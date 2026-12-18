using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using VetClinicSystem.Models;

namespace VetClinicSystem.Data
{
    public class ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : IdentityDbContext(options)
    {
        public DbSet<Clinic> Clinics => Set<Clinic>();

        public DbSet<ClinicWorkingHour> ClinicWorkingHours
            => Set<ClinicWorkingHour>();

        public DbSet<VeterinaryService> VeterinaryServices
            => Set<VeterinaryService>();

        public DbSet<VeterinarianProfile> VeterinarianProfiles
            => Set<VeterinarianProfile>();

        public DbSet<VeterinarianWorkingHour>
            VeterinarianWorkingHours
            => Set<VeterinarianWorkingHour>();

        public DbSet<VeterinarianServiceAssignment>
            VeterinarianServiceAssignments
            => Set<VeterinarianServiceAssignment>();

        public DbSet<Pet> Pets => Set<Pet>();

        public DbSet<VaccineRecord> VaccineRecords
            => Set<VaccineRecord>();

        public DbSet<Appointment> Appointments
            => Set<Appointment>();

        public DbSet<UserNotification> UserNotifications
            => Set<UserNotification>();

        public DbSet<VaccineFollowUp> VaccineFollowUps
            => Set<VaccineFollowUp>();

        public DbSet<VaccinePlanDose> VaccinePlanDoses
            => Set<VaccinePlanDose>();

        // Eski kayıtlar geçmiş olarak korunur.
        // Yeni işlemler VaccinePlanDose üzerinden yapılır.

        private void EnsureLegacyVaccinesAreReadOnly()
        {
            ChangeTracker.DetectChanges();

            if (ChangeTracker.Entries<VaccineRecord>().Any(e =>
                    e.State == EntityState.Added ||
                    e.State == EntityState.Modified ||
                    e.State == EntityState.Deleted))
            {
                throw new InvalidOperationException(
                    "Eski aşı kayıtları salt okunurdur.");
            }
        }

