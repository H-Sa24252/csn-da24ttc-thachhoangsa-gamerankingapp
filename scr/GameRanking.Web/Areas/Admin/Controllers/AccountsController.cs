using GameRanking.Web.Data;
using GameRanking.Web.Security;
using GameRanking.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GameRanking.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = IdentityAccess.AdminOnly)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AccountsController(GameRankingDbContext db, AccountLockService accountLock) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await ReadAccounts(db.Users.OrderBy(account => account.Email).ThenBy(account => account.Id))
            .ToListAsync(cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Details(string id, CancellationToken cancellationToken)
    {
        var account = await ReadAccounts(db.Users.Where(item => item.Id == id)).SingleOrDefaultAsync(cancellationToken);
        return account is null ? NotFound() : View(account);
    }

    [HttpPost]
    public Task<IActionResult> Lock(string id) => SetLockAsync(id, true);

    [HttpPost]
    public Task<IActionResult> Unlock(string id) => SetLockAsync(id, false);

    private async Task<IActionResult> SetLockAsync(string id, bool locked)
    {
        if (string.IsNullOrWhiteSpace(id))
            return NotFound();

        return await accountLock.SetAsync(id, locked) switch
        {
            AccountLockResult.Success => RedirectToAction(nameof(Details), new { id }),
            AccountLockResult.NotFound => NotFound(),
            AccountLockResult.Ineligible => BadRequest("Chỉ quản lý trạng thái khóa của tài khoản Player."),
            _ => Conflict("Không thể cập nhật tài khoản. Tải lại trang rồi thử lại.")
        };
    }

    private IQueryable<AccountRow> ReadAccounts(IQueryable<GameRanking.Web.Models.ApplicationUser> accounts) =>
        accounts.AsNoTracking().Select(user => new AccountRow(user.Id, user.Email, user.IsAdministrativelyLocked,
            user.LockoutEnabled ? user.LockoutEnd : null,
            (from membership in db.UserRoles
             join role in db.Roles on membership.RoleId equals role.Id
             where membership.UserId == user.Id
             orderby role.Name
             select role.Name!).ToArray(),
            db.Players.Where(player => player.UserId == user.Id).Select(player => (int?)player.PlayerId).SingleOrDefault()));
}

public sealed record AccountRow(string Id, string? Email, bool IsAdministrativelyLocked,
    DateTimeOffset? LockoutEnd, string[] Roles, int? PlayerId)
{
    public bool CanManageLock => IdentityAccess.HasOnlyRole(Roles, IdentityAccess.Player);
}
