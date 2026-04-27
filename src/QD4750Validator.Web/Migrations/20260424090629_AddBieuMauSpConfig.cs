using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FHC.XMLCheckData.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddBieuMauSpConfig : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Chỉ tạo bảng mới — các bảng ChuKySoCauHinhs / MenuGroups / MenuItems /
            // ThongTu12CauHinhFields đã tồn tại trong DB (snapshot bị lệch ở migration cũ).
            migrationBuilder.CreateTable(
                name: "BieuMauSpConfigs",
                columns: table => new
                {
                    MauType   = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    TenSP     = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    MoTa      = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2",   nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BieuMauSpConfigs", x => x.MauType);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "BieuMauSpConfigs");
        }
    }
}
