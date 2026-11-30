using System.Globalization;
using GameRanking.Web.Models;

namespace GameRanking.Web.Services;

public static class PlayerRanking
{
    private static readonly CultureInfo NameCulture = CultureInfo.GetCultureInfo("vi-VN");
    internal static StringComparer DisplayNameComparer { get; } = StringComparer.Create(NameCulture, ignoreCase: true);

    public static bool NameContains(string displayName, string query) =>
        NameCulture.CompareInfo.IndexOf(displayName, query, CompareOptions.IgnoreCase) >= 0;

    public static IReadOnlyList<RankedPlayer> ByScore(PublicPlayer[] players) =>
        Rank(players, Order(RankingCriterion.Score));

    public static IReadOnlyList<RankedPlayer> ByLevel(PublicPlayer[] players) =>
        Rank(players, Order(RankingCriterion.Level));

    public static Comparison<PublicPlayer> Order(RankingCriterion criterion) => WithNameAndId(criterion switch
    {
        RankingCriterion.Score => CompareScore,
        RankingCriterion.Level => CompareLevel,
        _ => throw new ArgumentOutOfRangeException(nameof(criterion))
    });

    private static int CompareScore(PublicPlayer left, PublicPlayer right)
    {
        var score = right.TotalScore.CompareTo(left.TotalScore);
        return score != 0 ? score : left.ScoreReachedAtUtc.CompareTo(right.ScoreReachedAtUtc);
    }

    private static int CompareLevel(PublicPlayer left, PublicPlayer right)
    {
        var level = right.Level.CompareTo(left.Level);
        if (level != 0)
            return level;

        var exp = right.TotalExp.CompareTo(left.TotalExp);
        return exp != 0 ? exp : left.ExpReachedAtUtc.CompareTo(right.ExpReachedAtUtc);
    }

    private static Comparison<PublicPlayer> WithNameAndId(Comparison<PublicPlayer> compare) =>
        (left, right) =>
        {
            var order = compare(left, right);
            if (order != 0)
                return order;

            var name = DisplayNameComparer.Compare(left.DisplayName, right.DisplayName);
            return name != 0 ? name : left.PlayerId.CompareTo(right.PlayerId);
        };

    private static RankedPlayer[] Rank(PublicPlayer[] players, Comparison<PublicPlayer> compare)
    {
        PlayerSorting.Merge(players, compare);
        return AssignRanks(players);
    }

    internal static RankedPlayer[] AssignRanks(PublicPlayer[] players)
    {
        var results = new RankedPlayer[players.Length];
        for (var index = 0; index < players.Length; index++)
            results[index] = new RankedPlayer(index + 1, players[index]);
        return results;
    }
}
