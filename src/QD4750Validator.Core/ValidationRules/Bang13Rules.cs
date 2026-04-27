using FHC.XMLCheckData.Core.Constants;
using FHC.XMLCheckData.Core.Interfaces;
using FHC.XMLCheckData.Core.ValidationRules.Base;

namespace FHC.XMLCheckData.Core.ValidationRules;

public class Bang13Rules : IValidationRuleProvider
{
    public string BangCode => Constants.BangCode.Bang13;

    public List<FieldDefinition> GetFieldDefinitions() =>
    [
        F("MA_LK",               "String",  250,  true,  "Mã đợt điều trị"),
        F("SO_HOSO",             "String",  100,  true,  "Số hồ sơ"),
        F("SO_CHUYENTUYEN",      "String",  100,  true,  "Số chuyển tuyến"),
        F("GIAY_CHUYEN_TUYEN",   "String",  100,  true,  "Giấy chuyển tuyến"),
        F("MA_CSKCB",            "String",  5,    false, "Mã cơ sở KCB"),
        F("MA_NOI_DI",           "String",  5,    false, "Mã nơi đi"),
        F("MA_NOI_DEN",          "String",  5,    false, "Mã nơi đến"),
        F("HO_TEN",              "String",  255,  true,  "Họ tên bệnh nhân"),
        F("NGAY_SINH",           "String",  12,   false, "Ngày sinh", fmt: "yyyymmddHHMM"),
        F("GIOI_TINH",           "Number",  1,    false, "Giới tính",                   allowed: ["1", "2", "3"]),
        F("MA_QUOCTICH",         "String",  3,    false, "Mã quốc tịch"),
        F("MA_DANTOC",           "String",  2,    false, "Mã dân tộc"),
        F("MA_NGHE_NGHIEP",      "String",  5,    false, "Mã nghề nghiệp"),
        F("DIA_CHI",             "String",  1024, false, "Địa chỉ"),
        F("MA_THE_BHYT",         "String",  200,  false, "Mã thẻ BHYT"),
        F("GT_THE_DEN",          "String",  200,  false, "Giá trị thẻ đến ngày"),
        F("NGAY_VAO",            "String",  12,   false, "Ngày vào", fmt: "yyyymmddHHMM"),
        F("NGAY_VAO_NOI_TRU",    "String",  12,   false, "Ngày vào nội trú", fmt: "yyyymmddHHMM"),
        F("NGAY_RA",             "String",  12,   false, "Ngày ra", fmt: "yyyymmddHHMM"),
        F("DAU_HIEU_LS",         "String",  4000, true,  "Dấu hiệu lâm sàng"),
        F("CHAN_DOAN_RV",        "String",  4000, false, "Chẩn đoán ra viện"),
        F("QT_BENHLY",           "String",  4000, true,  "Quá trình bệnh lý"),
        F("TOMTAT_KQ",           "String",  4000, false, "Tóm tắt kết quả"),
        F("PP_DIEUTRI",          "String",  4000, false, "Phương pháp điều trị"),
        F("MA_BENH_CHINH",       "String",  50,   false, "Mã bệnh chính (ICD-10)"),
        F("MA_BENH_KT",          "String",  200,  false, "Mã bệnh kèm theo"),
        F("MA_BENH_YHCT",        "String",  255,  false, "Mã bệnh y học cổ truyền"),
        F("TEN_DICH_VU",         "String",  1024, true,  "Tên dịch vụ"),
        F("TEN_THUOC",           "String",  1024, false, "Tên thuốc"),
        F("PP_DIEU_TRI",         "String",  4000, false, "Phương pháp điều trị (chi tiết)"),
        F("MA_LOAI_RV",          "Number",  1,    false, "Mã loại ra viện"),
        F("MA_LYDO_CT",          "Number",  1,    true,  "Mã lý do chuyển tuyến",       allowed: ["1", "2", "3"]),
        F("HUONG_DIEU_TRI",      "String",  4000, true,  "Hướng điều trị"),
        F("PHUONGTIEN_VC",       "String",  255,  true,  "Phương tiện vận chuyển"),
        F("HOTEN_NGUOI_HT",      "String",  255,  false, "Họ tên người hộ tống"),
        F("CHUCDANH_NGUOI_HT",   "String",  255,  false, "Chức danh người hộ tống"),
        F("MA_BAC_SI",           "String",  255,  true,  "Mã bác sĩ"),
        F("MA_TTDV",             "String",  20,   true,  "Mã tổ chức/đơn vị"),
        F("DU_PHONG",            "String",  4000, false, "Dự phòng"),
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
