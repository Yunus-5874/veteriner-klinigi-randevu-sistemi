using System;
using System.Collections.Generic;
using System.Globalization;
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
    [Authorize(Roles = "Member")]
    public class VaccineFollowUpsController
        : VaccineWorkflowController
    {
        public VaccineFollowUpsController(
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

            var pets = await Db.Pets
                .AsNoTracking()
                .Where(p => p.OwnerUserId == userId)
                .OrderBy(p => p.Name)
                .Select(p => new VaccineFollowUpCard
                {
                    PetId = p.Id,
                    PetName = p.Name
                })
                .ToListAsync(cancellationToken);

            var enrollments = await Db.VaccineFollowUps
                .AsNoTracking()
                .Where(f => f.Pet.OwnerUserId == userId)
                .Select(f => new VaccineFollowUpCard
                {
                    EnrollmentId = f.Id,
                    PetId = f.PetId,
                    Revision = f.Revision,

                    VeterinarianId =
                        f.VeterinarianProfileId,

                    VeterinarianName =
                        f.VeterinarianProfile.FullName,

                    Status = f.Status,
                    DecisionNote = f.DecisionNote
                })
                .ToDictionaryAsync(
                    f => f.PetId,
                    cancellationToken);

            var doses = await Db.VaccinePlanDoses
                .AsNoTracking()
                .Where(d =>
                    d.VaccineFollowUp.Pet.OwnerUserId == userId)
                .OrderByDescending(d => d.DueAtUtc)
                .Select(VaccineDoseItem.Select)
                .ToListAsync(cancellationToken);

            var dosesByEnrollment =
                doses.ToLookup(d => d.EnrollmentId);

            var oldRows = await Db.VaccineRecords
                .AsNoTracking()
                .Where(v => v.Pet.OwnerUserId == userId)
                .Select(v => new
                {
                    v.PetId,
                    v.VaccineName,
                    v.AdministeredOn,
                    v.NextDueDate
                })
                .ToListAsync(cancellationToken);

            var legacy = oldRows
                .Select(v => new LegacyVaccineItem
                {
                    PetId = v.PetId,

                    VaccineName = v.VaccineName,

                    AdministeredOn =
                        v.AdministeredOn.ToString(
                            "dd.MM.yyyy",
                            CultureInfo.InvariantCulture),

                    NextDueDate =
                        v.NextDueDate?.ToString(
                            "dd.MM.yyyy",
                            CultureInfo.InvariantCulture)
                })
                .ToLookup(v => v.PetId);

            foreach (var pet in pets)
            {
                pet.LegacyRecords =
                    legacy[pet.PetId].ToList();

                if (!enrollments.TryGetValue(
                    pet.PetId, out var enrollment))
                {
                    continue;
                }

                pet.EnrollmentId =
                    enrollment.EnrollmentId;

                pet.Revision =
                    enrollment.Revision;

                pet.VeterinarianId =
                    enrollment.VeterinarianId;

                pet.VeterinarianName =
                    enrollment.VeterinarianName;

                pet.Status =
                    enrollment.Status;

                pet.DecisionNote =
                    enrollment.DecisionNote;

                pet.Doses =
                    dosesByEnrollment[
                        enrollment.EnrollmentId
                    ].ToList();
            }

            var vets = await VaccineWorkflow
                .ActiveVets(Db)
                .AsNoTracking()
                .OrderBy(v => v.FullName)
                .Select(v => new VaccineVetOption
                {
                    Id = v.Id,
                    Name = v.FullName,
                    Specialization = v.Specialization
                })
                .ToListAsync(cancellationToken);

            return View(new VaccineOwnerPage
            {
                Pets = pets,
                Veterinarians = vets
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Submit(
            int petId,
            int veterinarianId,
            int revision,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] =
                    "Form bilgilerini kontrol edin.";

                return RedirectToAction(nameof(Index));
            }

            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (userId is null)
                return Challenge();

            var pet = await Db.Pets
                .AsNoTracking()
                .Where(p =>
                    p.Id == petId &&
                    p.OwnerUserId == userId)
                .Select(p => new
                {
                    p.Id,
                    p.Name
                })
                .SingleOrDefaultAsync(cancellationToken);

            if (pet is null)
                return NotFound();

            var vet = await VaccineWorkflow
                .ActiveVets(Db)
                .AsNoTracking()
                .Where(v => v.Id == veterinarianId)
                .Select(v => new
                {
                    v.Id,
                    v.UserId,
                    v.FullName
                })
                .SingleOrDefaultAsync(cancellationToken);

            if (vet is null)
            {
                TempData["ErrorMessage"] =
                    "Aktif bir veteriner seçin.";

                return RedirectToAction(nameof(Index));
            }

            var followUp = await Db.VaccineFollowUps
                .Include(f => f.Doses)
                .SingleOrDefaultAsync(
                    f => f.PetId == petId,
                    cancellationToken);

            if ((followUp?.Revision ?? 0) != revision)
            {
                TempData["ErrorMessage"] =
                    "Takip kaydı değişti. Sayfayı yenileyin.";

                return RedirectToAction(nameof(Index));
            }

            if (followUp is not null &&
                followUp.VeterinarianProfileId == veterinarianId &&
                followUp.Status != VaccineFollowUpStatus.Rejected)
            {
                TempData["ErrorMessage"] =
                    "Bu veteriner zaten seçili.";

                return RedirectToAction(nameof(Index));
            }

            if (followUp is null)
            {
                followUp = new VaccineFollowUp
                {
                    PetId = petId
                };

                Db.VaccineFollowUps.Add(followUp);
            }
            else
            {
                // Veteriner değiştiğinde eski planlar iptal edilir.

                foreach (var dose in followUp.Doses.Where(
                    d => d.Status == VaccineDoseStatus.Planned))
                {
                    dose.Status =
                        VaccineDoseStatus.Cancelled;
                }

                followUp.Revision++;
            }

            followUp.VeterinarianProfileId = veterinarianId;

            followUp.Status =
                VaccineFollowUpStatus.Pending;

            followUp.RequestToken = Guid.NewGuid();

            followUp.RequestedAtUtc = DateTime.UtcNow;

            followUp.DecidedAtUtc = null;

            followUp.DecisionNote = null;

            VaccineWorkflow.Notify(
                Db,
                vet.UserId,
                $"vax-request:{followUp.RequestToken}",
                NotificationKind.VaccineFollowUpRequested,
                "Aşı takibi talebi",
                $"{pet.Name} için aşı takibi talebi aldınız. " +
                "Veteriner aşı takip ekranından yanıtlayabilirsiniz.");

            if (await SaveAsync(cancellationToken))
            {
                TempData["SuccessMessage"] =
                    $"{vet.FullName} için takip talebi gönderildi.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}