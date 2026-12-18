using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using VetClinicSystem.Data;
using VetClinicSystem.Models;
using VetClinicSystem.Models.ViewModels;

namespace VetClinicSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class VeterinarianServiceAssignmentsController : Controller
    {
        private readonly ApplicationDbContext _context;

        private readonly ILogger<VeterinarianServiceAssignmentsController>
            _logger;

        public VeterinarianServiceAssignmentsController(
            ApplicationDbContext context,
            ILogger<VeterinarianServiceAssignmentsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // =====================================================
        // 1. VETERİNERİN HİZMETLERİNİ GÖRÜNTÜLE
        // =====================================================

        [HttpGet]
        public async Task<IActionResult> Edit(
            int id,
            CancellationToken cancellationToken)
        {
            var selectedIds = await _context
                .VeterinarianServiceAssignments
                .AsNoTracking()
                .Where(x => x.VeterinarianProfileId == id)
                .Select(x => x.VeterinaryServiceId)
                .ToListAsync(cancellationToken);

            var model = await BuildViewModelAsync(
                id,
                selectedIds,
                cancellationToken);

            if (model is null)
            {
                return NotFound();
            }

            return View(model);
        }

        // =====================================================
        // 2. HİZMET SEÇİMLERİNİ GÜNCELLE
        // =====================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            [FromRoute] int id,
            [FromForm] List<int>? selectedServiceIds,
            CancellationToken cancellationToken)
        {
            var selectedIds =
                (selectedServiceIds ?? new List<int>())
                .Distinct()
                .ToList();

            var model = await BuildViewModelAsync(
                id,
                selectedIds,
                cancellationToken);

            if (model is null)
            {
                return NotFound();
            }

            // Gönderilen hizmet ID değerlerini kontrol et.
            var validIds = model.Services
                .Select(s => s.Id)
                .ToHashSet();

            if (selectedIds.Any(serviceId =>
                    !validIds.Contains(serviceId)))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Geçersiz bir hizmet seçildi.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Veterinerin mevcut hizmetlerini getir.
            var existing = await _context
                .VeterinarianServiceAssignments
                .Where(x => x.VeterinarianProfileId == id)
                .ToListAsync(cancellationToken);

            var selectedSet = selectedIds.ToHashSet();

            var existingIds = existing
               .Select(x => x.VeterinaryServiceId)
               .ToHashSet();

            // Seçimi kaldırılmış hizmetleri belirle.
            var removed = existing
                .Where(x =>
                    !selectedSet.Contains(x.VeterinaryServiceId))
                .ToList();

            _context.VeterinarianServiceAssignments
                .RemoveRange(removed);

            // Yeni seçilen hizmetleri ekle.
            foreach (var serviceId in selectedIds)
            {
                if (existingIds.Contains(serviceId))
                {
                    continue;
                }

                _context.VeterinarianServiceAssignments.Add(
                    new VeterinarianServiceAssignment
                    {
                        VeterinarianProfileId = id,
                        VeterinaryServiceId = serviceId
                    });
            }

            try
            {
                await _context.SaveChangesAsync(
                    cancellationToken);
            }
            catch (DbUpdateException exception)
            {
                _logger.LogError(
                    exception,
                    "Veteriner hizmetleri güncellenemedi. " +
                    "VeterinerId {Id}",
                    id);

                ModelState.AddModelError(
                    string.Empty,
                    "Hizmetler kaydedilemedi. Tekrar deneyin.");

                return View(model);
            }

            TempData["SuccessMessage"] =
                "Veterinerin hizmetleri güncellendi.";

            return RedirectToAction(
                nameof(Edit),
                new { id });
        }

        // =====================================================
        // 3. NUMARAYLA HİZMET ATAMA
        // =====================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddById(
            [FromRoute] int id,
            [FromForm] string? serviceIds,
            CancellationToken cancellationToken)
        {
            // Veteriner mevcut mu?
            var vetExists = await _context.VeterinarianProfiles
                .AnyAsync(
                    v => v.Id == id,
                    cancellationToken);

            if (!vetExists)
            {
                return NotFound();
            }

            // Örnek girişler
            // 1, 2, 3
            // 1;2;3
            // 1 2 3

            var parts = (serviceIds ?? string.Empty).Split(
                new[] { ',', ';', ' ', '\t', '\r', '\n' },
                StringSplitOptions.RemoveEmptyEntries |
                StringSplitOptions.TrimEntries);

            var ids = new HashSet<int>();

            // Girilen numaraları doğrula.
            foreach (var part in parts)
            {
                if (!int.TryParse(part, out int serviceId)
                    || serviceId <= 0)
                {
                    TempData["ErrorMessage"] =
                        "Hizmet numaraları pozitif tam sayı olmalıdır.";

                    return RedirectToAction(
                        nameof(Edit),
                        new { id });
                }

                ids.Add(serviceId);
            }

            // En az bir hizmet numarası girilmeli.
            if (ids.Count == 0)
            {
                TempData["ErrorMessage"] =
                    "En az bir hizmet numarası girin.";

                return RedirectToAction(
                    nameof(Edit),
                    new { id });
            }

            // Hizmetlerin veritabanında bulunduğunu kontrol et.
            var validIds = await _context.VeterinaryServices
                .Where(s => ids.Contains(s.Id))
                .Select(s => s.Id)
                .ToListAsync(cancellationToken);

            if (validIds.Count != ids.Count)
            {
                TempData["ErrorMessage"] =
                    "Girilen numaralardan en az biri bulunamadı.";

                return RedirectToAction(
                    nameof(Edit),
                    new { id });
            }

            // Önceden atanmış hizmetleri getir.
            var existingIds = await _context
                .VeterinarianServiceAssignments
                .Where(a => a.VeterinarianProfileId == id)
                .Select(a => a.VeterinaryServiceId)
                .ToListAsync(cancellationToken);

            // Yalnızca yeni hizmetleri ekle.
            var newIds = ids
                .Except(existingIds)
                .ToList();

            if (newIds.Count == 0)
            {
                TempData["SuccessMessage"] =
                    "Bu hizmetler zaten veterinere atanmış.";

                return RedirectToAction(
                    nameof(Edit),
                    new { id });
            }

            foreach (var serviceId in newIds)
            {
                _context.VeterinarianServiceAssignments.Add(
                    new VeterinarianServiceAssignment
                    {
                        VeterinarianProfileId = id,
                        VeterinaryServiceId = serviceId
                    });
            }

            try
            {
                await _context.SaveChangesAsync(
                    cancellationToken);

                TempData["SuccessMessage"] =
                    "Yeni hizmetler veterinere başarıyla atandı.";
            }
            catch (DbUpdateException exception)
            {
                _logger.LogError(
                    exception,
                    "Numarayla hizmet atama başarısız. " +
                    "VeterinerId {Id}",
                    id);

                TempData["ErrorMessage"] =
                    "Atama kaydedilemedi. " +
                    "Listeyi kontrol edip tekrar deneyin.";
            }

            return RedirectToAction(
                nameof(Edit),
                new { id });
        }

        // =====================================================
        // 4. HİZMET ATAMA EKRANI İÇİN MODEL HAZIRLA
        // =====================================================

        private async Task<VeterinarianServiceAssignmentViewModel?>
            BuildViewModelAsync(
                int id,
                List<int> selectedIds,
                CancellationToken cancellationToken)
        {
            // Veteriner bilgilerini getir.
            var vet = await _context.VeterinarianProfiles
                .AsNoTracking()
                .Where(v => v.Id == id)
                .Select(v => new
                {
                    v.Id,
                    v.FullName
                })
                .SingleOrDefaultAsync(cancellationToken);

            if (vet is null)
            {
                return null;
            }

            // Hizmetleri ID sırasına göre getir.
            var services = await _context.VeterinaryServices
                .AsNoTracking()
                .OrderBy(s => s.Id)
                .Select(s => new VeterinaryServiceOption
                {
                    Id = s.Id,
                    Name = s.Name,
                    IsActive = s.IsActive
                })
                .ToListAsync(cancellationToken);

            return new VeterinarianServiceAssignmentViewModel
            {
                VeterinarianProfileId = vet.Id,
                VeterinarianName = vet.FullName,
                SelectedServiceIds = selectedIds,
                Services = services
            };
        }
    }
}