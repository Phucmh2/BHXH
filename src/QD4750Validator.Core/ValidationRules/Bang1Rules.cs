using FHC.XMLCheckData.Core.Constants;
using FHC.XMLCheckData.Core.Interfaces;
using FHC.XMLCheckData.Core.ValidationRules.Base;

namespace FHC.XMLCheckData.Core.ValidationRules;

public class Bang1Rules : IValidationRuleProvider
{
    public string BangCode => Constants.BangCode.Bang1;

    public List<FieldDefinition> GetFieldDefinitions() =>
    [
        F("MA_LK",              "String",  100,  true,  "Mã đợt điều trị"),
        F("STT",                "Number",  10,   false, "Số thứ tự"),
        F("MA_BN",              "String",  100,  true,  "Mã người bệnh"),
        F("HO_TEN",             "String",  255,  true,  "Họ và tên"),
        F("SO_CCCD",            "String",  15,   false, "Số CCCD/CMND"),
        F("NGAY_SINH",          "String",  12,   true,  "Ngày sinh", fmt: "yyyymmddHHMM"),
        F("GIOI_TINH",          "Number",  1,    true,  "Giới tính", allowed: ["1","2","3"]),
        F("NHOM_MAU",           "String",  10,   false, "Nhóm máu (QĐ 4750)"),
        F("MA_QUOCTICH",        "Number",  3,    true,  "Mã quốc tịch (TT07/2016/TT-BCA)"),
        F("MA_DANTOC",          "Number",  2,    true,  "Mã dân tộc (QĐ 121-TCTK/PPCĐ)"),
        F("MA_NGHE_NGHIEP",     "String",  5,    true,  "Mã nghề nghiệp (QĐ 3176)"),
        F("DIA_CHI",            "String",  1024, true,  "Địa chỉ cư trú"),
        F("MATINH_CU_TRU",      "String",  3,    true,  "Mã tỉnh cư trú (QĐ 124/2004/QĐ-TTg)"),
        F("MAHUYEN_CU_TRU",     "String",  3,    false, "Mã huyện cư trú (không bắt buộc từ TT 3176)"),
        F("MAXA_CU_TRU",        "String",  5,    true,  "Mã xã cư trú"),
        F("DIEN_THOAI",         "String",  15,   false, "Số điện thoại"),
        F("MA_THE_BHYT",        "String",  null, false, "Mã thẻ BHYT (nhiều mã cách dấu \";\")"),
        F("MA_DKBD",            "String",  null, false, "Mã CSKCB đăng ký ban đầu"),
        F("GT_THE_TU",          "String",  null, false, "Ngày thẻ bắt đầu có giá trị", fmt: "yyyymmdd"),
        F("GT_THE_DEN",         "String",  null, false, "Ngày thẻ hết giá trị", fmt: "yyyymmdd"),
        F("NGAY_MIEN_CCT",      "Number",  12,   false, "Ngày miễn cùng chi trả"),
        F("LY_DO_VV",           "String",  null, true,  "Lý do vào viện"),
        F("LY_DO_VNT",          "String",  null, false, "Lý do vào nội trú"),
        F("MA_LY_DO_VNT",       "String",  5,    false, "Mã lý do vào nội trú"),
        F("CHAN_DOAN_VAO",       "String",  null, true,  "Chẩn đoán lúc vào"),
        F("CHAN_DOAN_RV",        "String",  null, true,  "Chẩn đoán ra/về"),
        F("MA_BENH_CHINH",      "String",  7,    true,  "Mã ICD-10 bệnh chính"),
        F("MA_BENH_KT",         "String",  100,  false, "Mã ICD-10 bệnh kèm theo"),
        F("MA_BENH_YHCT",       "String",  255,  false, "Mã bệnh y học cổ truyền"),
        F("MA_PTTT_QT",         "String",  125,  false, "Mã phẫu thuật/thủ thuật quy trình"),
        F("MA_DOITUONG_KCB",    "String",  5,    true,  "Mã đối tượng KCB"),
        F("MA_NOI_DI",          "String",  5,    false, "Mã nơi chuyển đi"),
        F("MA_NOI_DEN",         "String",  5,    false, "Mã nơi chuyển đến"),
        F("MA_TAI_NAN",         "String",  2,    false, "Mã tai nạn"),
        F("NGAY_VAO",           "String",  12,   true,  "Thời điểm vào KCB", fmt: "yyyymmddHHMM"),
        F("NGAY_VAO_NOI_TRU",   "String",  12,   false, "Thời điểm vào nội trú", fmt: "yyyymmddHHMM"),
        F("NGAY_RA",            "String",  12,   true,  "Thời điểm ra viện", fmt: "yyyymmddHHMM"),
        F("GIAY_CHUYEN_TUYEN",  "String",  50,   false, "Số giấy chuyển tuyến"),
        F("SO_NGAY_DTRI",       "Number",  3,    true,  "Số ngày điều trị"),
        F("PP_DIEU_TRI",        "String",  null, false, "Phương pháp điều trị"),
        F("KET_QUA_DTRI",       "Number",  1,    true,  "Kết quả điều trị"),
        F("MA_LOAI_RV",         "Number",  1,    true,  "Mã loại ra viện"),
        F("GHI_CHU",            "String",  null, false, "Ghi chú"),
        F("NGAY_TTOAN",         "String",  12,   false, "Ngày thanh toán", fmt: "yyyymmddHHMM"),
        F("T_THUOC",            "Number",  15,   true,  "Tiền thuốc"),
        F("T_VTYT",             "Number",  15,   true,  "Tiền vật tư y tế"),
        F("T_TONGCHI_BV",       "Number",  15,   true,  "Tổng chi phí BV"),
        F("T_TONGCHI_BH",       "Number",  15,   true,  "Tổng chi phí BHYT chấp nhận"),
        F("T_BNTT",             "Number",  15,   true,  "Tiền bệnh nhân tự trả"),
        F("T_BNCCT",            "Number",  15,   true,  "Tiền bệnh nhân cùng chi trả"),
        F("T_BHTT",             "Number",  15,   true,  "Tiền BHYT thanh toán"),
        F("T_NGUONKHAC",        "Number",  15,   true,  "Tiền nguồn khác"),
        F("T_BHTT_GDV",         "Number",  15,   true,  "Tiền BHYT thanh toán theo giá dịch vụ"),
        F("NAM_QT",             "Number",  4,    true,  "Năm quyết toán"),
        F("THANG_QT",           "Number",  2,    true,  "Tháng quyết toán"),
        F("MA_LOAI_KCB",        "String",  2,    true,  "Mã loại KCB"),
        F("MA_KHOA",            "String",  50,   true,  "Mã khoa điều trị"),
        F("MA_CSKCB",           "String",  5,    true,  "Mã CSKCB"),
        F("MA_KHUVUC",          "String",  2,    false, "Mã khu vực"),
        F("CAN_NANG",           "String",  6,    true,  "Cân nặng (kg)"),
        F("CAN_NANG_CON",       "String",  100,  false, "Cân nặng con (khi sinh)"),
        F("NAM_NAM_LIEN_TUC",   "String",  8,    false, "Ngày đủ 5 năm liên tục đóng BHYT", fmt: "yyyymmdd"),
        F("NGAY_TAI_KHAM",      "String",  50,   false, "Ngày tái khám"),
        F("MA_HSBA",            "String",  100,  true,  "Mã hồ sơ bệnh án"),
        F("MA_TTDV",            "String",  20,   false, "Mã thanh toán dịch vụ"),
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
