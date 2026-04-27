# CLAUDE.md — Hệ Thống Quản Lý BHYT (Thông Tư 12/BTC)

## Tổng Quan Dự Án

**Tên hệ thống:** BHYT Manager — Hệ Thống Quản Lý Bảo Hiểm Y Tế  
**Phiên bản:** 1.0.0  
**Mục đích:** Đáp ứng nghiệp vụ quản lý thanh toán chi phí khám chữa bệnh BHYT theo Thông tư 12/BTC của Bộ Tài Chính, bao gồm xác nhận BHYT ngoại trú/nội trú, quản lý hồ sơ bệnh nhân, dịch vụ y tế, và duyệt XML gửi cơ quan BHXH.

---

## Stack Công Nghệ

| Thành phần | Công nghệ |
|---|---|
| Backend | ASP.NET Core 8 MVC + Razor Pages |
| ORM | Entity Framework Core 8 |
| Database | SQL Server 2022 |
| Authentication | ASP.NET Core Identity + JWT |
| UI Framework | Bootstrap 5.3 |
| Icons | Font Awesome 6 |
| Charts | Chart.js |
| DataTable | DataTables.js |
| Password Hash | BCrypt.Net-Next |
| Excel Export | ClosedXML |
| XML | System.Xml + Newtonsoft.Json |

---

## Cấu Trúc Solution

```
BHYTManager/
├── BHYTManager.sln
├── src/
│   ├── BHYTManager.Web/              # ASP.NET Core 8 Web project
│   │   ├── Controllers/
│   │   │   ├── AccountController.cs
│   │   │   ├── HomeController.cs
│   │   │   ├── BenhNhanController.cs
│   │   │   ├── BHYTNgoaiTruController.cs
│   │   │   ├── BHYTNoiTruController.cs
│   │   │   ├── DichVuYTeController.cs
│   │   │   ├── DanhMucController.cs
│   │   │   ├── BaoCaoController.cs
│   │   │   ├── RoleController.cs
│   │   │   └── UserController.cs
│   │   ├── Views/
│   │   │   ├── Account/
│   │   │   │   ├── Login.cshtml
│   │   │   │   └── ChangePassword.cshtml
│   │   │   ├── Home/
│   │   │   │   └── Index.cshtml
│   │   │   ├── BenhNhan/
│   │   │   │   ├── Index.cshtml
│   │   │   │   ├── Create.cshtml
│   │   │   │   └── Edit.cshtml
│   │   │   ├── BHYTNgoaiTru/
│   │   │   │   ├── Index.cshtml        # Danh sách xác nhận BHYT NT
│   │   │   │   ├── XacNhan.cshtml      # Form xác nhận
│   │   │   │   └── DuyetXML.cshtml     # Duyệt XML gửi BHXH
│   │   │   ├── BHYTNoiTru/
│   │   │   │   ├── Index.cshtml
│   │   │   │   └── XacNhan.cshtml
│   │   │   ├── DichVuYTe/
│   │   │   │   ├── Index.cshtml
│   │   │   │   └── Edit.cshtml
│   │   │   ├── DanhMuc/
│   │   │   │   ├── BenhVien.cshtml
│   │   │   │   ├── LoaiDichVu.cshtml
│   │   │   │   ├── ICD10.cshtml
│   │   │   │   └── Thuoc.cshtml
│   │   │   ├── BaoCao/
│   │   │   │   ├── ThongKeBHYT.cshtml
│   │   │   │   └── ChiTietThanhToan.cshtml
│   │   │   ├── Role/
│   │   │   │   ├── Index.cshtml
│   │   │   │   └── Permissions.cshtml
│   │   │   ├── User/
│   │   │   │   ├── Index.cshtml
│   │   │   │   └── Edit.cshtml
│   │   │   └── Shared/
│   │   │       ├── _Layout.cshtml
│   │   │       ├── _LoginLayout.cshtml
│   │   │       ├── _Sidebar.cshtml
│   │   │       ├── _Header.cshtml
│   │   │       └── _Notification.cshtml
│   │   ├── Models/
│   │   │   └── ViewModels/
│   │   ├── wwwroot/
│   │   │   ├── css/
│   │   │   │   └── app.css            # Custom theme CSS
│   │   │   ├── js/
│   │   │   │   └── app.js
│   │   │   └── images/
│   │   ├── Program.cs
│   │   └── appsettings.json
│   └── BHYTManager.Core/             # Domain / Business Logic
│       ├── Entities/
│       ├── Interfaces/
│       ├── Services/
│       └── Helpers/
```

