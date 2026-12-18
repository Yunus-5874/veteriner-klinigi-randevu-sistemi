using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers;

[Authorize(Roles = "Member")]
public sealed class VaccineRecordsController(PetVaccineHistoryService history) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int petId, CancellationToken ct)
    {
        var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (ownerId is null) return Challenge();
        var records = await history.GetForOwnerAsync(petId, ownerId, ct);
        return records is null ? NotFound() : View(records);
    }
}