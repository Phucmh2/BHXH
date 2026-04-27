using FHC.XMLCheckData.Core.Constants;
using FHC.XMLCheckData.Core.Interfaces;
using FHC.XMLCheckData.Core.ValidationRules.Base;

namespace FHC.XMLCheckData.Core.ValidationRules;

public class Bang4Rules : IValidationRuleProvider
{
    public string BangCode => Constants.BangCode.Bang4;

    public List<FieldDefinition> GetFieldDefinitions() =>
    [
        F("MA_LK",          "String",  100,  true,  "Mã đợt điều trị"),
        F("STT",            "Number",  10,   true,  "Số thứ tự"),
        F("MA_DICH_VU",     "String",  50,   false, "Mã dịch vụ CLS"),
        F("MA_CHI_SO",      "String",  50,   false, "Mã chỉ số CLS"),
        F("TEN_CHI_SO",     "String",  255,  false, "Tên chỉ số CLS"),
        F("GIA_TRI",        "String",  100,  false, "Giá trị kết quả"),
        F("DON_VI_DO",      "String",  50,   false, "Đơn vị đo"),
        F("MO_TA",          "String",  null, false, "Mô tả chi tiết kết quả"),
        F("KET_LUAN",       "String",  null, false, "Kết luận CLS"),
        F("NGAY_KQ",        "String",  12,   false, "Ngày trả kết quả", fmt: "yyyymmddHHMM"),
        F("MA_BS_DOC_KQ",   "String",  255,  false, "Mã bác sĩ đọc kết quả"),
        F("DU_PHONG",       "String",  null, false, "Dự phòng"),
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
