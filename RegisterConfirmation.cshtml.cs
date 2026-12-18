using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;

namespace VetClinicSystem.Areas.Identity.Pages.Account;

[AllowAnonymous]
public sealed class RegisterConfirmationModel(
    UserManager<IdentityUser> users, IWebHostEnvironment environment) : PageModel
{
    public string? DevelopmentLink { get; private set; }

    public async Task<IActionResult> OnGetAsync(string? email, string? returnUrl = null)
    {
        Response.Headers.CacheControl = "no-store";
        if (!environment.IsDevelopment() || string.IsNullOrWhiteSpace(email)) return Page();
        var user = await users.FindByEmailAsync(email);
        if (user is null || await users.IsEmailConfirmedAsync(user)) return Page();
        var token = await users.GenerateEmailConfirmationTokenAsync(user);
        var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        var localReturn = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Content("~/");
        DevelopmentLink = Url.Page("/Account/ConfirmEmail", pageHandler: null,
            values: new { area = "Identity", userId = user.Id, code, returnUrl = localReturn });
        return Page();
    }
}