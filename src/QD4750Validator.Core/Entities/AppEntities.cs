using Microsoft.AspNetCore.Identity;

namespace FHC.XMLCheckData.Core.Entities;

public class ApplicationUser : IdentityUser
{
    public string FullName   { get; set; } = "";
    public bool   IsActive   { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAt { get; set; }

    /// <summary>Chức danh tự do (vd: "Bác sĩ chính", "Kế toán viên hạng II"…). Tùy chọn.</summary>
    public string ChucDanh { get; set; } = "";

    // ── Cờ chức danh — dùng để lọc người ký 02/BH ──
    public bool IsDieuDuongTruong  { get; set; }
    public bool IsKeToanTruong     { get; set; }
    public bool IsTruongKhoa       { get; set; }
    public bool IsThuTruongDonVi   { get; set; }
}

public class PhienKiemTra
{
    public Guid     Id            { get; set; } = Guid.NewGuid();
    public string   TenPhien      { get; set; } = "";
    public string   NguonDuLieu   { get; set; } = "";
    public string?  TenFile       { get; set; }
    public string?  TuNgay        { get; set; }
    public string?  DenNgay       { get; set; }
    public string?  MaBV          { get; set; }
    public string   TrangThai     { get; set; } = "DANG_CHAY";
    public DateTime NgayTao       { get; set; } = DateTime.UtcNow;
    public string   NguoiTao      { get; set; } = "";
    public int      ThoiGianChay  { get; set; }   // milliseconds

    public ICollection<KetQuaBang> KetQuaBangs { get; set; } = [];
}

public class KetQuaBang
{
    public Guid   Id            { get; set; } = Guid.NewGuid();
    public Guid   PhienId       { get; set; }
    public string TenBang       { get; set; } = "";
    public int    TongDong      { get; set; }
    public int    SoDongLoi     { get; set; }
    public int    SoDongCanhBao { get; set; }
    public int    SoLoiCauTruc  { get; set; }
    public int    SoLoiDuLieu   { get; set; }
    public int    SoLoiLienBang { get; set; }
    public string TrangThai     { get; set; } = "";

    public PhienKiemTra? Phien { get; set; }
    public ICollection<ChiTietLoi> ChiTietLois { get; set; } = [];
}

public class ChiTietLoi
{
    public Guid   Id             { get; set; } = Guid.NewGuid();
    public Guid   KetQuaBangId   { get; set; }
    public string LoaiKiemTra    { get; set; } = "";
    public string MucDo          { get; set; } = "";
    public int    SoDong         { get; set; }
    public string TenField       { get; set; } = "";
    public string GiaTriHienTai  { get; set; } = "";
    public string MoTaLoi        { get; set; } = "";
    public string QuyTac         { get; set; } = "";

