using FHC.XMLCheckData.Core.Constants;
using FHC.XMLCheckData.Core.Interfaces;
using FHC.XMLCheckData.Core.ValidationRules.Base;

namespace FHC.XMLCheckData.Core.ValidationRules;

public class Bang12Rules : IValidationRuleProvider
{
    public string BangCode => Constants.BangCode.Bang12;

    public List<FieldDefinition> GetFieldDefinitions() =>
    [
        F("NGUOI_CHU_TRI",       "String",  255,  true,  "Người chủ trì hội đồng giám định"),
        F("CHUC_VU",             "Number",  1,    true,  "Chức vụ người chủ trì",     allowed: ["1", "2"]),
        F("NGAY_HOP",            "String",  8,    true,  "Ngày họp hội đồng giám định", fmt: "yyyymmdd"),
        F("HO_TEN",              "String",  255,  true,  "Họ tên người được giám định"),
        F("NGAY_SINH",           "String",  8,    true,  "Ngày sinh", fmt: "yyyymmdd"),
        F("SO_CCCD",             "String",  15,   true,  "Số CCCD/CMND"),
        F("NGAY_CAP_CCCD",       "String",  8,    true,  "Ngày cấp CCCD/CMND", fmt: "yyyymmdd"),
        F("NOI_CAP_CCCD",        "String",  1024, true,  "Nơi cấp CCCD/CMND"),
        F("DIA_CHI",             "String",  1024, true,  "Địa chỉ"),
        F("MATINH_CU_TRU",       "String",  3,    true,  "Mã tỉnh cư trú"),
        F("MAHUYEN_CU_TRU",      "String",  3,    true,  "Mã huyện cư trú"),
        F("MAXA_CU_TRU",         "String",  5,    true,  "Mã xã cư trú"),
        F("MA_BHXH",             "Number",  10,   true,  "Mã số BHXH"),
        F("MA_THE_BHYT",         "String",  15,   false, "Mã thẻ BHYT"),
        F("NGHE_NGHIEP",         "String",  100,  false, "Nghề nghiệp"),
        F("DIEN_THOAI",          "String",  15,   true,  "Số điện thoại"),
        F("MA_DOI_TUONG",        "String",  20,   true,  "Mã đối tượng"),
        F("KHAM_GIAM_DINH",      "Number",  1,    true,  "Loại khám giám định",        allowed: ["1", "2", "3", "4", "5", "6", "7", "8"]),
        F("SO_BIEN_BAN",         "String",  200,  true,  "Số biên bản giám định"),
        F("TYLE_TTCT_CU",        "Number",  3,    false, "Tỷ lệ tổn thương cơ thể cũ (%)"),
        F("DANG_HUONG_CHE_DO",   "String",  3,    false, "Đang hưởng chế độ"),
        F("NGAY_CHUNG_TU",       "String",  8,    true,  "Ngày chứng từ", fmt: "yyyymmdd"),
        F("SO_GIAY_GIOI_THIEU",  "String",  200,  true,  "Số giấy giới thiệu"),
        F("NGAY_DE_NGHI",        "String",  8,    true,  "Ngày đề nghị giám định", fmt: "yyyymmdd"),
        F("MA_DONVI",            "String",  200,  true,  "Mã đơn vị đề nghị"),
        F("GIOI_THIEU_CUA",      "String",  1024, true,  "Giới thiệu của cơ quan/đơn vị"),
        F("KET_QUA_KHAM",        "String",  null, true,  "Kết quả khám giám định"),
        F("SO_VAN_BAN_CAN_CU",   "String",  200,  true,  "Số văn bản căn cứ"),
        F("TYLE_TTCT_MOI",       "Number",  3,    true,  "Tỷ lệ tổn thương cơ thể mới (%)"),
        F("TONG_TYLE_TTCT",      "Number",  3,    true,  "Tổng tỷ lệ tổn thương cơ thể (%)"),
        F("DANG_KHUYETTAT",      "Number",  1,    false, "Dạng khuyết tật",            allowed: ["1", "2", "3", "4", "5", "6"]),
        F("MUC_DO_KHUYETTAT",    "Number",  1,    false, "Mức độ khuyết tật",          allowed: ["1", "2", "3", "4"]),
        F("DE_NGHI",             "String",  null, true,  "Đề nghị của hội đồng giám định"),
        F("DUOC_XACDINH",        "String",  null, true,  "Được xác định"),
        F("DU_PHONG",            "String",  null, false, "Dự phòng"),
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
