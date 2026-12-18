using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models.ViewModels;

namespace VetClinicSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminAppointmentsController : Controller
    {
        private readonly ApplicationDbContext _dbContext;

        public AdminAppointmentsController(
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
                .OrderByDescending(a => a.StartAt)
                .ThenByDescending(a => a.Id)
                .Select(a => new AdminAppointmentListItem
                {
                    Id = a.Id,

                    PetName = a.Pet.Name,

                    Species = a.Pet.Species,

                    Owner = a.Pet.Owner.Email
                        ?? a.Pet.Owner.UserName
                        ?? a.Pet.OwnerUserId,

                    ServiceName = a.VeterinaryService.Name,

                    VeterinarianName =
                        a.VeterinarianProfile.FullName,

                    StartAt = a.StartAt,

                    Status = a.Status
                })
                .ToListAsync(cancellationToken);

            return View(appointments);
        }
    }
}