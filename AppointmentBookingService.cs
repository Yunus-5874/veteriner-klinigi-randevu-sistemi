using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using VetClinicSystem.Data;
using VetClinicSystem.Models;

namespace VetClinicSystem.Services
{
    public class AppointmentBookingService : IAppointmentBookingService
    {
        private readonly ApplicationDbContext _dbContext;

        private readonly IVeterinarianScheduleService _scheduleService;

        private readonly IVeterinarianEligibilityService _eligibilityService;

        public AppointmentBookingService(
            ApplicationDbContext dbContext,
            IVeterinarianScheduleService scheduleService,
            IVeterinarianEligibilityService eligibilityService)
        {
            _dbContext = dbContext;
            _scheduleService = scheduleService;
            _eligibilityService = eligibilityService;
        }

        public async Task<AppointmentBookingResult> CreateAsync(
            int petId, int veterinaryServiceId, int veterinarianProfileId,
            DateTime startAt, string ownerUserId, CancellationToken cancellationToken = default) =>
            (await CreateWithDetailsAsync(petId, veterinaryServiceId, veterinarianProfileId,
                startAt, ownerUserId, cancellationToken)).Result;

        public async Task<AppointmentBookingOutcome> CreateWithDetailsAsync(
            int petId, int veterinaryServiceId, int veterinarianProfileId,
            DateTime startAt, string ownerUserId, CancellationToken cancellationToken = default)
        {
            try
            {
                return await CreateCoreAsync(petId, veterinaryServiceId, veterinarianProfileId,
                    startAt, ownerUserId, cancellationToken, null);
            }
            catch (Exception ex) when (IsDeadlock(ex))
            {
                return new(AppointmentBookingResult.TimeConflict);
            }
        }

        public async Task<AppointmentBookingOutcome> RescheduleAsync(
            int appointmentId, int petId, int veterinaryServiceId, int veterinarianProfileId,
            DateTime startAt, string ownerUserId, CancellationToken cancellationToken = default)
        {
            try
            {
                return await CreateCoreAsync(petId, veterinaryServiceId, veterinarianProfileId,
                    startAt, ownerUserId, cancellationToken, appointmentId);
            }
            catch (Exception ex) when (IsDeadlock(ex))
            {
                return new(AppointmentBookingResult.TimeConflict);
            }
        }

        public async Task<bool> CancelAsync(int appointmentId, string ownerUserId, CancellationToken cancellationToken = default)
        {
            var now = ClinicClock.Now;
            var changed = await _dbContext.Appointments
                .Where(a => a.Id == appointmentId && a.Pet.OwnerUserId == ownerUserId &&
                    a.StartAt > now && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved))
                .ExecuteUpdateAsync(s => s.SetProperty(a => a.Status, AppointmentStatus.Cancelled), cancellationToken);
            return changed == 1;
        }

        private static bool IsDeadlock(Exception ex) =>
            ex is SqlException sql && sql.Number == 1205 ||
            ex.InnerException is not null && IsDeadlock(ex.InnerException);

        private async Task<AppointmentBookingOutcome> CreateCoreAsync(
            int petId, int veterinaryServiceId, int veterinarianProfileId,
            DateTime startAt, string ownerUserId, CancellationToken cancellationToken, int? appointmentId)
        {
            startAt = DateTime.SpecifyKind(startAt, DateTimeKind.Unspecified);
            if (startAt > DateTime.MaxValue.AddMinutes(-480) ||
                ClinicClock.Zone.IsInvalidTime(startAt) || ClinicClock.Zone.IsAmbiguousTime(startAt))
                return new(AppointmentBookingResult.InvalidLocalTime);
            // 1. Randevu gelecekte olmalıdır.
            if (startAt <= ClinicClock.Now)
            {
                return new(AppointmentBookingResult.StartMustBeFuture);
            }

            await using var transaction =
                await _dbContext.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable,
                    cancellationToken);

