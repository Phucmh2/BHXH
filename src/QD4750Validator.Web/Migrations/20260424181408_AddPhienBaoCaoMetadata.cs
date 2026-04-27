using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FHC.XMLCheckData.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddPhienBaoCaoMetadata : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DenNgay",
                table: "TT12PhienKetXuats",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Nam",
                table: "TT12PhienKetXuats",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Quy",
                table: "TT12PhienKetXuats",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SoChuKy",
                table: "TT12PhienKetXuats",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "TuNgay",
                table: "TT12PhienKetXuats",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DenNgay",
                table: "TT12PhienKetXuats");

            migrationBuilder.DropColumn(
                name: "Nam",
                table: "TT12PhienKetXuats");

            migrationBuilder.DropColumn(
                name: "Quy",
                table: "TT12PhienKetXuats");

            migrationBuilder.DropColumn(
                name: "SoChuKy",
                table: "TT12PhienKetXuats");

            migrationBuilder.DropColumn(
                name: "TuNgay",
                table: "TT12PhienKetXuats");
        }
    }
}