    public KetQuaBang? KetQuaBang { get; set; }
}

public class CauHinhStoredProc
{
    public string   TenBang   { get; set; } = "";
    public string   TenSP     { get; set; } = "";
    public string?  MoTa      { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public string   UpdatedBy { get; set; } = "";
}

/// <summary>Quy tắc so sánh chéo giữa 2 field trong CÙNG 1 bảng XML (CrossField nội bảng).</summary>
public class QuyTacTrongBang
{
    public int       Id              { get; set; }
    public string    TenBang         { get; set; } = "";  // BANG2, BANG3 ...
    public string    TenField        { get; set; } = "";  // field nguồn
    public string    CompareOperator { get; set; } = "";  // >= / <= / > / < / == / !=
    public string    CompareField    { get; set; } = "";  // field so sánh cùng bảng
    public string    MoTa            { get; set; } = "";
    public string    MucDo           { get; set; } = "LOI";
    public bool      IsActive        { get; set; } = true;
    public DateTime  NgayTao         { get; set; } = DateTime.UtcNow;
    public string    NguoiTao        { get; set; } = "";
    public DateTime? NgaySua         { get; set; }
    public string?   NguoiSua        { get; set; }
}

/// <summary>Quy tắc so sánh ngày hoặc kiểm tra tồn tại giá trị GIỮA 2 bảng XML khác nhau.</summary>
public class QuyTacLienBang
{
    public int       Id              { get; set; }
    public string    BangCon         { get; set; } = "";  // bảng nguồn (child)
    public string    FieldCon        { get; set; } = "";
    public string    BangCha         { get; set; } = "";  // bảng tham chiếu (parent)
    public string    FieldCha        { get; set; } = "";
    /// <summary>DATE_COMPARE: so sánh ngày cùng MA_LK | VALUE_EXISTS: kiểm tra giá trị tồn tại trong bảng cha</summary>
    public string    LoaiKiemTra     { get; set; } = "DATE_COMPARE";
    /// <summary>DATE_COMPARE: >= / <=  |  VALUE_EXISTS: EXISTS / NOT_EXISTS</summary>
    public string    CompareOperator { get; set; } = ">=";
    public string    MoTa            { get; set; } = "";
    public string    MucDo           { get; set; } = "LOI";
    /// <summary>Nếu field này trong bảng con có giá trị tương ứng → bỏ qua rule</summary>
    public string?   BoQuaField      { get; set; }
    public string?   BoQuaGiaTri     { get; set; }
    public bool      IsActive        { get; set; } = true;
    public DateTime  NgayTao         { get; set; } = DateTime.UtcNow;
    public string    NguoiTao        { get; set; } = "";
    public DateTime? NgaySua         { get; set; }
    public string?   NguoiSua        { get; set; }
}

// ═══════════════════════════════════════════════════════════════════════
// DANH MỤC (MAU_01 – MAU_06)
// ═══════════════════════════════════════════════════════════════════════

/// <summary>MAU_01 — Bộ phận chuyên môn</summary>
public class DmBoPhanChuyenMon
{
    public int      Id          { get; set; }
    public int      STT         { get; set; }
    public string   MA_KHOA     { get; set; } = "";
    public string   TEN_KHOA    { get; set; } = "";
    public string?  BAN_KHAM    { get; set; }
    public string?  GIUONG_PD   { get; set; }
    public string?  GIUONG_TK   { get; set; }
    public string?  GIUONG_HSTC { get; set; }
    public string?  GIUONG_HSCC { get; set; }
    public string   TU_NGAY     { get; set; } = "";
    public string?  DEN_NGAY    { get; set; }
    public string   MA_CSKCB    { get; set; } = "";
    public DateTime NgayTao     { get; set; } = DateTime.UtcNow;
    public string   NguoiTao    { get; set; } = "";
    public DateTime? NgaySua    { get; set; }
    public string?  NguoiSua    { get; set; }
}

/// <summary>MAU_02 — Nhân lực KCB</summary>
public class DmNhanLucKCB
{
    public int      Id             { get; set; }
    public int      STT            { get; set; }
    public string   MA_KHOA        { get; set; } = "";
    public string   TEN_KHOA       { get; set; } = "";
    public string   HO_TEN         { get; set; } = "";
    public string?  GIOI_TINH      { get; set; }
    public string?  SO_DINH_DANH   { get; set; }
    public string?  CHUCDANH_NN    { get; set; }
    public string?  VI_TRI         { get; set; }
    public string?  MACCHN         { get; set; }
    public string?  NGAYCAP_CCHN   { get; set; }
    public string?  NOICAP_CCHN    { get; set; }
    public string?  PHAMVI_CM      { get; set; }
    public string?  PHAMVI_CMBS    { get; set; }
    public string?  DVKT_KHAC      { get; set; }
    public string?  VB_PHANCONG    { get; set; }
    public string?  THOIGIAN_DK    { get; set; }
    public string?  THOIGIAN_NGAY  { get; set; }
    public string?  THOIGIAN_TUAN  { get; set; }
    public string?  CSKCB_KHAC     { get; set; }
    public string?  CSKCB_CGKT     { get; set; }
    public string?  QD_CGKT        { get; set; }
    public string   TU_NGAY        { get; set; } = "";
    public string?  DEN_NGAY       { get; set; }
    public string   MA_CSKCB       { get; set; } = "";
    public DateTime NgayTao        { get; set; } = DateTime.UtcNow;
    public string   NguoiTao       { get; set; } = "";
    public DateTime? NgaySua       { get; set; }
    public string?  NguoiSua       { get; set; }
}

/// <summary>MAU_03 — Thuốc / Chế phẩm máu</summary>
public class DmThuocChePhamMau
{
    public int      Id              { get; set; }
    public int      STT             { get; set; }
    public string   MA_THUOC        { get; set; } = "";
    public string   TEN_HOAT_CHAT   { get; set; } = "";
    public string   TEN_THUOC       { get; set; } = "";
    public string?  DON_VI_TINH     { get; set; }
    public string?  HAM_LUONG       { get; set; }
    public string?  DUONG_DUNG      { get; set; }
    public string?  MA_DUONG_DUNG   { get; set; }
    public string?  DANG_BAO_CHE    { get; set; }
    public string?  SO_DANG_KY      { get; set; }
    public string?  SO_LUONG        { get; set; }
    public string?  DON_GIA         { get; set; }
    public string?  DON_GIA_BH      { get; set; }
    public string?  QUY_CACH        { get; set; }
    public string?  NHA_SX          { get; set; }
    public string?  NUOC_SX         { get; set; }
    public string?  NHA_THAU        { get; set; }
    public string?  TT_THAU         { get; set; }
    public string?  TU_NGAY_HD      { get; set; }
    public string?  DEN_NGAY_HD     { get; set; }
    public string   MA_CSKCB        { get; set; } = "";
    public string?  LOAI_THUOC      { get; set; }
    public string?  LOAI_THAU       { get; set; }
    public string?  HT_THAU         { get; set; }
    public string?  MA_DVKT         { get; set; }
    public string?  TCCL            { get; set; }
    public string?  BO_PHAN_VT      { get; set; }
    public string?  TEN_KHOA_HOC    { get; set; }
    public string?  NGUON_GOC       { get; set; }
    public string?  PP_CHEBIEN      { get; set; }
    public string?  MA_DL_NHAP      { get; set; }
    public string?  MA_DL_CB        { get; set; }
    public string?  TLHH_CB         { get; set; }
    public string?  TLHH_BQ         { get; set; }
    public string?  MA_CSKCB_THUOC  { get; set; }
    public string   TU_NGAY         { get; set; } = "";
    public string?  DEN_NGAY        { get; set; }
    public DateTime NgayTao         { get; set; } = DateTime.UtcNow;
    public string   NguoiTao        { get; set; } = "";
    public DateTime? NgaySua        { get; set; }
    public string?  NguoiSua        { get; set; }
}

/// <summary>MAU_04 — Trang thiết bị y tế (vật tư)</summary>
public class DmTrangThietBiYT
{
    public int      Id              { get; set; }
    public int      STT             { get; set; }
    public string   MA_VAT_TU       { get; set; } = "";
    public string?  NHOM_VAT_TU     { get; set; }
    public string   TEN_VAT_TU      { get; set; } = "";
    public string?  MA_HIEU         { get; set; }
    public string?  SO_LUU_HANH     { get; set; }
    public string?  TINHNANG_KT     { get; set; }
    public string?  QUY_CACH        { get; set; }
    public string?  HANG_SX         { get; set; }
    public string?  NUOC_SX         { get; set; }
    public string?  DON_VI_TINH     { get; set; }
    public string?  DON_GIA         { get; set; }
    public string?  DON_GIA_BH      { get; set; }
    public string?  TYLE_TT_BH      { get; set; }
    public string?  SO_LUONG        { get; set; }
    public string?  DINH_MUC        { get; set; }
    public string?  NHA_THAU        { get; set; }
    public string?  TT_THAU         { get; set; }
    public string?  TU_NGAY_HD      { get; set; }
    public string?  DEN_NGAY_HD     { get; set; }
    public string   MA_CSKCB        { get; set; } = "";
    public string?  LOAI_THAU       { get; set; }
    public string?  HT_THAU         { get; set; }
    public string?  MA_CSKCB_TBYT   { get; set; }
    public string   TU_NGAY         { get; set; } = "";
    public string?  DEN_NGAY        { get; set; }
    public DateTime NgayTao         { get; set; } = DateTime.UtcNow;
    public string   NguoiTao        { get; set; } = "";
    public DateTime? NgaySua        { get; set; }
    public string?  NguoiSua        { get; set; }
}

/// <summary>MAU_05 — Dịch vụ KCB</summary>
public class DmDichVuKCB
{
    public int      Id               { get; set; }
    public int      STT              { get; set; }
    public string   MA_DICH_VU       { get; set; } = "";
    public string   TEN_DICH_VU      { get; set; } = "";
    public string?  TEN_DVKT_GIA     { get; set; }
    public string?  DON_GIA          { get; set; }
    public string?  QUY_TRINH        { get; set; }
    public string?  SO_LUONG_CGKT    { get; set; }
    public string?  CSKCB_CGKT       { get; set; }
    public string?  CSKCB_CLS        { get; set; }
    public string?  QD_DVKT          { get; set; }
    public string?  QD_PD_GIA        { get; set; }
    public string?  GHI_CHU          { get; set; }
    public string   TU_NGAY          { get; set; } = "";
    public string?  DEN_NGAY         { get; set; }
    public string   MA_CSKCB         { get; set; } = "";
    public string?  GIA_THANH_TOAN   { get; set; }
    public DateTime NgayTao          { get; set; } = DateTime.UtcNow;
    public string   NguoiTao         { get; set; } = "";
    public DateTime? NgaySua         { get; set; }
    public string?  NguoiSua         { get; set; }

