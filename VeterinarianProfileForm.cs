using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models.ViewModels
{
    public class VeterinarianProfileForm
    {
        [Required(ErrorMessage = "Ad soyad zorunludur.")]
        [StringLength(120, ErrorMessage = "Ad soyad en fazla 120 karakter olabilir.")]
        [Display(Name = "Ad Soyad")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
        [StringLength(100, ErrorMessage = "Uzmanlık en fazla 100 karakter olabilir.")]
        [Display(Name = "Uzmanlık")]
        public string Specialization { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ruhsat numarası zorunludur.")]
        [StringLength(50, ErrorMessage = "Ruhsat numarası en fazla 50 karakter olabilir.")]
        [Display(Name = "Ruhsat Numarası")]
        public string LicenseNumber { get; set; } = string.Empty;

        [StringLength(1000, ErrorMessage = "Biyografi en fazla 1000 karakter olabilir.")]
        [Display(Name = "Biyografi")]
        public string? Biography { get; set; }

        [Display(Name = "Aktif")]
        public bool IsActive { get; set; } = true;
    }

    public class VeterinarianAccountForm
    {
        [Required(ErrorMessage = "E-posta zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin.")]
        [StringLength(256)]
        [Display(Name = "E-posta")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre zorunludur.")]
        [DataType(DataType.Password)]
        [Display(Name = "Başlangıç şifresi")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifreyi tekrar girin.")]
        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "Şifreler eşleşmiyor.")]
        [Display(Name = "Şifre tekrar")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Display(Name = "E-posta adresinin veterinere ait olduğunu doğruladım")]
        public bool EmailVerified { get; set; }
    }

    public class CreateVeterinarianForm : VeterinarianProfileForm
    {
        public VeterinarianAccountForm Account { get; set; } = new();
    }

    public class ChangeVeterinarianAccountForm : VeterinarianAccountForm
    {
        [Required(ErrorMessage = "Eski hesabın ne olacağını seçin.")]
        [Display(Name = "Eski hesap")]
        public bool? KeepOldAsMember { get; set; }
    }
}