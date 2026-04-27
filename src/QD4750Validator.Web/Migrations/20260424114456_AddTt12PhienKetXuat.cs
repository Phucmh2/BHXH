using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FHC.XMLCheckData.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddTt12PhienKetXuat : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TT12PhienKetXuats",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MauType = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    TenFileGoc = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    XmlFileName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    XmlSize = table.Column<long>(type: "bigint", nullable: false),
                    SignedFileName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SignedSize = table.Column<long>(type: "bigint", nullable: true),
                    KySoThanhCong = table.Column<bool>(type: "bit", nullable: false),
                    ThongBaoKySo = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SoDongImport = table.Column<int>(type: "int", nullable: false),
                    TrangThaiGd = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    MaGiaoDichGd = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NguoiTao = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TT12PhienKetXuats", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TT12PhienKetXuats_MauType_NgayTao",
                table: "TT12PhienKetXuats",
                columns: new[] { "MauType", "NgayTao" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TT12PhienKetXuats");
        }
    }
}
