using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using VetClinicSystem.Models;

namespace VetClinicSystem.Models.ViewModels
{
    public class VeterinarianWeeklyHourInput
    {
        public int DayOfWeek { get; set; }
        public bool IsWorking { get; set; }
        public string? OpensAt { get; set; }
        public string? ClosesAt { get; set; }
    }

    public static class VeterinarianWeeklyHoursForm
    {
        public static IReadOnlyList<DayOfWeek> Days { get; } =
            Array.AsReadOnly(new[]
            {
                DayOfWeek.Monday,
                DayOfWeek.Tuesday,
                DayOfWeek.Wednesday,
                DayOfWeek.Thursday,
                DayOfWeek.Friday,
                DayOfWeek.Saturday,
                DayOfWeek.Sunday
            });

        public static string DayName(DayOfWeek day) => day switch
        {
            DayOfWeek.Monday => "Pazartesi",
            DayOfWeek.Tuesday => "Salı",
            DayOfWeek.Wednesday => "Çarşamba",
            DayOfWeek.Thursday => "Perşembe",
            DayOfWeek.Friday => "Cuma",
            DayOfWeek.Saturday => "Cumartesi",
            DayOfWeek.Sunday => "Pazar",
            _ => "Bilinmeyen gün"
        };

        public static List<VeterinarianWeeklyHourInput> CreateRows(
            IReadOnlyList<VeterinarianWeeklyHourInput>? posted = null)
        {
            return Days.Select(day =>
                posted?.FirstOrDefault(row =>
                    row is not null &&
                    row.DayOfWeek == (int)day)
                ?? new VeterinarianWeeklyHourInput
                {
                    DayOfWeek = (int)day,
                    OpensAt = "09:00",
                    ClosesAt = "17:00"
                }).ToList();
        }

        public static bool TryBuild(
            IReadOnlyList<VeterinarianWeeklyHourInput>? rows,
            out List<VeterinarianWorkingHour> hours,
            out string? error)
        {
            hours = new List<VeterinarianWorkingHour>();
            error = null;

            if (rows is null || rows.Count != 7 ||
                rows.Any(row =>
                    row is null ||
                    row.DayOfWeek < 0 ||
                    row.DayOfWeek > 6) ||
                rows.Select(row => row.DayOfWeek)
                    .Distinct().Count() != 7)
            {
                error = "Haftalık çalışma günleri geçersiz. Formu yeniden açın.";

                return false;
            }

            foreach (var row in rows)
            {
                var day = (DayOfWeek)row.DayOfWeek;

                var opensAt = TimeOnly.MinValue;
                var closesAt = TimeOnly.MinValue;

                if (row.IsWorking)
                {
                    if (!TimeOnly.TryParseExact(
                            row.OpensAt,
                            "HH:mm",
                            CultureInfo.InvariantCulture,
                            DateTimeStyles.None,
                            out opensAt) ||

                        !TimeOnly.TryParseExact(
                            row.ClosesAt,
                            "HH:mm",
                            CultureInfo.InvariantCulture,
                            DateTimeStyles.None,
                            out closesAt) ||

                        closesAt <= opensAt)
                    {
                        error =
                            $"{DayName(day)} için geçerli saatler girin. " +
                            "Bitiş saati başlangıçtan sonra olmalıdır.";

                        return false;
                    }
                }

                hours.Add(new VeterinarianWorkingHour
                {
                    DayOfWeek = day,
                    IsClosed = !row.IsWorking,
                    OpensAt = opensAt,
                    ClosesAt = closesAt
                });
            }

            return true;
        }
    }
}