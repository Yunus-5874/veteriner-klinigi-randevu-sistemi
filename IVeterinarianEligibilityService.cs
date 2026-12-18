using VetClinicSystem.Models.DTOs;

namespace VetClinicSystem.Services
{
    public interface IVeterinarianEligibilityService
    {
        Task<List<VeterinarianOptionDto>> GetForServiceAsync(
            int serviceId,
            CancellationToken cancellationToken = default);

        Task<bool> CanProvideServiceAsync(
            int veterinarianId,
            int serviceId,
            CancellationToken cancellationToken = default);
    }
}