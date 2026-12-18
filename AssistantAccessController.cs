using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace VetClinicSystem.Controllers;

[Authorize(AuthenticationSchemes = "Identity.Application", Roles = "Member")]
public sealed class AssistantAccessController(
    UserManager<IdentityUser> users, SignInManager<IdentityUser> signIn) : Controller
{
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Index() => View();

    [HttpPost, ValidateAntiForgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Token()
    {
        var user = await signIn.ValidateSecurityStampAsync(User);
        if (user is null || !await users.IsInRoleAsync(user, "Member") ||
            !await users.IsEmailConfirmedAsync(user) || await users.IsLockedOutAsync(user))
            return Forbid();
        var principal = await signIn.CreateUserPrincipalAsync(user);
        await HttpContext.SignInAsync(IdentityConstants.BearerScheme, principal);
        return new EmptyResult();
    }
}
