using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FHC.XMLCheckData.Core.Constants;
using FHC.XMLCheckData.Core.Entities;
using FHC.XMLCheckData.Web.Data;
using FHC.XMLCheckData.Web.Services;
using FHC.XMLCheckData.Web.Services.GiamDinh;

namespace FHC.XMLCheckData.Web.Controllers;

[Authorize]
public class ThongTu12Controller : Controller
{
    private readonly ThongTu12Service      _svc;
    private readonly AppDbContext          _db;
    private readonly ChuKySoService        _cksSvc;
    private readonly ChuKySoSigningService _sigSvc;
    private readonly BieuMauBHService      _bmSvc;
    private readonly Tt12ExportStorage     _store;
    private readonly Pdf02BHSignerService  _pdfSigner;
    private readonly IGiamDinhBhxhService  _gdSvc;

    public ThongTu12Controller(
        ThongTu12Service svc,
        AppDbContext db,
        ChuKySoService cksSvc,
        ChuKySoSigningService sigSvc,
        BieuMauBHService bmSvc,
        Tt12ExportStorage store,
        Pdf02BHSignerService pdfSigner,
        IGiamDinhBhxhService gdSvc)
    {
        _svc       = svc;
        _db        = db;
        _cksSvc    = cksSvc;
        _sigSvc    = sigSvc;
        _bmSvc     = bmSvc;
        _store     = store;
        _pdfSigner = pdfSigner;
        _gdSvc     = gdSvc;
    }

    // ── Helper phân quyền ───────────────────────────────────────────────────

    private bool CanAccess(string permCode)
        => FHC.XMLCheckData.Core.Security.RoleHelper.HasPermission(User, permCode);

    /// <summary>Trả permission tương ứng với mauType ("01BH" → tt12_01bh, "02BH" → tt12_02bh).</summary>
    private static string PermForMau(string? mauType) =>
        (mauType ?? "").Equals("02BH", StringComparison.OrdinalIgnoreCase)
            ? AppPermissions.Tt12_02BH
            : AppPermissions.Tt12_01BH;

    private IActionResult NoAccess()
    {
        TempData["Error"] = "Bạn không có quyền truy cập chức năng này.";
        return RedirectToAction("Index", "Home");
    }

    // ── Kết xuất XML ────────────────────────────────────────────────────────

    [HttpGet]
    public IActionResult KetXuatXml()
    {
        if (!CanAccess(AppPermissions.Tt12KetXuat)) return NoAccess();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> KetXuatXml(
        string mauType,
        IFormFile? file,
        bool kySo = false)
    {
        if (!CanAccess(AppPermissions.Tt12KetXuat)) return NoAccess();

        // Request AJAX? (JS fetch gửi header X-Requested-With)
        bool isAjax = string.Equals(
            Request.Headers["X-Requested-With"].ToString(),
            "XMLHttpRequest",
            StringComparison.OrdinalIgnoreCase);

        IActionResult Fail(string msg)
        {
            if (isAjax) return Json(new { ok = false, error = msg });
            ModelState.AddModelError("", msg);
            return View();
        }

        if (string.IsNullOrWhiteSpace(mauType))
            return Fail("Vui lòng chọn loại mẫu.");

        if (file == null || file.Length == 0)
            return Fail("Vui lòng chọn file Excel đầu vào.");

        var ext = Path.GetExtension(file.FileName).ToLower();
        if (ext != ".xlsx" && ext != ".xls")
            return Fail("Chỉ chấp nhận file Excel (.xlsx, .xls).");

        try
        {
            // Buffer file để dùng cho cả count row và convert
            using var ms = new MemoryStream();
            await file.CopyToAsync(ms);
            ms.Position = 0;

            // Đếm số dòng thành công (đọc preview)
            int soDong = 0;
            try
            {
                var preview = await _svc.PreviewExcelAsync(ms, maxRows: int.MaxValue);
                soDong = preview.TotalRows;
                ms.Position = 0;
            }
            catch { /* ignore — không chặn quá trình xuất nếu preview lỗi */ }

            var (xmlBytes, xmlFileName) = await _svc.ConvertAsync(mauType, ms, kySo);

            // Lưu file XML chưa ký
            var (xmlSaved, _, xmlSize) = await _store.SaveAsync(xmlFileName, xmlBytes);

            // ── Ký số (nếu được yêu cầu) ──────────────────────────────────
            string? signedSaved = null;
            long?   signedSize  = null;
            bool    kyOk        = false;
            string? kyMsg       = null;

            if (kySo)
            {
                var activeNcc = await _cksSvc.GetActiveProviderAsync();
                if (string.IsNullOrWhiteSpace(activeNcc))
                {
                    kyMsg = "Chưa thiết lập nhà cung cấp CKS đang dùng. " +
                            "Vui lòng vào Quản Trị → Chữ Ký Số để cấu hình và kích hoạt.";
                }
                else
                {
                    var cfg = await _cksSvc.GetDecryptedAsync(activeNcc);
                    var r   = await _sigSvc.SignXmlAsync(xmlBytes, activeNcc, cfg);
                    if (r.Success)
                    {
                        var signedName = Path.GetFileNameWithoutExtension(xmlSaved) + "_signed.xml";
                        var (s, _, sz) = await _store.SaveAsync(signedName, r.Bytes);
                        signedSaved = s;
                        signedSize  = sz;
                        kyOk        = true;
                    }
                    else
                    {
                        kyMsg = r.Message;
                    }
                }
            }

            // Lưu metadata phiên kết xuất
            var phien = new FHC.XMLCheckData.Core.Entities.TT12PhienKetXuat
            {
                MauType        = mauType,
                TenFileGoc     = file.FileName,
                XmlFileName    = xmlSaved,
                XmlSize        = xmlSize,
                SignedFileName = signedSaved,
                SignedSize     = signedSize,
                KySoThanhCong  = kyOk,
                ThongBaoKySo   = kyMsg,
                SoDongImport   = soDong,
                NgayTao        = DateTime.UtcNow,
                NguoiTao       = User.Identity?.Name ?? "",
            };
            _db.TT12PhienKetXuats.Add(phien);
            await _db.SaveChangesAsync();

            // Kết quả trả về
            return Json(new
            {
                ok            = true,
                phienId       = phien.Id,
                soDong        = soDong,
                mauType,
                xml = new
                {
                    fileName  = xmlSaved,
                    size      = xmlSize,
                    url       = Url.Action(nameof(DownloadFile),
                                           new { phienId = phien.Id, signed = false }),
                },
                ky = kySo ? new
                {
                    requested = true,
                    ok        = kyOk,
                    message   = kyMsg,
                    fileName  = signedSaved,
                    size      = signedSize,
                    url       = signedSaved == null ? null
                                : Url.Action(nameof(DownloadFile),
                                             new { phienId = phien.Id, signed = true }),
                } : null,
            });
        }
        catch (Exception ex)
        {
            return Fail($"Lỗi khi chuyển đổi: {ex.Message}");
        }
    }

    // ── Download file đã lưu ─────────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> DownloadFile(int phienId, bool signed = false)
    {
        if (!CanAccess(AppPermissions.Tt12KetXuat)) return NoAccess();

        var phien = await _db.TT12PhienKetXuats.FindAsync(phienId);
        if (phien == null) return NotFound("Không tìm thấy phiên kết xuất.");

        var name = signed ? phien.SignedFileName : phien.XmlFileName;
        if (string.IsNullOrEmpty(name) || !_store.Exists(name))
            return NotFound("File không tồn tại hoặc đã bị xoá.");

        var bytes = await _store.ReadAllBytesAsync(name);
        var mime  = Path.GetExtension(name).ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf",
            ".xml" => "application/xml",
            _      => "application/octet-stream",
        };
        return File(bytes, mime, name);
    }

