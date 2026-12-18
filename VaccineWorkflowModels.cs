using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using VetClinicSystem.Models;

namespace VetClinicSystem.Models.ViewModels
{
    public class VaccineVetOption
    {
        public int Id { get; set; }

        public string Name { get; set; }
            = string.Empty;

        public string Specialization { get; set; }
            = string.Empty;
    }

    public class VaccineFollowUpCard
    {
        public int EnrollmentId { get; set; }

        public int PetId { get; set; }

        public string PetName { get; set; }
            = string.Empty;

        public int Revision { get; set; }

        public int VeterinarianId { get; set; }

        public string? VeterinarianName { get; set; }

        public VaccineFollowUpStatus? Status { get; set; }

        public string? DecisionNote { get; set; }

        public List<VaccineDoseItem> Doses { get; set; }
            = new();

        public List<LegacyVaccineItem> LegacyRecords
        {
            get;
            set;
        } = new();
    }

    public class LegacyVaccineItem
    {
        public int PetId { get; set; }

        public string VaccineName { get; set; }
            = string.Empty;

        public string AdministeredOn { get; set; }
            = string.Empty;

        public string? NextDueDate { get; set; }
    }

    public class VaccineOwnerPage
    {
        public List<VaccineFollowUpCard> Pets
        {
            get;
            set;
        } = new();

        public List<VaccineVetOption> Veterinarians
        {
            get;
            set;
        } = new();
    }

    public class VaccineDoseItem
    {
        public int Id { get; set; }

        public int EnrollmentId { get; set; }

        public string PetName { get; set; }
            = string.Empty;

        public string VeterinarianName { get; set; }
            = string.Empty;

        public string VaccineName { get; set; }
            = string.Empty;

        public DateTime DueAtUtc { get; set; }

        public DateTime? AdministeredAtUtc { get; set; }

        public VaccineDoseStatus Status { get; set; }

        public string? Notes { get; set; }

        public static readonly Expression<
            Func<VaccinePlanDose, VaccineDoseItem>> Select =

            d => new VaccineDoseItem
            {
                Id = d.Id,

                EnrollmentId =
                    d.VaccineFollowUpId,

                PetName =
                    d.VaccineFollowUp.Pet.Name,

                VeterinarianName =
                    d.VeterinarianProfile.FullName,

                VaccineName =
                    d.VaccineName,

                DueAtUtc =
                    d.DueAtUtc,

                AdministeredAtUtc =
                    d.AdministeredAtUtc,

                Status =
                    d.Status,

                Notes =
                    d.Notes
            };
    }
}