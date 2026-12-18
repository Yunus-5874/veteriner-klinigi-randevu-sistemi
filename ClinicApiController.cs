using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers;

public sealed class CreateAppointmentRequest
{
    [Range(1, int.MaxValue)] public int PetId { get; set; }
    [Range(1, int.MaxValue)] public int ServiceId { get; set; }
    [Range(1, int.MaxValue)] public int VeterinarianId { get; set; }
    [Required] public string StartAt { get; set; } = "";
}

[ApiController]
[Route("api/clinic")]
[Authorize(Policy = "ClinicAssistant")]
public sealed class ClinicApiController(ClinicAssistantService assistant) : ControllerBase
{
    [HttpGet("available-slots")]
    public async Task<IActionResult> Slots([FromQuery] int serviceId, [FromQuery] string? date, CancellationToken ct) =>
        Respond(await assistant.GetSlotsAsync(serviceId, date, ct));

    [HttpGet("pets/{petId:int}/vaccines")]
    public async Task<IActionResult> Vaccines(int petId, CancellationToken ct) =>
        Respond(await assistant.GetVaccinesAsync(petId, OwnerId(), ct));

    [HttpPost("appointments")]
    public async Task<IActionResult> Create(CreateAppointmentRequest request, CancellationToken ct)
    {
        var result = await assistant.CreateAppointmentAsync(request.PetId, request.ServiceId,
            request.VeterinarianId, request.StartAt, OwnerId(), ct);
        if (result.Data is not null)
            return StatusCode(StatusCodes.Status201Created, result.Data);
        return Respond(result);
    }

    private string OwnerId() => User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new UnauthorizedAccessException();

    private IActionResult Respond<T>(AssistantResult<T> result) where T : class =>
        result.Data is not null ? Ok(result.Data) : result.Code switch
        {
            "not_found" => NotFound(new { result.Code, result.Message }),
            "conflict" => Conflict(new { result.Code, result.Message }),
            _ => BadRequest(new { result.Code, result.Message })
        };
}