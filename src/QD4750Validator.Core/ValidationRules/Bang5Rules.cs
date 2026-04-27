using FHC.XMLCheckData.Core.Constants;
using FHC.XMLCheckData.Core.Interfaces;
using FHC.XMLCheckData.Core.ValidationRules.Base;

namespace FHC.XMLCheckData.Core.ValidationRules;

public class Bang5Rules : IValidationRuleProvider
{
    public string BangCode => Constants.BangCode.Bang5;

    public List<FieldDefinition> GetFieldDefinitions() =>
    [
        F("MA_LK",              "String",  100,  true,  "Mã đợt điều trị"),
        F("STT",                "Number",  10,   true,  "Số thứ tự"),
        F("DIEN_BIEN_LS",       "String",  null, true,  "Diễn biến lâm sàng"),
        F("GIAI_DOAN_BENH",     "String",  null, false, "Giai đoạn bệnh"),
        F("HOI_CHAN",            "String",  null, false, "Nội dung hội chẩn"),
        F("PHAU_THUAT",         "String",  null, false, "Thông tin phẫu thuật/thủ thuật"),
        F("THOI_DIEM_DBLS",     "String",  12,   true,  "Thời điểm ghi diễn biến lâm sàng", fmt: "yyyymmddHHMM"),
        F("NGUOI_THUC_HIEN",    "String",  255,  true,  "Người thực hiện/ghi nhận"),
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
