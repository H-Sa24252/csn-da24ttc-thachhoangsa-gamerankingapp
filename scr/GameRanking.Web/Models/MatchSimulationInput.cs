using System.ComponentModel.DataAnnotations;

namespace GameRanking.Web.Models;

public sealed class MatchSimulationInput
{
    [Range(1, int.MaxValue, ErrorMessage = "Chọn đối thủ.")]
    [Display(Name = "Đối thủ")]
    public int OpponentPlayerId { get; set; }

    public Guid RequestId { get; set; }
}

public sealed record MatchSimulationResult(int MatchId, string Winner, string Loser);
