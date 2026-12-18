using VetClinicSystem.Models;

namespace VetClinicSystem.Services
{
    public interface IPetService
    {
        Task<List<Pet>> GetOwnedPetsAsync(
            string ownerUserId,
            CancellationToken cancellationToken = default);

        Task<Pet?> GetOwnedPetAsync(
            int petId,
            string ownerUserId,
            CancellationToken cancellationToken = default);

        Task AddPetAsync(
            Pet pet,
            string ownerUserId,
            CancellationToken cancellationToken = default);

        Task<bool> UpdatePetAsync(
            int petId,
            Pet updatedPet,
            string ownerUserId,
            CancellationToken cancellationToken = default);

        Task<bool> DeletePetAsync(
            int petId,
            string ownerUserId,
            CancellationToken cancellationToken = default);
    }
}