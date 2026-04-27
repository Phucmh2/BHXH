# CLAUDE.md — Hệ Thống Kiểm Tra Dữ Liệu XML BHYT (QĐ 4750/BYT)

## Tổng Quan Dự Án

**Tên hệ thống:** QD4750 Validator — Hệ Thống Kiểm Tra Dữ Liệu KCB BHYT  
**Phiên bản:** 1.0.0  
**Căn cứ pháp lý:** Quyết định 130/QĐ-BYT, Quyết định 4750/QĐ-BYT, Quyết định 3176/QĐ-BYT  
**Mục đích:** WebApp kiểm tra tính đúng đắn của dữ liệu khám chữa bệnh BHYT theo QĐ 4750 — bao gồm Bảng Check-in và Bảng 1 đến XML14 (13 bảng thực hiện). Hệ thống nhận dữ liệu đầu vào từ **3 nguồn**: file Excel, file XML, hoặc Stored Procedure từ database server. Kiểm tra 2 loại: **(1) cấu trúc bảng** (đủ field, đúng tên) và **(2) định dạng/giá trị từng field** theo quy định.

---

## Stack Công Nghệ

| Thành phần | Công nghệ |
|---|---|
| Backend | ASP.NET Core 8 MVC + Razor Pages |
| ORM | Entity Framework Core 8 (chỉ cho DB nội bộ) |
| Database nội bộ | SQL Server 2022 (lưu lịch sử kiểm tra, config) |
| DB nguồn dữ liệu | SQL Server (kết nối qua SP — cấu hình riêng) |
| Authentication | ASP.NET Core Identity + JWT |
| UI Framework | Bootstrap 5.3 |
| Icons | Font Awesome 6 |
| Charts | Chart.js |
| DataTable | DataTables.js |
| Password Hash | BCrypt.Net-Next |
| Excel đọc | ClosedXML / EPPlus |
| XML parse | System.Xml.Linq (XDocument) |
| Config | Microsoft.Extensions.Configuration + JSON |
| Export báo cáo | ClosedXML (Excel), iTextSharp (PDF) |

---

## Cấu Trúc Solution

