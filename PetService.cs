using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models;

namespace VetClinicSystem.Services
{
    public sealed class PetService : IPetService
    {
        private readonly ApplicationDbContext _dbContext;

        public PetService(ApplicationDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<List<Pet>> GetOwnedPetsAsync(
            string ownerUserId,
            CancellationToken cancellationToken = default)
        {
            return await _dbContext.Pets
                .AsNoTracking()
                .Where(pet => pet.OwnerUserId == ownerUserId)
                .OrderBy(pet => pet.Name)
                .ToListAsync(cancellationToken);
        }

        public async Task<Pet?> GetOwnedPetAsync(
            int petId,
            string ownerUserId,
            CancellationToken cancellationToken = default)
        {
            return await _dbContext.Pets
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    pet => pet.Id == petId &&
                           pet.OwnerUserId == ownerUserId,
                    cancellationToken);
        }

        public async Task AddPetAsync(
            Pet pet,
            string ownerUserId,
            CancellationToken cancellationToken = default)
        {
            pet.Id = 0;
            pet.OwnerUserId = ownerUserId;
            pet.Owner = null!;

            await _dbContext.Pets.AddAsync(pet, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task<bool> UpdatePetAsync(
            int petId,
            Pet updatedPet,
            string ownerUserId,
            CancellationToken cancellationToken = default)
        {
            var existingPet = await _dbContext.Pets
                .FirstOrDefaultAsync(
                    pet => pet.Id == petId &&
                           pet.OwnerUserId == ownerUserId,
                    cancellationToken);

            if (existingPet is null)
            {
                return false;
            }

            // Yalnızca düzenlenmesine izin verilen alanları güncelliyoruz.
            existingPet.Name = updatedPet.Name;
            existingPet.Species = updatedPet.Species;
            existingPet.Breed = updatedPet.Breed;
            existingPet.BirthDate = updatedPet.BirthDate;
            existingPet.WeightKg = updatedPet.WeightKg;
            existingPet.Sex = updatedPet.Sex;
            existingPet.Notes = updatedPet.Notes;

            await _dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task<bool> DeletePetAsync(
            int petId,
            string ownerUserId,
            CancellationToken cancellationToken = default)
        {
            var pet = await _dbContext.Pets
                .FirstOrDefaultAsync(
                    item => item.Id == petId &&
                            item.OwnerUserId == ownerUserId,
                    cancellationToken);

            if (pet is null)
            {
                return false;
            }

            _dbContext.Pets.Remove(pet);
            await _dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}