---

## Database Schema (SQL Server 2022)

### Nhóm 1: Quản Lý Người Dùng & Phân Quyền

```sql
-- Bảng người dùng (tích hợp ASP.NET Identity)
Users (Id, UserName, Email, PasswordHash, FullName, 
       PhoneNumber, MaBenhVien, IsActive, CreatedAt, LastLoginAt)

-- Bảng vai trò
Roles (Id, Name, Description, IsSystem)

-- Bảng phân quyền chi tiết
RolePermissions (Id, RoleId, ModuleCode, CanView, CanCreate, 
                 CanEdit, CanDelete, CanApprove, CanExport)

-- Module hệ thống
SystemModules (Id, Code, Name, ParentId, Icon, SortOrder, Url)
```

### Nhóm 2: Danh Mục

```sql
-- Bệnh viện / Cơ sở KCB
DanhMucBenhVien (MaBV, TenBV, DiaChi, MaTinh, MaHuyen, 
                 HangBV, LoaiBV, IsActive)

-- Danh mục ICD-10
DanhMucICD10 (MaICD, TenICD, MoTa, IsActive)

-- Danh mục dịch vụ kỹ thuật
DanhMucDichVu (MaDV, TenDV, MaLoaiDV, DonViTinh, 
               DonGiaBV, DonGiaBHYT, IsActive)

-- Danh mục thuốc
DanhMucThuoc (MaThuoc, TenThuoc, HoatChat, NongDo, 
              DuongDung, DonViTinh, DonGia, IsActive)

-- Tỉnh/Huyện
DanhMucTinh (MaTinh, TenTinh)
DanhMucHuyen (MaHuyen, TenHuyen, MaTinh)
```

### Nhóm 3: Bệnh Nhân & Tiếp Nhận

```sql
-- Thông tin bệnh nhân
BenhNhan (MaBenhNhan, HoTen, NgaySinh, GioiTinh, DiaChi,
          CCCD, SoDienThoai, CreatedAt)

-- Thông tin thẻ BHYT
TheBHYT (Id, MaBenhNhan, SoTheBHYT, MaCSKCBDKBD,
         TenCSKCBDKBD, MucHuong, NgayBatDau, NgayKetThuc,
         MaDTSS, IsActive)

-- Hồ sơ tiếp nhận
TiepNhan (SoTiepNhan, MaBenhNhan, MaBV, NgayTiepNhan,
          LoaiKham, TrangThai, MaNoiChiDinh, CreatedBy)
```

### Nhóm 4: BHYT Ngoại Trú (Module chính theo TT12)

```sql
-- Hồ sơ khám bệnh ngoại trú
HoSoNgoaiTru (Id, SoTiepNhan, MaBenhNhan, SoTheBHYT,
              NgayKham, MaICDChinh, MaICDPhu, 
              MaCSKCBDKBD, MucHuong, TenBacSi,
              TrangThaiXacNhan, NgayXacNhan, NguoiXacNhan,
              TrangThaiDuyetXML, NgayDuyetXML,
              LyDoTuChoi, TrangThaiThanhToan)

-- Chi tiết dịch vụ ngoại trú
ChiTietDichVuNT (Id, HoSoId, MaDV, TenDV, SoLuong, DonViTinh,
                 LoaiGia, DonGiaBV, ThanhTienBV,
                 DonGiaBHYT, ThanhTienBHYT, ThanhTienBHYTTT,
                 NguonKhacTT, NBCanTT, TyLeTTDV, TyLeTTBHYT,
                 TrangThai, CachGiaiQuyet)

-- Chi tiết thuốc ngoại trú
ChiTietThuocNT (Id, HoSoId, MaThuoc, TenThuoc, SoLuong,
                DonViTinh, DonGiaBV, ThanhTienBV,
                DonGiaBHYT, ThanhTienBHYT, TrangThai)
```

