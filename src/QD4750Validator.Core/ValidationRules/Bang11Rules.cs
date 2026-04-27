using FHC.XMLCheckData.Core.Constants;
using FHC.XMLCheckData.Core.Interfaces;
using FHC.XMLCheckData.Core.ValidationRules.Base;

namespace FHC.XMLCheckData.Core.ValidationRules;

public class Bang11Rules : IValidationRuleProvider
{
    public string BangCode => Constants.BangCode.Bang11;

    public List<FieldDefinition> GetFieldDefinitions() =>
    [
        F("MA_LK",               "String",  100,  true,  "Mã đợt điều trị"),
        F("SO_CT",               "String",  200,  true,  "Số chứng từ"),
        F("SO_SERI",             "String",  200,  true,  "Số seri"),
        F("SO_KCB",              "String",  200,  true,  "Số KCB"),
        F("DON_VI",              "String",  1024, true,  "Đơn vị công tác"),
        F("MA_BHXH",             "Number",  10,   true,  "Mã BHXH"),
        F("MA_THE_BHYT",         "String",  null, false, "Mã thẻ BHYT"),
        F("CHAN_DOAN_RV",        "String",  null, true,  "Chẩn đoán ra viện"),
        F("PP_DIEUTRI",          "String",  null, true,  "Phương pháp điều trị"),
        F("MA_DINH_CHI_THAI",    "String",  1,    false, "Mã đình chỉ thai"),
        F("NGUYENNHAN_DINHCHI",  "String",  null, false, "Nguyên nhân đình chỉ"),
        F("TUOI_THAI",           "Number",  2,    false, "Tuổi thai (tuần)"),
        F("SO_NGAY_NGHI",        "Number",  3,    true,  "Số ngày nghỉ"),
        F("TU_NGAY",             "String",  8,    true,  "Từ ngày",                  fmt: "yyyymmdd"),
        F("DEN_NGAY",            "String",  8,    true,  "Đến ngày",                 fmt: "yyyymmdd"),
        F("HO_TEN_CHA",          "String",  255,  false, "Họ tên cha"),
        F("HO_TEN_ME",           "String",  255,  false, "Họ tên mẹ"),
        F("MA_TTDV",             "Number",  20,   true,  "Mã thực thể dịch vụ"),
        F("MA_BS",               "String",  200,  true,  "Mã bác sĩ"),
        F("NGAY_CT",             "String",  8,    true,  "Ngày chứng từ",            fmt: "yyyymmdd"),
        F("MA_THE_TAM",          "String",  15,   false, "Mã thẻ tạm"),
        F("MAU_SO",              "String",  5,    false, "Mẫu số"),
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
