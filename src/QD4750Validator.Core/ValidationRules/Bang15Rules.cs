using FHC.XMLCheckData.Core.Constants;
using FHC.XMLCheckData.Core.Interfaces;
using FHC.XMLCheckData.Core.ValidationRules.Base;

namespace FHC.XMLCheckData.Core.ValidationRules;

public class Bang15Rules : IValidationRuleProvider
{
    public string BangCode => Constants.BangCode.Bang15;

    public List<FieldDefinition> GetFieldDefinitions() =>
    [
        F("MA_LK",                "String",  200,  true,  "Mã đợt điều trị"),
        F("STT",                  "Number",  10,   false, "Số thứ tự"),
        F("MA_BN",                "String",  200,  true,  "Mã bệnh nhân"),
        F("HO_TEN",               "String",  255,  false, "Họ tên bệnh nhân"),
        F("SO_CCCD",              "String",  15,   false, "Số CCCD/CMND"),
        F("PHANLOAI_LAO_VITRI",   "Number",  1,    true,  "Phân loại lao theo vị trí",   allowed: ["1", "2"]),
        F("PHANLOAI_LAO_TS",      "Number",  1,    true,  "Phân loại lao theo tiền sử",  allowed: ["1", "2", "3", "4", "5", "6"]),
        F("PHANLOAI_LAO_HIV",     "Number",  1,    true,  "Phân loại lao theo HIV",       allowed: ["1", "2", "3"]),
        F("PHANLOAI_LAO_VK",      "Number",  1,    true,  "Phân loại lao theo vi khuẩn", allowed: ["1", "2"]),
        F("PHANLOAI_LAO_KT",      "Number",  1,    true,  "Phân loại lao theo kháng thuốc", allowed: ["1", "2", "3", "4", "5", "6"]),
        F("LOAI_DTRI_LAO",        "Number",  1,    true,  "Loại điều trị lao",            allowed: ["0", "1", "2", "3"]),
        F("NGAYBD_DTRI_LAO",      "String",  8,    true,  "Ngày bắt đầu điều trị lao", fmt: "yyyymmdd"),
        F("PHACDO_DTRI_LAO",      "Number",  2,    true,  "Phác đồ điều trị lao"),
        F("NGAYKT_DTRI_LAO",      "String",  8,    false, "Ngày kết thúc điều trị lao", fmt: "yyyymmdd"),
        F("KET_QUA_DTRI_LAO",     "Number",  1,    true,  "Kết quả điều trị lao",        allowed: ["1", "2", "3", "4", "5", "6"]),
        F("MA_CSKCB",             "String",  5,    false, "Mã cơ sở KCB"),
        F("NGAYKD_HIV",           "String",  8,    false, "Ngày khẳng định HIV", fmt: "yyyymmdd"),
        F("BDDT_ARV",             "String",  8,    false, "Ngày bắt đầu điều trị ARV", fmt: "yyyymmdd"),
        F("NGAY_BAT_DAU_DT_CTX",  "String",  8,    false, "Ngày bắt đầu điều trị CTX", fmt: "yyyymmdd"),
        F("DU_PHONG",             "String",  null, false, "Dự phòng"),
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
