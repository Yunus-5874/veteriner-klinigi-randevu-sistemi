using System;
using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models
{
    public enum NotificationKind
    {
        VaccineReminder = 0,
        ExaminationCompleted = 1,
        VaccineFollowUpRequested = 2,
        VaccineFollowUpDecided = 3
    }

    public class UserNotification
    {
        public int Id { get; set; }

        [Required, StringLength(450)]
        public string RecipientUserId { get; set; }
            = string.Empty;

        [Required, StringLength(160)]
        public string DeduplicationKey { get; set; }
            = string.Empty;

        public NotificationKind Kind { get; set; }

        [Required, StringLength(160)]
        public string Title { get; set; }
            = string.Empty;

        [Required, StringLength(4000)]
        public string Message { get; set; }
            = string.Empty;

        public DateTime CreatedAtUtc { get; set; }
            = DateTime.UtcNow;

        public DateTime? ReadAtUtc { get; set; }
    }
}