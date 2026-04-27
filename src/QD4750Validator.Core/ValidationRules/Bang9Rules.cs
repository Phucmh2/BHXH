using FHC.XMLCheckData.Core.Constants;
using FHC.XMLCheckData.Core.Interfaces;
using FHC.XMLCheckData.Core.ValidationRules.Base;

namespace FHC.XMLCheckData.Core.ValidationRules;

public class Bang9Rules : IValidationRuleProvider
{
    public string BangCode => Constants.BangCode.Bang9;

    public List<FieldDefinition> GetFieldDefinitions() =>
    [
        F("MA_LK",              "String",  100,  true,  "Mã đợt điều trị"),
        F("MA_BHXH_NND",        "Number",  10,   false, "Mã BHXH người nhà đẻ"),
        F("MA_THE_NND",         "String",  15,   false, "Mã thẻ BHYT người nhà đẻ"),
        F("HO_TEN_NND",         "String",  255,  true,  "Họ tên người nhà đẻ"),
        F("NGAYSINH_NND",       "String",  8,    true,  "Ngày sinh người nhà đẻ",       fmt: "yyyymmdd"),
        F("MA_DANTOC_NND",      "Number",  2,    true,  "Mã dân tộc người nhà đẻ"),
        F("SO_CCCD_NND",        "String",  15,   true,  "Số CCCD/CMND người nhà đẻ"),
        F("NGAYCAP_CCCD_NND",   "String",  8,    true,  "Ngày cấp CCCD người nhà đẻ",  fmt: "yyyymmdd"),
        F("NOICAP_CCCD_NND",    "String",  1024, true,  "Nơi cấp CCCD người nhà đẻ"),
        F("NOI_CU_TRU_NND",     "String",  1024, true,  "Nơi cư trú người nhà đẻ"),
        F("MA_QUOCTICH",        "Number",  3,    true,  "Mã quốc tịch"),
        F("MATINH_CU_TRU",      "String",  3,    true,  "Mã tỉnh cư trú"),
        F("MAHUYEN_CU_TRU",     "String",  3,    true,  "Mã huyện cư trú"),
        F("MAXA_CU_TRU",        "String",  5,    true,  "Mã xã cư trú"),
        F("HO_TEN_CHA",         "String",  255,  false, "Họ tên cha"),
        F("MA_THE_TAM",         "String",  15,   true,  "Mã thẻ tạm"),
        F("HO_TEN_CON",         "String",  255,  false, "Họ tên con"),
        F("GIOI_TINH_CON",      "Number",  1,    true,  "Giới tính con",                allowed: ["1", "2", "3"]),
        F("SO_CON",             "Number",  2,    true,  "Số con"),
        F("LAN_SINH",           "Number",  2,    true,  "Lần sinh"),
        F("SO_CON_SONG",        "Number",  2,    true,  "Số con sống"),
        F("CAN_NANG_CON",       "Number",  10,   true,  "Cân nặng con (gram)"),
        F("NGAY_SINH_CON",      "String",  12,   true,  "Ngày sinh con",                fmt: "yyyymmddHHMM"),
        F("NOI_SINH_CON",       "String",  1024, true,  "Nơi sinh con"),
        F("TINH_TRANG_CON",     "String",  null, true,  "Tình trạng con"),
        F("SINHCON_PHAUTHUAT",  "String",  1,    true,  "Sinh con phẫu thuật",          allowed: ["0", "1"]),
        F("SINHCON_DUOI32TUAN", "String",  1,    true,  "Sinh con dưới 32 tuần",        allowed: ["0", "1"]),
        F("GHI_CHU",            "String",  null, true,  "Ghi chú"),
        F("NGUOI_DO_DE",        "String",  255,  true,  "Người đỡ đẻ"),
        F("NGUOI_GHI_PHIEU",    "String",  255,  true,  "Người ghi phiếu"),
        F("NGAY_CT",            "String",  8,    true,  "Ngày chứng từ",                fmt: "yyyymmdd"),
        F("SO",                 "String",  200,  true,  "Số"),
        F("QUYEN_SO",           "String",  200,  true,  "Quyển số"),
        F("MA_TTDV",            "Number",  20,   true,  "Mã thực thể dịch vụ"),
        F("DU_PHONG",           "String",  4000, false, "Dự phòng"),
    ];

    private static FieldDefinition F(string name, string type, int? maxLen, bool required,
        string desc = "", string fmt = "", string[] allowed = null!, List<FieldRule> rules = null!) =>
        new()
        {
            Name          = name,
            DataType      = type,
            MaxLength     = maxLen,
            IsRequired    = required,
            Description   = desc,
            Format        = fmt,
            AllowedValues = allowed ?? [],
            Rules         = rules ?? []
        };
}
