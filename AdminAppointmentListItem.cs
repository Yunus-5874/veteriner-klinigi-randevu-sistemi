using System;
using VetClinicSystem.Models;

namespace VetClinicSystem.Models.ViewModels
{
    public class AdminAppointmentListItem
    {
        public int Id { get; set; }

        public string PetName { get; set; }
            = string.Empty;

        public string Species { get; set; }
            = string.Empty;

        public string Owner { get; set; }
            = string.Empty;

        public string ServiceName { get; set; }
            = string.Empty;

        public string VeterinarianName { get; set; }
            = string.Empty;

        public DateTime StartAt { get; set; }

        public AppointmentStatus Status { get; set; }

        public string StatusText => Status switch
        {
            AppointmentStatus.Pending =>
                "Bekliyor",

            AppointmentStatus.Approved =>
                "Onaylandı",

            AppointmentStatus.Rejected =>
                "Reddedildi",

            AppointmentStatus.Cancelled =>
                "İptal edildi",

            AppointmentStatus.Completed =>
                "Tamamlandı",

            _ => "Bilinmiyor"
        };
    }
}