```
QD4750Validator/
├── QD4750Validator.sln
├── src/
│   ├── QD4750Validator.Web/                  # ASP.NET Core 8 MVC
│   │   ├── Controllers/
│   │   │   ├── AccountController.cs
│   │   │   ├── HomeController.cs             # Dashboard
│   │   │   ├── ValidatorController.cs        # Điều phối kiểm tra
│   │   │   ├── DataSourceController.cs       # Cấu hình nguồn dữ liệu
│   │   │   ├── KetQuaController.cs           # Xem kết quả kiểm tra
│   │   │   ├── LichSuController.cs           # Lịch sử các lần kiểm tra
│   │   │   ├── CauHinhController.cs          # Quản lý cấu hình SP
│   │   │   ├── BaoCaoController.cs           # Xuất báo cáo
│   │   │   └── UserController.cs
│   │   ├── Views/
│   │   │   ├── Account/
│   │   │   │   ├── Login.cshtml
│   │   │   │   └── ChangePassword.cshtml
│   │   │   ├── Home/
│   │   │   │   └── Index.cshtml              # Dashboard tổng quan
│   │   │   ├── Validator/
│   │   │   │   ├── Index.cshtml              # Trang chọn nguồn & chạy check
│   │   │   │   ├── UploadExcel.cshtml        # Upload file Excel
│   │   │   │   ├── UploadXml.cshtml          # Upload file XML
│   │   │   │   └── ChonStoredProc.cshtml     # Chọn bảng + gọi SP
│   │   │   ├── KetQua/
│   │   │   │   ├── Index.cshtml              # Bảng kết quả tổng hợp
│   │   │   │   ├── ChiTiet.cshtml            # Chi tiết lỗi từng field
│   │   │   │   └── _BangLoi.cshtml           # Partial: danh sách lỗi
│   │   │   ├── CauHinh/
│   │   │   │   ├── StoredProc.cshtml         # Cấu hình tên SP theo bảng
│   │   │   │   └── KetNoi.cshtml             # Cấu hình connection string
│   │   │   ├── LichSu/
│   │   │   │   └── Index.cshtml
│   │   │   ├── BaoCao/
│   │   │   │   └── Index.cshtml
│   │   │   └── Shared/
│   │   │       ├── _Layout.cshtml
│   │   │       ├── _LoginLayout.cshtml
│   │   │       ├── _Sidebar.cshtml
│   │   │       ├── _Header.cshtml
│   │   │       └── _Notification.cshtml
│   │   ├── wwwroot/
│   │   │   ├── css/app.css
│   │   │   ├── js/app.js
│   │   │   └── upload/                       # Thư mục lưu file tạm
│   │   ├── Program.cs
│   │   ├── appsettings.json                  # Cấu hình hệ thống
│   │   └── datasource-config.json            # Cấu hình SP từng bảng
│   │
│   └── QD4750Validator.Core/                 # Business Logic
│       ├── Constants/
│       │   └── BangXmlConstants.cs           # Tên field, tên bảng
│       ├── Entities/                         # DB nội bộ
│       ├── Interfaces/
│       │   ├── IDataSourceAdapter.cs
│       │   ├── IValidationEngine.cs
│       │   └── IValidationRuleProvider.cs
│       ├── Adapters/                         # Đọc dữ liệu từ 3 nguồn
│       │   ├── ExcelDataAdapter.cs
│       │   ├── XmlDataAdapter.cs
│       │   └── StoredProcAdapter.cs
│       ├── ValidationRules/                  # Rule từng bảng
│       │   ├── Base/
│       │   │   ├── FieldRule.cs
│       │   │   └── ValidationResult.cs
│       │   ├── CheckInRules.cs
│       │   ├── Bang1Rules.cs
│       │   ├── Bang2Rules.cs
│       │   ├── Bang3Rules.cs
│       │   ├── Bang4Rules.cs
│       │   ├── Bang5Rules.cs
│       │   ├── Bang7Rules.cs
│       │   ├── Bang8Rules.cs
│       │   ├── Bang9Rules.cs
│       │   ├── Bang10Rules.cs
│       │   ├── Bang11Rules.cs
│       │   ├── XML13Rules.cs
│       │   └── XML14Rules.cs
│       ├── Services/
│       │   ├── ValidationOrchestrator.cs     # Điều phối toàn bộ quá trình
│       │   ├── StructureValidator.cs         # Kiểm tra cấu trúc bảng
│       │   ├── DataFormatValidator.cs        # Kiểm tra định dạng field
│       │   ├── DataSourceConfigService.cs    # Đọc config SP
│       │   └── ReportService.cs             # Tổng hợp & xuất báo cáo
│       └── Helpers/
│           ├── DateTimeHelper.cs             # Validate yyyymmddHHMM
│           └── BhytCardHelper.cs            # Validate mã thẻ BHYT
```

---

## Cấu Hình Nguồn Dữ Liệu (datasource-config.json)

File cấu hình riêng cho tên Stored Procedure của từng bảng. Người dùng có thể chỉnh sửa trực tiếp trên UI hoặc trong file.

```json
{
  "DataSourceConfig": {
    "StoredProcedure": {
      "ConnectionString": "Server=SERVER_IP;Database=HIS_DB;User Id=sa;Password=xxx;TrustServerCertificate=True;",
      "CommandTimeoutSeconds": 120,
      "Tables": {
        "CheckIn":  "sp_export_checkin_qd4750",
        "Bang1":    "sp_export_bang1_tong_hop",
        "Bang2":    "sp_export_bang2_thuoc",
        "Bang3":    "sp_export_bang3_dvkt_vtyt",
        "Bang4":    "sp_export_bang4_cls",
        "Bang5":    "sp_export_bang5_lam_sang",
        "Bang7":    "sp_export_bang7_giay_ra_vien",
        "Bang8":    "sp_export_bang8_tom_tat_hsba",
        "Bang9":    "sp_export_bang9_chung_sinh",
        "Bang10":   "sp_export_bang10_duong_thai",
        "Bang11":   "sp_export_bang11_bhxh",
        "XML13":    "sp_export_xml13_chuyen_tuyen",
        "XML14":    "sp_export_xml14_giay_hen"
      },
      "Parameters": {
        "TuNgay":  "@TuNgay",
        "DenNgay": "@DenNgay",
        "MaBV":    "@MaBV"
      }
    }
  }
}
```

