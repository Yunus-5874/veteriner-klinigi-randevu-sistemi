using System;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models;
using VetClinicSystem.Models.ViewModels;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers
{
    [Authorize(Roles = "Veterinarian")]
    public class VeterinarianVaccinesController
        : VaccineWorkflowController
    {
        public VeterinarianVaccinesController(
            ApplicationDbContext db) : base(db)
        {
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (userId is null)
                return Challenge();

            var activeIds = VaccineWorkflow
                .ActiveVets(Db)
                .Where(v => v.UserId == userId)
                .Select(v => v.Id);

            var cards = await Db.VaccineFollowUps
                .AsNoTracking()
                .Where(f =>
                    activeIds.Contains(
                        f.VeterinarianProfileId))
                .OrderBy(f => f.Status)
                .ThenBy(f => f.Pet.Name)
                .Select(f => new VaccineFollowUpCard
                {
                    EnrollmentId = f.Id,

                    PetId = f.PetId,

                    PetName = f.Pet.Name,

                    VeterinarianId =
                        f.VeterinarianProfileId,

                    VeterinarianName =
                        f.VeterinarianProfile.FullName,

                    Revision = f.Revision,

                    Status = f.Status,

                    DecisionNote = f.DecisionNote
                })
                .ToListAsync(cancellationToken);

            var doses = await Db.VaccinePlanDoses
                .AsNoTracking()
                .Where(d =>
                    activeIds.Contains(
                        d.VeterinarianProfileId) &&
                    activeIds.Contains(
                        d.VaccineFollowUp.VeterinarianProfileId))
                .OrderBy(d => d.DueAtUtc)
                .Select(VaccineDoseItem.Select)
                .ToListAsync(cancellationToken);

            var byEnrollment =
                doses.ToLookup(d => d.EnrollmentId);

            foreach (var card in cards)
            {
                card.Doses =
                    byEnrollment[card.EnrollmentId].ToList();
            }

            return View(cards);
        }

        private Task<VaccineFollowUp?> LoadAsync(
            int id,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            var activeVets =
                VaccineWorkflow.ActiveVets(Db);

            return Db.VaccineFollowUps
                .Include(f => f.Pet)
                .Where(f =>
                    f.Id == id &&
                    activeVets.Any(v =>
                        v.Id == f.VeterinarianProfileId &&
                        v.UserId == userId))
                .SingleOrDefaultAsync(cancellationToken);
        }

        private IActionResult Error(string message)
        {
            TempData["ErrorMessage"] = message;

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Decide(
            int id,
            int revision,
            string decision,
            string? note,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return Error("Form bilgilerini kontrol edin.");

            var f = await LoadAsync(
                id, cancellationToken);

            if (f is null)
                return NotFound();

            if (f.Revision != revision ||
                f.Status != VaccineFollowUpStatus.Pending)
            {
                return Error(
                    "Talep değişti veya daha önce yanıtlandı.");
            }

            if (decision != "approve" &&
                decision != "reject")
            {
                return Error("Geçersiz karar.");
            }

            if (note?.Trim().Length > 500)
            {
                return Error(
                    "Açıklama en fazla 500 karakter olabilir.");
            }

            f.Status = decision == "approve"
                ? VaccineFollowUpStatus.Approved
                : VaccineFollowUpStatus.Rejected;

            f.DecisionNote =
                string.IsNullOrWhiteSpace(note)
                    ? null
                    : note.Trim();

            f.DecidedAtUtc = DateTime.UtcNow;

            f.Revision++;

            VaccineWorkflow.Notify(
                Db,
                f.Pet.OwnerUserId,
                $"vax-decision:{f.RequestToken}",
                NotificationKind.VaccineFollowUpDecided,
                "Aşı takibi talebi",
                $"{f.Pet.Name} için aşı takibi talebiniz " +
                (f.Status == VaccineFollowUpStatus.Approved
                    ? "onaylandı."
                    : "reddedildi.") +
                (f.DecisionNote is null
                    ? ""
                    : $" Açıklama: {f.DecisionNote}"));

            if (await SaveAsync(cancellationToken))
            {
                TempData["SuccessMessage"] =
                    "Karar kaydedildi.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveDose(
            int id,
            int revision,
            int? doseId,
            string? vaccineName,
            string? dueLocal,
            string? notes,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return Error("Form bilgilerini kontrol edin.");

            var f = await LoadAsync(
                id, cancellationToken);

            if (f is null)
                return NotFound();

            if (f.Revision != revision ||
                f.Status != VaccineFollowUpStatus.Approved)
            {
                return Error(
                    "Takip henüz onaylı değil veya kayıt değişti.");
            }

            var name = vaccineName?.Trim();

            if (string.IsNullOrEmpty(name) ||
                name.Length > 120 ||
                notes?.Trim().Length > 1000)
            {
                return Error(
                    "Aşı adı ve açıklama uzunluğunu kontrol edin.");
            }

            if (!VaccineWorkflow.TryLocalToUtc(
                    dueLocal, out var dueUtc) ||
                dueUtc <= DateTime.UtcNow)
            {
                return Error(
                    "İleri bir tarih ve saat girin.");
            }

            if (await VaccineWorkflow.HasDoseTooCloseAsync(
                    Db, f.PetId, name, dueUtc, doseId, cancellationToken))
                return Error("Aynı aşı için dozlar arasında en az 24 saat olmalıdır.");

            VaccinePlanDose dose;

            if (doseId.HasValue)
            {
                var existing = await Db.VaccinePlanDoses
                    .SingleOrDefaultAsync(d =>
                        d.Id == doseId.Value &&
                        d.VaccineFollowUpId == id &&
                        d.VeterinarianProfileId ==
                            f.VeterinarianProfileId,
                        cancellationToken);

                if (existing is null)
                    return NotFound();

                if (existing.Status != VaccineDoseStatus.Planned)
                {
                    return Error(
                        "Yalnızca planlanan doz düzenlenebilir.");
                }

                dose = existing;

                if (dose.DueAtUtc != dueUtc ||
                    dose.VaccineName != name)
                {
                    dose.ScheduleVersion++;
                }
            }
            else
            {
                dose = new VaccinePlanDose
                {
                    VaccineFollowUpId = id,

                    VeterinarianProfileId =
                        f.VeterinarianProfileId
                };

                Db.VaccinePlanDoses.Add(dose);
            }

            dose.VaccineName = name;

            dose.DueAtUtc = dueUtc;

            dose.Notes =
                string.IsNullOrWhiteSpace(notes)
                    ? null
                    : notes.Trim();

            f.Revision++;

            if (await SaveAsync(cancellationToken))
            {
                TempData["SuccessMessage"] =
                    "Aşı planı kaydedildi.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateDoseStatus(
            int id,
            int revision,
            int doseId,
            string operation,
            string? administeredLocal,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
                return Error("Form bilgilerini kontrol edin.");

            var f = await LoadAsync(
                id, cancellationToken);

            if (f is null)
                return NotFound();

            if (f.Revision != revision ||
                f.Status != VaccineFollowUpStatus.Approved)
            {
                return Error(
                    "Takip henüz onaylı değil veya kayıt değişti.");
            }

            var dose = await Db.VaccinePlanDoses
                .SingleOrDefaultAsync(d =>
                    d.Id == doseId &&
                    d.VaccineFollowUpId == id &&
                    d.VeterinarianProfileId ==
                        f.VeterinarianProfileId,
                    cancellationToken);

            if (dose is null)
                return NotFound();

            if (dose.Status != VaccineDoseStatus.Planned)
            {
                return Error(
                    "Bu doz artık planlanmış durumda değil.");
            }

            if (operation == "complete")
            {
                if (!VaccineWorkflow.TryLocalToUtc(
                        administeredLocal,
                        out var actualUtc) ||
                    actualUtc > DateTime.UtcNow)
                {
                    return Error(
                        "Uygulama için geçerli bir geçmiş " +
                        "tarih ve saat girin.");
                }

                if (await VaccineWorkflow.HasDoseTooCloseAsync(
                        Db, f.PetId, dose.VaccineName, actualUtc, dose.Id, cancellationToken))
                    return Error("Aynı aşı için dozlar arasında en az 24 saat olmalıdır.");

                dose.Status =
                    VaccineDoseStatus.Administered;

                dose.AdministeredAtUtc = actualUtc;
            }
            else if (operation == "cancel")
            {
                dose.Status =
                    VaccineDoseStatus.Cancelled;
            }
            else
            {
                return Error("Geçersiz işlem.");
            }

            f.Revision++;

            if (await SaveAsync(cancellationToken))
            {
                TempData["SuccessMessage"] =
                    "Aşı kaydı güncellendi.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}