### Nhóm 5: BHYT Nội Trú

```sql
-- Hồ sơ điều trị nội trú
HoSoNoiTru (Id, SoTiepNhan, MaBenhNhan, SoTheBHYT,
            NgayVao, NgayRa, SoNgayDieuTri,
            MaKhoa, MaICDChinh, MaICDPhu, 
            MucHuong, TrangThaiXacNhan, TrangThaiThanhToan)

-- Chi tiết dịch vụ nội trú
ChiTietDichVuNoiTru (Id, HoSoId, MaDV, SoLuong, DonViTinh,
                     DonGiaBV, ThanhTienBV, DonGiaBHYT,
                     ThanhTienBHYT, TrangThai)
```

### Nhóm 6: Thanh Toán & Quyết Toán

```sql
-- Phiên thanh toán
PhienThanhToan (Id, SoHoaDon, MaBenhNhan, NgayThanhToan,
                TongTienBV, TongTienBHYT, TongTienBHYTTT,
                TongNguonKhac, TongNBCanTT, 
                TrangThai, NguoiThanhToan)

-- Lịch sử XML gửi BHXH
LichSuXML (Id, LoaiHoSo, HoSoId, XMLContent, 
           NgayGui, TrangThaiGui, MaLoi, GhiChu)
```

---

## Chức Năng Nghiệp Vụ Chi Tiết

### 1. Xác Nhận BHYT Ngoại Trú (Module BIL09)

Chức năng cốt lõi theo thông tư:

- **Tìm kiếm** hồ sơ: theo ngày, trạng thái, đối tượng, tên/mã BN
- **Danh sách** chờ xác nhận (lưới dữ liệu):
  - Thời gian vào, Số tiếp nhận, Mã NB, Họ tên, Tuổi
  - Nội dung, Số BHYT, Ngày xác nhận, Người xác nhận
  - Trạng thái, Lý do, Duyệt XML, Đã kiểm tra, Trạng thái TT
- **Panel chi tiết** (phần dưới):
  - Danh sách dịch vụ: Nội dung, Trạng thái, Cách giải quyết
  - Số lượng, DVT, Loại giá, Đơn giá BV, Thành tiền BV
  - Đơn giá BHYT, Thành tiền BHYT, Thành tiền BHYT TT
  - Nguồn khác TT, NB cần TT, TL TT DV(%), TL TT BHYT(%)
  - Tổng tiền NB cần thanh toán
- **Actions**: Xác nhận | Hủy xác nhận | Xem phiếu | In | Xem phiếu BHYT | In phiếu BHYT | Đóng | Kiểm tra thông tuyến | Duyệt XML | Đã kiểm tra

### 2. Xác Nhận BHYT Nội Trú

- Tương tự ngoại trú với thêm thông tin: ngày vào/ra, số ngày điều trị, khoa điều trị
- Tính toán chi phí theo ngày giường, thủ thuật, thuốc

### 3. Quản Lý Bệnh Nhân

- CRUD thông tin bệnh nhân
- Quản lý thẻ BHYT (số thẻ, ngày hết hạn, mức hưởng)
- Lịch sử khám chữa bệnh
- Kiểm tra thông tuyến KCB

### 4. Quản Lý Dịch Vụ Y Tế

- Danh mục dịch vụ kỹ thuật theo Thông tư
- Giá BV vs giá BHYT
- Tỷ lệ thanh toán BHYT theo đối tượng

### 5. Duyệt XML Gửi BHXH

- Tạo file XML theo chuẩn BHXH Việt Nam (4210/BHXH)
- Kiểm tra tính hợp lệ dữ liệu trước khi gửi
- Theo dõi trạng thái gửi/nhận phản hồi
- Lưu lịch sử XML

### 6. Báo Cáo & Thống Kê