> **Lưu ý:** Tên SP, tên tham số, connection string đều có thể thay đổi trên màn hình **Cấu hình → Stored Procedure** mà không cần sửa code.

---

## Các Bảng Cần Kiểm Tra

| Bảng | Tên | Thực hiện | Sheet gốc |
|---|---|---|---|
| Check-in | Trạng thái KCB | Có | Bang Check-in |
| Bảng 1 | Tổng hợp KCB | Có | Bang 1_Tong hop |
| Bảng 2 | Chi tiết thuốc | Có | Bang 2_Thuoc |
| Bảng 3 | Chi tiết DVKT & VTYT | Có | Bang 3_DVKT, VTYT |
| Bảng 4 | Chi tiết dịch vụ CLS | Có | Bang 4_Dich vu CLS |
| Bảng 5 | Diễn biến lâm sàng | Có | Bang 5_Dien bien lam sang |
| Bảng 6 | HIV/AIDS | **Không** | — |
| Bảng 7 | Giấy ra viện | Có | Bang 7_Giay ra vien |
| Bảng 8 | Tóm tắt HSBA | Có | Bang 8_Tom tat HSBA |
| Bảng 9 | Giấy chứng sinh | Có | Bang 9_Giay chung sinh |
| Bảng 10 | Nghỉ dưỡng thai | Có | Bang 10_Giay nghi duong thai |
| Bảng 11 | Nghỉ việc hưởng BHXH | Có | Bang 11_Giay nghi huong BHXH |
| Bảng 12 | Giám định y khoa | **Không** | — |
| XML13 | Giấy chuyển tuyến | Có | XML13 |
| XML14 | Giấy hẹn khám lại | Có | XML14_Chi tieu Giay Hen |
| XML15 | Chi tiết điều trị lao | **Không** | — |

---

## Kiến Trúc Validation Engine

### Luồng Xử Lý Tổng Quát

```
Người dùng chọn:
  [Excel] → ExcelDataAdapter  ─┐
  [XML]   → XmlDataAdapter    ─┼─→ IDataTable (chuẩn hoá) → ValidationOrchestrator
  [SP]    → StoredProcAdapter ─┘
                                         │
                          ┌──────────────┴──────────────┐
                          ▼                              ▼
                 StructureValidator             DataFormatValidator
               (kiểm tra cấu trúc)           (kiểm tra từng field)
                          │                              │
                          └──────────────┬──────────────┘
                                         ▼
                                  ValidationResult
                              (danh sách lỗi + cảnh báo)
                                         │
                                  ReportService
                              (HTML / Excel / PDF)
```

### 2 Loại Kiểm Tra

#### Loại 1: Kiểm Tra Cấu Trúc Bảng (StructureValidator)
- Có đủ tất cả field bắt buộc không?
- Tên field có đúng theo chuẩn QĐ 4750 không? (phân biệt hoa thường)
- Field thừa (không có trong chuẩn) — cảnh báo, không lỗi

#### Loại 2: Kiểm Tra Định Dạng & Giá Trị (DataFormatValidator)
Mỗi field được kiểm tra theo rule sau:

| Loại rule | Mô tả | Ví dụ |
|---|---|---|
| `Required` | Field bắt buộc không được trống | `MA_LK`, `MA_BN` |
| `MaxLength` | Độ dài tối đa | `MA_LK` ≤ 100 ký tự |
| `DataType` | Kiểu dữ liệu (String/Number) | `GIOI_TINH` phải là số |
| `DateTimeFormat` | Định dạng ngày giờ | `NGAY_VAO` → `yyyymmddHHMM` (12 ký tự) |
| `DateFormat` | Định dạng ngày | `GT_THE_TU` → `yyyymmdd` (8 ký tự) |
| `AllowedValues` | Tập giá trị hợp lệ | `GIOI_TINH` ∈ {1, 2, 3} |
| `Regex` | Biểu thức chính quy | `MA_THE_BHYT` = 15 ký tự mỗi mã |
| `ConditionalRequired` | Bắt buộc theo điều kiện | `SO_LUU_TRU` bắt buộc khi là IPD |
| `CrossField` | Ràng buộc chéo giữa fields | `NGAY_RA` ≥ `NGAY_VAO` |

