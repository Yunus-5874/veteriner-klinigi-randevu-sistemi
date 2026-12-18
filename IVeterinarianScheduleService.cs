namespace VetClinicSystem.Services
{
    public interface IVeterinarianScheduleService
    {
        Task<bool> IsAppointmentWithinWorkingHoursAsync(
            int veterinarianProfileId,
            DateTime startAt,
            int durationMinutes,
            CancellationToken cancellationToken = default);
    }
}