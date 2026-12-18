namespace VetClinicSystem.Services
{
    public enum AppointmentBookingResult
    {
        Success,
        InvalidLocalTime,
        AppointmentUnavailable,
        StartMustBeFuture,
        PetNotOwned,
        ServiceUnavailable,
        VeterinarianUnavailable,
        VeterinarianNotAssignedToService,
        OutsideWorkingHours,
        TimeConflict
    }
}
namespace VetClinicSystem.Services
{
    public sealed record AppointmentBookingOutcome(AppointmentBookingResult Result, int? AppointmentId = null);
}