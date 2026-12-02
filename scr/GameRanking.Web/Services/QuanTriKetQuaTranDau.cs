using System.Data;
using GameRanking.Web.Data;
using GameRanking.Web.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace GameRanking.Web.Services;

public enum MatchChangeResult { Saved, NotFound, AlreadyCancelled, Conflict, InvalidReason }

/// <summary>Quản trị sửa hoặc hủy mềm kết quả, lưu nhật ký và cập nhật lại hai hồ sơ.</summary>
public sealed class MatchAdministration(GameRankingDbContext db)
{
    /// <summary>Kiểm tra lý do và phiên bản dòng. Ghi trận, nhật ký và thành tích trong cùng giao dịch.</summary>
    public async Task<MatchChangeResult> ChangeAsync(int id, string adminId, byte[] rowVersion,
        string? reason, bool cancel, CancellationToken cancellationToken)
    {
        reason = reason?.Trim();
        if (reason is null || reason.Length is < 1 or > 500)
            return MatchChangeResult.InvalidReason;

        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var match = await db.Matches.SingleOrDefaultAsync(item => item.MatchId == id, cancellationToken);
            if (match is null)
                return MatchChangeResult.NotFound;
            if (match.IsCancelled)
                return MatchChangeResult.AlreadyCancelled;
            if (!match.RowVersion.AsSpan().SequenceEqual(rowVersion))
                return MatchChangeResult.Conflict;

            var previousWinner = match.WinnerPlayerId;
            var previousLoser = match.LoserPlayerId;
            if (cancel)
                match.IsCancelled = true;
            else
                (match.WinnerPlayerId, match.LoserPlayerId) = (previousLoser, previousWinner);

            db.MatchResultAudits.Add(new MatchResultAudit
            {
                MatchId = id,
                AdminUserId = adminId,
                ChangedAtUtc = DateTime.UtcNow,
                Action = cancel ? MatchResultAudit.Cancellation : MatchResultAudit.Correction,
                Reason = reason,
                PreviousWinnerId = previousWinner,
                PreviousLoserId = previousLoser,
                WinnerId = match.WinnerPlayerId,
                LoserId = match.LoserPlayerId,
                WasCancelled = false,
                IsCancelled = match.IsCancelled
            });
            await db.SaveChangesAsync(cancellationToken);
            await RecalculateAsync(previousWinner, previousLoser, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return MatchChangeResult.Saved;
        }
        catch (Exception error) when (error is DbUpdateConcurrencyException ||
            (error as SqlException ?? error.InnerException as SqlException) is { Number: 1205 })
        {
            db.ChangeTracker.Clear();
            return MatchChangeResult.Conflict;
        }
    }

    /// <summary>Tính lại thành tích từ các trận hiệu lực và dùng mốc nền khi không còn trận hợp lệ.</summary>
    private async Task RecalculateAsync(int firstId, int secondId, CancellationToken cancellationToken)
    {
        var players = await db.Players.Where(player => player.PlayerId == firstId || player.PlayerId == secondId)
            .ToDictionaryAsync(player => player.PlayerId, cancellationToken);
        foreach (var player in players.Values)
        {
            player.TotalScore = player.TotalExp = player.Wins = player.Losses = 0;
            player.ScoreReachedAtUtc = player.ExpReachedAtUtc = player.BaselineAtUtc;
        }

        var matches = db.Matches.AsNoTracking().Where(match => !match.IsCancelled &&
            (match.WinnerPlayerId == firstId || match.WinnerPlayerId == secondId ||
             match.LoserPlayerId == firstId || match.LoserPlayerId == secondId))
            .OrderBy(match => match.PlayedAtUtc).ThenBy(match => match.MatchId).AsAsyncEnumerable();
        await foreach (var match in matches.WithCancellation(cancellationToken))
        {
            if (players.TryGetValue(match.WinnerPlayerId, out var winner))
                MatchSimulation.ApplyAwards(winner, true, match.PlayedAtUtc);
            if (players.TryGetValue(match.LoserPlayerId, out var loser))
                MatchSimulation.ApplyAwards(loser, false, match.PlayedAtUtc);
        }
    }
}
