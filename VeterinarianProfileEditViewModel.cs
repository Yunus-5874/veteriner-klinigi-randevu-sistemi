using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace VetClinicSystem.Models.ViewModels
{
    public class VeterinarianProfileEditViewModel
    {
        [BindNever]
        public int Id { get; set; }

        [Required(ErrorMessage = "Ad soyad zorunludur.")]
        [StringLength(120)]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
        [StringLength(100)]
        public string Specialization { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ruhsat numarası zorunludur.")]
        [StringLength(50)]
        public string LicenseNumber { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? Biography { get; set; }

        public bool IsActive { get; set; }
    }
}