- Tổng hợp chi phí KCB BHYT theo kỳ
- Báo cáo chi tiết thanh toán theo đối tượng BHYT
- Thống kê theo khoa/phòng
- Xuất Excel báo cáo quyết toán

### 7. Quản Lý Tài Khoản & Phân Quyền

- Quản lý người dùng (CRUD)
- Mật khẩu mã hóa BCrypt
- Phân vai trò: Admin, Kế toán BHYT, Bác sĩ, Thủ quỹ, Kiểm soát viên
- Phân quyền chi tiết theo module: Xem/Thêm/Sửa/Xóa/Duyệt/Xuất

---

## Theme & Giao Diện

### Bảng Màu (từ hình ảnh mẫu)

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
  --success:       #2E7D32;
  --warning:       #F57F17;
  --danger:        #C62828;
  --info:          #00838F;
}
```

### Layout

- **Login page**: Background gradient xanh dương với SVG pattern y tế (tim, ECG), form card trung tâm có bo góc, logo bệnh viện
- **Main layout**: 
  - Header cố định trên (logo, tên hệ thống, user menu, thông báo)
  - Sidebar trái thu gọn được (danh mục module theo nhóm nghiệp vụ)
  - Content area với breadcrumb
  - Footer nhỏ (thông tin phiên bản, người dùng, thời gian)
- **Grid/Table**: Header hàng màu xanh đậm, alternate row, hover highlight
- **Form**: Compact, label trên input, validation inline

### Component UI

```
Cards thống kê (Dashboard): Icon + số liệu + trend
Sidebar menu: Nhóm thu gọn được, active indicator
DataTable: Server-side paging, column sort, search, export
Modal: Xác nhận action, form nhanh
Toast notification: Success/Error/Warning
Status badge: Màu theo trạng thái (Chờ/Đã xác nhận/Từ chối)
Split panel: Danh sách trên + Chi tiết dưới (như page.png)
```

---

## Vai Trò & Quyền Hệ Thống

| Vai trò | Mô tả | Quyền mặc định |
|---|---|---|
| `ADMIN` | Quản trị hệ thống | Toàn quyền |
| `KE_TOAN_BHYT` | Kế toán viên BHYT | Xác nhận, duyệt XML, báo cáo |
| `BAC_SI` | Bác sĩ điều trị | Xem hồ sơ, xác nhận dịch vụ |
| `THU_QUY` | Thu ngân/Thủ quỹ | Thanh toán, thu tiền |
| `KIEM_SOAT` | Kiểm soát viên | Xem, kiểm tra, xuất báo cáo |
| `QUAN_LY` | Ban giám đốc | Xem tất cả, báo cáo |

---

## Quy Tắc Lập Trình

### Backend (.NET Core 8)

1. **Pattern**: Repository + Service + Controller (3 lớp)
2. **DI**: Đăng ký tất cả services trong `Program.cs`
3. **EF Core**: Code-First, Migrations, Connection string từ `appsettings.json`
4. **Identity**: Mở rộng `IdentityUser` → `ApplicationUser`
5. **Authorization**: Policy-based, custom `IAuthorizationHandler`
6. **Validation**: DataAnnotations + FluentValidation
7. **Logging**: Serilog → file + console
8. **Password**: BCrypt hash, KHÔNG dùng MD5/SHA1
9. **Audit**: Tự động ghi `CreatedAt`, `CreatedBy`, `ModifiedAt`, `ModifiedBy`

### Frontend (Razor + Bootstrap 5)

1. **Layout**: `_Layout.cshtml` cho trang chính, `_LoginLayout.cshtml` cho login
2. **Partial Views**: Sidebar, Header tách thành partial riêng
3. **DataTables**: Server-side processing với AJAX
4. **Form**: AJAX submit cho modal, full-page submit cho form lớn
5. **Validation**: Client-side jQuery Validation + server-side
6. **Toast**: SweetAlert2 cho confirm, Toastr cho notification
7. **Responsive**: Mobile-friendly sidebar (collapse on mobile)

### SQL Server 2022

1. **Naming**: PascalCase cho tables, columns
2. **Index**: Tạo index cho các cột search thường dùng (SoTheBHYT, SoTiepNhan, NgayKham)
3. **Stored Procs**: Chỉ dùng cho báo cáo phức tạp
4. **Seed Data**: Script seed vai trò, admin mặc định, danh mục cơ bản

---

## Cấu Hình Môi Trường

```json
// appsettings.json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=.;Database=BHYTManagerDB;Trusted_Connection=True;TrustServerCertificate=True;"
  },
  "AppSettings": {
    "SystemName": "Hệ Thống Quản Lý BHYT",
    "Version": "1.0.0",
    "AdminEmail": "admin@bhyt.local",
    "DefaultAdminPassword": "Admin@123456",
    "SessionTimeout": 480,
    "MaxLoginAttempts": 5,
    "LockoutMinutes": 30
  },
  "Logging": {
    "LogLevel": { "Default": "Information" }
  }
}
```

---

## Lệnh Thực Thi

```bash
# Tạo solution và project
dotnet new sln -n BHYTManager
dotnet new mvc -n BHYTManager.Web --framework net8.0
dotnet new classlib -n BHYTManager.Core --framework net8.0

