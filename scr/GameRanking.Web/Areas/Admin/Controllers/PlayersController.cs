using GameRanking.Web.Data;
using GameRanking.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GameRanking.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = IdentityAccess.AdminOnly)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PlayersController(GameRankingDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await ReadProfiles(db.Players.OrderBy(player => player.DisplayName).ThenBy(player => player.PlayerId))
            .ToListAsync(cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var player = await ReadProfiles(db.Players.Where(item => item.PlayerId == id)).SingleOrDefaultAsync(cancellationToken);
        return player is null ? NotFound() : View(player);
    }

    private IQueryable<PlayerRow> ReadProfiles(IQueryable<GameRanking.Web.Models.Player> profiles) =>
        from player in profiles.AsNoTracking()
        join account in db.Users on player.UserId equals account.Id into accounts
        from account in accounts.DefaultIfEmpty()
        select new PlayerRow(player.PlayerId, player.DisplayName, player.UserId,
            account != null && account.IsAdministrativelyLocked, player.TotalScore, player.TotalExp,
            player.Wins, player.Losses, player.ScoreReachedAtUtc, player.ExpReachedAtUtc);
}

public sealed record PlayerRow(int Id, string DisplayName, string? UserId, bool IsAdministrativelyLocked,
    int TotalScore, int TotalExp, int Wins, int Losses, DateTime ScoreReachedAtUtc, DateTime ExpReachedAtUtc)
{
    public int Level => 1 + TotalExp / 500;
    public long TotalMatches => (long)Wins + Losses;
    public decimal WinRate => TotalMatches == 0 ? 0 : (decimal)Wins / TotalMatches;
    public string Source => UserId is null ? "Hồ sơ mẫu" : "Liên kết tài khoản";
    public string LockStatus => UserId is null ? "—" : IsAdministrativelyLocked ? "Đang khóa" : "Đang mở";
}
