using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FHC.XMLCheckData.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddDanhMucTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DmBoPhanChuyenMons",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    STT = table.Column<int>(type: "int", nullable: false),
                    MA_KHOA = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    TEN_KHOA = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    BAN_KHAM = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    GIUONG_PD = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    GIUONG_TK = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    GIUONG_HSTC = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    GIUONG_HSCC = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TU_NGAY = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DEN_NGAY = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    MA_CSKCB = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NguoiTao = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    NgaySua = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NguoiSua = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DmBoPhanChuyenMons", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DmDichVuKCBs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    STT = table.Column<int>(type: "int", nullable: false),
                    MA_DICH_VU = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    TEN_DICH_VU = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TEN_DVKT_GIA = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DON_GIA = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    QUY_TRINH = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SO_LUONG_CGKT = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CSKCB_CGKT = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CSKCB_CLS = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    QD_DVKT = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    QD_PD_GIA = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    GHI_CHU = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TU_NGAY = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DEN_NGAY = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    MA_CSKCB = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    GIA_THANH_TOAN = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NguoiTao = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    NgaySua = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NguoiSua = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DmDichVuKCBs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DmNhanLucKCBs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    STT = table.Column<int>(type: "int", nullable: false),
                    MA_KHOA = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    TEN_KHOA = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    HO_TEN = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    GIOI_TINH = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SO_DINH_DANH = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CHUCDANH_NN = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    VI_TRI = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    MACCHN = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NGAYCAP_CCHN = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NOICAP_CCHN = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PHAMVI_CM = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PHAMVI_CMBS = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DVKT_KHAC = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    VB_PHANCONG = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    THOIGIAN_DK = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    THOIGIAN_NGAY = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    THOIGIAN_TUAN = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CSKCB_KHAC = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CSKCB_CGKT = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    QD_CGKT = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TU_NGAY = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DEN_NGAY = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    MA_CSKCB = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NguoiTao = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    NgaySua = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NguoiSua = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DmNhanLucKCBs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DmThietBiYTThucHienDVs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    STT = table.Column<int>(type: "int", nullable: false),
                    TEN_TB = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    KY_HIEU = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CONGTY_SX = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NUOC_SX = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NAM_SX = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NAM_SD = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    MA_MAY = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    SO_LUU_HANH = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    HD_TU = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    HD_DEN = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TU_NGAY = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DEN_NGAY = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    MA_CSKCB = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NguoiTao = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    NgaySua = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NguoiSua = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DmThietBiYTThucHienDVs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DmThuocChePhamMaus",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    STT = table.Column<int>(type: "int", nullable: false),
                    MA_THUOC = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    TEN_HOAT_CHAT = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TEN_THUOC = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DON_VI_TINH = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    HAM_LUONG = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DUONG_DUNG = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    MA_DUONG_DUNG = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DANG_BAO_CHE = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SO_DANG_KY = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SO_LUONG = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DON_GIA = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DON_GIA_BH = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    QUY_CACH = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NHA_SX = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NUOC_SX = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NHA_THAU = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TT_THAU = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TU_NGAY_HD = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DEN_NGAY_HD = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    MA_CSKCB = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    LOAI_THUOC = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LOAI_THAU = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    HT_THAU = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    MA_DVKT = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TCCL = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    BO_PHAN_VT = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TEN_KHOA_HOC = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NGUON_GOC = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PP_CHEBIEN = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    MA_DL_NHAP = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    MA_DL_CB = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TLHH_CB = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TLHH_BQ = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    MA_CSKCB_THUOC = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TU_NGAY = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DEN_NGAY = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NguoiTao = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    NgaySua = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NguoiSua = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DmThuocChePhamMaus", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DmTrangThietBiYTs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    STT = table.Column<int>(type: "int", nullable: false),
                    MA_VAT_TU = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    NHOM_VAT_TU = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TEN_VAT_TU = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    MA_HIEU = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SO_LUU_HANH = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TINHNANG_KT = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    QUY_CACH = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    HANG_SX = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NUOC_SX = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DON_VI_TINH = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DON_GIA = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DON_GIA_BH = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TYLE_TT_BH = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SO_LUONG = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DINH_MUC = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NHA_THAU = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TT_THAU = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TU_NGAY_HD = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DEN_NGAY_HD = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    MA_CSKCB = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    LOAI_THAU = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    HT_THAU = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    MA_CSKCB_TBYT = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TU_NGAY = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DEN_NGAY = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NguoiTao = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    NgaySua = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NguoiSua = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DmTrangThietBiYTs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DmDichVuKCBThuocPXs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DichVuId = table.Column<int>(type: "int", nullable: false),
                    STT = table.Column<int>(type: "int", nullable: false),
                    MA_THUOC = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TEN_THUOC = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SO_DANG_KY = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DON_VI_TINH = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TT_THAU = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DON_GIA_THUOC = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DM_NSX_CDD = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DM_THUCTE_CDD = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LIEU_BQ_PX = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TL_THUCTE_BQ_PX = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    THANH_TIEN_THUOC = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DmDichVuKCBThuocPXs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DmDichVuKCBThuocPXs_DmDichVuKCBs_DichVuId",
                        column: x => x.DichVuId,
                        principalTable: "DmDichVuKCBs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DmBoPhanChuyenMons_MA_CSKCB_MA_KHOA",
                table: "DmBoPhanChuyenMons",
                columns: new[] { "MA_CSKCB", "MA_KHOA" });

            migrationBuilder.CreateIndex(
                name: "IX_DmDichVuKCBs_MA_CSKCB_MA_DICH_VU",
                table: "DmDichVuKCBs",
                columns: new[] { "MA_CSKCB", "MA_DICH_VU" });

            migrationBuilder.CreateIndex(
                name: "IX_DmDichVuKCBThuocPXs_DichVuId",
                table: "DmDichVuKCBThuocPXs",
                column: "DichVuId");

            migrationBuilder.CreateIndex(
                name: "IX_DmNhanLucKCBs_MA_CSKCB_MA_KHOA",
                table: "DmNhanLucKCBs",
                columns: new[] { "MA_CSKCB", "MA_KHOA" });

            migrationBuilder.CreateIndex(
                name: "IX_DmThietBiYTThucHienDVs_MA_CSKCB_MA_MAY",
                table: "DmThietBiYTThucHienDVs",
                columns: new[] { "MA_CSKCB", "MA_MAY" });

            migrationBuilder.CreateIndex(
                name: "IX_DmThuocChePhamMaus_MA_CSKCB_MA_THUOC",
                table: "DmThuocChePhamMaus",
                columns: new[] { "MA_CSKCB", "MA_THUOC" });

            migrationBuilder.CreateIndex(
                name: "IX_DmTrangThietBiYTs_MA_CSKCB_MA_VAT_TU",
                table: "DmTrangThietBiYTs",
                columns: new[] { "MA_CSKCB", "MA_VAT_TU" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DmBoPhanChuyenMons");

            migrationBuilder.DropTable(
                name: "DmDichVuKCBThuocPXs");

            migrationBuilder.DropTable(
                name: "DmNhanLucKCBs");

            migrationBuilder.DropTable(
                name: "DmThietBiYTThucHienDVs");

            migrationBuilder.DropTable(
                name: "DmThuocChePhamMaus");

            migrationBuilder.DropTable(
                name: "DmTrangThietBiYTs");

            migrationBuilder.DropTable(
                name: "DmDichVuKCBs");
        }
    }
}
