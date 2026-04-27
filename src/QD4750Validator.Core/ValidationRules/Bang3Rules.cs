using FHC.XMLCheckData.Core.Constants;
using FHC.XMLCheckData.Core.Interfaces;
using FHC.XMLCheckData.Core.ValidationRules.Base;

namespace FHC.XMLCheckData.Core.ValidationRules;

public class Bang3Rules : IValidationRuleProvider
{
    public string BangCode => Constants.BangCode.Bang3;

    public List<FieldDefinition> GetFieldDefinitions() =>
    [
        F("MA_LK",              "String",  100,  true,  "Mã đợt điều trị"),
        F("STT",                "Number",  10,   true,  "Số thứ tự"),
        F("MA_DICH_VU",         "String",  50,   false, "Mã dịch vụ kỹ thuật"),
        F("MA_PTTT_QT",         "String",  255,  false, "Mã phẫu thuật/thủ thuật quy trình"),
        F("MA_VAT_TU",          "String",  255,  false, "Mã vật tư y tế"),
        F("MA_NHOM",            "Number",  2,    true,  "Mã nhóm DVKT/VTYT"),
        F("GOI_VTYT",           "String",  4,    false, "Gói vật tư y tế"),
        F("TEN_VAT_TU",         "String",  1024, false, "Tên vật tư y tế"),
        F("TEN_DICH_VU",        "String",  1024, false, "Tên dịch vụ kỹ thuật"),
        F("MA_XANG_DAU",        "String",  20,   false, "Mã xăng dầu"),
        F("DON_VI_TINH",        "String",  50,   true,  "Đơn vị tính"),
        F("PHAM_VI",            "Number",  1,    true,  "Phạm vi thanh toán", allowed: ["1","2","3"]),
        F("SO_LUONG",           "Number",  10,   true,  "Số lượng"),
        F("DON_GIA_BV",         "Number",  15,   true,  "Đơn giá theo giá BV"),
        F("DON_GIA_BH",         "Number",  15,   true,  "Đơn giá BHYT chấp nhận"),
        F("TT_THAU",            "String",  100,  false, "Thông tin thầu"),
        F("TYLE_TT_DV",         "Number",  6,    true,  "Tỷ lệ thanh toán dịch vụ (%)"),
        F("TYLE_TT_BH",         "Number",  6,    true,  "Tỷ lệ thanh toán BHYT (%)"),
        F("THANH_TIEN_BV",      "Number",  15,   true,  "Thành tiền theo giá BV"),
        F("THANH_TIEN_BH",      "Number",  15,   true,  "Thành tiền BHYT chấp nhận"),
        F("T_TRANTT",           "Number",  15,   false, "Tiền trần thanh toán"),
        F("MUC_HUONG",          "Number",  6,    true,  "Mức hưởng BHYT (%)"),
        F("T_NGUONKHAC_NSNN",   "Number",  15,   true,  "Tiền nguồn khác — ngân sách nhà nước"),
        F("T_NGUONKHAC_VTNN",   "Number",  15,   true,  "Tiền nguồn khác — viện trợ nước ngoài"),
        F("T_NGUONKHAC_VTTN",   "Number",  15,   true,  "Tiền nguồn khác — viện trợ trong nước"),
        F("T_NGUONKHAC_CL",     "Number",  15,   true,  "Tiền nguồn khác — chênh lệch"),
        F("T_NGUONKHAC",        "Number",  15,   true,  "Tổng tiền nguồn khác"),
        F("T_BNTT",             "Number",  15,   true,  "Tiền bệnh nhân tự trả"),
        F("T_BNCCT",            "Number",  15,   true,  "Tiền bệnh nhân cùng chi trả"),
        F("T_BHTT",             "Number",  15,   true,  "Tiền BHYT thanh toán"),
        F("MA_KHOA",            "String",  20,   true,  "Mã khoa thực hiện"),
        F("MA_GIUONG",          "String",  50,   false, "Mã giường bệnh"),
        F("MA_BAC_SI",          "String",  255,  true,  "Mã bác sĩ chỉ định"),
        F("NGUOI_THUC_HIEN",    "String",  255,  false, "Người thực hiện"),
        F("MA_BENH",            "String",  100,  false, "Mã bệnh liên quan"),
        F("MA_BENH_YHCT",       "String",  255,  false, "Mã bệnh YHCT liên quan"),
        F("NGAY_YL",            "String",  12,   true,  "Ngày ra y lệnh", fmt: "yyyymmddHHMM"),
        F("NGAY_TH_YL",         "String",  12,   false, "Ngày thực hiện y lệnh", fmt: "yyyymmddHHMM"),
        F("NGAY_KQ",            "String",  12,   false, "Ngày trả kết quả",      fmt: "yyyymmddHHMM"),
        F("MA_PTTT",            "Number",  1,    true,  "Mã phẫu thuật/thủ thuật", allowed: ["1","2","3"]),
        F("VET_THUONG_TP",      "Number",  1,    false, "Vết thương, thương tích phần"),
        F("PP_VO_CAM",          "Number",  1,    false, "Phương pháp vô cảm"),
        F("VI_TRI_TH_DVKT",     "Number",  3,    false, "Vị trí thực hiện DVKT"),
        F("MA_MAY",             "String",  1024, false, "Mã máy thực hiện"),
        F("MA_HIEU_SP",         "String",  255,  false, "Mã hiệu sản phẩm/serial VTYT"),
        F("TAI_SU_DUNG",        "Number",  1,    false, "Tái sử dụng VTYT"),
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