    public ICollection<DmDichVuKCBThuocPX> ThuocPXItems { get; set; } = [];
}

/// <summary>MAU_05 child — Thuốc phẫu thuật trong dịch vụ KCB</summary>
public class DmDichVuKCBThuocPX
{
    public int      Id                { get; set; }
    public int      DichVuId          { get; set; }
    public int      STT               { get; set; }
    public string   MA_THUOC          { get; set; } = "";
    public string?  TEN_THUOC         { get; set; }
    public string?  SO_DANG_KY        { get; set; }
    public string?  DON_VI_TINH       { get; set; }
    public string?  TT_THAU           { get; set; }
    public string?  DON_GIA_THUOC     { get; set; }
    public string?  DM_NSX_CDD        { get; set; }
    public string?  DM_THUCTE_CDD     { get; set; }
    public string?  LIEU_BQ_PX        { get; set; }
    public string?  TL_THUCTE_BQ_PX   { get; set; }
    public string?  THANH_TIEN_THUOC  { get; set; }

    public DmDichVuKCB? DichVu        { get; set; }
}

/// <summary>MAU_06 — Thiết bị y tế thực hiện dịch vụ</summary>
public class DmThietBiYTThucHienDV
{
    public int      Id           { get; set; }
    public int      STT          { get; set; }
    public string   TEN_TB       { get; set; } = "";
    public string?  KY_HIEU      { get; set; }
    public string?  CONGTY_SX    { get; set; }
    public string?  NUOC_SX      { get; set; }
    public string?  NAM_SX       { get; set; }
    public string?  NAM_SD       { get; set; }
    public string?  MA_MAY       { get; set; }
    public string?  SO_LUU_HANH  { get; set; }
    public string?  HD_TU        { get; set; }
    public string?  HD_DEN       { get; set; }
    public string   TU_NGAY      { get; set; } = "";
    public string?  DEN_NGAY     { get; set; }
    public string   MA_CSKCB     { get; set; } = "";
    public DateTime NgayTao      { get; set; } = DateTime.UtcNow;
    public string   NguoiTao     { get; set; } = "";
    public DateTime? NgaySua     { get; set; }
    public string?  NguoiSua     { get; set; }
}

/// <summary>Override cấu hình kiểm tra cho từng field của từng bảng — null = dùng mặc định từ *Rules.cs</summary>
public class CauHinhField
{
    public int      Id            { get; set; }
    public string   TenBang       { get; set; } = "";
    public string   TenField      { get; set; } = "";
    public bool?    IsRequired    { get; set; }
    public string?  DataType      { get; set; }   // String | Number
    public int?     MaxLength     { get; set; }
    public string?  DateFormat    { get; set; }   // yyyymmddHHMM | yyyymmdd | ...
    public string?  AllowedValues { get; set; }   // JSON: ["1","2","3"]
    public string?  RegexPattern  { get; set; }
    public string?  MucDo         { get; set; }   // LOI | CANH_BAO
    public DateTime UpdatedAt     { get; set; } = DateTime.UtcNow;
    public string   UpdatedBy     { get; set; } = "";
}

// ── Menu động ────────────────────────────────────────────────────────────────

/// <summary>Nhóm menu trên sidebar (tương đương menu-section header)</summary>
public class MenuGroup
{
    public int    Id        { get; set; }
    public string Name      { get; set; } = "";
    public int    SortOrder { get; set; }
    public bool   IsVisible { get; set; } = true;
    public List<MenuItem> Items { get; set; } = [];
}

/// <summary>Menu item trong sidebar — ánh xạ tới Controller/Action</summary>
public class MenuItem
{
    public int     Id                 { get; set; }
    public int     GroupId            { get; set; }
    public string  Name               { get; set; } = "";
    public string  Icon               { get; set; } = "fas fa-circle";
    public string  Controller         { get; set; } = "";
    public string  Action             { get; set; } = "Index";
    public int     SortOrder          { get; set; }
    public bool    IsVisible          { get; set; } = true;
    public bool    IsSubItem          { get; set; } = true;   // true → nav-sub styling
    public string? RequiredPermission { get; set; }            // app_permission claim
    public string? RequiredRole       { get; set; }            // "ADMIN" = admin only
    public MenuGroup? Group           { get; set; }
}

// ── Chữ Ký Số Doanh Nghiệp ───────────────────────────────────────────────────

/// <summary>
/// Lưu cấu hình CKS theo từng nhà cung cấp dưới dạng key-value.
/// Trường nhạy cảm (LaNhayCam=true) được mã hoá AES-256-CBC với prefix "ENC:".
/// </summary>
public class ChuKySoCauHinh
{
    public int     Id          { get; set; }
    /// <summary>
    /// null  → cấu hình CHỮ KÝ DOANH NGHIỆP (tổ chức, dùng chung).
    /// có giá trị → cấu hình CHỮ KÝ CÁ NHÂN (gắn với 1 user, dùng để ký các vị
    /// trí cá nhân như Người lập / Kế toán trưởng / Thủ trưởng đơn vị trên 02/BH).
    /// </summary>
    public string? OwnerUserId { get; set; }
    public string  NhaCungCap { get; set; } = "";   // "SDS"|"VNPT"|"Viettel"|"Token"|"FPT"|"FPTCloud"|"VIN"
    public string  TenKey      { get; set; } = "";   // tên tham số
    public string? GiaTri      { get; set; }          // giá trị (ENC:... nếu nhạy cảm)
    public bool    LaNhayCam   { get; set; }          // true → mã hoá khi lưu
    public DateTime UpdatedAt  { get; set; } = DateTime.UtcNow;
    public string  UpdatedBy   { get; set; } = "";
}

/// <summary>Override cấu hình field cho từng biểu mẫu Thông Tư 12 — null = dùng giá trị mặc định từ ThongTu12FieldDefs</summary>
public class ThongTu12CauHinhField
{
    public int      Id            { get; set; }
    public string   MauType       { get; set; } = "";   // mau01 | mau02 | ... | mau01bh
    public string   FieldName     { get; set; } = "";   // tên field XML / cột Excel
    public bool?    IsRequired    { get; set; }
    public string?  DataType      { get; set; }         // String | Number | Date | DateTime
    public int?     MaxLength     { get; set; }
    public string?  DateFormat    { get; set; }         // yyyymmdd | yyyymmddHHMM
    public string?  AllowedValues { get; set; }         // chuỗi phân cách dấu phẩy: "1,2,3"
    public string?  RegexPattern  { get; set; }
    public string?  GhiChu        { get; set; }         // ghi chú nghiệp vụ
    public DateTime UpdatedAt     { get; set; } = DateTime.UtcNow;
    public string   UpdatedBy     { get; set; } = "";
}

/// <summary>
/// Thông tin đơn vị sử dụng hệ thống (cơ sở KCB).
/// Bảng singleton — chỉ chứa 1 dòng (Id do EF tự sinh).
/// Dùng để hiển thị header trên các báo cáo (02/BH, ...).
/// </summary>
public class DonViThongTin
{
    public int      Id          { get; set; }    // IDENTITY — EF/SQL tự sinh
    public string   SoYTe       { get; set; } = "";   // VD: "Sở Y Tế Hà Nội"
    public string   TenBenhVien { get; set; } = "";   // VD: "Bệnh Viện Bạch Mai"
    public string   MaBenhVien  { get; set; } = "";   // VD: "01001"
    public string   DiaChi      { get; set; } = "";
    public DateTime UpdatedAt   { get; set; } = DateTime.UtcNow;
    public string   UpdatedBy   { get; set; } = "";
}

/// <summary>
/// Phiên kết xuất XML (Thông Tư 12) — lưu file XML và file đã ký trên server
/// để người dùng tải lại hoặc gửi giám định sau này.
/// </summary>
public class TT12PhienKetXuat
{
    public int      Id              { get; set; }
    public string   MauType         { get; set; } = "";  // mau01 | mau02 | … | mau01bh
    public string   TenFileGoc      { get; set; } = "";  // tên file Excel gốc (nếu có)
    public string   XmlFileName     { get; set; } = "";  // filename XML (không ký)
    public long     XmlSize         { get; set; }
    public string?  SignedFileName  { get; set; }        // filename đã ký (nếu có)
    public long?    SignedSize      { get; set; }
    public bool     KySoThanhCong   { get; set; }
    public string?  ThongBaoKySo    { get; set; }        // thông điệp chi tiết khi ký số lỗi
    public int      SoDongImport    { get; set; }        // số dòng đọc được từ Excel
    public string   TrangThaiGd     { get; set; } = "CHUA_GUI"; // CHUA_GUI | DANG_GUI | THANH_CONG | LOI
    public string?  MaGiaoDichGd    { get; set; }        // mã giao dịch cổng BHXH trả về
    public DateTime? GdGuiAt        { get; set; }        // thời điểm gửi (UTC)
    public string?  GdThongDiep     { get; set; }        // thông điệp cổng trả về
    public string?  GdResponseJson  { get; set; }        // raw JSON response để audit / retry

