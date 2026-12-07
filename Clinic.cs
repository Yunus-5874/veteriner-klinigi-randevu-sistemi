using System.C.    omponentModel.DataAnnotations;

namespace VetClinicSystem.Models;

public class Clinic
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(120)]
    public string Name { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Address { get; set; }

    [Phone]
    public string? Phone { get; set; }

    [EmailAddress]
    public string? Email { get; set; }

    public ICollection<ClinicWorkingHour> WorkingHours { get; set; }
        = new List<ClinicWorkingHour>();
}