---

## Database Nội Bộ (SQL Server 2022)

Chỉ lưu lịch sử kiểm tra và cấu hình — **không** lưu dữ liệu y tế của bệnh nhân.

```sql
-- Phiên kiểm tra
PhienKiemTra (
    Id           uniqueidentifier PK,
    TenPhien     nvarchar(200),
    NguonDuLieu  varchar(20),     -- 'EXCEL' | 'XML' | 'STORED_PROC'
    TenFile      nvarchar(500),   -- null nếu là SP
    TuNgay       date,            -- tham số lọc (dùng cho SP)
    DenNgay      date,
    MaBV         varchar(10),
    TrangThai    varchar(20),     -- 'DANG_CHAY' | 'HOAN_THANH' | 'LOI'
    NgayTao      datetime2,
    NguoiTao     nvarchar(100),
    ThoiGianChay int              -- milliseconds
)

-- Kết quả tổng hợp mỗi bảng trong 1 phiên
KetQuaBang (
    Id           uniqueidentifier PK,
    PhienId      uniqueidentifier FK,
    TenBang      varchar(20),     -- 'CHECK_IN' | 'BANG1' | ... | 'XML14'
    TongDong     int,
    SoDongLoi    int,
    SoDongCanhBao int,
    SoLoiCauTruc int,
    SoLoiDuLieu  int,
    TrangThai    varchar(20)      -- 'PASS' | 'FAIL' | 'WARNING'
)

-- Chi tiết từng lỗi
ChiTietLoi (
    Id           uniqueidentifier PK,
    KetQuaBangId uniqueidentifier FK,
    LoaiKiemTra  varchar(20),     -- 'CAU_TRUC' | 'DINH_DANG'
    MucDo        varchar(10),     -- 'LOI' | 'CANH_BAO'
    SoDong       int,             -- số dòng trong dữ liệu gốc
    TenField     varchar(100),
    GiaTriHienTai nvarchar(max),
    MoTaLoi      nvarchar(500),
    QuyTac       varchar(100)     -- tên rule vi phạm
)

-- Cấu hình SP (lưu thêm vào DB, đồng bộ với datasource-config.json)
CauHinhStoredProc (
    TenBang      varchar(20) PK,
    TenSP        nvarchar(200),
    MoTa         nvarchar(500),
    UpdatedAt    datetime2,
    UpdatedBy    nvarchar(100)
)

-- Người dùng & phân quyền
Users (Id, UserName, Email, PasswordHash, FullName, IsActive, CreatedAt)
Roles (Id, Name, Description)
```

---

## Validation Rules Từng Bảng

### Bảng Check-in (26 field)