    // ── Gửi giám định (Cổng BHXH TT12) ─────────────────────────────────────
    /// <summary>
    /// Đẩy file XML/PDF đã ký số lên Cổng giám định BHXH. Tự ánh xạ
    /// <see cref="TT12PhienKetXuat.MauType"/> → <see cref="LoaiHoSoBhxh"/>.
    /// Yêu cầu: phiên đã ký số thành công + file tồn tại trên storage.
    /// </summary>
    [HttpPost] [ValidateAntiForgeryToken]
    public async Task<IActionResult> GuiGiamDinh(int phienId)
    {
        var phien = await _db.TT12PhienKetXuats.FindAsync(phienId);
        if (phien == null)
            return Json(new { ok = false, error = "Không tìm thấy phiên kết xuất." });

        // Phân quyền theo mauType: 02BH → Tt12_02BH, còn lại → Tt12_01BH/KetXuat
        var perm = phien.MauType?.ToLowerInvariant() switch
        {
            "mau02bh" => AppPermissions.Tt12_02BH,
            "mau01bh" => AppPermissions.Tt12_01BH,
            _         => AppPermissions.Tt12KetXuat,
        };
        if (!CanAccess(perm))
            return Json(new { ok = false, error = "Không có quyền." });

        if (!phien.KySoThanhCong || string.IsNullOrEmpty(phien.SignedFileName))
            return Json(new { ok = false,
                error = "Cần ký số thành công trước khi gửi giám định." });

        if (!_store.Exists(phien.SignedFileName))
            return Json(new { ok = false, error = "File đã ký không tồn tại trên server." });

        // Nếu phiên 02BH có 3 chữ ký yêu cầu — kiểm tra
        if (phien.MauType == "mau02bh" && phien.SoChuKy < 3)
            return Json(new { ok = false,
                error = "Báo cáo 02/BH cần đủ 3 chữ ký mới được gửi giám định." });
        if (phien.IsCancelled)
            return Json(new { ok = false, error = "Phiên đã bị hủy — không thể gửi." });
        if (phien.TrangThaiGd == "THANH_CONG")
            return Json(new { ok = false, error = "Phiên đã gửi thành công trước đó." });

        // Map MauType → LoaiHoSoBhxh
        var loai = MapMauTypeToLoaiHoSo(phien.MauType);
        if (loai == null)
            return Json(new { ok = false,
                error = $"MauType '{phien.MauType}' chưa hỗ trợ gửi giám định." });

        // kyQT cho 01BH/02BH (YYYYMM)
        string? kyQt = null;
        if (loai == LoaiHoSoBhxh.Mau02BH_QuyetToan
         || loai == LoaiHoSoBhxh.Mau01BH_C79)
        {
            // 02BH: dùng cuối quý ⇒ tháng cuối quý của (Quy, Nam)
            // 01BH: dùng tháng kết thúc kỳ (DenNgay) hoặc tháng hiện tại
            if (phien.Quy.HasValue && phien.Nam.HasValue)
                kyQt = $"{phien.Nam:0000}{phien.Quy * 3:00}";
            else if (phien.DenNgay.HasValue)
                kyQt = phien.DenNgay.Value.ToString("yyyyMM");
            else
                kyQt = DateTime.Now.ToString("yyyyMM");
        }

        // Đọc file đã ký + chuyển sang DANG_GUI
        byte[] bytes;
        try { bytes = await _store.ReadAllBytesAsync(phien.SignedFileName!); }
        catch (Exception ex)
        {
            return Json(new { ok = false, error = "Không đọc được file: " + ex.Message });
        }

        phien.TrangThaiGd = "DANG_GUI";
        phien.GdGuiAt     = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var result = await _gdSvc.GuiAsync(loai.Value, bytes, kyQt);

        // Cập nhật kết quả vào DB
        phien.TrangThaiGd    = result.Success ? "THANH_CONG" : "LOI";
        phien.MaGiaoDichGd   = result.MaGiaoDich ?? phien.MaGiaoDichGd;
        phien.GdThongDiep    = result.Message;
        phien.GdResponseJson = result.RawResponse;
        await _db.SaveChangesAsync();

        return Json(new
        {
            ok           = result.Success,
            message      = result.Message,
            error        = result.Success ? null : result.Message,
            maGiaoDich   = result.MaGiaoDich,
            thoiGianTiepNhan = result.ThoiGianTiepNhan,
            trangThai    = phien.TrangThaiGd,
        });
    }

    /// <summary>Ánh xạ <c>MauType</c> nội bộ sang loại hồ sơ chuẩn TT12 BHXH.</summary>
    private static LoaiHoSoBhxh? MapMauTypeToLoaiHoSo(string? mauType) =>
        (mauType ?? "").ToLowerInvariant() switch
        {
            "mau01"   => LoaiHoSoBhxh.DM01_BoPhanChuyenMon,
            "mau02"   => LoaiHoSoBhxh.DM02_NhanLucKCB,
            "mau03"   => LoaiHoSoBhxh.DM03_DanhMucThuoc,
            "mau04"   => LoaiHoSoBhxh.DM04_VatTuYTe,
            "mau05"   => LoaiHoSoBhxh.DM05_DichVuKCB,
            "mau06"   => LoaiHoSoBhxh.DM06_ThietBiYTe,
            "mau01bh" => LoaiHoSoBhxh.Mau01BH_C79,
            "mau02bh" => LoaiHoSoBhxh.Mau02BH_QuyetToan,
            _         => null,
        };

