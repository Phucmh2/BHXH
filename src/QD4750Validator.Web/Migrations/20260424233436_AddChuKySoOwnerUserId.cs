using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FHC.XMLCheckData.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddChuKySoOwnerUserId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ChuKySoCauHinhs_NhaCungCap_TenKey",
                table: "ChuKySoCauHinhs");

            migrationBuilder.AddColumn<string>(
                name: "OwnerUserId",
                table: "ChuKySoCauHinhs",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ChuKySoCauHinhs_OwnerUserId_NhaCungCap_TenKey",
                table: "ChuKySoCauHinhs",
                columns: new[] { "OwnerUserId", "NhaCungCap", "TenKey" },
                unique: true,
                filter: "[OwnerUserId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ChuKySoCauHinhs_OwnerUserId_NhaCungCap_TenKey",
                table: "ChuKySoCauHinhs");

            migrationBuilder.DropColumn(
                name: "OwnerUserId",
                table: "ChuKySoCauHinhs");

            migrationBuilder.CreateIndex(
                name: "IX_ChuKySoCauHinhs_NhaCungCap_TenKey",
                table: "ChuKySoCauHinhs",
                columns: new[] { "NhaCungCap", "TenKey" },
                unique: true);
        }
    }
}
