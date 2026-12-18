using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models.ViewModels;

namespace VetClinicSystem.Controllers
{
    [Authorize(Roles = "Veterinarian")]
    public class VeterinarianAppointmentsController : Controller
    {
        private readonly ApplicationDbContext _db;

        public VeterinarianAppointmentsController(ApplicationDbContext db)
        {
            _db = db;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId is null)
            {
                return Challenge();
            }

            var appointments = await _db.Appointments
                .AsNoTracking()
                .Where(a => a.VeterinarianProfile.UserId == userId)
                .OrderByDescending(a => a.StartAt)
                .Select(a => new VeterinarianAppointmentItem
                {
                    Id = a.Id,
                    PetName = a.Pet.Name,
                    ServiceName = a.VeterinaryService.Name,
                    StartAt = a.StartAt,
                    DurationMinutes = a.DurationMinutesAtBooking,
                    Status = a.Status
                })
                .ToListAsync(cancellationToken);

            return View(appointments);
        }
    }
}