| Field | Bắt buộc | Kiểu | Kích thước | Rule bổ sung |
|---|---|---|---|---|
| MA_LK | x | String | 100 | OPD=SoTiepNhan, IPD=SoBenhAn |
| STT | x | Number | 10 | Tăng dần từ 1 |
| MA_BN | x | String | 100 | |
| HO_TEN | x | String | 255 | |
| SO_CCCD | | Number | 15 | 9 số (CMND) hoặc 12 số (CCCD) |
| NGAY_SINH | x | String | 12 | Format `yyyymmddHHMM` |
| GIOI_TINH | x | Number | 1 | ∈ {1, 2, 3} |
| MA_THE_BHYT | | String | 15 | Mỗi mã 15 ký tự, nhiều mã cách ";" |
| MA_DKBD | | String | 5 | 5 ký tự |
| GT_THE_TU | | String | 8 | Format `yyyymmdd` |
| GT_THE_DEN | | String | 8 | Format `yyyymmdd`, ≥ GT_THE_TU |
| MA_DOITUONG_KCB | x | Number | 1 | Theo bảng MA_DOITUONG_KCB |
| NGAY_VAO | x | String | 12 | Format `yyyymmddHHMM` |
| NGAY_VAO_NOI_TRU | | String | 12 | Format `yyyymmddHHMM`, ≥ NGAY_VAO |
| LY_DO_VNT | | String | n | |
| MA_LY_DO_VNT | | String | 5 | Chưa bắt buộc |
| MA_LOAI_KCB | x | Number | 2 | ∈ {01,02,03,05,08,09} |
| MA_CSKCB | x | String | 5 | 5 ký tự |
| MA_DICH_VU | x | String | 50 | |
| TEN_DICH_VU | x | String | 1024 | |
| MA_THUOC | | String | 255 | Bắt buộc nếu chi phí đầu tiên là thuốc |
| TEN_THUOC | | String | 1024 | |
| MA_VAT_TU | | String | 255 | Bắt buộc nếu chi phí đầu tiên là VTYT |
| TEN_VAT_TU | | String | 1024 | |
| NGAY_YL | x | String | 12 | Format `yyyymmddHHMM` |
| DU_PHONG | | String | n | Thường để trống |

### Bảng 1 — Tổng Hợp KCB (field bổ sung so với Check-in)

| Field | Bắt buộc | Kiểu | Kích thước | Rule bổ sung |
|---|---|---|---|---|
| NHOM_MAU | | String | n | QĐ 4750 — để trống nếu không có |
| MA_QUOCTICH | x | Number | 3 | Theo TT 07/2016/TT-BCA |
| MA_DANTOC | x | Number | 2 | Theo QĐ 121-TCTK/PPCĐ |
| MA_NGHE_NGHIEP | x | Number | 2 | 2 ký tự (QĐ 3176) |
| DIA_CHI | x | String | 1024 | |
| MATINH_CU_TRU | x | String | 3 | Theo QĐ 124/2004/QĐ-TTg |
| MAHUYEN_CU_TRU | x | String | 3 | |
| MAXA_CU_TRU | x | String | 5 | |
| DIEN_THOAI | | Number | 15 | |
| NGAY_MIEN_CCT | | String | 12 | Format `yyyymmdd` hoặc `yyyymmddHHMM` |
| LY_DO_VV | x | String | n | Bắt buộc |
| LY_DO_VNT | | String | n | |
| MA_LY_DO_VNT | | String | 5 | Chưa bắt buộc |
| CHAN_DOAN_VAO | x | String | n | |
| CHAN_DOAN_RV | x | String | n | |
| MA_BENH_CHINH | | String | 7 | Mã ICD-10 |
| NGAY_RA | | String | 12 | Format `yyyymmddHHMM`, ≥ NGAY_VAO |
| *(... toàn bộ field Bảng 1 theo QĐ 130)* | | | | |

### Bảng 7 — Giấy Ra Viện

> Chỉ áp dụng hồ sơ nội trú (IPD). Nếu dữ liệu chứa bản ghi của OPD/CC → lỗi nghiệp vụ.

| Field | Bắt buộc | Rule |
|---|---|---|
| MA_LK | x | Phải tồn tại trong Bảng 1 |
| SO_LUU_TRU | x | Số HSBA |
| MA_YTE | x | = MA_BN trong Bảng 1 |
| MA_KHOA_RV | x | |
| NGAY_VAO | x | Format `yyyymmddHHMM` |
| NGAY_RA | x | Format `yyyymmddHHMM`, > NGAY_VAO |
| *(... toàn bộ field Bảng 7)* | | |

*(Tương tự cho Bảng 2–5, 8–11, XML13–14 — rules chi tiết định nghĩa trong file `*Rules.cs` tương ứng)*

---

## Chức Năng Nghiệp Vụ Chi Tiết

### 1. Kiểm Tra Từ File Excel

