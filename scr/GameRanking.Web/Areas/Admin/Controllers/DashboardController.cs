using GameRanking.Web.Data;
using GameRanking.Web.Models;
using GameRanking.Web.Security;
using GameRanking.Web.Services;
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
        var overview = await RankingStatistics.ReadAsync(db, cancellationToken);
        var linkedProfiles = await db.Players.CountAsync(player => player.UserId != null, cancellationToken);
        var roleMemberships = from membership in db.UserRoles
                              join role in db.Roles on membership.RoleId equals role.Id
                              select new { membership.UserId, role.NormalizedName };
        var players = roleMemberships.Where(member => member.NormalizedName == IdentityAccess.Player.ToUpperInvariant());
        var lockedPlayers = await db.Users.CountAsync(user => user.IsAdministrativelyLocked &&
            players.Any(member => member.UserId == user.Id), cancellationToken);
        var cancelledMatches = await db.Matches.CountAsync(match => match.IsCancelled, cancellationToken);
        var model = new DashboardViewModel(overview,
            await db.Users.CountAsync(cancellationToken),
            await roleMemberships.CountAsync(member => member.NormalizedName == IdentityAccess.Admin.ToUpperInvariant(),
                cancellationToken),
            await players.CountAsync(cancellationToken),
            linkedProfiles, await db.Players.CountAsync(player => player.UserId == null, cancellationToken),
            lockedPlayers, cancelledMatches,
            await db.MatchResultAudits.CountAsync(audit => audit.Action == MatchResultAudit.Correction, cancellationToken),
            await db.MatchResultAudits.CountAsync(audit => audit.Action == MatchResultAudit.Cancellation, cancellationToken));
        return View(model);
    }
}

public sealed record DashboardViewModel(RankingStatistics Overview, int Accounts, int AdminAccounts,
    int PlayerAccounts, int LinkedProfiles, int SampleProfiles, int LockedPlayers, int CancelledMatches,
    int Corrections, int Cancellations);
