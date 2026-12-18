using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VetClinicSystem.Models.ViewModels
{
    public class VeterinarianWorkingHourFormViewModel
    {
        [Range(1, int.MaxValue, ErrorMessage = "Bir veteriner seçmelisiniz.")]
        [Display(Name = "Veteriner")]
        public int VeterinarianProfileId { get; set; }

        [Display(Name = "Haftanın günü")]
        public DayOfWeek DayOfWeek { get; set; }

        [DataType(DataType.Time)]
        [Display(Name = "Başlangıç saati")]
        public TimeOnly? OpensAt { get; set; }

        [DataType(DataType.Time)]
        [Display(Name = "Bitiş saati")]
        public TimeOnly? ClosesAt { get; set; }

        [Display(Name = "Bu gün kapalı")]
        public bool IsClosed { get; set; }

        [ValidateNever]
        public List<SelectListItem> Veterinarians { get; set; } = new();

        [ValidateNever]
        public List<SelectListItem> Days { get; set; } = new();
    }
}