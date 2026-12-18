using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VetClinicSystem.Models.ViewModels
{
    public class AppointmentFormViewModel
    {
        [Range(1, int.MaxValue, ErrorMessage = "Bir hayvan seçmelisiniz.")]
        [Display(Name = "Hayvan")]
        public int PetId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Bir hizmet seçmelisiniz.")]
        [Display(Name = "Hizmet")]
        public int VeterinaryServiceId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Bir veteriner seçmelisiniz.")]
        [Display(Name = "Veteriner")]
        public int VeterinarianProfileId { get; set; }

        [Required(ErrorMessage = "Randevu tarih ve saati zorunludur.")]
        [DataType(DataType.DateTime)]
        [Display(Name = "Randevu tarih ve saati")]
        public DateTime? StartAt { get; set; }

        // Bu listeler form seçeneklerini görüntüler; gönderilen veriye güvenilmez.
        [ValidateNever]
        public List<SelectListItem> Pets { get; set; } = new();

        [ValidateNever]
        public List<SelectListItem> Services { get; set; } = new();

        [ValidateNever]
        public List<SelectListItem> Veterinarians { get; set; } = new();
    }
}