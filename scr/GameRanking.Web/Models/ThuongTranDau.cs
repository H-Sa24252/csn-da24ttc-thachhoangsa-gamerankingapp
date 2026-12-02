namespace GameRanking.Web.Models;

/// <summary>Quy định điểm và EXP độc lập cho mỗi kết quả thắng hoặc thua.</summary>
public static class MatchAwards
{
    public static int Score(bool won) => won ? 50 : 5;
    public static int Exp(bool won) => won ? 100 : 20;
}
