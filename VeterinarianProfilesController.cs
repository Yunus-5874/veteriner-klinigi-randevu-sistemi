using System.Globalization;
using System.Data;
using System.Data.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using VetClinicSystem.Data;
using VetClinicSystem.Models;
using VetClinicSystem.Models.ViewModels;

namespace VetClinicSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class VeterinarianProfilesController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<IdentityUser> _users;
        private readonly RoleManager<IdentityRole> _roles;
        private readonly ILogger<VeterinarianProfilesController> _logger;

        public VeterinarianProfilesController(
            ApplicationDbContext db,
            UserManager<IdentityUser> users,
            RoleManager<IdentityRole> roles,
            ILogger<VeterinarianProfilesController> logger)
        {
            _db = db;
            _users = users;
            _roles = roles;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            var profiles = await _db.VeterinarianProfiles
                .AsNoTracking()
                .OrderBy(v => v.FullName)
                .ToListAsync(cancellationToken);

            return View(profiles);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new CreateVeterinarianForm());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            CreateVeterinarianForm model,
            [FromForm(Name = "WeeklyHours")] List<VeterinarianWeeklyHourInput>? weeklyHours,
            CancellationToken cancellationToken)
        {
            ViewData["WeeklyHours"] = weeklyHours;

            if (model.Account is null || !model.Account.EmailVerified)
            {
                ModelState.AddModelError("Account.EmailVerified",
                    "E-posta adresinin veterinere ait olduğunu doğrulayın.");
            }

            if (!VeterinarianWeeklyHoursForm.TryBuild(
                    weeklyHours, out var hours, out var hoursError))
            {
                ModelState.AddModelError(string.Empty, hoursError ?? "Saatler geçersiz.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var errors = await CreateProfileAsync(model, hours, cancellationToken);
                    if (errors.Count == 0)
                    {
                        TempData["SuccessMessage"] = "Veteriner hesabı ve profili oluşturuldu.";
                        return RedirectToAction(nameof(Index));
                    }

                    _db.ChangeTracker.Clear();
                    foreach (var error in errors)
                    {
                        ModelState.AddModelError(string.Empty, error);
                    }
                }
                catch (Exception ex) when (ex is DbUpdateException or DbException)
                {
                    _logger.LogWarning(ex, "Veteriner hesabı oluşturulamadı.");
                    _db.ChangeTracker.Clear();
                    ModelState.AddModelError(string.Empty,
                        "Kayıt tamamlanamadı. E-posta ve ruhsat numarasını kontrol edin.");
                }
            }

            return View(model);
        }

        private async Task<List<string>> CreateProfileAsync(
            CreateVeterinarianForm model,
            List<VeterinarianWorkingHour> hours,
            CancellationToken cancellationToken)
        {
            await using var transaction =
                await _db.Database.BeginTransactionAsync(cancellationToken);

            var license = model.LicenseNumber.Trim();
            if (await _db.VeterinarianProfiles.AnyAsync(
                    v => v.LicenseNumber == license, cancellationToken))
            {
                return new List<string> { "Bu ruhsat numarası zaten kullanılıyor." };
            }

            var (user, errors) = await CreateVeterinarianUserAsync(
                model.Account, cancellationToken);
            if (user is null)
            {
                return errors;
            }

            var profile = new VeterinarianProfile
            {
                UserId = user.Id,
                FullName = model.FullName.Trim(),
                Specialization = model.Specialization.Trim(),
                LicenseNumber = license,
                Biography = model.Biography?.Trim(),
                IsActive = model.IsActive,
                WorkingHours = hours
            };

            _db.VeterinarianProfiles.Add(profile);
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new List<string>();
        }

        // Çağıran işlem veritabanı transaction'ını yönetir.
        private async Task<(IdentityUser? User, List<string> Errors)> CreateVeterinarianUserAsync(
            VeterinarianAccountForm account, CancellationToken cancellationToken)
        {
            if (!account.EmailVerified)
            {
                return (null, new List<string> { "E-posta adresini doğrulayın." });
            }

            if (!await _roles.RoleExistsAsync("Veterinarian"))
            {
                return (null, new List<string> { "Veteriner rolü tanımlı değil." });
            }

            var email = account.Email.Trim();
            var normalizedEmail = _users.NormalizeEmail(email);
            if (await _users.Users.AnyAsync(
                    u => u.NormalizedEmail == normalizedEmail, cancellationToken) ||
                await _users.FindByNameAsync(email) is not null)
            {
                return (null, new List<string>
                {
                    "Bu e-posta ile bir hesap zaten var. Yeni bir e-posta kullanın."
                });
            }

            // Yönetici e-posta adresinin veterinere ait olduğunu doğruladı.
            var user = new IdentityUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };

            var created = await _users.CreateAsync(user, account.Password);
            if (!created.Succeeded)
            {
                return (null, created.Errors.Select(error => error.Description).ToList());
            }

            var roleResult = await _users.AddToRoleAsync(user, "Veterinarian");
            if (!roleResult.Succeeded)
            {
                return (null, new List<string> { "Veteriner rolü atanamadı. Kayıt tamamlanmadı." });
            }

            return (user, new List<string>());
        }

        [HttpGet]
        public async Task<IActionResult> ChangeAccount(int id, CancellationToken cancellationToken)
        {
            if (!await LoadAccountInfoAsync(id, cancellationToken))
            {
                return NotFound();
            }
            return View(new ChangeVeterinarianAccountForm());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeAccount(
            int id, ChangeVeterinarianAccountForm model, CancellationToken cancellationToken)
        {
            if (!await LoadAccountInfoAsync(id, cancellationToken))
            {
                return NotFound();
            }

            if (!model.EmailVerified)
            {
                ModelState.AddModelError(nameof(model.EmailVerified),
                    "E-posta adresinin veterinere ait olduğunu doğrulayın.");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var errors = await ChangeAccountAsync(id, model, cancellationToken);
                    if (errors.Count == 0)
                    {
                        TempData["SuccessMessage"] = "Veteriner hesabı ayrıldı. Randevu geçmişi korundu.";
                        return RedirectToAction(nameof(Index));
                    }

                    _db.ChangeTracker.Clear();
                    foreach (var error in errors)
                    {
                        ModelState.AddModelError(string.Empty, error);
                    }
                }
                catch (Exception ex) when (ex is DbUpdateException or DbException)
                {
                    _logger.LogWarning(ex, "Veteriner hesabı değiştirilemedi. Id {Id}", id);
                    _db.ChangeTracker.Clear();
                    ModelState.AddModelError(string.Empty, "Hesap değişikliği tamamlanamadı.");
                }
            }

            return View(model);
        }

        private async Task<bool> LoadAccountInfoAsync(int id, CancellationToken cancellationToken)
        {
            var info = await _db.VeterinarianProfiles.AsNoTracking()
                .Where(v => v.Id == id)
                .Select(v => new { v.FullName, Email = v.User.Email })
                .SingleOrDefaultAsync(cancellationToken);

            if (info is null) return false;

            ViewData["ProfileId"] = id;
            ViewData["VetName"] = info.FullName;
            ViewData["CurrentEmail"] = info.Email;
            return true;
        }

        private async Task<List<string>> ChangeAccountAsync(
            int id, ChangeVeterinarianAccountForm model, CancellationToken cancellationToken)
        {
            await using var transaction =
                await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

            var profile = await _db.VeterinarianProfiles
                .SingleOrDefaultAsync(v => v.Id == id, cancellationToken);
            if (profile is null)
            {
                return new List<string> { "Veteriner profili bulunamadı." };
            }

            var oldUser = await _users.FindByIdAsync(profile.UserId);
            if (oldUser is null)
            {
                return new List<string> { "Eski kullanıcı hesabı bulunamadı." };
            }

            var (newUser, errors) = await CreateVeterinarianUserAsync(model, cancellationToken);
            if (newUser is null) return errors;

            profile.UserId = newUser.Id;
            await _db.SaveChangesAsync(cancellationToken);

            if (await _users.IsInRoleAsync(oldUser, "Veterinarian"))
            {
                var removed = await _users.RemoveFromRoleAsync(oldUser, "Veterinarian");
                if (!removed.Succeeded)
                {
                    return new List<string> { "Eski hesabın veteriner rolü kaldırılamadı." };
                }
            }

            var remainingRoles = await _users.GetRolesAsync(oldUser);
            if (remainingRoles.Count == 0)
            {
                if (model.KeepOldAsMember == true)
                {
                    if (!await _roles.RoleExistsAsync("Member"))
                    {
                        return new List<string> { "Üye rolü tanımlı değil." };
                    }
                    var member = await _users.AddToRoleAsync(oldUser, "Member");
                    if (!member.Succeeded)
                    {
                        return new List<string> { "Eski hesaba üye rolü atanamadı." };
                    }
                }
                else
                {
                    var enabled = await _users.SetLockoutEnabledAsync(oldUser, true);
                    if (!enabled.Succeeded)
                    {
                        return new List<string> { "Eski hesap kilitlenemedi." };
                    }
                    var locked = await _users.SetLockoutEndDateAsync(
                        oldUser, DateTimeOffset.MaxValue);
                    if (!locked.Succeeded)
                    {
                        return new List<string> { "Eski hesap kilitlenemedi." };
                    }
                }
            }

            var stamp = await _users.UpdateSecurityStampAsync(oldUser);
            if (!stamp.Succeeded)
            {
                return new List<string> { "Eski hesabın oturumu yenilenemedi." };
            }

            await transaction.CommitAsync(cancellationToken);
            return new List<string>();
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
        {
            var profile = await _db.VeterinarianProfiles
                .AsNoTracking()
                .Include(v => v.WorkingHours)
                .SingleOrDefaultAsync(v => v.Id == id, cancellationToken);

            if (profile is null) return NotFound();

            ViewData["WeeklyHours"] = ToWeeklyHourInputs(profile.WorkingHours);
            return View(profile);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            VeterinarianProfileForm model,
            [FromForm(Name = "WeeklyHours")]
            List<VeterinarianWeeklyHourInput>? weeklyHours,
            CancellationToken cancellationToken)
        {
            ViewData["WeeklyHours"] = weeklyHours;

            var profile = await _db.VeterinarianProfiles
                .Include(v => v.WorkingHours)
                .SingleOrDefaultAsync(v => v.Id == id, cancellationToken);

            if (profile is null) return NotFound();

            if (!VeterinarianWeeklyHoursForm.TryBuild(
                    weeklyHours, out var hours, out var hoursError))
            {
                ModelState.AddModelError(
                    string.Empty, hoursError ?? "Saatler geçersiz.");
            }

            var license = model.LicenseNumber?.Trim() ?? string.Empty;
            if (await _db.VeterinarianProfiles.AnyAsync(
                    v => v.Id != id && v.LicenseNumber == license,
                    cancellationToken))
            {
                ModelState.AddModelError(nameof(model.LicenseNumber),
                    "Bu ruhsat numarası zaten kullanılıyor.");
            }

            if (!ModelState.IsValid) return View(profile);

            profile.FullName = model.FullName.Trim();
            profile.Specialization = model.Specialization.Trim();
            profile.LicenseNumber = license;
            profile.Biography = model.Biography?.Trim();
            profile.IsActive = model.IsActive;

            // Mevcut günleri güncelle, eksik günler için kayıt ekle.
            foreach (var hour in hours)
            {
                var existing = profile.WorkingHours
                    .SingleOrDefault(h => h.DayOfWeek == hour.DayOfWeek);

                if (existing is null)
                {
                    profile.WorkingHours.Add(hour);
                }
                else
                {
                    existing.IsClosed = hour.IsClosed;
                    existing.OpensAt = hour.OpensAt;
                    existing.ClosesAt = hour.ClosesAt;
                }
            }

            try
            {
                await _db.SaveChangesAsync(cancellationToken);
                TempData["SuccessMessage"] = "Veteriner ve çalışma saatleri güncellendi.";
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateException ex)
            {
                _logger.LogWarning(ex, "Veteriner profili güncellenemedi. Id {Id}", id);
                ModelState.AddModelError(string.Empty,
                    "Bilgiler veya çalışma saatleri kaydedilemedi. Tekrar deneyin.");
                return View(profile);
            }
        }

        private static List<VeterinarianWeeklyHourInput> ToWeeklyHourInputs(
            IEnumerable<VeterinarianWorkingHour> hours)
        {
            return VeterinarianWeeklyHoursForm.Days.Select(day =>
            {
                var hour = hours.FirstOrDefault(h => h.DayOfWeek == day);
                return new VeterinarianWeeklyHourInput
                {
                    DayOfWeek = (int)day,
                    IsWorking = hour is not null && !hour.IsClosed,
                    OpensAt = hour is { IsClosed: false }
                        ? hour.OpensAt.ToString("HH:mm", CultureInfo.InvariantCulture)
                        : "09:00",
                    ClosesAt = hour is { IsClosed: false }
                        ? hour.ClosesAt.ToString("HH:mm", CultureInfo.InvariantCulture)
                        : "17:00"
                };
            }).ToList();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(
            int id, CancellationToken cancellationToken, bool returnToPublic = false)
        {
            try
            {
                await using var transaction =
                    await _db.Database.BeginTransactionAsync(cancellationToken);

                var profile = await _db.VeterinarianProfiles
                    .Include(v => v.WorkingHours)
                    .SingleOrDefaultAsync(v => v.Id == id, cancellationToken);

                if (profile is null) return NotFound();

                if (await _db.Appointments.AnyAsync(
                        a => a.VeterinarianProfileId == id, cancellationToken))
                {
                    TempData["ErrorMessage"] =
                        "Bu veterinerin randevu geçmişi var. Kaydı korumak için düzenleme ekranından pasife alın.";
                    return RedirectAfterDelete(returnToPublic);
                }

                var user = await _users.FindByIdAsync(profile.UserId);
                if (user is null)
                {
                    TempData["ErrorMessage"] = "Bağlı kullanıcı hesabı bulunamadı.";
                    return RedirectAfterDelete(returnToPublic);
                }

                if (await _users.IsInRoleAsync(user, "Veterinarian"))
                {
                    var roleResult = await _users.RemoveFromRoleAsync(user, "Veterinarian");
                    if (!roleResult.Succeeded)
                    {
                        TempData["ErrorMessage"] = "Veterinarian rolü kaldırılamadı.";
                        return RedirectAfterDelete(returnToPublic);
                    }

                    var stampResult = await _users.UpdateSecurityStampAsync(user);
                    if (!stampResult.Succeeded)
                    {
                        TempData["ErrorMessage"] = "Oturum bilgileri güncellenemedi.";
                        return RedirectAfterDelete(returnToPublic);
                    }
                }

                var assignments = await _db.VeterinarianServiceAssignments
                    .Where(a => a.VeterinarianProfileId == id)
                    .ToListAsync(cancellationToken);

                _db.VeterinarianServiceAssignments.RemoveRange(assignments);
                _db.VeterinarianWorkingHours.RemoveRange(profile.WorkingHours);
                _db.VeterinarianProfiles.Remove(profile);

                await _db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                TempData["SuccessMessage"] =
                    "Veteriner profili silindi. Kullanıcı hesabı korundu.";
            }
            catch (DbUpdateException ex)
            {
                _logger.LogWarning(ex, "Veteriner profili silinemedi. Id {Id}", id);
                TempData["ErrorMessage"] = "Silme işlemi tamamlanamadı. Bağlı kayıtları kontrol edin.";
            }
            catch (DbException ex)
            {
                _logger.LogWarning(ex, "Veteriner silme işlemi başarısız. Id {Id}", id);
                TempData["ErrorMessage"] = "Veritabanı işlemi tamamlanamadı. Tekrar deneyin.";
            }

            return RedirectAfterDelete(returnToPublic);
        }

        private IActionResult RedirectAfterDelete(bool returnToPublic)
        {
            return returnToPublic
                ? RedirectToAction("Index", "Veterinarians")
                : RedirectToAction(nameof(Index));
        }

    }
}
