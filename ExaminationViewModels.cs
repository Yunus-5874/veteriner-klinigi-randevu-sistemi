using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace VetClinicSystem.Models.ViewModels
{
    public class ExaminationFormViewModel
    {
        [BindNever, ValidateNever]
        public int AppointmentId { get; set; }

        [BindNever, ValidateNever]
        public string PetName { get; set; }
            = string.Empty;

        [BindNever, ValidateNever]
        public string ServiceName { get; set; }
            = string.Empty;

        [BindNever, ValidateNever]
        public DateTime StartAt { get; set; }

        [Required(
            ErrorMessage = "Muayene notu zorunludur.")]
        [StringLength(
            2000,
            ErrorMessage = "Muayene notu en fazla 2000 karakter olabilir.")]
        [Display(Name = "Muayene notu")]
        public string? Notes { get; set; }
    }

    public class ExaminationListItem
    {
        public int AppointmentId { get; set; }

        public string PetName { get; set; }
            = string.Empty;

        public string ServiceName { get; set; }
            = string.Empty;

        public DateTime StartAt { get; set; }

        public bool IsCompleted { get; set; }

        public string? Notes { get; set; }
    }
}