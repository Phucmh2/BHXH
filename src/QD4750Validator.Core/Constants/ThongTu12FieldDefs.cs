namespace FHC.XMLCheckData.Core.Constants;

/// <summary>Định nghĩa mặc định cấu trúc field cho từng loại biểu mẫu Thông Tư 12.</summary>
public record Tt12FieldDef(
    string FieldName,
    string Label,
    bool   IsRequired   = false,
    string DataType     = "String",   // String | Number | Date | DateTime
    int?   MaxLength    = null,
    string? DateFormat  = null,       // yyyymmdd | yyyymmddHHMM
    string? AllowedValues = null,     // "1,2,3" hoặc null
    string? GhiChu      = null);

public static class ThongTu12FieldDefs
{
    // ── MAU_01 — Bộ phận chuyên môn ─────────────────────────────────────────
    public static readonly Tt12FieldDef[] Mau01 =
    [
        new("STT",          "Số thứ tự",        true,  "Number", 10),
        new("MA_KHOA",      "Mã khoa",           true,  "String", 20),
        new("TEN_KHOA",     "Tên khoa",          true,  "String", 200),
        new("BAN_KHAM",     "Bàn khám",          false, "Number"),
        new("GIUONG_PD",    "Giường phẫu thuật", false, "Number"),
        new("GIUONG_TK",    "Giường thông kê",   false, "Number"),
        new("GIUONG_HSTC",  "Giường HSTC",       false, "Number"),
        new("GIUONG_HSCC",  "Giường HSCC",       false, "Number"),
        new("TU_NGAY",      "Từ ngày",           true,  "Date",   8,  "yyyymmdd"),
        new("DEN_NGAY",     "Đến ngày",          true,  "Date",   8,  "yyyymmdd"),
        new("MA_CSKCB",     "Mã CSKCB",          true,  "String", 5),
    ];

    // ── MAU_02 — Nhân lực KCB ───────────────────────────────────────────────
    public static readonly Tt12FieldDef[] Mau02 =
    [
        new("STT",           "Số thứ tự",             true,  "Number", 10),
        new("MA_KHOA",       "Mã khoa",                true,  "String", 20),
        new("TEN_KHOA",      "Tên khoa",               true,  "String", 200),
        new("HO_TEN",        "Họ và tên",              true,  "String", 200),
        new("GIOI_TINH",     "Giới tính",              false, "Number", 1,  null, "1,2,3"),
        new("SO_DINH_DANH",  "Số định danh",           false, "String", 20),
        new("CHUCDANH_NN",   "Chức danh nghề nghiệp",  true,  "String", 100),
        new("VI_TRI",        "Vị trí làm việc",        true,  "String", 100),
        new("MACCHN",        "Mã chứng chỉ hành nghề", false, "String", 50),
        new("NGAYCAP_CCHN",  "Ngày cấp CCHN",          false, "Date",   8,  "yyyymmdd"),
        new("NOICAP_CCHN",   "Nơi cấp CCHN",           false, "String", 200),
        new("PHAMVI_CM",     "Phạm vi chuyên môn",      false, "String", 500),
        new("PHAMVI_CMBS",   "Phạm vi CM bổ sung",      false, "String", 500),
        new("DVKT_KHAC",     "DVKT khác",               false, "String", 500),
        new("VB_PHANCONG",   "Văn bản phân công",       false, "String", 200),
        new("THOIGIAN_DK",   "Thời gian định kỳ",       false, "Number"),
        new("THOIGIAN_NGAY", "Thời gian ngày",          false, "Number"),
        new("THOIGIAN_TUAN", "Thời gian tuần",          false, "Number"),
        new("CSKCB_KHAC",    "CSKCB khác",              false, "String", 200),
        new("CSKCB_CGKT",    "CSKCB chứng giám kỹ thuật",false,"String", 200),
        new("QD_CGKT",       "QĐ chứng giám kỹ thuật",  false, "String", 100),
        new("TU_NGAY",       "Từ ngày",                 true,  "Date",   8,  "yyyymmdd"),
        new("DEN_NGAY",      "Đến ngày",                true,  "Date",   8,  "yyyymmdd"),
        new("MA_CSKCB",      "Mã CSKCB",                true,  "String", 5),
    ];

