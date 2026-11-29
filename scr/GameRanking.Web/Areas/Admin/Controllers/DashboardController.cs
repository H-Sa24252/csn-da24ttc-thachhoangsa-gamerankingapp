using GameRanking.Web.Data;
using GameRanking.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GameRanking.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = IdentityAccess.AdminOnly)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DashboardController(GameRankingDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var model = new DashboardViewModel(
            await db.Users.CountAsync(cancellationToken),
            await db.Players.CountAsync(cancellationToken),
            await db.Matches.CountAsync(cancellationToken));
        return View(model);
    }
}

public sealed record DashboardViewModel(int Accounts, int Players, int Matches);
