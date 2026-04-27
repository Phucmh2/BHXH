using FHC.XMLCheckData.Core.Constants;
using FHC.XMLCheckData.Core.Interfaces;
using FHC.XMLCheckData.Core.ValidationRules.Base;

namespace FHC.XMLCheckData.Core.ValidationRules;

public class Bang2Rules : IValidationRuleProvider
{
    public string BangCode => Constants.BangCode.Bang2;

    public List<FieldDefinition> GetFieldDefinitions() =>
    [
        F("MA_LK",                  "String",  100,  true,  "Mã đợt điều trị"),
        F("STT",                    "Number",  10,   true,  "Số thứ tự"),
        F("MA_THUOC",               "String",  255,  true,  "Mã hoạt chất/thuốc"),
        F("MA_PP_CHEBIEN",          "String",  255,  false, "Mã phương pháp chế biến"),
        F("MA_CSKCB_THUOC",         "String",  10,   false, "Mã CSKCB cung cấp thuốc"),
        F("MA_NHOM",                "Number",  2,    true,  "Mã nhóm thuốc"),
        F("TEN_THUOC",              "String",  1024, true,  "Tên thuốc"),
        F("DON_VI_TINH",            "String",  50,   true,  "Đơn vị tính"),
        F("HAM_LUONG",              "String",  1024, false, "Hàm lượng/nồng độ"),
        F("DUONG_DUNG",             "String",  4,    false, "Đường dùng"),
        F("DANG_BAO_CHE",           "String",  1024, false, "Dạng bào chế"),
        F("LIEU_DUNG",              "String",  1024, true,  "Liều dùng"),
        F("CACH_DUNG",              "String",  1024, false, "Cách dùng"),
        F("SO_DANG_KY",             "String",  255,  false, "Số đăng ký lưu hành"),
        F("TT_THAU",                "String",  50,   false, "Thông tin thầu"),
        F("PHAM_VI",                "Number",  1,    true,  "Phạm vi thanh toán", allowed: ["1","2","3"]),
        F("TYLE_TT_BH",             "Number",  6,    true,  "Tỷ lệ thanh toán BHYT (%)"),
        F("SO_LUONG",               "Number",  10,   true,  "Số lượng"),
        F("DON_GIA",                "Number",  15,   true,  "Đơn giá"),
        F("THANH_TIEN_BV",          "Number",  15,   true,  "Thành tiền theo giá BV"),
        F("THANH_TIEN_BH",          "Number",  15,   true,  "Thành tiền BHYT chấp nhận"),
        F("T_NGUONKHAC_NSNN",       "Number",  15,   true,  "Tiền nguồn khác — ngân sách nhà nước"),
        F("T_NGUONKHAC_VTNN",       "Number",  15,   true,  "Tiền nguồn khác — viện trợ nước ngoài"),
        F("T_NGUONKHAC_VTTN",       "Number",  15,   true,  "Tiền nguồn khác — viện trợ trong nước"),
        F("T_NGUONKHAC_CL",         "Number",  15,   true,  "Tiền nguồn khác — chênh lệch"),
        F("T_NGUONKHAC",            "Number",  15,   true,  "Tổng tiền nguồn khác"),
        F("MUC_HUONG",              "Number",  6,    true,  "Mức hưởng BHYT (%)"),
        F("T_BNTT",                 "Number",  15,   true,  "Tiền bệnh nhân tự trả"),
        F("T_BNCCT",                "Number",  15,   true,  "Tiền bệnh nhân cùng chi trả"),
        F("T_BHTT",                 "Number",  15,   true,  "Tiền BHYT thanh toán"),
        F("MA_KHOA",                "String",  15,   true,  "Mã khoa chỉ định"),
        F("MA_BAC_SI",              "String",  255,  false, "Mã bác sĩ chỉ định"),
        F("MA_DICH_VU",             "String",  255,  false, "Mã dịch vụ liên quan"),
        F("NGAY_YL",                "String",  12,   true,  "Ngày ra y lệnh", fmt: "yyyymmddHHMM"),
        F("NGAY_TH_YL",             "String",  12,   false, "Ngày thực hiện y lệnh", fmt: "yyyymmddHHMM"),
        F("MA_PTTT",                "Number",  1,    true,  "Mã phẫu thuật/thủ thuật liên quan", allowed: ["1","2","3"]),
        F("NGUON_CTRA",             "Number",  1,    true,  "Nguồn chi trả", allowed: ["1","2","3","4"]),
        F("VET_THUONG_TP",          "Number",  1,    false, "Vết thương, thương tích phần"),
        F("DU_PHONG",               "String",  null, false, "Dự phòng"),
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