    /// <summary>Test kết nối Cổng BHXH (admin only).</summary>
    [HttpPost] [ValidateAntiForgeryToken]
    public async Task<IActionResult> KiemTraKetNoiBhxh()
    {
        if (!User.IsInRole("ADMIN") && !User.IsInRole("MANAGER"))
            return Json(new { ok = false, error = "Không có quyền." });
        var r = await _gdSvc.KiemTraKetNoiAsync();
        return Json(new { ok = r.Success, message = r.Message });
    }

    // ── Preview Excel (AJAX) ────────────────────────────────────────────────

    [HttpPost]
    public async Task<IActionResult> PreviewExcel(IFormFile? file)
    {
        if (!CanAccess(AppPermissions.Tt12KetXuat))
            return Json(new { ok = false, error = "Không có quyền." });

        if (file == null || file.Length == 0)
            return Json(new { ok = false, error = "Không có file." });

        var ext = Path.GetExtension(file.FileName).ToLower();
        if (ext != ".xlsx" && ext != ".xls")
            return Json(new { ok = false, error = "Chỉ chấp nhận file .xlsx hoặc .xls." });

        try
        {
            using var stream = file.OpenReadStream();
            var result = await _svc.PreviewExcelAsync(stream, maxRows: 1000);
            return Json(new
            {
                ok        = true,
                sheetName = result.SheetName,
                headers   = result.Headers,
                rows      = result.Rows,
                total     = result.TotalRows,
                shown     = result.Rows.Count
            });
        }
        catch (Exception ex)
        {
            return Json(new { ok = false, error = ex.Message });
        }
    }

    // ── Biểu Mẫu 01/BH và 02/BH ─────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> BieuMau01BH()
    {
        if (!CanAccess(AppPermissions.Tt12_01BH)) return NoAccess();
        return View("BieuMauBH", await BuildBieuMauViewModelAsync("01BH"));
    }

    [HttpGet]
    public async Task<IActionResult> BieuMau02BH(int? phienId)
    {
        if (!CanAccess(AppPermissions.Tt12_02BH)) return NoAccess();
        var cfg = await _bmSvc.GetSpConfigAsync("02BH");
        ViewBag.TenSP  = cfg?.TenSP ?? "";
        ViewBag.MoTaSP = cfg?.MoTa  ?? "";

        // Thông tin đơn vị — hiển thị header báo cáo
        var donVi = await _db.DonViThongTins.FirstOrDefaultAsync();
        ViewBag.DonVi_SoYTe       = donVi?.SoYTe       ?? "";
        ViewBag.DonVi_TenBenhVien = donVi?.TenBenhVien ?? "";
        ViewBag.DonVi_MaBenhVien  = donVi?.MaBenhVien  ?? "";
        ViewBag.DonVi_DiaChi      = donVi?.DiaChi      ?? "";

        // ── Danh sách user cho combo NGƯỜI KÝ ─────────────────────────────
        // Loại trừ user thuộc role ADMIN. KTT/TT chỉ load user có tích đúng chức danh.
        var adminUserIds = await (
            from ur in _db.UserRoles
            join r in _db.Roles on ur.RoleId equals r.Id
            where r.Name == "ADMIN"
            select ur.UserId
        ).ToListAsync();
        var adminSet = new HashSet<string>(adminUserIds);

        var allActive = await _db.Users
            .Where(u => u.IsActive)
            .OrderBy(u => u.FullName).ThenBy(u => u.UserName)
            .Select(u => new
            {
                id                = u.Id,
                userName          = u.UserName,
                fullName          = u.FullName,
                isKeToanTruong    = u.IsKeToanTruong,
                isThuTruongDonVi  = u.IsThuTruongDonVi,
            })
            .ToListAsync();
        var nonAdmin = allActive.Where(u => !adminSet.Contains(u.id)).ToList();

        // Lọc theo chức danh
        var kttUsers = nonAdmin.Where(u => u.isKeToanTruong  ).ToList();
        var ttUsers  = nonAdmin.Where(u => u.isThuTruongDonVi).ToList();

        ViewBag.UserListKtt = kttUsers;   // Kế toán trưởng
        ViewBag.UserListTt  = ttUsers;    // Thủ trưởng đơn vị

        // User đang đăng nhập — Người lập biểu (mặc định, không cho thay đổi)
        ViewBag.CurrentUserId   = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        ViewBag.CurrentUserName = User.Identity?.Name ?? "";
        ViewBag.CurrentFullName = User.FindFirstValue("FullName") ?? "";

        // Mở lại phiên cũ
        if (phienId.HasValue)
        {
            var phien = await _db.TT12PhienKetXuats.FindAsync(phienId.Value);
            if (phien != null && phien.MauType == "mau02bh"
                              && !string.IsNullOrEmpty(phien.MetaJson))
            {
                ViewBag.LoadPhienId = phien.Id;
                ViewBag.LoadMeta    = phien.MetaJson;
            }
            else if (phien != null)
            {
                TempData["Error"] = "Phiên này không có dữ liệu snapshot — không thể mở lại. " +
                                    "Vui lòng tạo phiên mới.";
            }
            else
            {
                TempData["Error"] = $"Không tìm thấy phiên #{phienId}.";
            }
        }
        return View("BaoCao02BH");
    }

    // ── Lịch Sử Phiên Báo Cáo 02/BH ─────────────────────────────────────────

    [HttpGet]
    public IActionResult LichSuPhien02BH() =>
        !CanAccess(AppPermissions.Tt12_02BH) ? NoAccess() : View();

