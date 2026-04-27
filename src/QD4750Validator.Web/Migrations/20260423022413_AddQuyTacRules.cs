using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FHC.XMLCheckData.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddQuyTacRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "QuyTacLienBangs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BangCon = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    FieldCon = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    BangCha = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    FieldCha = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    LoaiKiemTra = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CompareOperator = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    MoTa = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    MucDo = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    BoQuaField = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    BoQuaGiaTri = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NguoiTao = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    NgaySua = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NguoiSua = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuyTacLienBangs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "QuyTacTrongBangs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenBang = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    TenField = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    CompareOperator = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CompareField = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    MoTa = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    MucDo = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NguoiTao = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    NgaySua = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NguoiSua = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuyTacTrongBangs", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_QuyTacLienBangs_BangCon_FieldCon_BangCha_FieldCha",
                table: "QuyTacLienBangs",
                columns: new[] { "BangCon", "FieldCon", "BangCha", "FieldCha" });

            migrationBuilder.CreateIndex(
                name: "IX_QuyTacTrongBangs_TenBang_TenField_CompareField",
                table: "QuyTacTrongBangs",
                columns: new[] { "TenBang", "TenField", "CompareField" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "QuyTacLienBangs");

            migrationBuilder.DropTable(
                name: "QuyTacTrongBangs");
        }
    }
}
