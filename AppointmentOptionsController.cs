using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers
{
    [Authorize]
    [Route("AppointmentOptions")]
    public class AppointmentOptionsController : Controller
    {
        private readonly IVeterinarianEligibilityService _eligibility;

        public AppointmentOptionsController(
            IVeterinarianEligibilityService eligibility)
        {
            _eligibility = eligibility;
        }

        [HttpGet("Veterinarians")]
        public async Task<IActionResult> Veterinarians(
            [FromQuery] int serviceId,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid || serviceId <= 0)
            {
                return BadRequest(new
                {
                    message = "Geçerli bir hizmet seçmelisiniz."
                });
            }

            var veterinarians =
                await _eligibility.GetForServiceAsync(
                    serviceId,
                    cancellationToken);

            return Ok(veterinarians);
        }
    }
}