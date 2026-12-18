using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models;
using VetClinicSystem.Models.ViewModels;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers
{
    [Authorize(Roles = "Member")]
    public class AppointmentsController : Controller
    {
        private readonly ApplicationDbContext _dbContext;
        private readonly IAppointmentBookingService _bookingService;

        public AppointmentsController(
            ApplicationDbContext dbContext,
            IAppointmentBookingService bookingService)
        {
            _dbContext = dbContext;
            _bookingService = bookingService;
        }

        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userId is null)
            {
                return Challenge();
            }

            var appointments = await _dbContext.Appointments
                .AsNoTracking()
                .Include(a => a.Pet)
                .Include(a => a.VeterinaryService)
                .Include(a => a.VeterinarianProfile)
                .Where(a => a.Pet.OwnerUserId == userId)
                .OrderByDescending(a => a.StartAt)
                .ToListAsync();

            return View(appointments);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userId is null)
            {
                return Challenge();
            }

            var viewModel = new AppointmentFormViewModel();
            await LoadFormOptionsAsync(viewModel, userId);

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AppointmentFormViewModel model)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userId is null)
            {
                return Challenge();
            }

            if (!ModelState.IsValid || model.StartAt is null)
            {
                await LoadFormOptionsAsync(model, userId);
                return View(model);
            }

            var result = await _bookingService.CreateAsync(
                model.PetId,
                model.VeterinaryServiceId,
                model.VeterinarianProfileId,
                model.StartAt.Value,
                userId);

            if (result == AppointmentBookingResult.Success)
            {
                TempData["SuccessMessage"] =
                    "Randevu isteğiniz oluşturuldu.";

                return RedirectToAction(nameof(Index));
            }

            var errorMessage = result switch
            {
                AppointmentBookingResult.StartMustBeFuture =>
                    "Randevu tarihi ve saati gelecekte olmalıdır.",

                AppointmentBookingResult.PetNotOwned =>
                    "Seçilen hayvan hesabınıza ait değil.",

                AppointmentBookingResult.ServiceUnavailable =>
                    "Seçilen hizmet şu anda kullanılamıyor.",

                AppointmentBookingResult.VeterinarianUnavailable =>
                    "Seçilen veteriner şu anda kullanılamıyor.",

                AppointmentBookingResult.VeterinarianNotAssignedToService =>
                    "Seçilen veteriner bu hizmeti vermemektedir.",

                AppointmentBookingResult.OutsideWorkingHours =>
                    "Seçilen saat veterinerin çalışma saatleri dışında.",

                AppointmentBookingResult.TimeConflict =>
                    "Bu saat seçilen hayvan veya veteriner için dolu.",

                _ => "Randevu oluşturulamadı. Bilgileri kontrol edip tekrar deneyin."
            };

            ModelState.AddModelError(string.Empty, errorMessage);
            await LoadFormOptionsAsync(model, userId);

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id, CancellationToken ct)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId is null) return Challenge();
            var appointment = await _dbContext.Appointments.AsNoTracking()
                .Include(a => a.Pet).Include(a => a.VeterinaryService).Include(a => a.VeterinarianProfile)
                .SingleOrDefaultAsync(a => a.Id == id && a.Pet.OwnerUserId == userId, ct);
            return appointment is null ? NotFound() : View(appointment);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id, CancellationToken ct)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId is null) return Challenge();
            var now = ClinicClock.Now;
            var appointment = await _dbContext.Appointments.AsNoTracking()
                .SingleOrDefaultAsync(a => a.Id == id && a.Pet.OwnerUserId == userId &&
                    a.Status == VetClinicSystem.Models.AppointmentStatus.Pending && a.StartAt > now, ct);
            if (appointment is null) return NotFound();
            var model = new AppointmentFormViewModel
            {
                PetId = appointment.PetId,
                VeterinaryServiceId = appointment.VeterinaryServiceId,
                VeterinarianProfileId = appointment.VeterinarianProfileId,
                StartAt = appointment.StartAt
            };
            await LoadFormOptionsAsync(model, userId);
            return View(model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, AppointmentFormViewModel model, CancellationToken ct)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId is null) return Challenge();
            if (ModelState.IsValid && model.StartAt.HasValue)
            {
                var result = await _bookingService.RescheduleAsync(id, model.PetId, model.VeterinaryServiceId,
                    model.VeterinarianProfileId, model.StartAt.Value, userId, ct);
                if (result.Result == AppointmentBookingResult.Success)
                {
                    TempData["SuccessMessage"] = "Randevu güncellendi.";
                    return RedirectToAction(nameof(Index));
                }
                if (result.Result == AppointmentBookingResult.AppointmentUnavailable) return NotFound();
                ModelState.AddModelError("", result.Result switch
                {
                    AppointmentBookingResult.TimeConflict => "Bu saat hayvan veya veteriner için dolu.",
                    AppointmentBookingResult.OutsideWorkingHours => "Saat çalışma saatleri dışında.",
                    _ => "Randevu bilgilerini ve seçilen hizmeti kontrol edin."
                });
            }
            await LoadFormOptionsAsync(model, userId);
            return View(model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id, CancellationToken ct)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId is null) return Challenge();
            if (!await _bookingService.CancelAsync(id, userId, ct)) return NotFound();
            TempData["SuccessMessage"] = "Randevu iptal edildi.";
            return RedirectToAction(nameof(Index));
        }

        private async Task LoadFormOptionsAsync(
            AppointmentFormViewModel model,
            string userId)
        {
            model.Pets = await _dbContext.Pets
                .AsNoTracking()
                .Where(p => p.OwnerUserId == userId)
                .OrderBy(p => p.Name)
                .Select(p => new SelectListItem
                {
                    Value = p.Id.ToString(),
                    Text = p.Name
                })
                .ToListAsync();

            model.Services = await _dbContext.VeterinaryServices
                .AsNoTracking()
                .Where(s => s.IsActive)
                .OrderBy(s => s.Name)
                .Select(s => new SelectListItem
                {
                    Value = s.Id.ToString(),
                    Text = s.Name
                })
                .ToListAsync();

            model.Veterinarians = await _dbContext.VeterinarianProfiles
                .AsNoTracking()
                .Where(v => v.IsActive)
                .OrderBy(v => v.FullName)
                .Select(v => new SelectListItem
                {
                    Value = v.Id.ToString(),
                    Text = v.FullName
                })
                .ToListAsync();
        }
    }
}