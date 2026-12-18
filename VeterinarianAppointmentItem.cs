using VetClinicSystem.Models;

namespace VetClinicSystem.Models.ViewModels
{
    public class VeterinarianAppointmentItem
    {
        public int Id { get; set; }
        public string PetName { get; set; } = string.Empty;
        public string ServiceName { get; set; } = string.Empty;
        public DateTime StartAt { get; set; }
        public int DurationMinutes { get; set; }
        public AppointmentStatus Status { get; set; }
    }
}
