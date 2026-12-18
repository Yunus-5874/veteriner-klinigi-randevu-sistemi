using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models;

namespace VetClinicSystem.Services;

public sealed record VaccineHistoryItem(
    string VaccineName, DateTime? AdministeredAtLocal, DateTime? NextDueAtLocal, string Status);

public sealed class PetVaccineHistoryService(ApplicationDbContext db)
{
    public async Task<List<VaccineHistoryItem>?> GetForOwnerAsync(int petId, string ownerId, CancellationToken ct = default)
    {
        if (petId <= 0 || string.IsNullOrWhiteSpace(ownerId) ||
            !await db.Pets.AsNoTracking().AnyAsync(p => p.Id == petId && p.OwnerUserId == ownerId, ct))
            return null;

        var legacy = await db.VaccineRecords.AsNoTracking()
            .Where(r => r.PetId == petId && r.Pet.OwnerUserId == ownerId)
            .Select(r => new { r.VaccineName, r.AdministeredOn, r.NextDueDate }).ToListAsync(ct);
        var doses = await db.VaccinePlanDoses.AsNoTracking()
            .Where(d => d.VaccineFollowUp.PetId == petId &&
                        d.VaccineFollowUp.Pet.OwnerUserId == ownerId &&
                        d.VaccineFollowUp.Status == VaccineFollowUpStatus.Approved &&
                        d.Status != VaccineDoseStatus.Cancelled)
            .Select(d => new { d.VaccineName, d.AdministeredAtUtc, d.DueAtUtc, d.Status }).ToListAsync(ct);

        return legacy.Select(r => new VaccineHistoryItem(r.VaccineName,
                r.AdministeredOn.ToDateTime(TimeOnly.MinValue),
                r.NextDueDate?.ToDateTime(TimeOnly.MinValue), "Geçmiş kayıt"))
            .Concat(doses.Select(d => new VaccineHistoryItem(d.VaccineName,
                d.AdministeredAtUtc.HasValue ? ClinicClock.FromUtc(d.AdministeredAtUtc.Value) : null,
                d.Status == VaccineDoseStatus.Planned ? ClinicClock.FromUtc(d.DueAtUtc) : null,
                d.Status == VaccineDoseStatus.Planned ? "Planlandı" : "Uygulandı")))
            .OrderByDescending(r => r.NextDueAtLocal ?? r.AdministeredAtLocal).ToList();
    }
}