            Appointment? existing = null;
            if (appointmentId is int id)
            {
                var now = ClinicClock.Now;
                existing = await _dbContext.Appointments.SingleOrDefaultAsync(
                    a => a.Id == id && a.Pet.OwnerUserId == ownerUserId &&
                         a.Status == AppointmentStatus.Pending && a.StartAt > now,
                    cancellationToken);
                if (existing is null) return new(AppointmentBookingResult.AppointmentUnavailable);
            }

            // 2. Hayvanın giriş yapan kullanıcıya ait olduğunu kontrol et.
            var pet = await _dbContext.Pets
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    p => p.Id == petId &&
                         p.OwnerUserId == ownerUserId,
                    cancellationToken);

            if (pet is null)
            {
                return new(AppointmentBookingResult.PetNotOwned);
            }

            // 3. Hizmetin mevcut ve aktif olduğunu kontrol et.
            var veterinaryService = await _dbContext.VeterinaryServices
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    s => s.Id == veterinaryServiceId &&
                         s.IsActive,
                    cancellationToken);

            if (veterinaryService is null)
            {
                return new(AppointmentBookingResult.ServiceUnavailable);
            }

            // 4. Veterinerin mevcut ve aktif olduğunu kontrol et.
            var veterinarian = await _dbContext.VeterinarianProfiles
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    v => v.Id == veterinarianProfileId &&
                         v.IsActive,
                    cancellationToken);

            if (veterinarian is null)
            {
                return new(AppointmentBookingResult.VeterinarianUnavailable);
            }

            // 5. Veteriner seçilen hizmete atanmış mı?
            var canProvideService =
                await _eligibilityService.CanProvideServiceAsync(
                    veterinarianProfileId,
                    veterinaryServiceId,
                    cancellationToken);

            if (!canProvideService)
            {
                return new(AppointmentBookingResult.VeterinarianNotAssignedToService);
            }

            // 6. Randevu çalışma saatlerine uygun mu?
            var isWithinWorkingHours =
                await _scheduleService.IsAppointmentWithinWorkingHoursAsync(
                    veterinarianProfileId,
                    startAt,
                    veterinaryService.DurationMinutes,
                    cancellationToken);

            if (!isWithinWorkingHours)
            {
                return new(AppointmentBookingResult.OutsideWorkingHours);
            }

            // 7. Randevunun bitiş saatini hesapla.
            var requestedEndAt =
                startAt.AddMinutes(veterinaryService.DurationMinutes);

            // 8. Veteriner veya hayvan için saat çakışması kontrolü.
            var excludedId = appointmentId ?? 0;
            var hasConflict = await _dbContext.Appointments
                .AnyAsync(
                    a =>
                        a.Id != excludedId &&
                        (a.VeterinarianProfileId == veterinarianProfileId ||
                         a.PetId == petId) &&

                        (a.Status == AppointmentStatus.Pending ||
                         a.Status == AppointmentStatus.Approved) &&

                        a.StartAt < requestedEndAt &&

                        a.StartAt.AddMinutes(
                            a.DurationMinutesAtBooking) > startAt,

                    cancellationToken);

            if (hasConflict)
            {
                return new(AppointmentBookingResult.TimeConflict);
            }

            // 9. Randevuyu oluştur.
            var appointment = existing ?? new Appointment();
            appointment.StartAt = startAt;
            appointment.DurationMinutesAtBooking = veterinaryService.DurationMinutes;
            appointment.PriceAtBooking = veterinaryService.Price;
            appointment.Status = AppointmentStatus.Pending;
            appointment.PetId = petId;
            appointment.VeterinaryServiceId = veterinaryServiceId;
            appointment.VeterinarianProfileId = veterinarianProfileId;
            if (existing is null) _dbContext.Appointments.Add(appointment);

            // 10. Veritabanına kaydet.
            await _dbContext.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return new(AppointmentBookingResult.Success, appointment.Id);
        }
    }
}