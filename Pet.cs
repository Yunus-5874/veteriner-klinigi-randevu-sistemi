using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VetClinicSystem.Models
{
    public class Pet
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hayvan adı zorunludur.")]
        [StringLength(80)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Hayvan türü zorunludur.")]
        [StringLength(50)]
        public string Species { get; set; } = string.Empty;

        [StringLength(80)]
        public string? Breed { get; set; }

        [DataType(DataType.Date)]
        public DateOnly? BirthDate { get; set; }

        [Range(typeof(decimal), "0.01", "1000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
        public decimal? WeightKg { get; set; }

        [StringLength(20)]
        public string? Sex { get; set; }

        [StringLength(500)]
        public string? Notes { get; set; }

        // Hayvanın sahibi olan Identity hesabı
        [Required]
        public string OwnerUserId { get; set; } = string.Empty;

        public IdentityUser Owner { get; set; } = null!;

        public ICollection<VaccineRecord> VaccineRecords { get; set; }
            = new List<VaccineRecord>();
    }
}