    /// <summary>AJAX — danh sách phiên 02/BH kèm filter theo năm/quý.</summary>
    [HttpGet]
    public async Task<IActionResult> DanhSachPhien02BH(int? nam, int? quy, string? q)
    {
        if (!CanAccess(AppPermissions.Tt12_02BH))
            return Json(new { ok = false, error = "Không có quyền." });

        var query = _db.TT12PhienKetXuats
            .Where(x => x.MauType == "mau02bh");

        if (nam.HasValue) query = query.Where(x => x.Nam == nam);
        if (quy.HasValue) query = query.Where(x => x.Quy == quy);
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(x => x.NguoiTao.Contains(q) || x.SignedFileName!.Contains(q));

        var list = await query
            .OrderByDescending(x => x.NgayTao)
            .Take(500)
            .Select(x => new
            {
                id           = x.Id,
                quy          = x.Quy,
                nam          = x.Nam,
                ngayTao      = x.NgayTao,
                nguoiTao     = x.NguoiTao,
                soDong       = x.SoDongImport,
                soChuKy      = x.SoChuKy,
                isCancelled  = x.IsCancelled,
                kyOk         = x.KySoThanhCong,
                fileName     = x.SignedFileName,
                fileSize     = x.SignedSize,
                trangThaiGd  = x.TrangThaiGd,
                maGiaoDichGd = x.MaGiaoDichGd,
                metaJson     = x.MetaJson,
            })
            .ToListAsync();

        // currentUserId để xác định quyền xoá phiên (chỉ NLB signer được xoá)
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

        // Có tồn tại file thực sự trên đĩa không?
        // EF đọc datetime2 với Kind=Unspecified → JSON serialize không có 'Z' →
        // browser hiểu nhầm là LOCAL → lệch múi giờ. Phải SpecifyKind UTC để
        // JS biết đây là UTC và tự convert sang local của browser.
        var result = list.Select(x =>
        {
            // Trích signerUserId của NGƯỜI LẬP BIỂU từ MetaJson để xác định quyền xoá
            string? nlbSignerUserId = null;
            if (!string.IsNullOrEmpty(x.metaJson))
            {
                try
                {
                    using var doc = System.Text.Json.JsonDocument.Parse(x.metaJson);
                    if (doc.RootElement.TryGetProperty("signatures", out var sigsEl)
                        && sigsEl.ValueKind == System.Text.Json.JsonValueKind.Object
                        && sigsEl.TryGetProperty("NGUOILAPBIEU", out var nlbEl)
                        && nlbEl.ValueKind == System.Text.Json.JsonValueKind.Object
                        && nlbEl.TryGetProperty("signerUserId", out var su)
                        && su.ValueKind == System.Text.Json.JsonValueKind.String)
                    {
                        nlbSignerUserId = su.GetString();
                    }
                }
                catch { /* MetaJson lỗi → bỏ qua, canDelete = false */ }
            }

            return new
            {
                x.id, x.quy, x.nam,
                ngayTao      = DateTime.SpecifyKind(x.ngayTao, DateTimeKind.Utc),
                x.nguoiTao,  x.soDong, x.soChuKy, x.isCancelled, x.kyOk,
                x.fileName,  x.fileSize, x.trangThaiGd, x.maGiaoDichGd,
                fileExists  = !string.IsNullOrEmpty(x.fileName) && _store.Exists(x.fileName),
                downloadUrl = string.IsNullOrEmpty(x.fileName) ? null
                    : Url.Action(nameof(DownloadFile), new { phienId = x.id, signed = true }),
                // Chỉ user đã ký vị trí Người lập biểu mới có quyền xoá phiên
                canDelete = !string.IsNullOrEmpty(nlbSignerUserId)
                            && string.Equals(nlbSignerUserId, currentUserId, StringComparison.Ordinal),
            };
        });

        return Json(new { ok = true, rows = result });
    }

    /// <summary>
    /// Hủy chữ ký tại 1 vị trí — đánh dấu phiên là "Đã hủy".
    /// PAdES không xoá được signature đã nhúng, nên chỉ đánh dấu workflow status.
    /// </summary>
    [HttpPost] [ValidateAntiForgeryToken]
    public async Task<IActionResult> HuyChuKy02BH(int phienId, string? viTri)
    {
        if (!CanAccess(AppPermissions.Tt12_02BH))
            return Json(new { ok = false, error = "Không có quyền." });

        var phien = await _db.TT12PhienKetXuats.FindAsync(phienId);
        if (phien == null || phien.MauType != "mau02bh")
            return Json(new { ok = false, error = "Không tìm thấy phiên." });

        // ── Chỉ user đã ký vị trí này mới được hủy ký ──
        // Đọc signatures dict từ MetaJson để tìm signerUserId của vị trí viTri
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        if (!string.IsNullOrEmpty(viTri) && !string.IsNullOrEmpty(phien.MetaJson))
        {
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(phien.MetaJson);
                if (doc.RootElement.TryGetProperty("signatures", out var sigsEl)
                    && sigsEl.ValueKind == System.Text.Json.JsonValueKind.Object
                    && sigsEl.TryGetProperty(viTri, out var sigEl)
                    && sigEl.ValueKind == System.Text.Json.JsonValueKind.Object)
                {
                    string? signerUserId = null;
                    if (sigEl.TryGetProperty("signerUserId", out var su)
                        && su.ValueKind == System.Text.Json.JsonValueKind.String)
                        signerUserId = su.GetString();

                    if (!string.IsNullOrEmpty(signerUserId)
                        && !string.Equals(signerUserId, currentUserId, StringComparison.Ordinal))
                    {
                        return Json(new { ok = false,
                            error = "Chỉ user đã ký vị trí này mới được hủy ký." });
                    }
                }
            }
            catch { /* MetaJson lỗi → fallback cho qua, không chặn */ }
        }

