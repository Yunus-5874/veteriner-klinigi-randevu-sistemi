using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models.ViewModels;

public sealed class ClinicHourInput
{
    [Range(0, 6)]
    public int Day { get; set; }
    public bool IsClosed { get; set; }
    [DataType(DataType.Time)]
    public TimeOnly? OpensAt { get; set; }
    [DataType(DataType.Time)]
    public TimeOnly? ClosesAt { get; set; }
}

public sealed class ClinicForm : IValidatableObject
{
    [Required, StringLength(120), Display(Name = "Klinik adı")]
    public string Name { get; set; } = "";
    [StringLength(250), Display(Name = "Adres")]
    public string? Address { get; set; }
    [Phone, StringLength(20), Display(Name = "Telefon")]
    public string? Phone { get; set; }
    [EmailAddress, StringLength(254), Display(Name = "E-posta")]
    public string? Email { get; set; }
    public List<ClinicHourInput> Hours { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Hours is null || Hours.Count != 7 || Hours.Any(h => h is null) ||
            Hours.Select(h => h.Day).Distinct().Count() != 7 ||
            Hours.Any(h => h.Day < 0 || h.Day > 6))
        {
            yield return new ValidationResult("Haftanın yedi günü birer kez belirtilmelidir.");
            yield break;
        }
        foreach (var h in Hours.Where(h => !h.IsClosed))
        {
            if (h.OpensAt is null || h.ClosesAt is null || h.OpensAt >= h.ClosesAt)
                yield return new ValidationResult("Açık günlerde bitiş saati başlangıçtan sonra olmalıdır.");
        }
    }

    public static ClinicForm Empty() => new()
    {
        Hours = new[] { 1, 2, 3, 4, 5, 6, 0 }.Select(day => new ClinicHourInput
        {
            Day = day,
            IsClosed = true,
            OpensAt = new TimeOnly(9, 0),
            ClosesAt = new TimeOnly(17, 0)
        }).ToList()
    };
}