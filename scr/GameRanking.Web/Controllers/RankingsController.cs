using GameRanking.Web.Data;
using GameRanking.Web.Models;
using GameRanking.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace GameRanking.Web.Controllers;

[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class RankingsController(GameRankingDbContext db) : Controller
{
    [HttpGet]
    public Task<IActionResult> Score(bool rows, string? q, int? top, CancellationToken cancellationToken) =>
        ShowRankingAsync(RankingCriterion.Score, "Bảng xếp hạng tổng điểm", rows, q, top, cancellationToken);

    [HttpGet]
    public Task<IActionResult> Level(bool rows, string? q, int? top, CancellationToken cancellationToken) =>
        ShowRankingAsync(RankingCriterion.Level, "Bảng xếp hạng cấp độ", rows, q, top, cancellationToken);

    private async Task<IActionResult> ShowRankingAsync(RankingCriterion criterion, string title,
        bool rows, string? q, int? top, CancellationToken cancellationToken)
    {
        ViewData["Title"] = title;
        var query = q?.Trim() ?? string.Empty;
        // Top-N lọc theo hạng toàn hệ thống sau khi Merge Sort và gán vị trí.
        int? limit = top is 3 or 5 or 10 ? top : null;
        var players = await RankingStatistics.ReadPlayersAsync(db, cancellationToken);
        var ranking = criterion == RankingCriterion.Score ? PlayerRanking.ByScore(players) : PlayerRanking.ByLevel(players);
        var filtered = ranking.Where(row => (!limit.HasValue || row.Rank <= limit.Value)
            && (query.Length == 0 || PlayerRanking.NameContains(row.Player.DisplayName, query))).ToArray();
        return rows ? PartialView("_Rows", filtered) : View("Index", new RankingViewModel(query, limit, filtered));
    }
}

public sealed record RankingViewModel(string Query, int? Top, IReadOnlyList<RankedPlayer> Rows);
