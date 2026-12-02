using GameRanking.Web.Models;
using GameRanking.Web.Security;
using Microsoft.AspNetCore.Identity;

namespace GameRanking.Web.Services;

/// <summary>Đổi trạng thái khóa quản trị của tài khoản đủ điều kiện qua Identity.</summary>
public sealed class AccountLockService(UserManager<ApplicationUser> users)
{
    public async Task<AccountLockResult> SetAsync(string id, bool locked)
    {
        var user = await users.FindByIdAsync(id);
        if (user is null)
            return AccountLockResult.NotFound;
        if (!IdentityAccess.HasOnlyRole(await users.GetRolesAsync(user), IdentityAccess.Player))
            return AccountLockResult.Ineligible;
        if (user.IsAdministrativelyLocked == locked)
            return AccountLockResult.Success;

        user.IsAdministrativelyLocked = locked;
        // UserManager persists the flag and new stamp in the same concurrency-checked update.
        var result = locked ? await users.UpdateSecurityStampAsync(user) : await users.UpdateAsync(user);
        return result.Succeeded ? AccountLockResult.Success : AccountLockResult.Conflict;
    }
}

public enum AccountLockResult { Success, NotFound, Ineligible, Conflict }