- Upload 1 hoặc nhiều file `.xlsx` / `.xls`
- Mỗi file có thể chứa 1 hoặc nhiều sheet (mỗi sheet = 1 bảng)
- Sheet name mapping: tự động nhận dạng theo tên (`Bang 1_Tong hop`, `Bang 2_Thuoc`...) hoặc cho user ánh xạ thủ công
- Dòng header tự động phát hiện (hỗ trợ header không ở dòng 1)
- Bỏ qua dòng trống / dòng comment

### 2. Kiểm Tra Từ File XML

- Upload file `.xml` theo cấu trúc chuẩn QĐ 130/4750
- Tự động phân tích node → bảng tương ứng
- Validate XML well-formed trước khi kiểm tra nội dung
- Hỗ trợ XML gộp nhiều bảng hoặc từng file XML riêng cho mỗi bảng

### 3. Kiểm Tra Từ Stored Procedure

- Chọn bảng cần kiểm tra (checkbox, có thể chọn nhiều)
- Nhập tham số: Từ ngày, Đến ngày, Mã BV
- Gọi SP tương ứng theo cấu hình trong `datasource-config.json`
- Timeout cấu hình được, hiển thị progress khi chạy lâu
- Kết quả SP → IDataTable → chạy validation như các nguồn khác

### 4. Kết Quả Kiểm Tra

**Màn hình tổng hợp:**
- Card mỗi bảng: Tổng dòng / Lỗi / Cảnh báo / Pass-Fail badge
- Biểu đồ tròn tỷ lệ pass/fail toàn phiên
- Nút export báo cáo (Excel / PDF)

**Màn hình chi tiết (theo từng bảng):**
- DataTable: Số dòng | Tên field | Giá trị hiện tại | Mô tả lỗi | Rule vi phạm
- Filter: lọc theo mức độ (Lỗi / Cảnh báo), loại (Cấu trúc / Định dạng), field
- Highlight màu: đỏ = lỗi, vàng = cảnh báo

### 5. Cấu Hình Stored Procedure (Màn Hình Admin)

- Bảng danh sách 13 SP (bảng + tên SP hiện tại)
- Inline edit tên SP trực tiếp
- Test connection string
- Test từng SP (gọi thử với tham số mẫu, xem có trả về kết quả không)
- Sync config → file `datasource-config.json`

### 6. Lịch Sử Kiểm Tra

- Danh sách phiên kiểm tra theo ngày
- Xem lại kết quả phiên cũ
- So sánh 2 phiên (bảng diff lỗi tăng/giảm)
- Xóa phiên cũ

### 7. Xuất Báo Cáo

- **Excel:** 1 file, mỗi bảng = 1 sheet; sheet "Tổng hợp" ở đầu
- **PDF:** Báo cáo đầy đủ, có logo, tiêu đề, chữ ký
- Format báo cáo: Tên phiên, Ngày kiểm tra, Người kiểm tra, Nguồn dữ liệu, Tổng lỗi
### 8. Định dạng cấu trúc field

- Chức năng edit định dạng của từng field của 14 bảng 
- Dữ liệu mặc định ban đầu là theo quyết định 4750
---

## Theme & Giao Diện

### Bảng Màu

```css
:root {
  --primary:       #1565C0;   /* Xanh dương đậm - màu chủ đạo */
  --primary-dark:  #0D47A1;   /* Header, Sidebar */
  --primary-light: #1976D2;   /* Hover states */
  --accent:        #42A5F5;   /* Active items, badges */
  --sidebar-bg:    #0D2B5E;   /* Sidebar nền */
  --sidebar-text:  #B0BEC5;   /* Sidebar text inactive */
  --header-bg:     #1565C0;   /* Header nền */
  --content-bg:    #F5F7FA;   /* Body background */
  --card-bg:       #FFFFFF;
  --border:        #E3E8EE;
  --text-primary:  #1A2332;
  --text-muted:    #6B7A8D;
  --success:       #2E7D32;   /* Pass */
  --warning:       #F57F17;   /* Cảnh báo */
  --danger:        #C62828;   /* Lỗi */
  --info:          #00838F;
}
```

### Layout

