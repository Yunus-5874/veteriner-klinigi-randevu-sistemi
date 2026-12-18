namespace VetClinicSystem.Models
{
    public class VeterinarianServiceAssignment
    {
        public int VeterinarianProfileId { get; set; }

        public VeterinarianProfile VeterinarianProfile { get; set; }
            = null!;

        public int VeterinaryServiceId { get; set; }

        public VeterinaryService VeterinaryService { get; set; }
            = null!;
    }
}
