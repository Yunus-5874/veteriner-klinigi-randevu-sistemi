using System.Collections.Generic;

namespace VetClinicSystem.Models.ViewModels
{
    public class VeterinarianListItemViewModel
    {
        public int Id { get; set; }

        public string FullName { get; set; } = string.Empty;

        public string Specialization { get; set; } = string.Empty;

        public List<string> Services { get; set; } = new();
    }
}