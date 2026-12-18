using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using VetClinicSystem.Data;

namespace VetClinicSystem.Areas.Identity.Pages.Account;

[AllowAnonymous]
public sealed class RegisterModel(
    UserManager<IdentityUser> users, IEmailSender<IdentityUser> emailSender,
    ApplicationDbContext db) : PageModel
{
    [BindProperty] public InputModel Input { get; set; } = new();

    public sealed class InputModel
    {
        [Required, EmailAddress, Display(Name = "E-posta")]
        public string Email { get; set; } = "";
        [Required, DataType(DataType.Password), Display(Name = "Şifre")]
        public string Password { get; set; } = "";
        [Required, DataType(DataType.Password), Display(Name = "Şifre tekrar"), Compare(nameof(Password))]
        public string ConfirmPassword { get; set; } = "";
    }

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        returnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Content("~/");
        if (!ModelState.IsValid) return Page();

        var email = Input.Email.Trim();
        var user = new IdentityUser { UserName = email, Email = email };
        await using var tx = await db.Database.BeginTransactionAsync();
        var created = await users.CreateAsync(user, Input.Password);
        if (!created.Succeeded)
        {
            foreach (var error in created.Errors) ModelState.AddModelError("", error.Description);
            return Page();
        }
        var role = await users.AddToRoleAsync(user, "Member");
        if (!role.Succeeded)
        {
            foreach (var error in role.Errors) ModelState.AddModelError("", error.Description);
            return Page();
        }
        var token = await users.GenerateEmailConfirmationTokenAsync(user);
        var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        var link = Url.Page("/Account/ConfirmEmail", pageHandler: null,
            values: new { area = "Identity", userId = user.Id, code, returnUrl },
            protocol: Request.Scheme) ?? throw new InvalidOperationException("Onay bağlantısı oluşturulamadı.");
        await tx.CommitAsync();
        await emailSender.SendConfirmationLinkAsync(user, email, HtmlEncoder.Default.Encode(link));
        return RedirectToPage("./RegisterConfirmation", new { email, returnUrl });
    }
}