    // ── MAU_03 — Thuốc / Chế phẩm máu ──────────────────────────────────────
    public static readonly Tt12FieldDef[] Mau03 =
    [
        new("STT",          "Số thứ tự",          true,  "Number", 10),
        new("MA_THUOC",     "Mã thuốc",            true,  "String", 50),
        new("TEN_HOAT_CHAT","Tên hoạt chất",       true,  "String", 500),
        new("TEN_THUOC",    "Tên thuốc",           true,  "String", 500),
        new("DON_VI_TINH",  "Đơn vị tính",         false, "String", 50),
        new("HAM_LUONG",    "Hàm lượng",           false, "String", 100),
        new("DUONG_DUNG",   "Đường dùng",          false, "String", 100),
        new("MA_DUONG_DUNG","Mã đường dùng",       false, "String", 20),
        new("DANG_BAO_CHE", "Dạng bào chế",        false, "String", 100),
        new("SO_DANG_KY",   "Số đăng ký",          false, "String", 100),
        new("SO_LUONG",     "Số lượng",            false, "Number"),
        new("DON_GIA",      "Đơn giá",             false, "Number"),
        new("DON_GIA_BH",   "Đơn giá BH",          false, "Number"),
        new("QUY_CACH",     "Quy cách đóng gói",   false, "String", 200),
        new("NHA_SX",       "Nhà sản xuất",        false, "String", 200),
        new("NUOC_SX",      "Nước sản xuất",       false, "String", 100),
        new("NHA_THAU",     "Nhà thầu",            false, "String", 200),
        new("TT_THAU",      "Tình trạng thầu",     false, "String", 50),
        new("TU_NGAY_HD",   "Từ ngày hợp đồng",    false, "Date",   8,  "yyyymmdd"),
        new("DEN_NGAY_HD",  "Đến ngày hợp đồng",   false, "Date",   8,  "yyyymmdd"),
        new("MA_CSKCB",     "Mã CSKCB",            true,  "String", 5),
        new("LOAI_THUOC",   "Loại thuốc",          false, "String", 20),
        new("LOAI_THAU",    "Loại thầu",           false, "String", 20),
        new("HT_THAU",      "Hình thức thầu",      false, "String", 20),
        new("MA_DVKT",      "Mã DVKT",             false, "String", 50),
        new("TCCL",         "Tiêu chuẩn chất lượng",false,"String", 200),
        new("TU_NGAY",      "Từ ngày hiệu lực",    true,  "Date",   8,  "yyyymmdd"),
        new("DEN_NGAY",     "Đến ngày hiệu lực",   true,  "Date",   8,  "yyyymmdd"),
    ];