- **Login page:** Background gradient xanh dương với SVG pattern y tế, form card trung tâm bo góc
- **Main layout:**
  - Header cố định (logo, tên hệ thống, user menu, thông báo)
  - Sidebar trái thu gọn được (nhóm: Kiểm Tra / Kết Quả / Cấu Hình / Lịch Sử / Báo Cáo)
  - Content area với breadcrumb
  - Footer nhỏ (phiên bản, người dùng, thời gian)

### Component UI Đặc Thù

```
Upload Zone: Drag & drop file, preview tên file, progress bar khi đọc
Source Selector: 3 tab (Excel / XML / Stored Proc) với icon riêng
Progress Modal: Hiển thị tiến trình kiểm tra từng bảng realtime (SignalR)
Result Card: Badge Pass(xanh)/Fail(đỏ)/Warning(vàng) + số liệu tóm tắt
Error DataTable: Cột màu highlight theo mức độ lỗi
Diff View: So sánh 2 phiên kiểm tra (tăng đỏ / giảm xanh)
```

---

## Vai Trò & Quyền Hệ Thống

| Vai trò | Mô tả | Quyền |
|---|---|---|
| `ADMIN` | Quản trị hệ thống | Toàn quyền + cấu hình SP + quản lý user |
| `VALIDATOR` | Người kiểm tra dữ liệu | Chạy kiểm tra, xem kết quả, xuất báo cáo |
| `VIEWER` | Xem báo cáo | Chỉ xem lịch sử và kết quả, không chạy mới |

---

## Quy Tắc Lập Trình

### Backend (.NET Core 8)

1. **Pattern:** Repository + Service + Controller (3 lớp)
2. **Adapter pattern:** `IDataSourceAdapter` → 3 implementation (Excel, XML, SP)
3. **Strategy pattern:** `IValidationRuleProvider` → rule riêng từng bảng
4. **DI:** Đăng ký tất cả trong `Program.cs`; dùng `IOptions<DataSourceConfig>` cho config
5. **Config:** `datasource-config.json` bind vào `DataSourceConfig` class; hot-reload hỗ trợ
6. **EF Core:** Code-First, Migrations cho DB nội bộ
7. **Logging:** Serilog → file + console; log chi tiết từng bước validation
8. **Async:** Tất cả I/O (đọc file, gọi SP, ghi DB) phải dùng `async/await`
9. **Realtime:** SignalR hub báo tiến trình kiểm tra cho client
10. **Password:** BCrypt hash

### Frontend (Razor + Bootstrap 5)

1. **Upload:** `<input type="file">` + JS preview + AJAX submit
2. **Progress:** SignalR client nhận event từng bảng đang kiểm tra
3. **DataTables:** Client-side cho kết quả nhỏ, server-side cho > 5000 dòng lỗi
4. **Toast:** SweetAlert2 confirm | Toastr notification
5. **Validation:** Client-side cho form cấu hình; không validate dữ liệu y tế ở client

### SQL Server 2022

1. **Naming:** PascalCase cho tables/columns
2. **Index:** `PhienId`, `TenBang`, `MucDo` trong `ChiTietLoi`
3. **Không lưu** dữ liệu bệnh nhân vào DB nội bộ — chỉ lưu thống kê và metadata lỗi

---

## Cấu Hình Môi Trường

```json
// appsettings.json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=.;Database=QD4750ValidatorDB;Trusted_Connection=True;TrustServerCertificate=True;"
  },
  "AppSettings": {
    "SystemName": "QĐ4750 Validator",
    "Version": "1.0.0",
    "AdminEmail": "admin@validator.local",
    "DefaultAdminPassword": "Admin@123456",
    "SessionTimeout": 480,
    "MaxUploadSizeMB": 50,
    "UploadTempPath": "D:\\Temp\\QD4750Upload\\",
    "MaxLoginAttempts": 5,
    "LockoutMinutes": 30
  },
  "DataSourceConfigPath": "datasource-config.json"
}
```

---

## Lệnh Thực Thi

