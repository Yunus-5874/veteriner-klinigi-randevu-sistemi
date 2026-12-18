using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models;
using VetClinicSystem.Models.ViewModels;

namespace VetClinicSystem.Controllers;

[Authorize(Roles = "Admin")]
public sealed class ClinicsController(ApplicationDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await db.Clinics.AsNoTracking().Include(c => c.WorkingHours).OrderBy(c => c.Name).ToListAsync(ct));

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken ct)
    {
        if (await db.Clinics.AnyAsync(ct)) return BadRequest("Bu kurulumda tek klinik kullanılabilir.");
        return View("Form", ClinicForm.Empty());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ClinicForm form, CancellationToken ct)
    {
        if (!ModelState.IsValid) return View("Form", form);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        if (await db.Clinics.AnyAsync(ct))
        {
            ModelState.AddModelError("", "Bu kurulumda tek klinik kullanılabilir.");
            return View("Form", form);
        }
        var clinic = new Clinic();
        Apply(form, clinic);
        db.Clinics.Add(clinic);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        TempData["SuccessMessage"] = "Klinik oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var clinic = await db.Clinics.AsNoTracking().Include(c => c.WorkingHours)
            .SingleOrDefaultAsync(c => c.Id == id, ct);
        if (clinic is null) return NotFound();
        var form = ClinicForm.Empty();
        form.Name = clinic.Name;
        form.Address = clinic.Address;
        form.Phone = clinic.Phone;
        form.Email = clinic.Email;
        foreach (var row in form.Hours)
        {
            var hour = clinic.WorkingHours.SingleOrDefault(h => (int)h.DayOfWeek == row.Day);
            if (hour is null) continue;
            row.IsClosed = hour.IsClosed;
            row.OpensAt = hour.OpensAt;
            row.ClosesAt = hour.ClosesAt;
        }
        ViewData["ClinicId"] = id;
        return View("Form", form);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ClinicForm form, CancellationToken ct)
    {
        var clinic = await db.Clinics.Include(c => c.WorkingHours).SingleOrDefaultAsync(c => c.Id == id, ct);
        if (clinic is null) return NotFound();
        ViewData["ClinicId"] = id;
        if (!ModelState.IsValid) return View("Form", form);
        Apply(form, clinic);
        await db.SaveChangesAsync(ct);
        TempData["SuccessMessage"] = "Klinik güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var clinic = await db.Clinics.Include(c => c.WorkingHours).SingleOrDefaultAsync(c => c.Id == id, ct);
        if (clinic is null) return NotFound();
        if (await db.Appointments.AnyAsync(ct))
        {
            TempData["ErrorMessage"] = "Randevu kaydı varken klinik silinemez.";
            return RedirectToAction(nameof(Index));
        }
        db.Clinics.Remove(clinic);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        TempData["SuccessMessage"] = "Klinik silindi.";
        return RedirectToAction(nameof(Index));
    }

    private static void Apply(ClinicForm form, Clinic clinic)
    {
        clinic.Name = form.Name.Trim();
        clinic.Address = form.Address;
        clinic.Phone = form.Phone;
        clinic.Email = form.Email;
        foreach (var row in form.Hours)
        {
            var hour = clinic.WorkingHours.SingleOrDefault(h => (int)h.DayOfWeek == row.Day);
            if (hour is null)
            {
                hour = new ClinicWorkingHour { DayOfWeek = (DayOfWeek)row.Day };
                clinic.WorkingHours.Add(hour);
            }
            hour.IsClosed = row.IsClosed;
            hour.OpensAt = row.OpensAt ?? TimeOnly.MinValue;
            hour.ClosesAt = row.ClosesAt ?? TimeOnly.MinValue;
        }
    }
}