# Thêm packages chính
dotnet add BHYTManager.Web package Microsoft.EntityFrameworkCore.SqlServer
dotnet add BHYTManager.Web package Microsoft.EntityFrameworkCore.Tools
dotnet add BHYTManager.Web package Microsoft.AspNetCore.Identity.EntityFrameworkCore
dotnet add BHYTManager.Web package BCrypt.Net-Next
dotnet add BHYTManager.Web package ClosedXML
dotnet add BHYTManager.Web package Serilog.AspNetCore
dotnet add BHYTManager.Web package FluentValidation.AspNetCore

# Migration
dotnet ef migrations add InitialCreate --project BHYTManager.Web
dotnet ef database update --project BHYTManager.Web
```

---

## Thứ Tự Implement

1. **Phase 1 - Nền tảng**
   - [ ] Cấu trúc solution, packages
   - [ ] Entity models + DbContext
   - [ ] ASP.NET Identity setup (ApplicationUser, Roles)
   - [ ] Database migrations + seed data
   - [ ] Login page (UI + logic)
   - [ ] Layout chính (Header, Sidebar, Content)
   - [ ] Middleware auth + authorization policies

2. **Phase 2 - Quản trị**
   - [ ] Quản lý người dùng (CRUD + đổi mật khẩu)
   - [ ] Quản lý vai trò
   - [ ] Phân quyền theo module
   - [ ] Dashboard (thống kê nhanh)

3. **Phase 3 - Danh mục**
   - [ ] Danh mục bệnh viện
   - [ ] Danh mục ICD-10
   - [ ] Danh mục dịch vụ kỹ thuật
   - [ ] Danh mục thuốc

4. **Phase 4 - Nghiệp vụ BHYT**
   - [ ] Quản lý bệnh nhân + thẻ BHYT
   - [ ] Tiếp nhận bệnh nhân
   - [ ] Xác nhận BHYT Ngoại trú (module chính)
   - [ ] Xác nhận BHYT Nội trú
   - [ ] Duyệt XML gửi BHXH

5. **Phase 5 - Báo cáo**
   - [ ] Báo cáo tổng hợp BHYT
   - [ ] Xuất Excel
   - [ ] Thống kê Dashboard

---

## Ghi Chú Quan Trọng

- Mọi mật khẩu PHẢI hash bằng BCrypt trước khi lưu DB
- Tất cả form có CSRF protection (AntiForgeryToken)
- Xác nhận BHYT tuân thủ quy trình: Chờ → Xác nhận → Duyệt XML → Gửi BHXH
- Trường `SoTheBHYT` cần validate định dạng theo chuẩn BHXH
- Kiểm tra ngày hết hạn thẻ BHYT khi xác nhận
- Log tất cả hành động xác nhận/hủy xác nhận vào audit table
- XML xuất theo chuẩn 4210/BHXH-CNTT