```bash
# Tạo solution
dotnet new sln -n QD4750Validator
dotnet new mvc -n QD4750Validator.Web --framework net8.0
dotnet new classlib -n QD4750Validator.Core --framework net8.0

# Thêm packages
dotnet add QD4750Validator.Web package Microsoft.EntityFrameworkCore.SqlServer
dotnet add QD4750Validator.Web package Microsoft.EntityFrameworkCore.Tools
dotnet add QD4750Validator.Web package Microsoft.AspNetCore.Identity.EntityFrameworkCore
dotnet add QD4750Validator.Web package BCrypt.Net-Next
dotnet add QD4750Validator.Web package ClosedXML
dotnet add QD4750Validator.Web package EPPlus
dotnet add QD4750Validator.Web package Serilog.AspNetCore
dotnet add QD4750Validator.Web package Microsoft.AspNetCore.SignalR
dotnet add QD4750Validator.Web package iTextSharp.LGPLv2.Core

# Migration DB nội bộ
dotnet ef migrations add InitialCreate --project QD4750Validator.Web
dotnet ef database update --project QD4750Validator.Web
```

---

## Thứ Tự Implement

1. **Phase 1 — Nền Tảng**
   - [ ] Cấu trúc solution, packages
   - [ ] Entity models DB nội bộ + DbContext
   - [ ] ASP.NET Identity (User, Role: ADMIN/VALIDATOR/VIEWER)
   - [ ] Migrations + seed data (roles, admin mặc định)
   - [ ] Login page + Layout chính (Header, Sidebar, Content)
   - [ ] Đọc & bind `datasource-config.json` → `DataSourceConfig`

2. **Phase 2 — Validation Engine Core**
   - [ ] `IDataSourceAdapter` interface + `DataTable` model chuẩn hoá
   - [ ] `ExcelDataAdapter` (ClosedXML + EPPlus)
   - [ ] `XmlDataAdapter` (XDocument parse)
   - [ ] `StoredProcAdapter` (ADO.NET, timeout config)
   - [ ] `StructureValidator` (kiểm tra đủ field, đúng tên)
   - [ ] `DataFormatValidator` + `FieldRule` base classes
   - [ ] `ValidationOrchestrator` điều phối 2 validator

3. **Phase 3 — Rules Từng Bảng**
   - [ ] `CheckInRules` (26 field)
   - [ ] `Bang1Rules` (toàn bộ field Bảng 1)
   - [ ] `Bang2Rules` → `Bang5Rules`
   - [ ] `Bang7Rules` → `Bang11Rules`
   - [ ] `XML13Rules`, `XML14Rules`

4. **Phase 4 — Giao Diện**
   - [ ] Màn hình chọn nguồn + upload/cấu hình SP
   - [ ] Progress realtime (SignalR)
   - [ ] Màn hình kết quả tổng hợp (cards + biểu đồ)
   - [ ] Màn hình chi tiết lỗi (DataTable filter)
   - [ ] Màn hình cấu hình SP (edit + test)
   - [ ] Lịch sử kiểm tra

5. **Phase 5 — Báo Cáo & Hoàn Thiện**
   - [ ] Xuất Excel báo cáo
   - [ ] Xuất PDF báo cáo
   - [ ] So sánh 2 phiên (diff view)
   - [ ] Quản lý user

---

## Ghi Chú Quan Trọng

- **Không lưu dữ liệu bệnh nhân** vào DB nội bộ — chỉ lưu thống kê số lỗi và metadata
- Tên SP trong `datasource-config.json` là cấu hình — **không hardcode** trong code
- Khi SP trả về nhiều result set → chỉ lấy result set đầu tiên
- File Excel có thể có header không ở dòng 1 → cần auto-detect hoặc cho user chỉ định
- XML từ HIS có thể encode UTF-8 hoặc UTF-16 → handle cả hai
- Rule `CrossField` (ràng buộc chéo field) chỉ check khi cả 2 field đều không lỗi `Required`
- Bảng 7 (Giấy ra viện): nếu `MA_LOAI_KCB` ∉ {03, 09} → cảnh báo nghiệp vụ (không phải IPD)
- `NGAY_SINH` format `yyyymmddHHMM`: nếu trẻ ≤ 28 ngày tuổi thì giờ/phút không được là `0000`
- Mỗi lần chạy kiểm tra tạo 1 `PhienKiemTra` mới — không ghi đè phiên cũ
