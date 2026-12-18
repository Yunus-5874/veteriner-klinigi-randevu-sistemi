using System;
using VetClinicSystem.Models;

namespace VetClinicSystem.Models.ViewModels
{
    public class AdminPetListItem
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Species { get; set; } = string.Empty;

        public string? Breed { get; set; }

        public decimal? WeightKg { get; set; }

        public string Owner { get; set; } = string.Empty;

        public AdminPetAppointmentItem? LatestAppointment { get; set; }

        public AdminPetAppointmentItem? LastCompleted { get; set; }
    }

    public class AdminPetAppointmentItem
    {
        public int Id { get; set; }

        public DateTime CreatedAtUtc { get; set; }

        public DateTime StartAt { get; set; }

        public string ServiceName { get; set; } = string.Empty;

        public AppointmentStatus Status { get; set; }

        public string StatusText => Status switch
        {
            AppointmentStatus.Pending => "Bekliyor",
            AppointmentStatus.Approved => "Onaylandı",
            AppointmentStatus.Rejected => "Reddedildi",
            AppointmentStatus.Cancelled => "İptal edildi",
            AppointmentStatus.Completed => "Tamamlandı",
            _ => "Bilinmiyor"
        };
    }
}