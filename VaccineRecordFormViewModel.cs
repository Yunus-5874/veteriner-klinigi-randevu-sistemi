using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models.ViewModels
{
    public class VaccineRecordFormViewModel : IValidatableObject
    {
        [Required(ErrorMessage = "Aşı adı zorunludur.")]
        [StringLength(120)]
        [Display(Name = "Aşı adı")]
        public string VaccineName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Uygulama tarihi zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Uygulama tarihi")]
        public DateOnly? AdministeredOn { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Sonraki doz tarihi")]
        public DateOnly? NextDueDate { get; set; }

        [StringLength(100)]
        [Display(Name = "Üretici")]
        public string? Manufacturer { get; set; }

        [StringLength(80)]
        [Display(Name = "Seri numarası")]
        public string? BatchNumber { get; set; }

        [StringLength(500)]
        [Display(Name = "Notlar")]
        public string? Notes { get; set; }

        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);

            if (AdministeredOn.HasValue && AdministeredOn.Value > today)
            {
                yield return new ValidationResult(
                    "Uygulama tarihi gelecekte olamaz.",
                    new[] { nameof(AdministeredOn) });
            }

            if (AdministeredOn.HasValue &&
                NextDueDate.HasValue &&
                NextDueDate.Value < AdministeredOn.Value)
            {
                yield return new ValidationResult(
                    "Sonraki doz tarihi uygulama tarihinden önce olamaz.",
                    new[] { nameof(NextDueDate) });
            }
        }
    }
}