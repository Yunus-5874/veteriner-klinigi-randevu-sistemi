using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VetClinicSystem.Models
{
    public class VeterinarianProfile
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Ad soyad zorunludur.")]
        [StringLength(120, ErrorMessage = "Ad soyad en fazla 120 karakter olabilir.")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
        [StringLength(100, ErrorMessage = "Uzmanlık alanı en fazla 100 karakter olabilir.")]
        public string Specialization { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ruhsat numarası zorunludur.")]
        [StringLength(50, ErrorMessage = "Ruhsat numarası en fazla 50 karakter olabilir.")]
        public string LicenseNumber { get; set; } = string.Empty;

        [StringLength(1000, ErrorMessage = "Biyografi en fazla 1000 karakter olabilir.")]
        public string? Biography { get; set; }

        public bool IsActive { get; set; } = true;

        // Bu profilin giriş yaparken kullanacağı Identity hesabı
        [Required]
        public string UserId { get; set; } = string.Empty;

        public IdentityUser User { get; set; } = null!;

        public ICollection<VeterinarianWorkingHour> WorkingHours { get; set; }
            = new List<VeterinarianWorkingHour>();
    }
}