    // ── MAU_04 — Trang thiết bị y tế ────────────────────────────────────────
    public static readonly Tt12FieldDef[] Mau04 =
    [
        new("STT",           "Số thứ tự",           true,  "Number", 10),
        new("MA_VAT_TU",     "Mã vật tư",           true,  "String", 50),
        new("NHOM_VAT_TU",   "Nhóm vật tư",         false, "String", 100),
        new("TEN_VAT_TU",    "Tên vật tư",          true,  "String", 500),
        new("MA_HIEU",       "Mã hiệu",             false, "String", 100),
        new("SO_LUU_HANH",   "Số lưu hành",         false, "String", 100),
        new("TINHNANG_KT",   "Tính năng kỹ thuật",  false, "String", 500),
        new("QUY_CACH",      "Quy cách",            false, "String", 200),
        new("HANG_SX",       "Hãng sản xuất",       false, "String", 200),
        new("NUOC_SX",       "Nước sản xuất",       false, "String", 100),
        new("DON_VI_TINH",   "Đơn vị tính",         true,  "String", 50),
        new("DON_GIA",       "Đơn giá",             false, "Number"),
        new("DON_GIA_BH",    "Đơn giá BH",          false, "Number"),
        new("TYLE_TT_BH",    "Tỷ lệ TT BH (%)",     false, "Number"),
        new("SO_LUONG",      "Số lượng",            false, "Number"),
        new("DINH_MUC",      "Định mức",            false, "String", 200),
        new("NHA_THAU",      "Nhà thầu",            false, "String", 200),
        new("TT_THAU",       "Tình trạng thầu",     false, "String", 50),
        new("TU_NGAY_HD",    "Từ ngày hợp đồng",    false, "Date",   8,  "yyyymmdd"),
        new("DEN_NGAY_HD",   "Đến ngày hợp đồng",   false, "Date",   8,  "yyyymmdd"),
        new("MA_CSKCB",      "Mã CSKCB",            true,  "String", 5),
        new("LOAI_THAU",     "Loại thầu",           false, "String", 20),
        new("HT_THAU",       "Hình thức thầu",      false, "String", 20),
        new("MA_CSKCB_TBYT", "Mã CSKCB thiết bị",   false, "String", 5),
        new("TU_NGAY",       "Từ ngày hiệu lực",    true,  "Date",   8,  "yyyymmdd"),
        new("DEN_NGAY",      "Đến ngày hiệu lực",   true,  "Date",   8,  "yyyymmdd"),
    ];

    // ── MAU_05 — Dịch vụ KCB ────────────────────────────────────────────────
    public static readonly Tt12FieldDef[] Mau05 =
    [
        new("STT",             "Số thứ tự",              true,  "Number", 10),
        new("MA_DICH_VU",      "Mã dịch vụ",             true,  "String", 50),
        new("TEN_DICH_VU",     "Tên dịch vụ",            true,  "String", 500),
        new("TEN_DVKT_GIA",    "Tên DVKT tính giá",      false, "String", 500),
        new("DON_GIA",         "Đơn giá",                false, "Number"),
        new("GIA_THANH_TOAN",  "Giá thanh toán",         false, "Number"),
        new("TU_NGAY",         "Từ ngày hiệu lực",       true,  "Date",   8,  "yyyymmdd"),
        new("DEN_NGAY",        "Đến ngày hiệu lực",      true,  "Date",   8,  "yyyymmdd"),
        new("MA_CSKCB",        "Mã CSKCB",               true,  "String", 5),
        // DS_THUOCPX — tiền tố PX_ trong Excel
        new("PX_STT",          "[PX] Số thứ tự thuốc",   false, "Number", null, null, null, "Cột trong Excel: PX_STT"),
        new("PX_MA_THUOC",     "[PX] Mã thuốc",           false, "String", 50,   null, null, "Cột trong Excel: PX_MA_THUOC"),
        new("PX_TEN_THUOC",    "[PX] Tên thuốc",          false, "String", 500,  null, null, "Cột trong Excel: PX_TEN_THUOC"),
        new("PX_DON_GIA_THUOC","[PX] Đơn giá thuốc",      false, "Number", null, null, null, "Cột trong Excel: PX_DON_GIA_THUOC"),
        new("PX_LIEU_BQ_PX",   "[PX] Liều bình quân PX",  false, "Number", null, null, null, "Cột trong Excel: PX_LIEU_BQ_PX"),
        new("PX_THANH_TIEN",   "[PX] Thành tiền thuốc",   false, "Number", null, null, null, "Cột trong Excel: PX_THANH_TIEN_THUOC"),
    ];

