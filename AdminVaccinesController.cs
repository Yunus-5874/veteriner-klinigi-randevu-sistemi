using System.Linq;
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
    [Authorize(Roles = "Admin")]
    public class AdminVaccinesController : Controller
    {
        private readonly ApplicationDbContext _db;

        public AdminVaccinesController(ApplicationDbContext db)
            => _db = db;

        [HttpGet]
        public async Task<IActionResult> Index(
            CancellationToken cancellationToken)
        {
            var doses = await _db.VaccinePlanDoses
                .AsNoTracking()
                .Where(d =>
                    d.Status == VaccineDoseStatus.Planned ||
                    d.Status == VaccineDoseStatus.Administered)
                .OrderByDescending(d => d.DueAtUtc)
                .Select(VaccineDoseItem.Select)
                .ToListAsync(cancellationToken);

            return View(doses);
        }
    }
}