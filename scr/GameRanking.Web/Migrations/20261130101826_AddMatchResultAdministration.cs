using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GameRanking.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddMatchResultAdministration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "DaHuy",
                table: "TranDau",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<byte[]>(
                name: "PhienBanDong",
                table: "TranDau",
                type: "rowversion",
                rowVersion: true,
                nullable: false);

            migrationBuilder.AddColumn<bool>(
                name: "MocNenUocLe",
                table: "NguoiChoi",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "ThoiDiemNenUtc",
                table: "NguoiChoi",
                type: "datetime2",
                nullable: true);

            // Mốc hiện tại của hồ sơ đã đấu đã bị ghi đè. Dùng trận đầu làm mốc ước lệ.
            migrationBuilder.Sql("""
                IF EXISTS (
                    SELECT 1 FROM dbo.NguoiChoi AS p
                    WHERE NOT EXISTS (
                        SELECT 1 FROM dbo.TranDau AS m
                        WHERE m.MaNguoiThang = p.MaNguoiChoi OR m.MaNguoiThua = p.MaNguoiChoi
                    ) AND (p.ThoiDiemDatDiemUtc <> p.ThoiDiemDatKinhNghiemUtc
                        OR p.SoTranThang <> 0 OR p.SoTranThua <> 0
                        OR p.TongDiem <> 0 OR p.TongKinhNghiem <> 0)
                )
                    THROW 50013, N'Hồ sơ chưa đấu có thành tích hoặc mốc nền không nhất quán.', 1;

                EXEC(N'
                UPDATE p
                SET ThoiDiemNenUtc = COALESCE(firstMatch.PlayedAt, p.ThoiDiemDatDiemUtc),
                    MocNenUocLe = CASE WHEN firstMatch.PlayedAt IS NULL THEN 0 ELSE 1 END
                FROM dbo.NguoiChoi AS p
                OUTER APPLY (
                    SELECT MIN(m.ThoiDiemDauUtc) AS PlayedAt
                    FROM dbo.TranDau AS m
                    WHERE m.MaNguoiThang = p.MaNguoiChoi OR m.MaNguoiThua = p.MaNguoiChoi
                ) AS firstMatch;');
                """);

            migrationBuilder.AlterColumn<DateTime>(
                name: "ThoiDiemNenUtc",
                table: "NguoiChoi",
                type: "datetime2",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);

            migrationBuilder.CreateTable(
                name: "NhatKyKetQuaTranDau",
                columns: table => new
                {
                    MaNhatKy = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaTranDau = table.Column<int>(type: "int", nullable: false),
                    MaQuanTriVien = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ThoiDiemThaoTacUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LoaiThaoTac = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    LyDo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    MaNguoiThangTruoc = table.Column<int>(type: "int", nullable: false),
                    MaNguoiThuaTruoc = table.Column<int>(type: "int", nullable: false),
                    MaNguoiThangSau = table.Column<int>(type: "int", nullable: false),
                    MaNguoiThuaSau = table.Column<int>(type: "int", nullable: false),
                    DaHuyTruoc = table.Column<bool>(type: "bit", nullable: false),
                    DaHuySau = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NhatKyKetQuaTranDau", x => x.MaNhatKy);
                    table.ForeignKey(
                        name: "FK_NhatKyKetQuaTranDau_AspNetUsers_MaQuanTriVien",
                        column: x => x.MaQuanTriVien,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_NhatKyKetQuaTranDau_NguoiChoi_MaNguoiThangSau",
                        column: x => x.MaNguoiThangSau,
                        principalTable: "NguoiChoi",
                        principalColumn: "MaNguoiChoi");
                    table.ForeignKey(
                        name: "FK_NhatKyKetQuaTranDau_NguoiChoi_MaNguoiThangTruoc",
                        column: x => x.MaNguoiThangTruoc,
                        principalTable: "NguoiChoi",
                        principalColumn: "MaNguoiChoi");
                    table.ForeignKey(
                        name: "FK_NhatKyKetQuaTranDau_NguoiChoi_MaNguoiThuaSau",
                        column: x => x.MaNguoiThuaSau,
                        principalTable: "NguoiChoi",
                        principalColumn: "MaNguoiChoi");
                    table.ForeignKey(
                        name: "FK_NhatKyKetQuaTranDau_NguoiChoi_MaNguoiThuaTruoc",
                        column: x => x.MaNguoiThuaTruoc,
                        principalTable: "NguoiChoi",
                        principalColumn: "MaNguoiChoi");
                    table.ForeignKey(
                        name: "FK_NhatKyKetQuaTranDau_TranDau_MaTranDau",
                        column: x => x.MaTranDau,
                        principalTable: "TranDau",
                        principalColumn: "MaTranDau");
                });

            migrationBuilder.CreateIndex(
                name: "IX_NhatKyKetQuaTranDau_MaNguoiThangSau",
                table: "NhatKyKetQuaTranDau",
                column: "MaNguoiThangSau");

            migrationBuilder.CreateIndex(
                name: "IX_NhatKyKetQuaTranDau_MaNguoiThangTruoc",
                table: "NhatKyKetQuaTranDau",
                column: "MaNguoiThangTruoc");

            migrationBuilder.CreateIndex(
                name: "IX_NhatKyKetQuaTranDau_MaNguoiThuaSau",
                table: "NhatKyKetQuaTranDau",
                column: "MaNguoiThuaSau");

            migrationBuilder.CreateIndex(
                name: "IX_NhatKyKetQuaTranDau_MaNguoiThuaTruoc",
                table: "NhatKyKetQuaTranDau",
                column: "MaNguoiThuaTruoc");

            migrationBuilder.CreateIndex(
                name: "IX_NhatKyKetQuaTranDau_MaQuanTriVien",
                table: "NhatKyKetQuaTranDau",
                column: "MaQuanTriVien");

            migrationBuilder.CreateIndex(
                name: "IX_NhatKyKetQuaTranDau_MaTranDau_ThoiDiemThaoTacUtc_MaNhatKy",
                table: "NhatKyKetQuaTranDau",
                columns: new[] { "MaTranDau", "ThoiDiemThaoTacUtc", "MaNhatKy" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "NhatKyKetQuaTranDau");

            migrationBuilder.DropColumn(
                name: "DaHuy",
                table: "TranDau");

            migrationBuilder.DropColumn(
                name: "PhienBanDong",
                table: "TranDau");

            migrationBuilder.DropColumn(
                name: "MocNenUocLe",
                table: "NguoiChoi");

            migrationBuilder.DropColumn(
                name: "ThoiDiemNenUtc",
                table: "NguoiChoi");
        }
    }
}
