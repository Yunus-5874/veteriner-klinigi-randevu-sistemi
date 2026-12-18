using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models;
using VetClinicSystem.Models.ViewModels;

namespace VetClinicSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AppointmentReviewsController : Controller
    {
        private readonly ApplicationDbContext _dbContext;

        public AppointmentReviewsController(
            ApplicationDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            CancellationToken cancellationToken)
        {
            var appointments = await _dbContext.Appointments
                .AsNoTracking()
                .Where(a => a.Status == AppointmentStatus.Pending)
                .OrderBy(a => a.StartAt)
                .Select(a => new AppointmentReviewItem
                {
                    Id = a.Id,
                    PetName = a.Pet.Name,
                    ServiceName = a.VeterinaryService.Name,
                    VeterinarianName = a.VeterinarianProfile.FullName,
                    StartAt = a.StartAt,
                    DurationMinutes = a.DurationMinutesAtBooking,
                    Price = a.PriceAtBooking
                })
                .ToListAsync(cancellationToken);

            return View(appointments);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Decide(
            int id,
            string decision,
            CancellationToken cancellationToken)
        {
            if (decision != "approve" && decision != "reject")
            {
                return BadRequest();
            }

            var newStatus = decision == "approve"
                ? AppointmentStatus.Approved
                : AppointmentStatus.Rejected;

            var updated = await _dbContext.Appointments
                .Where(a =>
                    a.Id == id &&
                    a.Status == AppointmentStatus.Pending)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(
                        a => a.Status,
                        newStatus),
                    cancellationToken);

            if (updated == 0)
            {
                TempData["ErrorMessage"] =
                    "Randevu bulunamadı veya daha önce işlendi.";
            }
            else
            {
                TempData["SuccessMessage"] = decision == "approve"
                    ? "Randevu onaylandı."
                    : "Randevu reddedildi.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}