        phien.IsCancelled = true;
        await _db.SaveChangesAsync();
        return Json(new { ok = true, message = "Đã hủy phiên ký." });
    }

    /// <summary>Xoá 1 phiên 02/BH (xoá cả file PDF trên disk).</summary>
    [HttpPost] [ValidateAntiForgeryToken]
    public async Task<IActionResult> XoaPhien02BH(int id)
    {
        if (!CanAccess(AppPermissions.Tt12_02BH))
            return Json(new { ok = false, error = "Không có quyền." });

        var phien = await _db.TT12PhienKetXuats.FindAsync(id);
        if (phien == null || phien.MauType != "mau02bh")
            return Json(new { ok = false, error = "Không tìm thấy phiên." });

        // ── Chỉ user đã ký NGƯỜI LẬP BIỂU mới được xoá phiên ──
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
        if (!string.IsNullOrEmpty(phien.MetaJson))
        {
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(phien.MetaJson);
                string? nlbSignerUserId = null;
                if (doc.RootElement.TryGetProperty("signatures", out var sigsEl)
                    && sigsEl.ValueKind == System.Text.Json.JsonValueKind.Object
                    && sigsEl.TryGetProperty("NGUOILAPBIEU", out var nlbEl)
                    && nlbEl.ValueKind == System.Text.Json.JsonValueKind.Object
                    && nlbEl.TryGetProperty("signerUserId", out var su)
                    && su.ValueKind == System.Text.Json.JsonValueKind.String)
                {
                    nlbSignerUserId = su.GetString();
                }

                // Phiên đã có signer NLB → check quyền. Nếu chưa có (phiên hỏng/cũ),
                // cho qua để tránh chặn cleanup.
                if (!string.IsNullOrEmpty(nlbSignerUserId)
                    && !string.Equals(nlbSignerUserId, currentUserId, StringComparison.Ordinal))
                {
                    return Json(new { ok = false,
                        error = "Chỉ user đã ký vị trí Người lập biểu mới được xoá phiên." });
                }
            }
            catch { /* MetaJson lỗi → fallback cho qua */ }
        }

        // Xoá file trên disk (nếu có)
        foreach (var fn in new[] { phien.XmlFileName, phien.SignedFileName })
        {
            if (string.IsNullOrEmpty(fn) || !_store.Exists(fn)) continue;
            try { System.IO.File.Delete(_store.ResolvePath(fn)); }
            catch { /* best-effort */ }
        }

        _db.TT12PhienKetXuats.Remove(phien);
        await _db.SaveChangesAsync();
        return Json(new { ok = true, message = $"Đã xoá phiên #{id}." });
    }

    /// <summary>AJAX — load báo cáo 02/BH theo Quý + Năm.</summary>
    [HttpPost] [ValidateAntiForgeryToken]
    public async Task<IActionResult> LoadBaoCao02BH(int quy, int nam)
    {
        if (!CanAccess(AppPermissions.Tt12_02BH))
            return Json(new { ok = false, error = "Không có quyền." });

        if (quy < 1 || quy > 4)  return Json(new { ok = false, error = "Quý phải từ 1 đến 4." });
        if (nam < 2000 || nam > 2100)
            return Json(new { ok = false, error = "Năm không hợp lệ." });

        var r = await _bmSvc.LoadBaoCao02BHAsync(quy, nam);
        if (!r.Ok) return Json(new { ok = false, error = r.Error });

        return Json(new
        {
            ok = true, spName = r.SpName, quy = r.Quy, nam = r.Nam,
            rows = r.Rows.Select(x => new
            {
                stt       = x.Stt,
                chiTieu   = x.ChiTieu,
                soLuot    = x.SoLuot,
                tongBv    = x.TongBv,
                tongBh    = x.TongBh,
                bhTt      = x.BhTt,
                nbCct     = x.NbCct,
                nguonKhac = x.NguonKhac,
                nbTt      = x.NbTt,
                isBold    = x.IsBold,
            })
        });
    }

    // DTO dùng chung cho ký số + xuất PDF (client serialize lại từ báo cáo đã load)
    public record BaoCao02BHPayload(
        int Quy, int Nam,
        List<BaoCao02BhRowDto> Rows,
        Dictionary<string, SignedSigDto>? Signatures);

    public record BaoCao02BhRowDto(
        string  Stt,
        string  ChiTieu,
        long    SoLuot,
        decimal TongBv,
        decimal TongBh,
        decimal BhTt,
        decimal NbCct,
        decimal NguonKhac,
        decimal NbTt,
        bool    IsBold);

    public record SignedSigDto(string SignerName, string Serial, string SignedAt, string SignatureXml, string? ChucDanh = null);

    private static readonly Dictionary<string, string> _roleLabels = new()
    {
        ["NGUOILAPBIEU"]   = "Người lập biểu",
        ["KETOANTRUONG"]   = "Kế toán trưởng",
        ["THUTRUONGDONVI"] = "Thủ trưởng đơn vị",
    };

    /// <summary>
    /// Ký PAdES vào PDF báo cáo 02/BH tại 1 vị trí.
    /// Lần đầu: build PDF từ dữ liệu, ký, lưu phiên → trả phienId.
    /// Lần sau: load PDF đã ký, append chữ ký mới (incremental update).
    /// PDF trả về verify được bằng Adobe Reader (Signature Panel).
    /// </summary>
    [HttpPost] [ValidateAntiForgeryToken]
    public async Task<IActionResult> KySoBaoCao02BH([FromBody] KyBaoCaoRequest req)
    {
        if (!CanAccess(AppPermissions.Tt12_02BH))
            return Json(new { ok = false, error = "Không có quyền." });

        if (!_roleLabels.ContainsKey(req.ViTri))
            return Json(new { ok = false, error = "Vị trí ký không hợp lệ." });

        // ── Xác định user ký vị trí này (PHẢI làm TRƯỚC khi build PDF để inject signer
        //    info vào QuestPDF — tránh hiện "(chưa ký)" + thiếu dòng "Người ký:" / "Ngày ký:") ──
        // - NGUOILAPBIEU mặc định = current user
        // - KETOANTRUONG / THUTRUONGDONVI = userId được client chọn
        var signerUserId = req.SignerUserId;
        if (string.IsNullOrEmpty(signerUserId))
        {
            if (req.ViTri == "NGUOILAPBIEU")
                signerUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
            else
                return Json(new { ok = false,
                    error = $"Vị trí {_roleLabels[req.ViTri]} cần chọn người ký." });
        }

        // Verify user tồn tại
        var signerUser = await _db.Users.FindAsync(signerUserId);
        if (signerUser == null)
            return Json(new { ok = false, error = "Không tìm thấy tài khoản người ký." });

        // ── Format display name "ChucDanh + FullName" (vd "BS.CKII Nguyễn Thị Mơ") ──
        var chucDanh    = (signerUser.ChucDanh ?? "").Trim();
        var fullName    = (signerUser.FullName ?? "").Trim();
        var displayName = string.IsNullOrEmpty(chucDanh)
                          ? fullName
                          : (chucDanh + " " + fullName).Trim();

        // ── Lấy PDF nguồn: nếu có phienId thì load từ server, ngược lại build mới ──
        byte[] pdfBytes;
        TT12PhienKetXuat? phien = null;

        if (req.PhienId.HasValue)
        {
            phien = await _db.TT12PhienKetXuats.FindAsync(req.PhienId.Value);
            if (phien == null || string.IsNullOrEmpty(phien.SignedFileName)
                                || !_store.Exists(phien.SignedFileName))
                return Json(new { ok = false, error = "Không tìm thấy phiên PDF đã tồn tại." });

            pdfBytes = await _store.ReadAllBytesAsync(phien.SignedFileName);
        }
        else
        {
            if (req.Rows == null || req.Rows.Count == 0)
                return Json(new { ok = false, error = "Không có dữ liệu báo cáo để ký." });

            // Build PDF unsigned từ rows client gửi (kèm thông tin đơn vị + chữ ký vị trí
            // đang ký để QuestPDF render text "Người ký:" / "Ngày ký:" thay vì "(chưa ký)").
            var donVi = await _db.DonViThongTins.FirstOrDefaultAsync();
            var sigInfoForCurrentRole = new Services.BaoCao02BhPdfBuilder.SignatureInfo
            {
                SignerName = fullName,
                ChucDanh   = chucDanh,
                SignedAt   = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"),
            };
            var pdfInput = new Services.BaoCao02BhPdfBuilder.PdfInput
            {
                Quy = req.Quy, Nam = req.Nam,
                SoYTe       = donVi?.SoYTe       ?? "",
                TenBenhVien = donVi?.TenBenhVien ?? "",
                MaBenhVien  = donVi?.MaBenhVien  ?? "",
                DiaChi      = donVi?.DiaChi      ?? "",
                Rows = req.Rows.Select(r => new Services.BieuMauBHService.BaoCao02BhRow
                {
                    Stt = r.Stt, ChiTieu = r.ChiTieu, SoLuot = r.SoLuot,
                    TongBv = r.TongBv, TongBh = r.TongBh, BhTt = r.BhTt,
                    NbCct = r.NbCct, NguonKhac = r.NguonKhac, NbTt = r.NbTt,
                    IsBold = r.IsBold,
                }).ToList(),
                Signatures = new()
                {
                    [req.ViTri] = sigInfoForCurrentRole,
                },
            };
            pdfBytes = Services.BaoCao02BhPdfBuilder.Build(pdfInput);
        }

        // ── Ký ──
        var signRes = await _pdfSigner.SignPdfAsync(
            pdfBytes, req.ViTri, _roleLabels[req.ViTri], req.Quy, req.Nam,
            signerUserId, displayName);

        if (!signRes.Ok || signRes.SignedPdf == null)
            return Json(new { ok = false, error = signRes.Error ?? "Ký PDF thất bại." });

        // ── Lưu vào storage + DB ──
        string fileName;
        var newSignerInfo = new
        {
            signerUserId = signerUserId,
            userName     = signerUser.UserName,
            fullName     = signerUser.FullName,
            chucDanh     = chucDanh,
            displayName  = displayName,
            signerName   = signRes.SignerName,
            serial       = signRes.Serial,
            signedAt     = signRes.SignedAt,
        };

        if (phien == null)
        {
            fileName = $"BAOCAO_02BH_Q{req.Quy}_{req.Nam}_{DateTime.Now:yyyyMMddHHmmss}_signed.pdf";
            var (saved, _, size) = await _store.SaveAsync(fileName, signRes.SignedPdf);

            // Snapshot dữ liệu báo cáo + chữ ký đầu tiên (lưu để mở lại phiên sau)
            var meta = new
            {
                quy        = req.Quy,
                nam        = req.Nam,
                rows       = req.Rows,
                signatures = new Dictionary<string, object>
                {
                    [req.ViTri] = newSignerInfo,
                },
            };

            phien = new TT12PhienKetXuat
            {
                MauType        = "mau02bh",
                TenFileGoc     = "",
                XmlFileName    = saved,    // reuse column; đây là PDF
                XmlSize        = size,
                SignedFileName = saved,
                SignedSize     = size,
                KySoThanhCong  = true,
                SoDongImport   = req.Rows?.Count ?? 0,
                Quy            = req.Quy,
                Nam            = req.Nam,
                SoChuKy        = 1,
                MetaJson       = System.Text.Json.JsonSerializer.Serialize(meta),
                NgayTao        = DateTime.UtcNow,
                NguoiTao       = User.Identity?.Name ?? "",
            };
            _db.TT12PhienKetXuats.Add(phien);
        }
        else
        {
            // Ghi đè file đã có + tăng số chữ ký + cập nhật signatures trong MetaJson
            var path = _store.ResolvePath(phien.SignedFileName!);
            await System.IO.File.WriteAllBytesAsync(path, signRes.SignedPdf);
            phien.SignedSize = signRes.SignedPdf.Length;
            phien.SoChuKy    = Math.Min(3, phien.SoChuKy + 1);

            // Update MetaJson — thêm chữ ký mới vào dict
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(phien.MetaJson ?? "{}");
                var meta = new Dictionary<string, object?>();
                foreach (var p in doc.RootElement.EnumerateObject())
                    meta[p.Name] = p.Value.Clone();

                // signatures dict
                var sigDict = new Dictionary<string, object>();
                if (meta.TryGetValue("signatures", out var sigEl) && sigEl is System.Text.Json.JsonElement je
                    && je.ValueKind == System.Text.Json.JsonValueKind.Object)
                {
                    foreach (var p in je.EnumerateObject())
                        sigDict[p.Name] = p.Value.Clone();
                }
                sigDict[req.ViTri] = newSignerInfo;
                meta["signatures"] = sigDict;

                phien.MetaJson = System.Text.Json.JsonSerializer.Serialize(meta);
            }
            catch
            {
                // Best-effort — nếu MetaJson lỗi thì rebuild tối thiểu
                phien.MetaJson = System.Text.Json.JsonSerializer.Serialize(new
                {
                    quy = phien.Quy, nam = phien.Nam,
                    signatures = new Dictionary<string, object> { [req.ViTri] = newSignerInfo },
                });
            }
        }
        await _db.SaveChangesAsync();

        return Json(new
        {
            ok           = true,
            phienId      = phien.Id,
            fileName     = phien.SignedFileName,
            fileSize     = phien.SignedSize,
            downloadUrl  = Url.Action(nameof(DownloadFile),
                                      new { phienId = phien.Id, signed = true }),
            signerName   = signRes.SignerName,
            chucDanh     = chucDanh,
            displayName  = displayName,
            signerUserId = signerUserId,
            serial       = signRes.Serial,
            signedAt     = signRes.SignedAt,
        });
    }

    public record KyBaoCaoRequest(
        int?    PhienId,
        string  ViTri,
        int     Quy,
        int     Nam,
        string? SignerUserId,                 // user thực hiện ký vị trí này
        List<BaoCao02BhRowDto>? Rows);

    /// <summary>
    /// Xuất PDF báo cáo 02/BH (KHÔNG ký — dùng khi user chỉ muốn xem/tải PDF thô).
    /// Nếu muốn PDF đã ký → dùng endpoint <see cref="KySoBaoCao02BH"/> rồi
    /// download qua <see cref="DownloadFile"/> theo phienId.
    /// </summary>
    [HttpPost] [ValidateAntiForgeryToken]
    public async Task<IActionResult> XuatPdfBaoCao02BH([FromBody] BaoCao02BHPayload payload)
    {
        if (!CanAccess(AppPermissions.Tt12_02BH)) return NoAccess();

        var donVi = await _db.DonViThongTins.FirstOrDefaultAsync();
        var input = new Services.BaoCao02BhPdfBuilder.PdfInput
        {
            Quy = payload.Quy, Nam = payload.Nam,
            SoYTe       = donVi?.SoYTe       ?? "",
            TenBenhVien = donVi?.TenBenhVien ?? "",
            MaBenhVien  = donVi?.MaBenhVien  ?? "",
            DiaChi      = donVi?.DiaChi      ?? "",
            Rows = payload.Rows.Select(r => new Services.BieuMauBHService.BaoCao02BhRow
            {
                Stt = r.Stt, ChiTieu = r.ChiTieu, SoLuot = r.SoLuot,
                TongBv = r.TongBv, TongBh = r.TongBh, BhTt = r.BhTt,
                NbCct = r.NbCct, NguonKhac = r.NguonKhac, NbTt = r.NbTt,
                IsBold = r.IsBold,
            }).ToList(),
            Signatures = payload.Signatures?.ToDictionary(
                kv => kv.Key,
                kv => new Services.BaoCao02BhPdfBuilder.SignatureInfo
                {
                    SignerName = kv.Value.SignerName,
                    ChucDanh   = kv.Value.ChucDanh ?? "",
                    Serial     = kv.Value.Serial,
                    SignedAt   = kv.Value.SignedAt,
                }) ?? new(),
        };

        var bytes    = Services.BaoCao02BhPdfBuilder.Build(input);
        var fileName = $"BAOCAO_02BH_Q{payload.Quy}_{payload.Nam}_{DateTime.Now:yyyyMMddHHmm}.pdf";
        return File(bytes, "application/pdf", fileName);
    }

    private async Task<BieuMauBHViewModel> BuildBieuMauViewModelAsync(string mauType)
    {
        var cfg = await _bmSvc.GetSpConfigAsync(mauType);
        return new BieuMauBHViewModel
        {
            MauType   = mauType,
            TenSP     = cfg?.TenSP  ?? "",
            MoTaSP    = cfg?.MoTa   ?? "",
            Fields    = FHC.XMLCheckData.Web.Services.BieuMauBHService.GetFields(mauType),
            TieuDe    = mauType == "01BH"
                ? "Biểu Mẫu 01/BH — Tổng hợp đề nghị thanh toán KCB BHYT"
                : "Biểu Mẫu 02/BH — Tổng hợp chi phí KCB",
        };
    }

    /// <summary>AJAX — Load dữ liệu từ SP theo Từ ngày / Đến ngày.</summary>
    [HttpPost] [ValidateAntiForgeryToken]
    public async Task<IActionResult> LoadDataBieuMau(string mauType, DateTime? tuNgay, DateTime? denNgay)
    {
        if (!CanAccess(PermForMau(mauType)))
            return Json(new { ok = false, error = "Không có quyền." });

        if (tuNgay == null || denNgay == null)
            return Json(new { ok = false, error = "Vui lòng chọn Từ ngày và Đến ngày." });
        if (denNgay < tuNgay)
            return Json(new { ok = false, error = "Đến ngày phải lớn hơn hoặc bằng Từ ngày." });

        var result = await _bmSvc.LoadDataAsync(mauType, tuNgay, denNgay);
        if (!result.Ok)
            return Json(new { ok = false, error = result.Error });

        // Chỉ trả về các field theo định nghĩa biểu mẫu (giữ thứ tự chuẩn)
        var fields  = FHC.XMLCheckData.Web.Services.BieuMauBHService.GetFields(mauType);
        var headers = fields.Select(f => f.Key).ToList();
        var rows    = result.Rows.Select(r => headers
            .Select(h => r.TryGetValue(h, out var v) ? v : "")
            .ToList()).ToList();

        return Json(new
        {
            ok = true,
            spName = result.SpName,
            headers,
            rows,
            total  = rows.Count,
        });
    }

    /// <summary>
    /// Xuất XML biểu mẫu (có tuỳ chọn ký số) — lưu lên server + trả JSON
    /// chứa phienId, URL download file XML và file ký số (dùng chung
    /// endpoint <see cref="DownloadFile"/> / <see cref="GuiGiamDinh"/>
    /// với chức năng Kết Xuất XML).
    /// </summary>
    [HttpPost] [ValidateAntiForgeryToken]
    public async Task<IActionResult> XuatXmlBieuMau(
        string mauType, DateTime? tuNgay, DateTime? denNgay, bool kySo = false)
    {
        if (!CanAccess(PermForMau(mauType))) return NoAccess();

        if (tuNgay == null || denNgay == null)
            return Json(new { ok = false, error = "Vui lòng chọn Từ ngày và Đến ngày trước khi xuất XML." });

        var data = await _bmSvc.LoadDataAsync(mauType, tuNgay, denNgay);
        if (!data.Ok)
            return Json(new { ok = false, error = data.Error ?? "Không load được dữ liệu." });

        // 1. Build & lưu XML (chưa ký)
        var (xmlBytes, xmlFileName) = _bmSvc.BuildXml(mauType, data.Rows, kySo);
        var (xmlSaved, _, xmlSize)  = await _store.SaveAsync(xmlFileName, xmlBytes);

        // 2. Ký số (nếu yêu cầu) — lưu file ký riêng
        string? signedSaved = null;
        long?   signedSize  = null;
        bool    kyOk        = false;
        string? kyMsg       = null;

        if (kySo)
        {
            var activeNcc = await _cksSvc.GetActiveProviderAsync();
            if (string.IsNullOrWhiteSpace(activeNcc))
            {
                kyMsg = "Chưa thiết lập nhà cung cấp CKS đang dùng. " +
                        "Vui lòng vào Quản Trị → Chữ Ký Số để cấu hình và kích hoạt.";
            }
            else
            {
                var cksCfg = await _cksSvc.GetDecryptedAsync(activeNcc);
                var res    = await _sigSvc.SignXmlAsync(xmlBytes, activeNcc, cksCfg);
                if (res.Success)
                {
                    var signedName = Path.GetFileNameWithoutExtension(xmlSaved) + "_signed.xml";
                    var (s, _, sz) = await _store.SaveAsync(signedName, res.Bytes);
                    signedSaved = s;
                    signedSize  = sz;
                    kyOk        = true;
                }
                else
                {
                    kyMsg = res.Message;
                }
            }
        }

        // 3. Lưu phiên kết xuất
        var phien = new FHC.XMLCheckData.Core.Entities.TT12PhienKetXuat
        {
            MauType        = mauType.ToLower() == "02bh" ? "mau02bh" : "mau01bh",
            TenFileGoc     = "",   // không có file Excel đầu vào — nguồn là SP
            XmlFileName    = xmlSaved,
            XmlSize        = xmlSize,
            SignedFileName = signedSaved,
            SignedSize     = signedSize,
            KySoThanhCong  = kyOk,
            ThongBaoKySo   = kyMsg,
            SoDongImport   = data.Rows.Count,
            NgayTao        = DateTime.UtcNow,
            NguoiTao       = User.Identity?.Name ?? "",
        };
        _db.TT12PhienKetXuats.Add(phien);
        await _db.SaveChangesAsync();

        return Json(new
        {
            ok      = true,
            phienId = phien.Id,
            soDong  = data.Rows.Count,
            mauType = phien.MauType,
            xml = new
            {
                fileName = xmlSaved,
                size     = xmlSize,
                url      = Url.Action(nameof(DownloadFile),
                                      new { phienId = phien.Id, signed = false }),
            },
            ky = kySo ? new
            {
                requested = true,
                ok        = kyOk,
                message   = kyMsg,
                fileName  = signedSaved,
                size      = signedSize,
                url       = signedSaved == null ? null
                            : Url.Action(nameof(DownloadFile),
                                         new { phienId = phien.Id, signed = true }),
            } : null,
        });
    }

    /// <summary>Lưu tên Stored Procedure cho biểu mẫu 01BH / 02BH.</summary>
    [HttpPost] [ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuSpBieuMau(string mauType, string tenSP, string? moTa)
    {
        if (!CanAccess(PermForMau(mauType)))
            return Json(new { ok = false, error = "Không có quyền." });

        if (string.IsNullOrWhiteSpace(tenSP))
            return Json(new { ok = false, error = "Tên Stored Procedure không được để trống." });

        await _bmSvc.SaveSpConfigAsync(mauType, tenSP, moTa,
            User.Identity?.Name ?? "ADMIN");
        return Json(new { ok = true, message = "Đã lưu cấu hình Stored Procedure." });
    }

    /// <summary>Test kết nối SP — gọi thử với ngày mẫu để xác minh SP tồn tại và tham số đúng.</summary>
    [HttpPost] [ValidateAntiForgeryToken]
    public async Task<IActionResult> TestSpBieuMau(string mauType)
    {
        if (!CanAccess(PermForMau(mauType)))
            return Json(new { ok = false, error = "Không có quyền." });

        var today   = DateTime.Today;
        var tuNgay  = today.AddMonths(-1);
        var denNgay = today;

        var data = await _bmSvc.LoadDataAsync(mauType, tuNgay, denNgay);
        if (!data.Ok)
            return Json(new { ok = false, message = data.Error });

        return Json(new
        {
            ok = true,
            message = $"SP '{data.SpName}' hoạt động — trả về {data.Rows.Count} dòng " +
                      $"(test từ {tuNgay:dd/MM/yyyy} đến {denNgay:dd/MM/yyyy})."
        });
    }

    // ── Cấu hình Field ──────────────────────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> CauHinhField(string mauType = "mau01")
    {
        if (!CanAccess(AppPermissions.Tt12CauHinh)) return NoAccess();

        mauType = mauType.ToLower();
        if (!ThongTu12FieldDefs.ByMauType.ContainsKey(mauType))
            mauType = "mau01";

        var defaults = ThongTu12FieldDefs.ByMauType[mauType];
        var overrides = await _db.ThongTu12CauHinhFields
            .Where(x => x.MauType == mauType)
            .ToDictionaryAsync(x => x.FieldName, StringComparer.OrdinalIgnoreCase);

        ViewBag.MauType    = mauType;
        ViewBag.MauLabels  = ThongTu12FieldDefs.MauLabels;
        ViewBag.Defaults   = defaults;
        ViewBag.Overrides  = overrides;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveField(
        string mauType,
        string fieldName,
        bool   isRequired,
        string? dataType,
        int?   maxLength,
        string? dateFormat,
        string? allowedValues,
        string? regexPattern,
        string? ghiChu)
    {
        if (!CanAccess(AppPermissions.Tt12CauHinh))
            return Json(new { ok = false, error = "Không có quyền." });

        mauType   = mauType.ToLower();
        fieldName = fieldName.Trim();

        var existing = await _db.ThongTu12CauHinhFields
            .FirstOrDefaultAsync(x => x.MauType == mauType && x.FieldName == fieldName);

        if (existing == null)
        {
            existing = new ThongTu12CauHinhField { MauType = mauType, FieldName = fieldName };
            _db.ThongTu12CauHinhFields.Add(existing);
        }

        existing.IsRequired    = isRequired;
        existing.DataType      = string.IsNullOrWhiteSpace(dataType) ? null : dataType;
        existing.MaxLength     = maxLength;
        existing.DateFormat    = string.IsNullOrWhiteSpace(dateFormat) ? null : dateFormat;
        existing.AllowedValues = string.IsNullOrWhiteSpace(allowedValues) ? null : allowedValues.Trim();
        existing.RegexPattern  = string.IsNullOrWhiteSpace(regexPattern) ? null : regexPattern.Trim();
        existing.GhiChu        = string.IsNullOrWhiteSpace(ghiChu) ? null : ghiChu.Trim();
        existing.UpdatedAt     = DateTime.UtcNow;
        existing.UpdatedBy     = User.Identity?.Name ?? "";

        await _db.SaveChangesAsync();
        return Json(new { ok = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetField(string mauType, string fieldName)
    {
        if (!CanAccess(AppPermissions.Tt12CauHinh))
            return Json(new { ok = false, error = "Không có quyền." });

        mauType   = mauType.ToLower();
        var item  = await _db.ThongTu12CauHinhFields
            .FirstOrDefaultAsync(x => x.MauType == mauType && x.FieldName == fieldName);

        if (item != null)
        {
            _db.ThongTu12CauHinhFields.Remove(item);
            await _db.SaveChangesAsync();
        }
        return Json(new { ok = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetAllFields(string mauType)
    {
        if (!CanAccess(AppPermissions.Tt12CauHinh))
            return Json(new { ok = false, error = "Không có quyền." });

        mauType   = mauType.ToLower();
        var items = await _db.ThongTu12CauHinhFields
            .Where(x => x.MauType == mauType)
            .ToListAsync();

        _db.ThongTu12CauHinhFields.RemoveRange(items);
        await _db.SaveChangesAsync();
        return Json(new { ok = true });
    }
}

public class BieuMauBHViewModel
{
    public string MauType { get; set; } = "";   // "01BH" | "02BH"
    public string TenSP   { get; set; } = "";
    public string MoTaSP  { get; set; } = "";
    public string TieuDe  { get; set; } = "";
    public (string Key, string Label)[] Fields { get; set; } = Array.Empty<(string, string)>();
}