    // Tham số lọc dữ liệu nguồn (để hiển thị lịch sử + tái tạo báo cáo khi cần)
    public int?     Quy             { get; set; }        // Quý (1–4) — dùng cho 02BH
    public int?     Nam             { get; set; }        // Năm — dùng cho 02BH
    public DateTime? TuNgay         { get; set; }        // Từ ngày — dùng cho 01BH
    public DateTime? DenNgay        { get; set; }        // Đến ngày — dùng cho 01BH
    public int      SoChuKy         { get; set; }        // Số chữ ký đã áp dụng (0–3 với 02BH)

    /// <summary>True nếu user đã hủy 1 trong các vị trí ký → phiên coi như bị hủy.</summary>
    public bool     IsCancelled     { get; set; }

    /// <summary>
    /// Snapshot dữ liệu báo cáo + thông tin từng chữ ký để có thể mở lại phiên,
    /// xem lại dữ liệu, ký tiếp các vị trí còn thiếu.
    /// JSON: { quy, nam, rows: [...], signatures: { ROLE: { signerName, serial, signedAt } } }
    /// </summary>
    public string?  MetaJson        { get; set; }

    public DateTime NgayTao         { get; set; } = DateTime.UtcNow;
    public string   NguoiTao        { get; set; } = "";
}

/// <summary>
/// Cấu hình tên Stored Procedure để load dữ liệu cho biểu mẫu 01/BH và 02/BH.
/// SP được gọi với 2 tham số: @TuNgay, @DenNgay (SqlDbType.Date).
/// Mỗi bản ghi là 1 biểu mẫu (key = "01BH" hoặc "02BH").
/// </summary>
public class BieuMauSpConfig
{
    public string   MauType   { get; set; } = "";   // "01BH" | "02BH"
    public string   TenSP     { get; set; } = "";   // tên Stored Procedure
    public string?  MoTa      { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public string   UpdatedBy { get; set; } = "";
}
