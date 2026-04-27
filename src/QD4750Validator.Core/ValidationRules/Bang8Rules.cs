using FHC.XMLCheckData.Core.Constants;
using FHC.XMLCheckData.Core.Interfaces;
using FHC.XMLCheckData.Core.ValidationRules.Base;

namespace FHC.XMLCheckData.Core.ValidationRules;

public class Bang8Rules : IValidationRuleProvider
{
    public string BangCode => Constants.BangCode.Bang8;

    public List<FieldDefinition> GetFieldDefinitions() =>
    [
        F("MA_LK",          "String",  100,  true,  "Mã đợt điều trị"),
        F("MA_LOAI_KCB",    "String",  2,    true,  "Mã loại KCB",               allowed: ["01","02","03","04","05","06","07","08","09"]),
        F("HO_TEN_CHA",     "String",  255,  false, "Họ tên cha"),
        F("HO_TEN_ME",      "String",  255,  false, "Họ tên mẹ"),
        F("NGUOI_GIAM_HO",  "String",  255,  false, "Người giám hộ"),
        F("DON_VI",         "String",  1024, false, "Đơn vị công tác"),
        F("NGAY_VAO",       "String",  12,   true,  "Ngày vào viện",             fmt: "yyyymmddHHMM"),
        F("NGAY_RA",        "String",  12,   true,  "Ngày ra viện",              fmt: "yyyymmddHHMM"),
        F("CHAN_DOAN_VAO",  "String",  null, true,  "Chẩn đoán vào viện"),
        F("CHAN_DOAN_RV",   "String",  null, true,  "Chẩn đoán ra viện"),
        F("QT_BENHLY",      "String",  null, true,  "Quá trình bệnh lý"),
        F("TOMTAT_KQ",      "String",  null, true,  "Tóm tắt kết quả điều trị"),
        F("PP_DIEUTRI",     "String",  null, true,  "Phương pháp điều trị"),
        F("NGAY_SINHCON",   "String",  8,    false, "Ngày sinh con",             fmt: "yyyymmdd"),
        F("NGAY_CONCHET",   "String",  8,    false, "Ngày con chết",             fmt: "yyyymmdd"),
        F("SO_CONCHET",     "Number",  2,    false, "Số con chết"),
        F("KET_QUA_DTRI",   "Number",  1,    true,  "Kết quả điều trị",          allowed: ["1", "2", "3", "4", "5", "6", "7"]),
        F("GHI_CHU",        "String",  null, false, "Ghi chú"),
        F("MA_TTDV",        "String",  20,   true,  "Mã thực thể dịch vụ"),
        F("NGAY_CT",        "String",  8,    true,  "Ngày chứng từ",             fmt: "yyyymmdd"),
        F("MA_THE_TAM",     "String",  15,   false, "Mã thẻ tạm"),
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
