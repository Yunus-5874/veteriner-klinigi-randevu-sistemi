namespace VetClinicSystem.Models.ViewModels
{
    public class VeterinarianServiceAssignmentViewModel
    {
        public int VeterinarianProfileId { get; set; }

        public string VeterinarianName { get; set; }
            = string.Empty;

        public List<int> SelectedServiceIds { get; set; }
            = new();

        public List<VeterinaryServiceOption> Services { get; set; }
            = new();
    }

    public class VeterinaryServiceOption
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public bool IsActive { get; set; }
    }
}