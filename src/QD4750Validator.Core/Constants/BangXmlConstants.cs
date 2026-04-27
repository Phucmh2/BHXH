namespace FHC.XMLCheckData.Core.Constants;

public static class BangCode
{
    public const string Bang1   = "BANG1";
    public const string Bang2   = "BANG2";
    public const string Bang3   = "BANG3";
    public const string Bang4   = "BANG4";
    public const string Bang5   = "BANG5";
    public const string Bang6   = "BANG6";
    public const string Bang7   = "BANG7";
    public const string Bang8   = "BANG8";
    public const string Bang9   = "BANG9";
    public const string Bang10  = "BANG10";
    public const string Bang11  = "BANG11";
    public const string Bang12  = "BANG12";
    public const string Bang13  = "BANG13";
    public const string Bang14  = "BANG14";
    public const string Bang15  = "BANG15";

    public static readonly string[] All =
    [
        Bang1, Bang2, Bang3, Bang4, Bang5, Bang6,
        Bang7, Bang8, Bang9, Bang10, Bang11, Bang12,
        Bang13, Bang14, Bang15
    ];

    public static readonly Dictionary<string, string> TenBang = new()
    {
        [Bang1]   = "XML 1 — Tổng hợp KCB",
        [Bang2]   = "XML 2 — Chi tiết thuốc",
        [Bang3]   = "XML 3 — Chi tiết DVKT & VTYT",
        [Bang4]   = "XML 4 — Chi tiết dịch vụ CLS",
        [Bang5]   = "XML 5 — Diễn biến lâm sàng",
        [Bang6]   = "XML 6 — HIV/AIDS",
        [Bang7]   = "XML 7 — Giấy ra viện",
        [Bang8]   = "XML 8 — Tóm tắt HSBA",
        [Bang9]   = "XML 9 — Giấy chứng sinh",
        [Bang10]  = "XML 10 — Nghỉ dưỡng thai",
        [Bang11]  = "XML 11 — Nghỉ việc hưởng BHXH",
        [Bang12]  = "XML 12 — Giám định y khoa",
        [Bang13]  = "XML 13 — Giấy chuyển tuyến BHYT",
        [Bang14]  = "XML 14 — Giấy hẹn khám lại",
        [Bang15]  = "XML 15 — Chi tiết điều trị lao",
    };
}

public static class NguonDuLieu
{
    public const string Excel       = "EXCEL";
    public const string Xml         = "XML";
    public const string StoredProc  = "STORED_PROC";
}

public static class TrangThaiPhien
{
    public const string DangChay    = "DANG_CHAY";
    public const string HoanThanh   = "HOAN_THANH";
    public const string Loi         = "LOI";
}

public static class TrangThaiKiemTra
{
    public const string Pass        = "PASS";
    public const string Fail        = "FAIL";
    public const string Warning     = "WARNING";
}

public static class LoaiKiemTra
{
    public const string CauTruc     = "CAU_TRUC";
    public const string DinhDang    = "DINH_DANG";
    public const string LienBang    = "LIEN_BANG";    // ràng buộc chéo giữa các bảng qua MA_LK
}

public static class MucDo
{
    public const string Loi         = "LOI";
    public const string CanhBao     = "CANH_BAO";
}

public static class LoaiQuyTacLienBang
{
    public const string SoSanhNgay   = "DATE_COMPARE";   // so sánh trường ngày, cùng MA_LK
    public const string TonTaiGiaTri = "VALUE_EXISTS";   // kiểm tra giá trị tồn tại/không tồn tại trong bảng cha
}

public static class ToanTuSoSanh
{
    public const string GTE        = ">=";
    public const string LTE        = "<=";
    public const string GT         = ">";
    public const string LT         = "<";
    public const string EQ         = "==";
    public const string NEQ        = "!=";
    public const string EXISTS     = "EXISTS";      // giá trị phải TỒN TẠI trong bảng cha
    public const string NOT_EXISTS = "NOT_EXISTS";  // giá trị KHÔNG ĐƯỢC tồn tại trong bảng cha
}

public static class LoaiRule
{
    public const string Required            = "Required";
    public const string MaxLength           = "MaxLength";
    public const string DataType            = "DataType";
    public const string DateTimeFormat      = "DateTimeFormat";
    public const string DateFormat          = "DateFormat";
    public const string AllowedValues       = "AllowedValues";
    public const string Regex               = "Regex";
    public const string ConditionalRequired = "ConditionalRequired";
    public const string CrossField          = "CrossField";
}
