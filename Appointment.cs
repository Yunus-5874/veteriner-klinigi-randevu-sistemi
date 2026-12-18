using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models
{
    public class Appointment
    {
        public int Id { get; set; }

        [Required]
        public DateTime StartAt { get; set; }

        [Range(5, 480)]
        public int DurationMinutesAtBooking { get; set; }

        [Range(
            typeof(decimal),
            "0.01",
            "1000000",
            ParseLimitsInInvariantCulture = true,
            ConvertValueInInvariantCulture = true)]
        public decimal PriceAtBooking { get; set; }

        public AppointmentStatus Status { get; set; }
            = AppointmentStatus.Pending;

        [StringLength(500)]
        public string? CancellationReason { get; set; }

        public DateTime CreatedAtUtc { get; set; }
            = DateTime.UtcNow;

        [StringLength(2000)]
        public string? ExaminationNotes { get; set; }

        public DateTime? ExaminedAtUtc { get; set; }

        public int PetId { get; set; }

        public Pet Pet { get; set; } = null!;

        public int VeterinaryServiceId { get; set; }

        public VeterinaryService VeterinaryService { get; set; }
            = null!;

        public int VeterinarianProfileId { get; set; }

        public VeterinarianProfile VeterinarianProfile
        {
            get;
            set;
        } = null!;
    }
}