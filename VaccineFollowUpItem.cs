namespace VetClinicSystem.Models.ViewModels
{
    public class VaccineFollowUpItem
    {
        public string PetName { get; set; } = string.Empty;

        public string VaccineName { get; set; } = string.Empty;

        public string AdministeredOn { get; set; } = string.Empty;

        public string NextDueDate { get; set; } = string.Empty;

        public string StatusText { get; set; } = string.Empty;
    }
}