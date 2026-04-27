using FHC.XMLCheckData.Core.Constants;
using FHC.XMLCheckData.Core.Interfaces;
using FHC.XMLCheckData.Core.ValidationRules.Base;

namespace FHC.XMLCheckData.Core.ValidationRules;

public class Bang7Rules : IValidationRuleProvider
{
    public string BangCode => Constants.BangCode.Bang7;

    public List<FieldDefinition> GetFieldDefinitions() =>
    [
        F("MA_LK",               "String",  100,  true,  "Mã đợt điều trị"),
        F("SO_LUU_TRU",          "String",  200,  true,  "Số lưu trữ HSBA"),
        F("MA_YTE",              "String",  200,  true,  "Mã y tế bệnh nhân"),
        F("MA_KHOA_RV",          "String",  200,  true,  "Mã khoa ra viện"),
        F("NGAY_VAO",            "String",  12,   true,  "Ngày vào viện",                fmt: "yyyymmddHHMM"),
        F("NGAY_RA",             "String",  12,   true,  "Ngày ra viện",                 fmt: "yyyymmddHHMM"),
        F("MA_DINH_CHI_THAI",    "Number",  1,    false, "Mã đình chỉ thai",             allowed: ["0", "1"]),
        F("NGUYENNHAN_DINHCHI",  "String",  null, false, "Nguyên nhân đình chỉ"),
        F("THOIGIAN_DINHCHI",    "String",  12,   false, "Thời gian đình chỉ thai",      fmt: "yyyymmddHHMM"),
        F("TUOI_THAI",           "Number",  2,    false, "Tuổi thai (tuần)"),
        F("CHAN_DOAN_RV",        "String",  1500, true,  "Chẩn đoán ra viện"),
        F("PP_DIEUTRI",          "String",  1500, true,  "Phương pháp điều trị"),
        F("GHI_CHU",             "String",  1500, false, "Ghi chú"),
        F("MA_TTDV",             "String",  20,   true,  "Mã thực thể dịch vụ"),
        F("MA_BS",               "String",  200,  true,  "Mã bác sĩ"),
        F("TEN_BS",              "String",  255,  true,  "Tên bác sĩ"),
        F("NGAY_CT",             "String",  8,    true,  "Ngày chứng từ",                fmt: "yyyymmdd"),
        F("MA_CHA",              "String",  10,   false, "Mã cha"),
        F("MA_ME",               "String",  10,   false, "Mã mẹ"),
        F("MA_THE_TAM",          "String",  15,   false, "Mã thẻ tạm"),
        F("HO_TEN_CHA",          "String",  255,  false, "Họ tên cha"),
        F("HO_TEN_ME",           "String",  255,  false, "Họ tên mẹ"),
        F("SO_NGAY_NGHI",        "Number",  2,    false, "Số ngày nghỉ"),
        F("NGOAITRU_TUNGAY",     "String",  8,    false, "Ngoại trú từ ngày",            fmt: "yyyymmdd"),
        F("NGOAITRU_DENNGAY",    "String",  8,    false, "Ngoại trú đến ngày",           fmt: "yyyymmdd"),
        F("DU_PHONG",            "String",  4000, false, "Dự phòng"),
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
