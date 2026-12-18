using ModelContextProtocol;
using ModelContextProtocol.Server;
using System.ComponentModel;
using System.Net.Mail;
using System.Security.Claims;
using VetClinicSystem.Services;

namespace VetClinicSystem.Mcp;

[McpServerToolType]
public sealed class ClinicMcpTools
{
    [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
    [Description("Seçilen hizmet için Türkiye saatiyle uygun veteriner ve saatleri listeler. Tarih yyyy-MM-dd biçimindedir.")]
    public static async Task<List<AvailableSlot>> Slots(
        ClinicAssistantService assistant, ClaimsPrincipal user, int serviceId, string date, CancellationToken ct)
    {
        _ = OwnerId(user);
        var result = await assistant.GetSlotsAsync(serviceId, date, ct);
        return result.Data ?? throw new McpException(result.Message ?? "İşlem başarısız.");
    }

    [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
    [Description("Oturum açan üyeye ait hayvanın geçmiş ve planlanan aşılarını getirir.")]
    public static async Task<List<VaccineHistoryItem>> Vaccines(ClinicAssistantService assistant, ClaimsPrincipal user, int petId, CancellationToken ct)
    {
        var result = await assistant.GetVaccinesAsync(petId, OwnerId(user), ct);
        return result.Data ?? throw new McpException(result.Message ?? "İşlem başarısız.");
    }

    [McpServerTool(Name = "randevu_olustur", Destructive = false)]
    [Description("Üyenin hayvanı için bekleyen randevu oluşturur. Kullanıcının onayından sonra çağırın. Saat Türkiye yerel saatinde yyyy-MM-ddTHH:mm biçimindedir.")]
    public static async Task<AppointmentReceipt> Create(
        ClinicAssistantService assistant, ClaimsPrincipal user, int petId, int serviceId, int veterinarianId, string startAt, CancellationToken ct)
    {
        var result = await assistant.CreateAppointmentAsync(petId, serviceId, veterinarianId, startAt, OwnerId(user), ct);
        return result.Data ?? throw new McpException(result.Message ?? "İşlem başarısız.");
    }

    private static string OwnerId(ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true && user.IsInRole("Member") &&
        user.FindFirstValue(ClaimTypes.NameIdentifier) is string id && !string.IsNullOrWhiteSpace(id)
            ? id : throw new McpException("Üye oturumu gerekli.");
}