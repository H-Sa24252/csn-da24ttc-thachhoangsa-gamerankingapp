using Microsoft.AspNetCore.Identity;

namespace GameRanking.Web.Models;

public sealed class ApplicationUser : IdentityUser
{
    public bool IsAdministrativelyLocked { get; set; }
}