    // ── MAU_06 — Thiết bị y tế thực hiện DV ────────────────────────────────
    public static readonly Tt12FieldDef[] Mau06 =
    [
        new("STT",         "Số thứ tự",         true,  "Number", 10),
        new("TEN_TB",      "Tên thiết bị",       true,  "String", 200),
        new("KY_HIEU",     "Ký hiệu",            false, "String", 100),
        new("CONGTY_SX",   "Công ty sản xuất",   false, "String", 200),
        new("NUOC_SX",     "Nước sản xuất",      false, "String", 100),
        new("NAM_SX",      "Năm sản xuất",       false, "String", 4),
        new("NAM_SD",      "Năm sử dụng",        false, "String", 4),
        new("MA_MAY",      "Mã máy",             true,  "String", 50),
        new("SO_LUU_HANH", "Số lưu hành",        false, "String", 100),
        new("HD_TU",       "Hợp đồng từ ngày",   false, "Date",   8,  "yyyymmdd"),
        new("HD_DEN",      "Hợp đồng đến ngày",  false, "Date",   8,  "yyyymmdd"),
        new("TU_NGAY",     "Từ ngày hiệu lực",   true,  "Date",   8,  "yyyymmdd"),
        new("DEN_NGAY",    "Đến ngày hiệu lực",  true,  "Date",   8,  "yyyymmdd"),
        new("MA_CSKCB",    "Mã CSKCB",           true,  "String", 5),
    ];

    // ── MAU_01BH — Chi phí KCB chi tiết (cấu trúc động) ────────────────────
    public static readonly Tt12FieldDef[] Mau01Bh =
    [
        new("MA_LK",       "Mã lần khám",         true,  "String", 100),
        new("MA_BN",       "Mã bệnh nhân",         true,  "String", 100),
        new("HO_TEN",      "Họ và tên",            true,  "String", 255),
        new("NGAY_SINH",   "Ngày sinh",            true,  "DateTime",12, "yyyymmddHHMM"),
        new("GIOI_TINH",   "Giới tính",            true,  "Number", 1,   null, "1,2,3"),
        new("MA_THE_BHYT", "Mã thẻ BHYT",          false, "String", 200),
        new("NGAY_VAO",    "Ngày vào",             true,  "DateTime",12, "yyyymmddHHMM"),
        new("NGAY_RA",     "Ngày ra",              false, "DateTime",12, "yyyymmddHHMM"),
        new("MA_LOAI_KCB", "Mã loại KCB",          true,  "Number", 2,   null, "01,02,03,05,08,09"),
        new("MA_CSKCB",    "Mã CSKCB",             true,  "String", 5),
        new("CHAN_DOAN",    "Chẩn đoán",            false, "String", 1024),
        new("MA_BENH",     "Mã bệnh ICD-10",        false, "String", 7),
        new("TONG_CHI_PHI","Tổng chi phí",          false, "Number"),
        new("BHYT_THANH_TOAN","BHYT thanh toán",    false, "Number"),
        new("NGUOI_BENH_DONG","Người bệnh đồng chi phí",false,"Number"),
    ];

    // ── Tra cứu theo mauType ─────────────────────────────────────────────────
    public static readonly Dictionary<string, Tt12FieldDef[]> ByMauType =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["mau01"]   = Mau01,
            ["mau02"]   = Mau02,
            ["mau03"]   = Mau03,
            ["mau04"]   = Mau04,
            ["mau05"]   = Mau05,
            ["mau06"]   = Mau06,
            ["mau01bh"] = Mau01Bh,
        };

    public static readonly Dictionary<string, string> MauLabels =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["mau01"]   = "MAU_01 — Bộ phận chuyên môn",
            ["mau02"]   = "MAU_02 — Nhân lực KCB",
            ["mau03"]   = "MAU_03 — Thuốc / Chế phẩm máu",
            ["mau04"]   = "MAU_04 — Trang thiết bị y tế",
            ["mau05"]   = "MAU_05 — Dịch vụ KCB",
            ["mau06"]   = "MAU_06 — Thiết bị y tế thực hiện DV",
            ["mau01bh"] = "MAU_01BH — Chi phí KCB chi tiết",
        };
}
