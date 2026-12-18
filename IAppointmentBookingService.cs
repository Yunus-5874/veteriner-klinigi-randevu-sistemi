namespace VetClinicSystem.Services
{
    public interface IAppointmentBookingService
    {
        Task<AppointmentBookingResult> CreateAsync(
            int petId,
            int veterinaryServiceId,
            int veterinarianProfileId,
            DateTime startAt,
            string ownerUserId,
            CancellationToken cancellationToken = default);

        Task<AppointmentBookingOutcome> CreateWithDetailsAsync(
            int petId, int veterinaryServiceId, int veterinarianProfileId,
            DateTime startAt, string ownerUserId, CancellationToken cancellationToken = default);

        Task<AppointmentBookingOutcome> RescheduleAsync(
            int appointmentId, int petId, int veterinaryServiceId, int veterinarianProfileId,
            DateTime startAt, string ownerUserId, CancellationToken cancellationToken = default);

        Task<bool> CancelAsync(int appointmentId, string ownerUserId, CancellationToken cancellationToken = default);
    }
}