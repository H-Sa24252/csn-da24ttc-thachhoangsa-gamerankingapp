using System.Data;
using GameRanking.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace GameRanking.Web.Data;

public static class DemoPlayers
{
    public static async Task SeedAsync(GameRankingDbContext db)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        // Khóa cập nhật ngăn hai tiến trình cùng thấy bảng rỗng và cùng thêm dữ liệu mẫu.
        if (!await db.Players.FromSqlRaw("SELECT * FROM dbo.NguoiChoi WITH (UPDLOCK, HOLDLOCK)").AnyAsync())
        {
            var utcNow = DateTime.UtcNow;
            for (var number = 1; number <= 10; number++)
            {
                db.Players.Add(Player.Create($"Người chơi mẫu {number:D2}", utcNow));
            }
            await db.SaveChangesAsync();
        }
        await transaction.CommitAsync();
    }
}
