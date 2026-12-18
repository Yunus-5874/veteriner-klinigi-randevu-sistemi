using VetClinicSystem.Models;

namespace VetClinicSystem.Services
{
    public interface IVaccineRecordService
    {
        Task<bool> OwnsPetAsync(
            int petId,
            string ownerUserId,
            CancellationToken cancellationToken = default);

        Task<List<VaccineRecord>> GetForPetAsync(
            int petId,
            string ownerUserId,
            CancellationToken cancellationToken = default);

        Task<VaccineRecord?> GetOwnedRecordAsync(
            int recordId,
            string ownerUserId,
            CancellationToken cancellationToken = default);

        Task<bool> AddForPetAsync(
            int petId,
            VaccineRecord record,
            string ownerUserId,
            CancellationToken cancellationToken = default);

        Task<bool> UpdateOwnedRecordAsync(
            int recordId,
            VaccineRecord updatedRecord,
            string ownerUserId,
            CancellationToken cancellationToken = default);

        Task<bool> DeleteOwnedRecordAsync(
            int recordId,
            string ownerUserId,
            CancellationToken cancellationToken = default);
    }
}