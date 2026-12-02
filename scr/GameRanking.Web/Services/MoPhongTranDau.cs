using System.Data;
using GameRanking.Web.Data;
using GameRanking.Web.Models;
using GameRanking.Web.Security;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace GameRanking.Web.Services;

/// <summary>Mô phỏng trận cho Player chính chủ và ghi trận cùng thành tích trong một giao dịch.</summary>
public sealed class MatchSimulation(GameRankingDbContext db)
{
    internal IQueryable<Player> EligiblePlayers() =>
        db.Players.Where(player => player.UserId == null ||
            db.Users.Any(user => user.Id == player.UserId && !user.IsAdministrativelyLocked &&
                db.UserRoles.Count(membership => membership.UserId == user.Id) == 1 &&
                (from membership in db.UserRoles
                 join role in db.Roles on membership.RoleId equals role.Id
                 where membership.UserId == user.Id && role.Name == IdentityAccess.Player
                 select membership).Any()));

    /// <summary>Chọn thắng thua ngẫu nhiên phía máy chủ và dùng RequestId để nhận biết yêu cầu đã xử lý.</summary>
    public async Task<MatchSimulationResult?> SimulateAsync(string userId, int opponentId, Guid requestId,
        CancellationToken cancellationToken)
    {
        const int maxAttempts = 4;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
                var eligible = EligiblePlayers();
                var current = await eligible.SingleOrDefaultAsync(player => player.UserId == userId, cancellationToken);
                if (current is null || current.PlayerId == opponentId)
                    return null;

                var opponent = await eligible.SingleOrDefaultAsync(player => player.PlayerId == opponentId, cancellationToken);
                if (opponent is null)
                    return null;

                var existing = await db.Matches.AsNoTracking()
                    .SingleOrDefaultAsync(match => match.RequestId == requestId, cancellationToken);
                if (existing is not null)
                {
                    if (existing.IsCancelled)
                        return null;

                    var currentWon = existing.WinnerPlayerId == current.PlayerId && existing.LoserPlayerId == opponentId;
                    var opponentWon = existing.WinnerPlayerId == opponentId && existing.LoserPlayerId == current.PlayerId;
                    await transaction.CommitAsync(cancellationToken);
                    return currentWon ? new(existing.MatchId, current.DisplayName, opponent.DisplayName)
                        : opponentWon ? new(existing.MatchId, opponent.DisplayName, current.DisplayName) : null;
                }

                var currentWins = Random.Shared.Next(2) == 0;
                var winner = currentWins ? current : opponent;
                var loser = currentWins ? opponent : current;
                var utcNow = DateTime.UtcNow;
                ApplyAwards(winner, true, utcNow);
                ApplyAwards(loser, false, utcNow);
                var match = new Match
                {
                    RequestId = requestId,
                    PlayedAtUtc = utcNow,
                    WinnerPlayerId = winner.PlayerId,
                    LoserPlayerId = loser.PlayerId
                };
                db.Matches.Add(match);
                await db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return new MatchSimulationResult(match.MatchId, winner.DisplayName, loser.DisplayName);
            }
            catch (Exception error) when (attempt < maxAttempts && IsRetryable(error))
            {
                // A new transaction must read both eligibility checks again.
                db.ChangeTracker.Clear();
            }
        }
    }

    private static bool IsRetryable(Exception error) => error is DbUpdateConcurrencyException ||
        (error as SqlException ?? error.InnerException as SqlException) is { Number: 1205 or 2601 or 2627 };

    internal static void ApplyAwards(Player player, bool won, DateTime utcNow)
    {
        checked
        {
            player.TotalScore += MatchAwards.Score(won);
            player.TotalExp += MatchAwards.Exp(won);
            if (won)
                player.Wins++;
            else
                player.Losses++;
        }
        if (player.TotalMatches == 1 || utcNow > player.ScoreReachedAtUtc)
            player.ScoreReachedAtUtc = utcNow;
        if (player.TotalMatches == 1 || utcNow > player.ExpReachedAtUtc)
            player.ExpReachedAtUtc = utcNow;
    }
}
