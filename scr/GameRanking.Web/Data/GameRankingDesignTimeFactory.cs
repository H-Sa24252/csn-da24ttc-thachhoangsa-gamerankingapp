using GameRanking.Web.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace GameRanking.Web.Data;

public sealed class GameRankingDesignTimeFactory : IDesignTimeDbContextFactory<GameRankingDbContext>
{
    public GameRankingDbContext CreateDbContext(string[] args)
    {
        // Chỉ dựng mô hình EF. Không dựng host web, mở kết nối hay chạy seed.
        var builder = WebApplication.CreateBuilder(args);
        var target = SqlTarget.Read(builder.Configuration);
        var services = new ServiceCollection();
        services.Configure<IdentityOptions>(IdentityAccess.ConfigureIdentity);
        var provider = services.BuildServiceProvider();
        var options = new DbContextOptionsBuilder<GameRankingDbContext>()
            .UseApplicationServiceProvider(provider)
            .UseSqlServer(target.ConnectionString)
            .Options;
        return new GameRankingDbContext(options);
    }
}
