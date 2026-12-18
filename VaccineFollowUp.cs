using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models
{
    public enum VaccineFollowUpStatus
    {
        Pending = 0,
        Approved = 1,
        Rejected = 2
    }

    public enum VaccineDoseStatus
    {
        Planned = 0,
        Administered = 1,
        Cancelled = 2
    }

    public class VaccineFollowUp
    {
        public int Id { get; set; }

        public int PetId { get; set; }

        public Pet Pet { get; set; } = null!;

        public int VeterinarianProfileId { get; set; }

        public VeterinarianProfile VeterinarianProfile
        {
            get;
            set;
        } = null!;

        public VaccineFollowUpStatus Status { get; set; }
            = VaccineFollowUpStatus.Pending;

        public Guid RequestToken { get; set; }
            = Guid.NewGuid();

        public DateTime RequestedAtUtc { get; set; }
            = DateTime.UtcNow;

        public DateTime? DecidedAtUtc { get; set; }

        [StringLength(500)]
        public string? DecisionNote { get; set; }

        // Her değişiklikte artırılır.

        [ConcurrencyCheck]
        public int Revision { get; set; } = 1;

        public ICollection<VaccinePlanDose> Doses
        {
            get;
            set;
        } = new List<VaccinePlanDose>();
    }

    public class VaccinePlanDose
    {
        public int Id { get; set; }

        public int VaccineFollowUpId { get; set; }

        public VaccineFollowUp VaccineFollowUp
        {
            get;
            set;
        } = null!;

        // Veteriner değişse bile eski kaydın veterineri korunur.

        public int VeterinarianProfileId { get; set; }

        public VeterinarianProfile VeterinarianProfile
        {
            get;
            set;
        } = null!;

        [Required, StringLength(120)]
        public string VaccineName { get; set; }
            = string.Empty;

        public DateTime DueAtUtc { get; set; }

        public VaccineDoseStatus Status { get; set; }
            = VaccineDoseStatus.Planned;

        public DateTime? AdministeredAtUtc { get; set; }

        public DateTime CreatedAtUtc { get; set; }
            = DateTime.UtcNow;

        [StringLength(1000)]
        public string? Notes { get; set; }

        // Tarih veya aşı adı değiştiğinde artırılır.

        public int ScheduleVersion { get; set; } = 1;
    }
}