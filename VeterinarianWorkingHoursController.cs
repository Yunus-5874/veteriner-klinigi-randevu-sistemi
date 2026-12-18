using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models;
using VetClinicSystem.Models.ViewModels;

namespace VetClinicSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class VeterinarianWorkingHoursController : Controller
    {
        private readonly ApplicationDbContext _dbContext;

        public VeterinarianWorkingHoursController(
            ApplicationDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<IActionResult> Index()
        {
            var workingHours = await _dbContext.VeterinarianWorkingHours
                .AsNoTracking()
                .Include(hour => hour.VeterinarianProfile)
                .OrderBy(hour => hour.VeterinarianProfile.FullName)
                .ThenBy(hour => hour.DayOfWeek)
                .ToListAsync();

            return View(workingHours);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new VeterinarianWorkingHourFormViewModel();
            await LoadOptionsAsync(model);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            VeterinarianWorkingHourFormViewModel model)
        {
            if (!Enum.IsDefined(typeof(DayOfWeek), model.DayOfWeek))
            {
                ModelState.AddModelError(
                    nameof(model.DayOfWeek),
                    "Geçerli bir gün seçmelisiniz.");
            }

            var veterinarianExists =
                await _dbContext.VeterinarianProfiles.AnyAsync(profile =>
                    profile.Id == model.VeterinarianProfileId &&
                    profile.IsActive);

            if (!veterinarianExists)
            {
                ModelState.AddModelError(
                    nameof(model.VeterinarianProfileId),
                    "Seçilen etkin veteriner bulunamadı.");
            }

            if (!model.IsClosed)
            {
                if (model.OpensAt is null || model.ClosesAt is null)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "Açık günler için başlangıç ve bitiş saatlerini girmelisiniz.");
                }
                else if (model.OpensAt.Value >= model.ClosesAt.Value)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "Bitiş saati başlangıç saatinden sonra olmalıdır.");
                }
            }

            var duplicateDay = await _dbContext.VeterinarianWorkingHours
                .AnyAsync(hour =>
                    hour.VeterinarianProfileId ==
                        model.VeterinarianProfileId &&
                    hour.DayOfWeek == model.DayOfWeek);

            if (duplicateDay)
            {
                ModelState.AddModelError(
                    nameof(model.DayOfWeek),
                    "Bu veteriner için seçilen güne ait çalışma saati zaten var.");
            }

            if (!ModelState.IsValid)
            {
                await LoadOptionsAsync(model);
                return View(model);
            }

            var workingHour = new VeterinarianWorkingHour
            {
                VeterinarianProfileId = model.VeterinarianProfileId,
                DayOfWeek = model.DayOfWeek,
                IsClosed = model.IsClosed,
                OpensAt = model.IsClosed
                    ? TimeOnly.MinValue
                    : model.OpensAt!.Value,
                ClosesAt = model.IsClosed
                    ? TimeOnly.MinValue
                    : model.ClosesAt!.Value
            };

            _dbContext.VeterinarianWorkingHours.Add(workingHour);
            await _dbContext.SaveChangesAsync();

            TempData["SuccessMessage"] = "Çalışma saati kaydedildi.";
            return RedirectToAction(nameof(Index));
        }

        private async Task LoadOptionsAsync(
            VeterinarianWorkingHourFormViewModel model)
        {
            model.Veterinarians = await _dbContext.VeterinarianProfiles
                .AsNoTracking()
                .Where(profile => profile.IsActive)
                .OrderBy(profile => profile.FullName)
                .Select(profile => new SelectListItem
                {
                    Value = profile.Id.ToString(),
                    Text = profile.FullName
                })
                .ToListAsync();

            model.Days = new List<SelectListItem>
            {
                new() { Value = nameof(DayOfWeek.Monday), Text = "Pazartesi" },
                new() { Value = nameof(DayOfWeek.Tuesday), Text = "Salı" },
                new() { Value = nameof(DayOfWeek.Wednesday), Text = "Çarşamba" },
                new() { Value = nameof(DayOfWeek.Thursday), Text = "Perşembe" },
                new() { Value = nameof(DayOfWeek.Friday), Text = "Cuma" },
                new() { Value = nameof(DayOfWeek.Saturday), Text = "Cumartesi" },
                new() { Value = nameof(DayOfWeek.Sunday), Text = "Pazar" }
            };
        }
    }
}