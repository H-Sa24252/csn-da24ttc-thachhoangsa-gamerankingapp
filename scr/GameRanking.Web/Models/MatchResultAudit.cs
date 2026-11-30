namespace GameRanking.Web.Models;

public sealed class MatchResultAudit
{
    public int AuditId { get; set; }
    public int MatchId { get; set; }
    public required string AdminUserId { get; set; }
    public ApplicationUser AdminUser { get; set; } = null!;
    public DateTime ChangedAtUtc { get; set; }
    public required string Action { get; set; }
    public required string Reason { get; set; }
    public int PreviousWinnerId { get; set; }
    public int PreviousLoserId { get; set; }
    public int WinnerId { get; set; }
    public int LoserId { get; set; }
    public bool WasCancelled { get; set; }
    public bool IsCancelled { get; set; }

    public const string Correction = "Correct";
    public const string Cancellation = "Cancel";
}
