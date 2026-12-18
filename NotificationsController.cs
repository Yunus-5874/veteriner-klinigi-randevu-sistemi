using System;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;

namespace VetClinicSystem.Controllers
{
    [Authorize]
    public class NotificationsController : Controller
    {
        private readonly ApplicationDbContext _db;

        public NotificationsController(ApplicationDbContext db)
        {
            _db = db;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (userId is null)
                return Challenge();

            var notifications = await _db.UserNotifications
                .AsNoTracking()
                .Where(n => n.RecipientUserId == userId)
                .OrderByDescending(n => n.CreatedAtUtc)
                .ThenByDescending(n => n.Id)
                .ToListAsync(cancellationToken);

            return View(notifications);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkRead(
            int id,
            CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (userId is null)
                return Challenge();

            DateTime? readAt = DateTime.UtcNow;

            var updated = await _db.UserNotifications
                .Where(n =>
                    n.Id == id &&
                    n.RecipientUserId == userId &&
                    n.ReadAtUtc == null)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(
                        n => n.ReadAtUtc, readAt),
                    cancellationToken);

            if (updated == 0)
            {
                var exists = await _db.UserNotifications
                    .AnyAsync(n =>
                        n.Id == id &&
                        n.RecipientUserId == userId,
                        cancellationToken);

                if (!exists)
                    return NotFound();
            }

            return RedirectToAction(nameof(Index));
        }
    }
}