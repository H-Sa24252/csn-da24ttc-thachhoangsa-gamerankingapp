using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GameRanking.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddAdministrativeAccountLock : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsAdministrativelyLocked",
                table: "AspNetUsers",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsAdministrativelyLocked",
                table: "AspNetUsers");
        }
    }
}
