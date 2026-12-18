using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using VetClinicSystem.Models;
using VetClinicSystem.Models.ViewModels;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers
{
    [Authorize(Roles = "Member")]
    public class PetsController : Controller
    {
        private readonly IPetService _petService;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly ILogger<PetsController> _logger;

        public PetsController(
            IPetService petService,
            UserManager<IdentityUser> userManager,
            ILogger<PetsController> logger)
        {
            _petService = petService;
            _userManager = userManager;
            _logger = logger;
        }

        public async Task<IActionResult> Index(
            CancellationToken cancellationToken)
        {
            var userId = _userManager.GetUserId(User);

            if (userId is null)
            {
                return Challenge();
            }

            var pets = await _petService.GetOwnedPetsAsync(
                userId,
                cancellationToken);

            return View(pets);
        }

        public async Task<IActionResult> Details(
            int id,
            CancellationToken cancellationToken)
        {
            var userId = _userManager.GetUserId(User);

            if (userId is null)
            {
                return Challenge();
            }

            var pet = await _petService.GetOwnedPetAsync(
                id,
                userId,
                cancellationToken);

            if (pet is null)
            {
                return NotFound();
            }

            return View(pet);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new PetFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            PetFormViewModel model,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var userId = _userManager.GetUserId(User);

            if (userId is null)
            {
                return Challenge();
            }

            var pet = new Pet
            {
                Name = model.Name,
                Species = model.Species,
                Breed = model.Breed,
                BirthDate = model.BirthDate,
                WeightKg = model.WeightKg,
                Sex = model.Sex,
                Notes = model.Notes
            };

            await _petService.AddPetAsync(
                pet,
                userId,
                cancellationToken);

            TempData["Success"] = "Hayvan kaydı oluşturuldu.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(
            int id,
            CancellationToken cancellationToken)
        {
            var userId = _userManager.GetUserId(User);

            if (userId is null)
            {
                return Challenge();
            }

            var pet = await _petService.GetOwnedPetAsync(
                id,
                userId,
                cancellationToken);

            if (pet is null)
            {
                return NotFound();
            }

            var model = new PetFormViewModel
            {
                Name = pet.Name,
                Species = pet.Species,
                Breed = pet.Breed,
                BirthDate = pet.BirthDate,
                WeightKg = pet.WeightKg,
                Sex = pet.Sex,
                Notes = pet.Notes
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            PetFormViewModel model,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var userId = _userManager.GetUserId(User);

            if (userId is null)
            {
                return Challenge();
            }

            var updatedPet = new Pet
            {
                Name = model.Name,
                Species = model.Species,
                Breed = model.Breed,
                BirthDate = model.BirthDate,
                WeightKg = model.WeightKg,
                Sex = model.Sex,
                Notes = model.Notes
            };

            var updated = await _petService.UpdatePetAsync(
                id,
                updatedPet,
                userId,
                cancellationToken);

            if (!updated)
            {
                return NotFound();
            }

            TempData["Success"] = "Hayvan bilgileri güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(
            int id,
            CancellationToken cancellationToken)
        {
            var userId = _userManager.GetUserId(User);

            if (userId is null)
            {
                return Challenge();
            }

            try
            {
                var deleted = await _petService.DeletePetAsync(
                    id,
                    userId,
                    cancellationToken);

                if (!deleted)
                {
                    return NotFound();
                }

                TempData["Success"] = "Hayvan kaydı silindi.";
            }
            catch (DbUpdateException exception)
            {
                _logger.LogWarning(
                    exception,
                    "A pet with related records could not be deleted. PetId: {PetId}",
                    id);

                TempData["Error"] =
                    "Bu hayvana bağlı aşı veya randevu kaydı bulunduğu için silinemedi.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}