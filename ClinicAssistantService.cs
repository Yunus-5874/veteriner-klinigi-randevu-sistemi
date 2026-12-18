using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models;

namespace VetClinicSystem.Services;

public sealed record AvailableSlot(int VeterinarianId, string VeterinarianName, DateTime StartAt, DateTime EndAt);
public sealed record AppointmentReceipt(int AppointmentId, string Status);
public sealed record AssistantResult<T>(T? Data, string? Code = null, string? Message = null) where T : class
{
    public static AssistantResult<T> Ok(T data) => new(data);
    public static AssistantResult<T> Fail(string code, string message) => new(null, code, message);
}

public sealed class ClinicAssistantService(
    ApplicationDbContext db, ClinicHoursService clinicHours,
    IVeterinarianEligibilityService eligibility, IAppointmentBookingService booking,
    PetVaccineHistoryService history)
{
    public async Task<AssistantResult<List<AvailableSlot>>> GetSlotsAsync(int serviceId, string? date, CancellationToken ct = default)
    {
        if (serviceId <= 0 || !DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var day) ||
            day < DateOnly.FromDateTime(ClinicClock.Today) ||
            day > DateOnly.FromDateTime(ClinicClock.Today.AddDays(90)))
            return AssistantResult<List<AvailableSlot>>.Fail("invalid", "Geçerli bir hizmet ve bugün ile 90 gün arasında tarih girin.");

        var duration = await db.VeterinaryServices.AsNoTracking().Where(s => s.Id == serviceId && s.IsActive)
            .Select(s => (int?)s.DurationMinutes).SingleOrDefaultAsync(ct);
        if (duration is null)
            return AssistantResult<List<AvailableSlot>>.Fail("not_found", "Hizmet bulunamadı.");

        var clinic = await clinicHours.GetWindowAsync(day.DayOfWeek, ct);
        if (clinic is null) return AssistantResult<List<AvailableSlot>>.Ok(new());
        var vets = await eligibility.GetForServiceAsync(serviceId, ct);
        var ids = vets.Select(v => v.Id).ToList();
        var hours = await db.VeterinarianWorkingHours.AsNoTracking()
            .Where(h => ids.Contains(h.VeterinarianProfileId) && h.DayOfWeek == day.DayOfWeek && !h.IsClosed)
            .ToListAsync(ct);
        var dayStart = day.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);
        var busy = await db.Appointments.AsNoTracking()
            .Where(a => ids.Contains(a.VeterinarianProfileId) &&
                (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved) &&
                a.StartAt < dayEnd && a.StartAt.AddMinutes(a.DurationMinutesAtBooking) > dayStart)
            .Select(a => new { a.VeterinarianProfileId, a.StartAt, a.DurationMinutesAtBooking }).ToListAsync(ct);

        var slots = new List<AvailableSlot>();
        foreach (var vet in vets)
        {
            var hour = hours.SingleOrDefault(h => h.VeterinarianProfileId == vet.Id);
            if (hour is null) continue;
            var window = new HoursWindow(hour.OpensAt, hour.ClosesAt);
            for (var start = day.ToDateTime(clinic.OpensAt);
                 start < day.ToDateTime(clinic.ClosesAt); start = start.AddMinutes(15))
            {
                if (start <= ClinicClock.Now || !clinic.Contains(start, duration.Value) ||
                    !window.Contains(start, duration.Value)) continue;
                var end = start.AddMinutes(duration.Value);
                if (busy.Any(a => a.VeterinarianProfileId == vet.Id &&
                    a.StartAt < end && a.StartAt.AddMinutes(a.DurationMinutesAtBooking) > start)) continue;
                slots.Add(new(vet.Id, vet.FullName, start, end));
            }
        }
        return AssistantResult<List<AvailableSlot>>.Ok(slots.OrderBy(s => s.StartAt).ThenBy(s => s.VeterinarianName).ToList());
    }

    public async Task<AssistantResult<List<VaccineHistoryItem>>> GetVaccinesAsync(int petId, string ownerId, CancellationToken ct = default)
    {
        var items = await history.GetForOwnerAsync(petId, ownerId, ct);
        return items is null
            ? AssistantResult<List<VaccineHistoryItem>>.Fail("not_found", "Hayvan bulunamadı.")
            : AssistantResult<List<VaccineHistoryItem>>.Ok(items);
    }

    public async Task<AssistantResult<AppointmentReceipt>> CreateAppointmentAsync(
        int petId, int serviceId, int veterinarianId, string? startAt, string ownerId, CancellationToken ct = default)
    {
        if (petId <= 0 || serviceId <= 0 || veterinarianId <= 0 || string.IsNullOrWhiteSpace(ownerId) ||
            !DateTime.TryParseExact(startAt, "yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var local))
            return AssistantResult<AppointmentReceipt>.Fail("invalid", "Kimlikleri ve yyyy-MM-ddTHH:mm biçiminde Türkiye saatini girin.");

        var result = await booking.CreateWithDetailsAsync(petId, serviceId, veterinarianId, local, ownerId, ct);
        return result.Result switch
        {
            AppointmentBookingResult.Success => AssistantResult<AppointmentReceipt>.Ok(new(result.AppointmentId!.Value, "Pending")),
            AppointmentBookingResult.TimeConflict => AssistantResult<AppointmentReceipt>.Fail("conflict", "Saat hayvan veya veteriner için dolu."),
            AppointmentBookingResult.PetNotOwned => AssistantResult<AppointmentReceipt>.Fail("not_found", "Hayvan bulunamadı."),
            AppointmentBookingResult.ServiceUnavailable or AppointmentBookingResult.VeterinarianUnavailable =>
                AssistantResult<AppointmentReceipt>.Fail("not_found", "Hizmet veya veteriner bulunamadı."),
            AppointmentBookingResult.VeterinarianNotAssignedToService =>
                AssistantResult<AppointmentReceipt>.Fail("invalid", "Veteriner bu hizmeti vermiyor."),
            AppointmentBookingResult.OutsideWorkingHours =>
                AssistantResult<AppointmentReceipt>.Fail("invalid", "Saat klinik veya veteriner çalışma saatleri dışında."),
            _ => AssistantResult<AppointmentReceipt>.Fail("invalid", "Geçerli ve gelecekte bir saat seçin.")
        };
    }
}