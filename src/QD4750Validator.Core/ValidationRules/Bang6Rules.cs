using FHC.XMLCheckData.Core.Constants;
using FHC.XMLCheckData.Core.Interfaces;
using FHC.XMLCheckData.Core.ValidationRules.Base;

namespace FHC.XMLCheckData.Core.ValidationRules;

public class Bang6Rules : IValidationRuleProvider
{
    public string BangCode => Constants.BangCode.Bang6;

    public List<FieldDefinition> GetFieldDefinitions() =>
    [
        F("MA_LK",                    "String",  100,  true,  "Mã đợt điều trị"),
        F("MA_THE_BHYT",              "String",  null, false, "Mã thẻ BHYT"),
        F("SO_CCCD",                  "String",  15,   false, "Số CCCD/CMND"),
        F("NGAY_SINH",                "String",  12,   false, "Ngày sinh", fmt: "yyyymmddHHMM"),
        F("GIOI_TINH",                "Number",  1,    false, "Giới tính",                    allowed: ["1", "2", "3"]),
        F("DIA_CHI",                  "String",  1024, false, "Địa chỉ"),
        F("MATINH_CU_TRU",            "String",  3,    false, "Mã tỉnh cư trú"),
        F("MAHUYEN_CU_TRU",           "String",  3,    false, "Mã huyện cư trú"),
        F("MAXA_CU_TRU",              "String",  5,    false, "Mã xã cư trú"),
        F("NGAYKD_HIV",               "String",  8,    false, "Ngày khẳng định HIV", fmt: "yyyymmdd"),
        F("NOI_LAY_MAU_XN",           "String",  5,    true,  "Nơi lấy mẫu xét nghiệm"),
        F("NOI_XN_KD",                "String",  5,    true,  "Nơi xét nghiệm khẳng định"),
        F("NOI_BDDT_ARV",             "String",  5,    true,  "Nơi bắt đầu điều trị ARV"),
        F("BDDT_ARV",                 "String",  8,    false, "Ngày bắt đầu điều trị ARV", fmt: "yyyymmdd"),
        F("MA_PHAC_DO_DIEU_TRI_BD",   "String",  200,  false, "Mã phác đồ điều trị ban đầu"),
        F("MA_BAC_PHAC_DO_BD",        "Number",  1,    false, "Mã bậc phác đồ ban đầu",      allowed: ["1", "2", "3"]),
        F("MA_LYDO_DTRI",             "Number",  1,    true,  "Mã lý do điều trị",            allowed: ["1", "2", "3", "4", "5"]),
        F("LOAI_DTRI_LAO",            "Number",  1,    true,  "Loại điều trị lao",            allowed: ["0", "1", "2", "3"]),
        F("SANG_LOC_LAO",             "Number",  1,    true,  "Sàng lọc lao",                 allowed: ["1", "2", "3", "4"]),
        F("PHACDO_DTRI_LAO",          "Number",  2,    false, "Phác đồ điều trị lao"),
        F("NGAYBD_DTRI_LAO",          "String",  8,    false, "Ngày bắt đầu điều trị lao", fmt: "yyyymmdd"),
        F("NGAYKT_DTRI_LAO",          "String",  8,    false, "Ngày kết thúc điều trị lao", fmt: "yyyymmdd"),
        F("KQ_DTRI_LAO",              "Number",  1,    true,  "Kết quả điều trị lao",         allowed: ["1", "2", "3", "4", "5", "6", "7"]),
        F("MA_LYDO_XNTL_VR",          "Number",  1,    false, "Mã lý do xét nghiệm tải lượng vi-rút", allowed: ["1", "2", "3"]),
        F("NGAY_XN_TLVR",             "String",  8,    false, "Ngày xét nghiệm tải lượng vi-rút", fmt: "yyyymmdd"),
        F("KQ_XNTL_VR",               "Number",  1,    false, "Kết quả xét nghiệm tải lượng vi-rút", allowed: ["1", "2", "3", "4", "5"]),
        F("NGAY_KQ_XN_TLVR",          "String",  8,    false, "Ngày kết quả xét nghiệm TLVR", fmt: "yyyymmdd"),
        F("MA_LOAI_BN",               "Number",  1,    true,  "Mã loại bệnh nhân",            allowed: ["1", "2", "3", "4", "5"]),
        F("GIAI_DOAN_LAM_SANG",       "Number",  1,    true,  "Giai đoạn lâm sàng",           allowed: ["1", "2", "3", "4"]),
        F("NHOM_DOI_TUONG",           "Number",  2,    true,  "Nhóm đối tượng"),
        F("MA_TINH_TRANG_DK",         "String",  18,   true,  "Mã tình trạng đăng ký"),
        F("LAN_XN_PCR",               "Number",  1,    false, "Lần xét nghiệm PCR",           allowed: ["1", "2", "3"]),
        F("NGAY_XN_PCR",              "String",  8,    false, "Ngày xét nghiệm PCR", fmt: "yyyymmdd"),
        F("NGAY_KQ_XN_PCR",           "String",  8,    false, "Ngày kết quả xét nghiệm PCR", fmt: "yyyymmdd"),
        F("MA_KQ_XN_PCR",             "Number",  1,    false, "Mã kết quả xét nghiệm PCR",    allowed: ["0", "1"]),
        F("NGAY_NHAN_TT_MANG_THAI",   "String",  8,    false, "Ngày nhận thông tin mang thai", fmt: "yyyymmdd"),
        F("NGAY_BAT_DAU_DT_CTX",      "String",  8,    false, "Ngày bắt đầu điều trị CTX", fmt: "yyyymmdd"),
        F("MA_XU_TRI",                "Number",  1,    true,  "Mã xử trí"),
        F("NGAY_BAT_DAU_XU_TRI",      "String",  8,    false, "Ngày bắt đầu xử trí", fmt: "yyyymmdd"),
        F("NGAY_KET_THUC_XU_TRI",     "String",  8,    false, "Ngày kết thúc xử trí", fmt: "yyyymmdd"),
        F("MA_PHAC_DO_DIEU_TRI",      "String",  200,  true,  "Mã phác đồ điều trị"),
        F("MA_BAC_PHAC_DO",           "Number",  1,    false, "Mã bậc phác đồ",               allowed: ["1", "2", "3"]),
        F("SO_NGAY_CAP_THUOC_ARV",    "Number",  3,    false, "Số ngày cấp thuốc ARV"),
        F("NGAY_CHUYEN_PHAC_DO",      "String",  8,    true,  "Ngày chuyển phác đồ", fmt: "yyyymmdd"),
        F("LY_DO_CHUYEN_PHAC_DO",     "Number",  1,    true,  "Lý do chuyển phác đồ",         allowed: ["1", "2", "3", "4", "5", "6"]),
        F("MA_CSKCB",                 "String",  5,    false, "Mã cơ sở KCB"),
        F("DU_PHONG",                 "String",  null, false, "Dự phòng"),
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
