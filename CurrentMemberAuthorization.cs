using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

namespace VetClinicSystem.Security;

public sealed class CurrentMemberRequirement : IAuthorizationRequirement { }

public sealed class CurrentMemberHandler(
    SignInManager<IdentityUser> signIn, UserManager<IdentityUser> users)
    : AuthorizationHandler<CurrentMemberRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, CurrentMemberRequirement requirement)
    {
        var user = await signIn.ValidateSecurityStampAsync(context.User);
        if (user is null || !await users.IsInRoleAsync(user, "Member") ||
            !await users.IsEmailConfirmedAsync(user) || await users.IsLockedOutAsync(user))
            return;
        context.Succeed(requirement);
    }
}