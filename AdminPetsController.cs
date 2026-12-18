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
    public class AdminPetsController : Controller
    {
        private readonly ApplicationDbContext _db;

        public AdminPetsController(ApplicationDbContext db)
        {
            _db = db;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            CancellationToken cancellationToken)
        {
            var pets = await _db.Pets
                .AsNoTracking()
                .OrderBy(p => p.Name)
                .ThenBy(p => p.Id)
                .Select(p => new AdminPetListItem
                {
                    Id = p.Id,
                    Name = p.Name,
                    Species = p.Species,
                    Breed = p.Breed,
                    WeightKg = p.WeightKg,

                    Owner = p.Owner.Email
                        ?? p.Owner.UserName
                        ?? p.OwnerUserId,

                    LatestAppointment = _db.Appointments
                        .Where(a => a.PetId == p.Id)
                        .OrderByDescending(a => a.CreatedAtUtc)
                        .ThenByDescending(a => a.Id)
                        .Select(a => new AdminPetAppointmentItem
                        {
                            Id = a.Id,
                            CreatedAtUtc = a.CreatedAtUtc,
                            StartAt = a.StartAt,

                            ServiceName =
                                a.VeterinaryService.Name,

                            Status = a.Status
                        })
                        .FirstOrDefault(),

                    LastCompleted = _db.Appointments
                        .Where(a =>
                            a.PetId == p.Id &&
                            a.Status == AppointmentStatus.Completed)
                        .OrderByDescending(a => a.StartAt)
                        .ThenByDescending(a => a.Id)
                        .Select(a => new AdminPetAppointmentItem
                        {
                            Id = a.Id,
                            CreatedAtUtc = a.CreatedAtUtc,
                            StartAt = a.StartAt,

                            ServiceName =
                                a.VeterinaryService.Name,

                            Status = a.Status
                        })
                        .FirstOrDefault()
                })
                .ToListAsync(cancellationToken);

            return View(pets);
        }
    }
}