        public override int SaveChanges(
            bool acceptAllChangesOnSuccess)
        {
            EnsureLegacyVaccinesAreReadOnly();

            return base.SaveChanges(
                acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(
            bool acceptAllChangesOnSuccess,
            CancellationToken cancellationToken = default)
        {
            EnsureLegacyVaccinesAreReadOnly();

            return base.SaveChangesAsync(
                acceptAllChangesOnSuccess,
                cancellationToken);
        }

        protected override void OnModelCreating(
            ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Identity giriş anahtarlarının uzunlukları
            // Mevcut migration şemasıyla uyumlu tutulur.

            builder.Entity<IdentityUserLogin<string>>()
                .Property(x => x.LoginProvider)
                .HasMaxLength(128);

            builder.Entity<IdentityUserLogin<string>>()
                .Property(x => x.ProviderKey)
                .HasMaxLength(128);

            builder.Entity<IdentityUserToken<string>>()
                .Property(x => x.LoginProvider)
                .HasMaxLength(128);

            builder.Entity<IdentityUserToken<string>>()
                .Property(x => x.Name)
                .HasMaxLength(128);

            // Randevu ilişkileri

            builder.Entity<Appointment>()
                .HasOne(a => a.Pet)
                .WithMany()
                .HasForeignKey(a => a.PetId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Appointment>()
                .HasOne(a => a.VeterinaryService)
                .WithMany()
                .HasForeignKey(a => a.VeterinaryServiceId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Appointment>()
                .HasOne(a => a.VeterinarianProfile)
                .WithMany()
                .HasForeignKey(a => a.VeterinarianProfileId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Appointment>()
                .HasIndex(a => new
                {
                    a.VeterinarianProfileId,
                    a.StartAt
                });

            builder.Entity<Appointment>()
                .HasIndex(a => new
                {
                    a.PetId,
                    a.StartAt
                });

            builder.Entity<Appointment>()
                .Property(a => a.PriceAtBooking)
                .HasPrecision(10, 2);

            // Eski aşı kayıtları

            builder.Entity<VaccineRecord>()
                .HasOne(r => r.Pet)
                .WithMany(p => p.VaccineRecords)
                .HasForeignKey(r => r.PetId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<VaccineRecord>()
                .HasIndex(r => r.PetId);

            // Hayvan ve sahip ilişkisi

            builder.Entity<Pet>()
                .HasOne(p => p.Owner)
                .WithMany()
                .HasForeignKey(p => p.OwnerUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Hayvan ağırlığı

            builder.Entity<Pet>()
                .Property(p => p.WeightKg)
                .HasPrecision(7, 2);

            builder.Entity<Pet>()
                .HasIndex(p => p.OwnerUserId);

            // Veteriner ve kullanıcı ilişkisi

            builder.Entity<VeterinarianProfile>()
                .HasOne(p => p.User)
                .WithOne()
                .HasForeignKey<VeterinarianProfile>(
                    p => p.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<VeterinarianProfile>()
                .HasIndex(p => p.UserId)
                .IsUnique();

            builder.Entity<VeterinarianProfile>()
                .Property(p => p.LicenseNumber)
                .HasMaxLength(50)
                .IsRequired();

            builder.Entity<VeterinarianProfile>()
                .HasIndex(p => p.LicenseNumber)
                .IsUnique();

            // Hizmet ücretleri

            builder.Entity<VeterinaryService>()
                .Property(s => s.Price)
                .HasPrecision(10, 2);

            // Klinik çalışma saatleri

            builder.Entity<ClinicWorkingHour>()
                .HasIndex(h => new
                {
                    h.ClinicId,
                    h.DayOfWeek
                })
                .IsUnique();

            // Veteriner çalışma saatleri

            builder.Entity<VeterinarianWorkingHour>()
                .HasIndex(h => new
                {
                    h.VeterinarianProfileId,
                    h.DayOfWeek
                })
                .IsUnique();

            // Veteriner hizmet atamaları

            builder.Entity<VeterinarianServiceAssignment>(
                entity =>
                {
                    entity.ToTable(
                        "VeterinarianServiceAssignments");

                    entity.HasKey(a => new
                    {
                        a.VeterinarianProfileId,
                        a.VeterinaryServiceId
                    });

                    entity.HasOne(a =>
                            a.VeterinarianProfile)
                        .WithMany()
                        .HasForeignKey(a =>
                            a.VeterinarianProfileId)
                        .OnDelete(DeleteBehavior.Cascade);

                    entity.HasOne(a =>
                            a.VeterinaryService)
                        .WithMany()
                        .HasForeignKey(a =>
                            a.VeterinaryServiceId)
                        .OnDelete(DeleteBehavior.Cascade);
                });

            // Veteriner onaylı aşı takibi

            builder.Entity<VaccineFollowUp>(entity =>
            {
                entity.HasIndex(f => f.PetId)
                    .IsUnique();

                entity.Property(f => f.Revision)
                    .IsConcurrencyToken();

                entity.HasOne(f => f.Pet)
                    .WithMany()
                    .HasForeignKey(f => f.PetId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(f => f.VeterinarianProfile)
                    .WithMany()
                    .HasForeignKey(f =>
                        f.VeterinarianProfileId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Aşı doz planları

            builder.Entity<VaccinePlanDose>(entity =>
            {
                entity.HasOne(d => d.VaccineFollowUp)
                    .WithMany(f => f.Doses)
                    .HasForeignKey(d =>
                        d.VaccineFollowUpId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(d => d.VeterinarianProfile)
                    .WithMany()
                    .HasForeignKey(d =>
                        d.VeterinarianProfileId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(d => new
                {
                    d.Status,
                    d.DueAtUtc
                });
            });

            // Kullanıcı bildirimleri

            builder.Entity<UserNotification>(entity =>
            {
                entity.HasIndex(n => n.DeduplicationKey)
                    .IsUnique();

                entity.HasIndex(n => n.RecipientUserId);

                entity.HasOne<IdentityUser>()
                    .WithMany()
                    .HasForeignKey(n =>
                        n.RecipientUserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}