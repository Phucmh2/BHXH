using FHC.XMLCheckData.Core.Constants;
using FHC.XMLCheckData.Core.Interfaces;
using FHC.XMLCheckData.Core.ValidationRules.Base;

namespace FHC.XMLCheckData.Core.ValidationRules;

public class Bang14Rules : IValidationRuleProvider
{
    public string BangCode => Constants.BangCode.Bang14;

    public List<FieldDefinition> GetFieldDefinitions() =>
    [
        F("MA_LK",              "String",  200,  true,  "Mã đợt điều trị"),
        F("SO_GIAYHEN_KL",      "String",  100,  true,  "Số giấy hẹn khám lại"),
        F("MA_CSKCB",           "String",  5,    true,  "Mã cơ sở KCB"),
        F("HO_TEN",             "String",  255,  true,  "Họ tên bệnh nhân"),
        F("NGAY_SINH",          "String",  12,   false, "Ngày sinh", fmt: "yyyymmddHHMM"),
        F("GIOI_TINH",          "Number",  1,    false, "Giới tính",                   allowed: ["1", "2", "3"]),
        F("DIA_CHI",            "String",  1024, false, "Địa chỉ"),
        F("MA_THE_BHYT",        "String",  200,  false, "Mã thẻ BHYT"),
        F("GT_THE_DEN",         "String",  200,  false, "Giá trị thẻ đến ngày"),
        F("NGAY_VAO",           "String",  12,   false, "Ngày vào", fmt: "yyyymmddHHMM"),
        F("NGAY_VAO_NOI_TRU",   "String",  12,   false, "Ngày vào nội trú", fmt: "yyyymmddHHMM"),
        F("NGAY_RA",            "String",  12,   false, "Ngày ra", fmt: "yyyymmddHHMM"),
        F("NGAY_HEN_KL",        "String",  8,    true,  "Ngày hẹn khám lại", fmt: "yyyymmdd"),
        F("CHAN_DOAN_RV",       "String",  4000, false, "Chẩn đoán ra viện"),
        F("MA_BENH_CHINH",      "String",  50,   false, "Mã bệnh chính (ICD-10)"),
        F("MA_BENH_KT",         "String",  200,  false, "Mã bệnh kèm theo"),
        F("MA_BENH_YHCT",       "String",  255,  false, "Mã bệnh y học cổ truyền"),
        F("MA_DOITUONG_KCB",    "String",  10,   false, "Mã đối tượng KCB"),
        F("MA_BAC_SI",          "String",  255,  true,  "Mã bác sĩ"),
        F("MA_TTDV",            "String",  20,   true,  "Mã tổ chức/đơn vị"),
        F("NGAY_CT",            "String",  8,    true,  "Ngày chứng từ", fmt: "yyyymmdd"),
        F("DU_PHONG",           "String",  null, false, "Dự phòng"),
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
