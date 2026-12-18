using System.Data;
using System.Data.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using VetClinicSystem.Data;
using VetClinicSystem.Models.ViewModels;

namespace VetClinicSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class LegacyMembersController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<IdentityUser> _users;
        private readonly RoleManager<IdentityRole> _roles;
        private readonly ILogger<LegacyMembersController> _logger;

        public LegacyMembersController(
            ApplicationDbContext db,
            UserManager<IdentityUser> users,
            RoleManager<IdentityRole> roles,
            ILogger<LegacyMembersController> logger)
        {
            _db = db;
            _users = users;
            _roles = roles;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            var accounts = await _users.Users.AsNoTracking()
                .Where(u => !_db.UserRoles.Any(r => r.UserId == u.Id) &&
                    !_db.VeterinarianProfiles.Any(v => v.UserId == u.Id))
                .OrderBy(u => u.Email)
                .Select(u => new LegacyMemberItem
                {
                    UserId = u.Id,
                    Email = u.Email ?? u.UserName ?? u.Id
                })
                .ToListAsync(cancellationToken);

            return View(accounts);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Assign(
            string id, bool confirmedCustomer, CancellationToken cancellationToken)
        {
            if (!confirmedCustomer || string.IsNullOrWhiteSpace(id))
            {
                TempData["ErrorMessage"] = "Müşteri hesabını doğrulayın.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                var error = await AssignMemberAsync(id, cancellationToken);
                if (error is null)
                {
                    TempData["SuccessMessage"] = "Hesaba Member rolü atandı.";
                }
                else
                {
                    TempData["ErrorMessage"] = error;
                }
            }
            catch (Exception ex) when (ex is DbUpdateException or DbException)
            {
                _logger.LogWarning(ex, "Eski üyeye rol atanamadı.");
                TempData["ErrorMessage"] = "İşlem tamamlanamadı.";
            }

            return RedirectToAction(nameof(Index));
        }

        private async Task<string?> AssignMemberAsync(
            string id, CancellationToken cancellationToken)
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable, cancellationToken);

            var user = await _users.FindByIdAsync(id);
            if (user is null) return "Hesap bulunamadı.";

            if ((await _users.GetRolesAsync(user)).Count != 0 ||
                await _db.VeterinarianProfiles.AnyAsync(v => v.UserId == id, cancellationToken))
            {
                return "Hesabın artık rolü veya veteriner profili var. Listeyi kontrol edin.";
            }

            if (!await _roles.RoleExistsAsync("Member"))
                return "Üye rolü tanımlı değil.";

            var result = await _users.AddToRoleAsync(user, "Member");
            if (!result.Succeeded) return "Üye rolü atanamadı.";

            var stamp = await _users.UpdateSecurityStampAsync(user);
            if (!stamp.Succeeded) return "Oturum bilgileri güncellenemedi.";

            await transaction.CommitAsync(cancellationToken);
            return null;
        }
    }
}
