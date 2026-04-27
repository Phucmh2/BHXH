using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FHC.XMLCheckData.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddUserChucDanh : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsDieuDuongTruong",
                table: "AspNetUsers",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsKeToanTruong",
                table: "AspNetUsers",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsThuTruongDonVi",
                table: "AspNetUsers",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsTruongKhoa",
                table: "AspNetUsers",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsDieuDuongTruong",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "IsKeToanTruong",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "IsThuTruongDonVi",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "IsTruongKhoa",
                table: "AspNetUsers");
        }
    }
}
