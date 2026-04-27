using FHC.XMLCheckData.Core.Constants;
using FHC.XMLCheckData.Core.Interfaces;
using FHC.XMLCheckData.Core.ValidationRules.Base;

namespace FHC.XMLCheckData.Core.ValidationRules;

public class Bang10Rules : IValidationRuleProvider
{
    public string BangCode => Constants.BangCode.Bang10;

    public List<FieldDefinition> GetFieldDefinitions() =>
    [
        F("MA_LK",        "String",  100,  true,  "Mã đợt điều trị"),
        F("SO_SERI",      "String",  200,  true,  "Số seri"),
        F("SO_CT",        "String",  200,  true,  "Số chứng từ"),
        F("SO_NGAY",      "Number",  3,    true,  "Số ngày nghỉ dưỡng thai"),
        F("DON_VI",       "String",  1024, true,  "Đơn vị công tác"),
        F("CHAN_DOAN_RV", "String",  null, true,  "Chẩn đoán ra viện"),
        F("TU_NGAY",      "String",  8,    true,  "Từ ngày",                   fmt: "yyyymmdd"),
        F("DEN_NGAY",     "String",  8,    true,  "Đến ngày",                  fmt: "yyyymmdd"),
        F("MA_TTDV",      "Number",  20,   true,  "Mã thực thể dịch vụ"),
        F("TEN_BS",       "String",  255,  true,  "Tên bác sĩ"),
        F("MA_BS",        "String",  200,  true,  "Mã bác sĩ"),
        F("NGAY_CT",      "String",  8,    true,  "Ngày chứng từ",             fmt: "yyyymmdd"),
        F("DU_PHONG",     "String",  4000, false, "Dự phòng"),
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
