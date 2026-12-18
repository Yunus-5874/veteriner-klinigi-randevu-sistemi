namespace VetClinicSystem.Models
{
    public class VeterinarianWorkingHour
    {
        public int Id { get; set; }

        public DayOfWeek DayOfWeek { get; set; }

        public TimeOnly OpensAt { get; set; }

        public TimeOnly ClosesAt { get; set; }

        public bool IsClosed { get; set; }

        public int VeterinarianProfileId { get; set; }

        public VeterinarianProfile VeterinarianProfile { get; set; } = null!;
    }
}