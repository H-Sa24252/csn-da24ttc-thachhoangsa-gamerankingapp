using GameRanking.Web.Data;
using GameRanking.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace GameRanking.Web.Services;

public sealed record RankingStatistics(
    int Players, int ActiveMatches, long TotalScore, long TotalExp, PublicPlayer? ScoreLeader, PublicPlayer? LevelLeader)
{
    internal static Task<PublicPlayer[]> ReadPlayersAsync(GameRankingDbContext db, CancellationToken cancellationToken) =>
        db.Players.Select(item => new PublicPlayer(item.PlayerId, item.DisplayName, item.TotalScore,
            item.TotalExp, item.Wins, item.Losses, item.ScoreReachedAtUtc, item.ExpReachedAtUtc))
            .ToArrayAsync(cancellationToken);

    internal static async Task<RankingStatistics> ReadAsync(GameRankingDbContext db, CancellationToken cancellationToken)
    {
        var players = await ReadPlayersAsync(db, cancellationToken);
        var activeMatches = await db.Matches.CountAsync(match => !match.IsCancelled, cancellationToken);
        return new RankingStatistics(players.Length, activeMatches,
            players.Sum(player => (long)player.TotalScore), players.Sum(player => (long)player.TotalExp),
            PlayerRanking.ByScore(players).FirstOrDefault()?.Player,
            PlayerRanking.ByLevel(players).FirstOrDefault()?.Player);
    }
}
