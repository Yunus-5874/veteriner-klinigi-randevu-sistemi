using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models
{
    public class VaccineRecord
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Aşı adı zorunludur.")]
        [StringLength(120)]
        public string VaccineName { get; set; } = string.Empty;

        [DataType(DataType.Date)]
        public DateOnly AdministeredOn { get; set; }

        [DataType(DataType.Date)]
        public DateOnly? NextDueDate { get; set; }

        [StringLength(100)]
        public string? Manufacturer { get; set; }

        [StringLength(80)]
        public string? BatchNumber { get; set; }

        [StringLength(500)]
        public string? Notes { get; set; }

        // Aşı kaydının ait olduğu hayvan
        public int PetId { get; set; }

        public Pet Pet { get; set; } = null!;
    }
}