using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models;

namespace VetClinicSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class VeterinaryServicesController : Controller
    {
        private readonly ApplicationDbContext _dbContext;

        public VeterinaryServicesController(ApplicationDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<IActionResult> Index()
        {
            var services = await _dbContext.VeterinaryServices
                .AsNoTracking()
                .OrderBy(service => service.Name)
                .ToListAsync();

            return View(services);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new VeterinaryService());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Name,Description,DurationMinutes,Price,IsActive")]
            VeterinaryService service)
        {
            service.Name = service.Name?.Trim() ?? string.Empty;

            if (!ModelState.IsValid)
            {
                return View(service);
            }

            _dbContext.VeterinaryServices.Add(service);
            await _dbContext.SaveChangesAsync();

            TempData["SuccessMessage"] = "Hizmet başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id is null)
            {
                return NotFound();
            }

            var service = await _dbContext.VeterinaryServices
                .FindAsync(id.Value);

            if (service is null)
            {
                return NotFound();
            }

            return View(service);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Name,Description,DurationMinutes,Price,IsActive")]
            VeterinaryService input)
        {
            var service = await _dbContext.VeterinaryServices.FindAsync(id);

            if (service is null)
            {
                return NotFound();
            }

            input.Name = input.Name?.Trim() ?? string.Empty;

            if (!ModelState.IsValid)
            {
                input.Id = id;
                return View(input);
            }

            service.Name = input.Name;
            service.Description = input.Description;
            service.DurationMinutes = input.DurationMinutes;
            service.Price = input.Price;
            service.IsActive = input.IsActive;

            await _dbContext.SaveChangesAsync();

            TempData["SuccessMessage"] = "Hizmet bilgileri güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id is null)
            {
                return NotFound();
            }

            var service = await _dbContext.VeterinaryServices
                .AsNoTracking()
                .FirstOrDefaultAsync(service => service.Id == id.Value);

            if (service is null)
            {
                return NotFound();
            }

            return View(service);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var service = await _dbContext.VeterinaryServices.FindAsync(id);

            if (service is null)
            {
                return NotFound();
            }

            var isUsedByAppointment =
                await _dbContext.Appointments.AnyAsync(
                    appointment => appointment.VeterinaryServiceId == id);

            if (isUsedByAppointment)
            {
                TempData["ErrorMessage"] =
                    "Bu hizmet mevcut randevularda kullanılıyor. " +
                    "Silmek yerine düzenleme ekranından pasifleştirin.";

                return RedirectToAction(nameof(Index));
            }

            _dbContext.VeterinaryServices.Remove(service);
            await _dbContext.SaveChangesAsync();

            TempData["SuccessMessage"] = "Hizmet silindi.";
            return RedirectToAction(nameof(Index));
        }
    }
}