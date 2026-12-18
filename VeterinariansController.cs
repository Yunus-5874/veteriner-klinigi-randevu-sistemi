using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;

namespace VetClinicSystem.Controllers
{
    [AllowAnonymous]
    public class VeterinariansController : Controller
    {
        private readonly ApplicationDbContext _db;

        public VeterinariansController(ApplicationDbContext db)
        {
            _db = db;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            CancellationToken cancellationToken)
        {
            var profiles = await _db.VeterinarianProfiles
                .AsNoTracking()
                .Where(v => v.IsActive)
                .Include(v => v.WorkingHours)
                .OrderBy(v => v.FullName)
                .ToListAsync(cancellationToken);

            var assignments = await _db.VeterinarianServiceAssignments
                .AsNoTracking()
                .Where(a => a.VeterinarianProfile.IsActive &&
                            a.VeterinaryService.IsActive)
                .Select(a => new
                {
                    a.VeterinarianProfileId,
                    ServiceName = a.VeterinaryService.Name
                })
                .OrderBy(a => a.ServiceName)
                .ToListAsync(cancellationToken);

            ViewData["ServicesByVeterinarian"] = assignments
                .GroupBy(a => a.VeterinarianProfileId)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(a => a.ServiceName).ToList());

            return View(profiles);
        }
    }
}