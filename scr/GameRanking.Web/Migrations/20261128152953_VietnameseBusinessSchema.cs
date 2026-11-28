using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GameRanking.Web.Migrations
{
    /// <inheritdoc />
    public partial class VietnameseBusinessSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Players_UserId",
                table: "Players");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Players_DisplayName",
                table: "Players");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Players_Stats",
                table: "Players");

            migrationBuilder.DropIndex(
                name: "IX_Matches_RequestId",
                table: "Matches");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Matches_DistinctPlayers",
                table: "Matches");

            migrationBuilder.RenameTable(
                name: "Players",
                newName: "NguoiChoi");

            migrationBuilder.RenameTable(
                name: "Matches",
                newName: "TranDau");

            migrationBuilder.RenameColumn(
                name: "Wins",
                table: "NguoiChoi",
                newName: "SoTranThang");

            migrationBuilder.RenameColumn(
                name: "UserId",
                table: "NguoiChoi",
                newName: "MaTaiKhoan");

            migrationBuilder.RenameColumn(
                name: "TotalScore",
                table: "NguoiChoi",
                newName: "TongDiem");

            migrationBuilder.RenameColumn(
                name: "TotalExp",
                table: "NguoiChoi",
                newName: "TongKinhNghiem");

            migrationBuilder.RenameColumn(
                name: "ScoreReachedAtUtc",
                table: "NguoiChoi",
                newName: "ThoiDiemDatDiemUtc");

            migrationBuilder.RenameColumn(
                name: "RowVersion",
                table: "NguoiChoi",
                newName: "PhienBanDong");

            migrationBuilder.RenameColumn(
                name: "Losses",
                table: "NguoiChoi",
                newName: "SoTranThua");

            migrationBuilder.RenameColumn(
                name: "ExpReachedAtUtc",
                table: "NguoiChoi",
                newName: "ThoiDiemDatKinhNghiemUtc");

            migrationBuilder.RenameColumn(
                name: "DisplayName",
                table: "NguoiChoi",
                newName: "TenHienThi");

            migrationBuilder.RenameColumn(
                name: "PlayerId",
                table: "NguoiChoi",
                newName: "MaNguoiChoi");

            migrationBuilder.RenameColumn(
                name: "WinnerPlayerId",
                table: "TranDau",
                newName: "MaNguoiThang");

            migrationBuilder.RenameColumn(
                name: "RequestId",
                table: "TranDau",
                newName: "MaYeuCau");

            migrationBuilder.RenameColumn(
                name: "PlayedAtUtc",
                table: "TranDau",
                newName: "ThoiDiemDauUtc");

            migrationBuilder.RenameColumn(
                name: "LoserPlayerId",
                table: "TranDau",
                newName: "MaNguoiThua");

            migrationBuilder.RenameColumn(
                name: "MatchId",
                table: "TranDau",
                newName: "MaTranDau");

            migrationBuilder.CreateIndex(
                name: "IX_Players_UserId",
                table: "NguoiChoi",
                column: "MaTaiKhoan",
                unique: true,
                filter: "[MaTaiKhoan] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Players_DisplayName",
                table: "NguoiChoi",
                sql: "LEN(TRIM([TenHienThi])) > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Players_Stats",
                table: "NguoiChoi",
                sql: "[TongDiem] >= 0 AND [TongKinhNghiem] >= 0 AND [SoTranThang] >= 0 AND [SoTranThua] >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_Matches_RequestId",
                table: "TranDau",
                column: "MaYeuCau",
                unique: true,
                filter: "[MaYeuCau] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Matches_DistinctPlayers",
                table: "TranDau",
                sql: "[MaNguoiThang] <> [MaNguoiThua]");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Matches_RequestId",
                table: "TranDau");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Matches_DistinctPlayers",
                table: "TranDau");

            migrationBuilder.DropIndex(
                name: "IX_Players_UserId",
                table: "NguoiChoi");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Players_DisplayName",
                table: "NguoiChoi");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Players_Stats",
                table: "NguoiChoi");

            migrationBuilder.RenameTable(
                name: "TranDau",
                newName: "Matches");

            migrationBuilder.RenameTable(
                name: "NguoiChoi",
                newName: "Players");

            migrationBuilder.RenameColumn(
                name: "ThoiDiemDauUtc",
                table: "Matches",
                newName: "PlayedAtUtc");

            migrationBuilder.RenameColumn(
                name: "MaYeuCau",
                table: "Matches",
                newName: "RequestId");

            migrationBuilder.RenameColumn(
                name: "MaNguoiThua",
                table: "Matches",
                newName: "LoserPlayerId");

            migrationBuilder.RenameColumn(
                name: "MaNguoiThang",
                table: "Matches",
                newName: "WinnerPlayerId");

            migrationBuilder.RenameColumn(
                name: "MaTranDau",
                table: "Matches",
                newName: "MatchId");

            migrationBuilder.RenameColumn(
                name: "TongKinhNghiem",
                table: "Players",
                newName: "TotalExp");

            migrationBuilder.RenameColumn(
                name: "TongDiem",
                table: "Players",
                newName: "TotalScore");

            migrationBuilder.RenameColumn(
                name: "ThoiDiemDatKinhNghiemUtc",
                table: "Players",
                newName: "ExpReachedAtUtc");

            migrationBuilder.RenameColumn(
                name: "ThoiDiemDatDiemUtc",
                table: "Players",
                newName: "ScoreReachedAtUtc");

            migrationBuilder.RenameColumn(
                name: "TenHienThi",
                table: "Players",
                newName: "DisplayName");

            migrationBuilder.RenameColumn(
                name: "SoTranThua",
                table: "Players",
                newName: "Losses");

            migrationBuilder.RenameColumn(
                name: "SoTranThang",
                table: "Players",
                newName: "Wins");

            migrationBuilder.RenameColumn(
                name: "PhienBanDong",
                table: "Players",
                newName: "RowVersion");

            migrationBuilder.RenameColumn(
                name: "MaTaiKhoan",
                table: "Players",
                newName: "UserId");

            migrationBuilder.RenameColumn(
                name: "MaNguoiChoi",
                table: "Players",
                newName: "PlayerId");

            migrationBuilder.CreateIndex(
                name: "IX_Matches_RequestId",
                table: "Matches",
                column: "RequestId",
                unique: true,
                filter: "[RequestId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Matches_DistinctPlayers",
                table: "Matches",
                sql: "[WinnerPlayerId] <> [LoserPlayerId]");

            migrationBuilder.CreateIndex(
                name: "IX_Players_UserId",
                table: "Players",
                column: "UserId",
                unique: true,
                filter: "[UserId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Players_DisplayName",
                table: "Players",
                sql: "LEN(TRIM([DisplayName])) > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Players_Stats",
                table: "Players",
                sql: "[TotalScore] >= 0 AND [TotalExp] >= 0 AND [Wins] >= 0 AND [Losses] >= 0");
        }
    }
}
