namespace FHC.XMLCheckData.Web.Services.GiamDinh;

/// <summary>
/// Cấu hình kết nối Cổng giám định BHXH (TT12). Bind từ section "BhxhApi"
/// trong appsettings.json — IOptionsMonitor để hot-reload không cần restart.
/// </summary>
public sealed class BhxhApiSettings
{
    /// <summary>VD: https://daotaoegw.baohiemxahoi.gov.vn (sandbox) hoặc
    /// https://egw.baohiemxahoi.gov.vn (production).</summary>
    public string BaseUrl { get; set; } = "";

    /// <summary>Endpoint đăng nhập lấy token. Mặc định "/api/token/take".</summary>
    public string LoginEndpoint { get; set; } = "/api/token/take";

    /// <summary>Base path các API gửi danh mục. Mặc định "/api/DanhMucGW".</summary>
    public string DanhMucGwBasePath { get; set; } = "/api/DanhMucGW";

    /// <summary>Base path API gửi 01/BH (C79). Mặc định "/api/HoSoTongHop7980".</summary>
    public string HoSoTongHop7980BasePath { get; set; } = "/api/HoSoTongHop7980";

    /// <summary>Endpoint gửi báo cáo 02/BH (cuối path). Mặc định "GuiBaoCaoQuyetToan02BH"
    /// — admin có thể override theo tài liệu BHXH.</summary>
    public string Mau02BHEndpoint { get; set; } = "GuiBaoCaoQuyetToan02BH";

    /// <summary>Username CSKCB cấp bởi BHXH (không phải user của hệ thống nội bộ).</summary>
    public string Username { get; set; } = "";

    /// <summary>Password gốc (chưa hash) — service sẽ MD5 trước khi gửi.</summary>
    public string Password { get; set; } = "";

    /// <summary>Mã tỉnh — VD "79" (TP.HCM).</summary>
    public string MaTinh { get; set; } = "";

    /// <summary>Mã CSKCB — VD "79647" (BV Ung Bướu).</summary>
    public string MaCSKCB { get; set; } = "";

    /// <summary>Timeout HTTP (ms). Mặc định 5 phút.</summary>
    public int Timeout { get; set; } = 300_000;

    /// <summary>Kích hoạt — false → action gửi giám định trả lỗi config disabled.</summary>
    public bool Enabled { get; set; } = false;
}

/// <summary>Loại hồ sơ TT12 → ánh xạ sang loaiHs theo tài liệu BHXH.</summary>
public enum LoaiHoSoBhxh
{
    DM01_BoPhanChuyenMon = 70,
    DM02_NhanLucKCB      = 71,
    DM03_DanhMucThuoc    = 10,
    DM04_VatTuYTe        = 11,
    DM05_DichVuKCB       = 12,
    DM06_ThietBiYTe      = 72,
    Mau01BH_C79          = 5,
    Mau02BH_QuyetToan    = 6,    // theo tham khảo TT12 (xác nhận với tài liệu BHXH)
}

/// <summary>Kết quả gọi API cổng BHXH.</summary>
public sealed class BhxhApiResult
{
    public bool    Success         { get; init; }
    public string? MaKetQua        { get; init; }
    public string? MaGiaoDich      { get; init; }
    public string? ThoiGianTiepNhan{ get; init; }
    public string? ThongDiep       { get; init; }
    public string? Message         { get; init; }
    public string? RawResponse     { get; init; }   // raw body để audit
    public int     HttpStatus      { get; init; }

    public static BhxhApiResult Ok(string msg, string? maGd = null, string? raw = null) =>
        new() { Success = true, Message = msg, MaGiaoDich = maGd, RawResponse = raw };

    public static BhxhApiResult Fail(string msg, int? httpStatus = null, string? raw = null) =>
        new() { Success = false, Message = msg, HttpStatus = httpStatus ?? 0, RawResponse = raw };
}
