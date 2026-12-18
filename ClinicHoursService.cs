using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;

namespace VetClinicSystem.Services;

public sealed record HoursWindow(TimeOnly OpensAt, TimeOnly ClosesAt)
{
    public bool Contains(DateTime start, int minutes)
    {
        if (minutes <= 0 || OpensAt >= ClosesAt) return false;
        var end = start.AddMinutes(minutes);
        return end.Date == start.Date &&
               TimeOnly.FromDateTime(start) >= OpensAt &&
               TimeOnly.FromDateTime(end) <= ClosesAt;
    }
}

// Uygulama tek klinik için yapılandırılır. Eksik veya belirsiz saatlerde rezervasyon açılmaz.
public sealed class ClinicHoursService(ApplicationDbContext db)
{
    public async Task<HoursWindow?> GetWindowAsync(DayOfWeek day, CancellationToken ct = default)
    {
        var clinics = await db.Clinics.AsNoTracking().Select(c => c.Id).Take(2).ToListAsync(ct);
        if (clinics.Count != 1) return null;
        var hour = await db.ClinicWorkingHours.AsNoTracking().SingleOrDefaultAsync(
            h => h.ClinicId == clinics[0] && h.DayOfWeek == day, ct);
        return hour is null || hour.IsClosed || hour.OpensAt >= hour.ClosesAt
            ? null : new HoursWindow(hour.OpensAt, hour.ClosesAt);
    }
}