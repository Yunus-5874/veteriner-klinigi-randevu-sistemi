using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models.ViewModels
{
    public class PetFormViewModel
    {
        [Required(ErrorMessage = "Hayvan adı zorunludur.")]
        [StringLength(80)]
        [Display(Name = "Hayvan adı")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Hayvan türü zorunludur.")]
        [StringLength(50)]
        [Display(Name = "Tür")]
        public string Species { get; set; } = string.Empty;

        [StringLength(80)]
        [Display(Name = "Irk")]
        public string? Breed { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Doğum tarihi")]
        public DateOnly? BirthDate { get; set; }

        [Required(ErrorMessage = "Kilo zorunludur.")]
        [Range(typeof(decimal), "0.01", "1000", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
        [Display(Name = "Kilo (kg)")]
        public decimal? WeightKg { get; set; }

        [StringLength(20)]
        [Display(Name = "Cinsiyet")]
        public string? Sex { get; set; }

        [StringLength(500)]
        [Display(Name = "Notlar")]
        public string? Notes { get; set; }
    }
}