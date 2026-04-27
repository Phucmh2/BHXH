using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FHC.XMLCheckData.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddUserChucDanhText : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ChucDanh",
                table: "AspNetUsers",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ChucDanh",
                table: "AspNetUsers");
        }
    }
}
