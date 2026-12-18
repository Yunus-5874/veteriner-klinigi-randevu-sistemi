using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models
{
    public class VeterinaryService
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hizmet adı zorunludur.")]
        [StringLength(
            100,
            ErrorMessage = "Hizmet adı en fazla 100 karakter olabilir.")]
        public string Name { get; set; } = string.Empty;

        [StringLength(
            500,
            ErrorMessage = "Açıklama en fazla 500 karakter olabilir.")]
        public string? Description { get; set; }

        [Range(
            5,
            480,
            ErrorMessage = "Hizmet süresi 5 ile 480 dakika arasında olmalıdır.")]
        public int DurationMinutes { get; set; }

        [Range(
            typeof(decimal),
            "0.01",
            "1000000",
            ErrorMessage = "Ücret 0'dan büyük olmalıdır.",
            ParseLimitsInInvariantCulture = true,
            ConvertValueInInvariantCulture = true)]
        public decimal Price { get; set; }

        public bool IsActive { get; set; } = true;
    }
}