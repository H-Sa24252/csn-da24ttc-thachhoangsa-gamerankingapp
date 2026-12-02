using GameRanking.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace GameRanking.Web.Data;

/// <summary>Ánh xạ thực thể EF Core sang SQL Server, gồm bảng nghiệp vụ và bảng Identity.</summary>
public sealed class GameRankingDbContext(DbContextOptions<GameRankingDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Player> Players => Set<Player>();
    public DbSet<Match> Matches => Set<Match>();
    public DbSet<MatchResultAudit> MatchResultAudits => Set<MatchResultAudit>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configuration)
    {
        configuration.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<ApplicationUser>().Property(user => user.IsAdministrativelyLocked).HasDefaultValue(false);
        builder.Entity<ApplicationUser>().HasIndex(user => user.NormalizedEmail)
            .HasDatabaseName("EmailIndex").IsUnique();

        builder.Entity<Player>(player =>
        {
            // Ánh xạ tên SQL nghiệp vụ, giữ tên thuộc tính C# và tên khóa kỹ thuật v0.1.
            player.ToTable("NguoiChoi", table =>
            {
                table.HasCheckConstraint("CK_Players_Stats", "[TongDiem] >= 0 AND [TongKinhNghiem] >= 0 AND [SoTranThang] >= 0 AND [SoTranThua] >= 0");
                table.HasCheckConstraint("CK_Players_DisplayName", "LEN(TRIM([TenHienThi])) > 0");
            });
            player.HasKey(item => item.PlayerId).HasName("PK_Players");
            player.Property(item => item.PlayerId).HasColumnName("MaNguoiChoi");
            player.Property(item => item.UserId).HasColumnName("MaTaiKhoan");
            player.Property(item => item.DisplayName).HasColumnName("TenHienThi").HasMaxLength(80);
            player.Property(item => item.TotalScore).HasColumnName("TongDiem").HasDefaultValue(0);
            player.Property(item => item.TotalExp).HasColumnName("TongKinhNghiem").HasDefaultValue(0);
            player.Property(item => item.Wins).HasColumnName("SoTranThang").HasDefaultValue(0);
            player.Property(item => item.Losses).HasColumnName("SoTranThua").HasDefaultValue(0);
            player.Property(item => item.ScoreReachedAtUtc).HasColumnName("ThoiDiemDatDiemUtc");
            player.Property(item => item.ExpReachedAtUtc).HasColumnName("ThoiDiemDatKinhNghiemUtc");
            player.Property(item => item.BaselineAtUtc).HasColumnName("ThoiDiemNenUtc");
            player.Property(item => item.IsApproximateBaseline).HasColumnName("MocNenUocLe").HasDefaultValue(false);
            player.Property(item => item.RowVersion).HasColumnName("PhienBanDong").IsRowVersion();
            player.HasIndex(item => item.UserId).HasDatabaseName("IX_Players_UserId")
                .IsUnique().HasFilter("[MaTaiKhoan] IS NOT NULL");
            player.HasOne<ApplicationUser>().WithOne().HasForeignKey<Player>(item => item.UserId)
                .HasConstraintName("FK_Players_AspNetUsers_UserId")
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Match>(match =>
        {
            match.ToTable("TranDau", table =>
                table.HasCheckConstraint("CK_Matches_DistinctPlayers", "[MaNguoiThang] <> [MaNguoiThua]"));
            match.HasKey(item => item.MatchId).HasName("PK_Matches");
            match.Property(item => item.MatchId).HasColumnName("MaTranDau");
            match.Property(item => item.WinnerPlayerId).HasColumnName("MaNguoiThang");
            match.Property(item => item.LoserPlayerId).HasColumnName("MaNguoiThua");
            match.Property(item => item.PlayedAtUtc).HasColumnName("ThoiDiemDauUtc");
            match.Property(item => item.IsCancelled).HasColumnName("DaHuy").HasDefaultValue(false);
            match.Property(item => item.RowVersion).HasColumnName("PhienBanDong").IsRowVersion();
            match.Property(item => item.RequestId).HasColumnName("MaYeuCau");
            match.HasOne<Player>().WithMany().HasForeignKey(item => item.WinnerPlayerId)
                .HasConstraintName("FK_Matches_Players_WinnerPlayerId")
                .OnDelete(DeleteBehavior.Restrict);
            match.HasOne<Player>().WithMany().HasForeignKey(item => item.LoserPlayerId)
                .HasConstraintName("FK_Matches_Players_LoserPlayerId")
                .OnDelete(DeleteBehavior.Restrict);
            match.HasIndex(item => new { item.WinnerPlayerId, item.PlayedAtUtc })
                .HasDatabaseName("IX_Matches_WinnerPlayerId_PlayedAtUtc");
            match.HasIndex(item => new { item.LoserPlayerId, item.PlayedAtUtc })
                .HasDatabaseName("IX_Matches_LoserPlayerId_PlayedAtUtc");
            match.HasIndex(item => item.RequestId).HasDatabaseName("IX_Matches_RequestId")
                .IsUnique().HasFilter("[MaYeuCau] IS NOT NULL");
        });

        builder.Entity<MatchResultAudit>(audit =>
        {
            audit.ToTable("NhatKyKetQuaTranDau");
            audit.HasKey(item => item.AuditId);
            audit.Property(item => item.AuditId).HasColumnName("MaNhatKy");
            audit.Property(item => item.MatchId).HasColumnName("MaTranDau");
            audit.Property(item => item.AdminUserId).HasColumnName("MaQuanTriVien");
            audit.Property(item => item.ChangedAtUtc).HasColumnName("ThoiDiemThaoTacUtc");
            audit.Property(item => item.Action).HasColumnName("LoaiThaoTac").HasMaxLength(10);
            audit.Property(item => item.Reason).HasColumnName("LyDo").HasMaxLength(500);
            audit.Property(item => item.PreviousWinnerId).HasColumnName("MaNguoiThangTruoc");
            audit.Property(item => item.PreviousLoserId).HasColumnName("MaNguoiThuaTruoc");
            audit.Property(item => item.WinnerId).HasColumnName("MaNguoiThangSau");
            audit.Property(item => item.LoserId).HasColumnName("MaNguoiThuaSau");
            audit.Property(item => item.WasCancelled).HasColumnName("DaHuyTruoc");
            audit.Property(item => item.IsCancelled).HasColumnName("DaHuySau");
            audit.HasIndex(item => new { item.MatchId, item.ChangedAtUtc, item.AuditId });
            audit.HasOne<Match>().WithMany().HasForeignKey(item => item.MatchId).OnDelete(DeleteBehavior.NoAction);
            audit.HasOne(item => item.AdminUser).WithMany().HasForeignKey(item => item.AdminUserId).OnDelete(DeleteBehavior.NoAction);
            audit.HasOne<Player>().WithMany().HasForeignKey(item => item.PreviousWinnerId).OnDelete(DeleteBehavior.NoAction);
            audit.HasOne<Player>().WithMany().HasForeignKey(item => item.PreviousLoserId).OnDelete(DeleteBehavior.NoAction);
            audit.HasOne<Player>().WithMany().HasForeignKey(item => item.WinnerId).OnDelete(DeleteBehavior.NoAction);
            audit.HasOne<Player>().WithMany().HasForeignKey(item => item.LoserId).OnDelete(DeleteBehavior.NoAction);
        });
    }

    private sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
        value => value,
        value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
