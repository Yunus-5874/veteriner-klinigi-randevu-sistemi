using System;
using System.Globalization;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models;
using VetClinicSystem.Models.ViewModels;

namespace VetClinicSystem.Controllers
{
    [Authorize(Roles = "Veterinarian")]
    public class ExaminationsController : Controller
    {
        private readonly ApplicationDbContext _dbContext;

        public ExaminationsController(
            ApplicationDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (userId is null)
                return Challenge();

            var appointments = await _dbContext.Appointments
                .AsNoTracking()
                .Where(a =>
                    a.VeterinarianProfile.UserId == userId &&
                    (a.Status == AppointmentStatus.Approved ||
                     a.Status == AppointmentStatus.Completed))
                .OrderByDescending(a => a.StartAt)
                .Select(a => new ExaminationListItem
                {
                    AppointmentId = a.Id,

                    PetName = a.Pet.Name,

                    ServiceName = a.VeterinaryService.Name,

                    StartAt = a.StartAt,

                    IsCompleted =
                        a.Status == AppointmentStatus.Completed,

                    Notes = a.ExaminationNotes
                })
                .ToListAsync(cancellationToken);

            return View(appointments);
        }

        [HttpGet]
        public async Task<IActionResult> Create(
            int id,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (userId is null)
                return Challenge();

            var form = await LoadFormAsync(
                id, userId, cancellationToken);

            if (form is null)
                return NotFound();

            return View(form);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            int id,
            ExaminationFormViewModel model,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (userId is null)
                return Challenge();

            var form = await LoadFormAsync(
                id, userId, cancellationToken);

            if (form is null)
            {
                TempData["ErrorMessage"] =
                    "Randevu bulunamadı veya artık onaylı değil.";

                return RedirectToAction(nameof(Index));
            }

            if (!ModelState.IsValid)
            {
                form.Notes = model.Notes;
                return View(form);
            }

            var notes = model.Notes!.Trim();

            DateTime? examinedAtUtc = DateTime.UtcNow;

            // Not ve sahibine ait bildirim birlikte kaydedilir.

            await using var transaction =
                await _dbContext.Database
                    .BeginTransactionAsync(cancellationToken);

            var updated = await _dbContext.Appointments
                .Where(a =>
                    a.Id == id &&
                    a.VeterinarianProfile.UserId == userId &&
                    a.Status == AppointmentStatus.Approved)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(
                            a => a.ExaminationNotes,
                            notes)
                        .SetProperty(
                            a => a.ExaminedAtUtc,
                            examinedAtUtc)
                        .SetProperty(
                            a => a.Status,
                            AppointmentStatus.Completed),
                    cancellationToken);

            if (updated == 0)
            {
                TempData["ErrorMessage"] =
                    "Randevu artık onaylı değil veya yetkiniz yok.";

                return RedirectToAction(nameof(Index));
            }

            var target = await _dbContext.Appointments
                .AsNoTracking()
                .Where(a => a.Id == id)
                .Select(a => new
                {
                    OwnerUserId = a.Pet.OwnerUserId,

                    PetName = a.Pet.Name,

                    ServiceName = a.VeterinaryService.Name,

                    a.StartAt
                })
                .SingleAsync(cancellationToken);

            var date = target.StartAt.ToString(
                "dd.MM.yyyy HH:mm",
                CultureInfo.InvariantCulture);

            _dbContext.UserNotifications.Add(
                new UserNotification
                {
                    RecipientUserId = target.OwnerUserId,

                    DeduplicationKey = $"exam:{id}",

                    Kind = NotificationKind.ExaminationCompleted,

                    Title = "Muayene notunuz hazır",

                    Message =
                        $"{target.PetName} için " +
                        $"{target.ServiceName} " +
                        $"({date}) muayene notu:\n{notes}"
                });

            await _dbContext.SaveChangesAsync(
                cancellationToken);

            await transaction.CommitAsync(
                cancellationToken);

            TempData["SuccessMessage"] =
                "Muayene tamamlandı ve hayvan sahibine bildirim oluşturuldu.";

            return RedirectToAction(nameof(Index));
        }

        private Task<ExaminationFormViewModel?> LoadFormAsync(
            int id,
            string userId,
            CancellationToken cancellationToken)
        {
            return _dbContext.Appointments
                .AsNoTracking()
                .Where(a =>
                    a.Id == id &&
                    a.VeterinarianProfile.UserId == userId &&
                    a.Status == AppointmentStatus.Approved)
                .Select(a => new ExaminationFormViewModel
                {
                    AppointmentId = a.Id,

                    PetName = a.Pet.Name,

                    ServiceName = a.VeterinaryService.Name,

                    StartAt = a.StartAt
                })
                .SingleOrDefaultAsync(cancellationToken);
        }
    }
}