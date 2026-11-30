using GameRanking.Web.Models;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace GameRanking.Web.Security;

internal static class IdentityAccess
{
    internal const string Admin = "Admin";
    internal const string Player = "Player";
    internal const string AdminOnly = "AdminOnly";
    internal const string PlayerOnly = "PlayerOnly";
    internal const string VersionClaim = "gameranking:session-version";
    internal const string Version = "1";

    internal static void ConfigureIdentity(IdentityOptions options)
    {
        options.User.RequireUniqueEmail = true;
        options.Stores.MaxLengthForKeys = 128;
    }

    internal static async Task ValidateCookieAsync(CookieValidatePrincipalContext context)
    {
        var versions = context.Principal?.FindAll(VersionClaim).ToArray();
        if (versions is not { Length: 1 } || versions[0].Value != Version)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
            return;
        }

        if (context.Principal?.IsInRole(Player) == true)
        {
            var signIn = context.HttpContext.RequestServices.GetRequiredService<SignInManager<ApplicationUser>>();
            var user = await signIn.ValidateSecurityStampAsync(context.Principal);
            if (user is null || user.IsAdministrativelyLocked)
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
                return;
            }
        }

        await SecurityStampValidator.ValidatePrincipalAsync(context);
    }

    internal static bool HasOnlyRole(IList<string> roles, string required) =>
        roles.Count == 1 && roles[0] == required;
}

internal sealed class VersionedPrincipalFactory(
    UserManager<ApplicationUser> users, RoleManager<IdentityRole> roles, IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>(users, roles, options)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        foreach (var claim in identity.FindAll(IdentityAccess.VersionClaim).ToArray())
            identity.RemoveClaim(claim);

        // Identity dùng lại factory khi làm mới principal theo SecurityStamp.
        identity.AddClaim(new Claim(IdentityAccess.VersionClaim, IdentityAccess.Version));
        return identity;
    }
}

internal sealed record ExclusiveRoleRequirement(string Role) : IAuthorizationRequirement;

internal sealed class ExclusiveRoleHandler(UserManager<ApplicationUser> users)
    : AuthorizationHandler<ExclusiveRoleRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context, ExclusiveRoleRequirement requirement)
    {
        if (context.User.Identity is not ClaimsIdentity { IsAuthenticated: true } identity
            || !identity.HasClaim(IdentityAccess.VersionClaim, IdentityAccess.Version))
            return;

        var claims = identity.FindAll(identity.RoleClaimType).ToArray();
        if (claims.Length != 1 || claims[0].Value != requirement.Role)
            return;

        var user = await users.GetUserAsync(context.User);
        if (user is not null && (requirement.Role != IdentityAccess.Player || !user.IsAdministrativelyLocked) && IdentityAccess.HasOnlyRole(await users.GetRolesAsync(user), requirement.Role))
            context.Succeed(requirement);
    }
}
