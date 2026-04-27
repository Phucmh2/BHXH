namespace FHC.XMLCheckData.Core.Constants;

/// <summary>
/// Mã quyền chi tiết theo từng menu item trong hệ thống.
/// Lưu trong AspNetUserClaims với ClaimType = <see cref="ClaimType"/>.
/// ADMIN luôn bypass — không cần gán claim.
/// </summary>
public static class AppPermissions
{
    /// <summary>Claim type dùng để nhận dạng permission claim</summary>
    public const string ClaimType = "app_permission";

    // ── Tổng Quan ───────────────────────────────────────────────────────
    public const string Dashboard = "dashboard";

    // ── Kiểm Tra ────────────────────────────────────────────────────────
    public const string KiemTra   = "kiem_tra";    // menu chính "Chạy Kiểm Tra"
    public const string XmlFile   = "xml_file";
    public const string XmlFolder = "xml_folder";
    public const string Excel     = "excel";
    public const string HIS       = "his";

    // ── Kết Quả ────────────────────────────────────────────────────────
    public const string LichSu    = "lich_su";

    // ── Danh Mục (giá trị khớp với RequiredPermission trong MenuItems) ──
    public const string DanhMuc01 = "danhmuc_01";
    public const string DanhMuc02 = "danhmuc_02";
    public const string DanhMuc03 = "danhmuc_03";
    public const string DanhMuc04 = "danhmuc_04";
    public const string DanhMuc05 = "danhmuc_05";
    public const string DanhMuc06 = "danhmuc_06";

    // ── Thông Tư 12 ─────────────────────────────────────────────────────
    public const string Tt12KetXuat  = "tt12_ket_xuat";
    public const string Tt12BieuMau  = "tt12_bieu_mau";    // giữ lại để backward-compat
    public const string Tt12_01BH    = "tt12_01bh";        // Biểu Mẫu 01/BH
    public const string Tt12_02BH    = "tt12_02bh";        // Biểu Mẫu 02/BH
    public const string Tt12CauHinh  = "tt12_cau_hinh";

    // ── Quản Trị ────────────────────────────────────────────────────────
    public const string AdminCauHinhSP    = "admin_sp";
    public const string AdminCauHinhField = "admin_field";
    public const string AdminQuyTac       = "admin_quy_tac";
    public const string AdminUser         = "admin_user";
    public const string AdminMenu         = "admin_menu";
    public const string AdminCks          = "admin_cks";
    public const string AdminDonVi        = "admin_don_vi";   // Thông tin đơn vị sử dụng

    // ═══════════════════════════════════════════════════════════════════
    // Danh sách nhóm cho UI phân quyền (Edit.cshtml)
    // ═══════════════════════════════════════════════════════════════════

    public static readonly (string Code, string Label, string Icon)[] AllTongQuan =
    [
        (Dashboard, "Dashboard", "fas fa-tachometer-alt text-primary"),
    ];

    public static readonly (string Code, string Label, string Icon)[] AllKiemTra =
    [
        (KiemTra,   "Chạy Kiểm Tra (menu chính)", "fas fa-play-circle text-warning"),
        (XmlFile,   "Kiểm tra từ File XML",        "fas fa-file-code text-warning"),
        (XmlFolder, "Kiểm tra XML từ Thư Mục",     "fas fa-folder-open text-warning"),
        (Excel,     "Kiểm tra từ File Excel",      "fas fa-file-excel text-success"),
        (HIS,       "Kết nối Hệ Thống HIS",        "fas fa-hospital text-primary"),
    ];

    public static readonly (string Code, string Label, string Icon)[] AllKetQua =
    [
        (LichSu, "Lịch Sử Kiểm Tra", "fas fa-history text-secondary"),
    ];

    public static readonly (string Code, string Label, string Icon)[] AllDanhMucFull =
    [
        (DanhMuc01, "01 — Bộ phận chuyên môn",         "fas fa-hospital-user text-info"),
        (DanhMuc02, "02 — Nhân lực KCB",               "fas fa-user-md text-info"),
        (DanhMuc03, "03 — Thuốc / Chế phẩm máu",      "fas fa-pills text-info"),
        (DanhMuc04, "04 — Trang thiết bị y tế",        "fas fa-stethoscope text-info"),
        (DanhMuc05, "05 — Dịch vụ KCB",                "fas fa-hand-holding-medical text-info"),
        (DanhMuc06, "06 — Thiết bị y tế thực hiện DV", "fas fa-x-ray text-info"),
    ];

    public static readonly (string Code, string Label, string Icon)[] AllThongTu12 =
    [
        (Tt12KetXuat, "Kết Xuất XML",     "fas fa-file-export text-purple"),
        (Tt12_01BH,   "Biểu Mẫu 01/BH",  "fas fa-file-invoice-dollar text-purple"),
        (Tt12_02BH,   "Biểu Mẫu 02/BH",  "fas fa-file-medical-alt text-purple"),
        (Tt12CauHinh, "Cấu Hình Field",   "fas fa-sliders-h text-purple"),
    ];

    public static readonly (string Code, string Label, string Icon)[] AllQuanTri =
    [
        (AdminCauHinhSP,    "Cấu Hình Stored Procedure", "fas fa-cogs text-dark"),
        (AdminCauHinhField, "Cấu Hình Field",            "fas fa-sliders-h text-dark"),
        (AdminQuyTac,       "Quy Tắc Kiểm Tra",          "fas fa-code-branch text-dark"),
        (AdminUser,         "Quản Lý Người Dùng",         "fas fa-users-cog text-dark"),
        (AdminMenu,         "Quản Lý Menu",              "fas fa-bars text-dark"),
        (AdminCks,          "Chữ Ký Số",                 "fas fa-certificate text-dark"),
        (AdminDonVi,        "Thông Tin Đơn Vị",          "fas fa-hospital text-dark"),
    ];

    /// <summary>Toàn bộ quyền (phẳng) — để dụng trong UI phân quyền tổng</summary>
    public static readonly (string Code, string Label, string Icon)[] All =
        AllTongQuan
            .Concat(AllKiemTra)
            .Concat(AllKetQua)
            .Concat(AllDanhMucFull.Select(p => (p.Code, "Danh mục " + p.Label, p.Icon)))
            .Concat(AllThongTu12 .Select(p => (p.Code, "TT12 — "   + p.Label, p.Icon)))
            .Concat(AllQuanTri   .Select(p => (p.Code, "Quản Trị — " + p.Label, p.Icon)))
            .ToArray();

    /// <summary>Nhóm có thứ tự hiển thị (Label nhóm, Icon nhóm, array quyền)</summary>
    public static readonly (string GroupLabel, string GroupIcon, (string Code, string Label, string Icon)[] Items)[] AllGrouped =
    [
        ("Tổng Quan",    "fas fa-tachometer-alt", AllTongQuan),
        ("Kiểm Tra",     "fas fa-search-plus",    AllKiemTra),
        ("Kết Quả",      "fas fa-chart-bar",      AllKetQua),
        ("Danh Mục",     "fas fa-list",           AllDanhMucFull),
        ("Thông Tư 12",  "fas fa-file-medical",   AllThongTu12),
        ("Quản Trị",     "fas fa-user-shield",    AllQuanTri),
    ];

    /// <summary>Chỉ các mã quyền danh mục (backward compat)</summary>
    public static readonly string[] AllDanhMuc =
        [DanhMuc01, DanhMuc02, DanhMuc03, DanhMuc04, DanhMuc05, DanhMuc06];
}
