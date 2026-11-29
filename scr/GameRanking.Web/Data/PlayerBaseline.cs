using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace GameRanking.Web.Data;

internal static class PlayerBaseline
{
    internal const int ExpectedPlayers = 11;

    internal static async Task<byte[]?> ReadApprovedDigestAsync(string path)
    {
        try
        {
            using var reader = new StreamReader(path);
            var buffer = new char[68];
            var length = await reader.ReadBlockAsync(buffer);
            var hex = new string(buffer, 0, length).Trim();
            return length < buffer.Length && hex.Length == 64 ? Convert.FromHexString(hex) : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException
            or NotSupportedException or FormatException)
        {
            return null;
        }
    }

    internal static async Task<List<PlayerLink>> ReadLinksAsync(GameRankingDbContext db) =>
        await db.Players.AsNoTracking().Where(player => player.UserId != null)
            .Select(player => new PlayerLink(player.UserId!, player.PlayerId))
            .ToListAsync();

    internal static byte[] ComputeDigest(IEnumerable<PlayerLink> links)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> integer = stackalloc byte[sizeof(int)];
        foreach (var link in links.OrderBy(link => link.UserId, StringComparer.Ordinal).ThenBy(link => link.PlayerId))
        {
            var id = Encoding.UTF8.GetBytes(link.UserId);
            BinaryPrimitives.WriteInt32BigEndian(integer, id.Length);
            hash.AppendData(integer);
            hash.AppendData(id);
            BinaryPrimitives.WriteInt32BigEndian(integer, link.PlayerId);
            hash.AppendData(integer);
        }

        return hash.GetHashAndReset();
    }

    internal sealed record PlayerLink(string UserId, int PlayerId);
}
