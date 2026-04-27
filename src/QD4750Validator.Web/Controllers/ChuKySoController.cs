using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FHC.XMLCheckData.Web.Data;
using FHC.XMLCheckData.Web.Services;

namespace FHC.XMLCheckData.Web.Controllers;

// ── Schema định nghĩa field cho từng nhà cung cấp CKS ────────────────────────
public static class ChuKySoSchema
{
    public record FieldDef(
        string Key,
        string Label,
        bool   Sensitive,
        string? Placeholder = null,
        string? Help        = null);

    public record ProviderDef(
        string   Name,
        string   Icon,
        string   Color,
        FieldDef[] Fields);

    // Thứ tự hiển thị tab = thứ tự khai báo dưới đây
    public static readonly Dictionary<string, ProviderDef> Providers = new()
    {
        ["SDS"] = new("SDS — EasyCA", "fas fa-usb", "#1565C0", new[]
        {
            new FieldDef("MayChur",     "URL máy chủ ký số",  false, "https://sign.easyca.vn/api/"),
            new FieldDef("TenDangNhap", "Tên đăng nhập",      false),
            new FieldDef("MatKhau",     "Mật khẩu",           true),
            new FieldDef("SoSeri",      "Số sê-ri chứng thư", false),
            new FieldDef("MaPin",       "Mã PIN",             true),
        }),

        ["VNPT"] = new("VNPT SmartCA", "fas fa-cloud", "#C62828", new[]
        {
            new FieldDef("MayChur",       "URL máy chủ",                false, "https://cloudca.vnpt.vn"),
            new FieldDef("ClientId",      "Client ID",                  false),
            new FieldDef("ClientSecret",  "Client Secret",              true),
            new FieldDef("TenDangNhap",   "Tên đăng nhập",              false),
            new FieldDef("MatKhau",       "Mật khẩu",                   true),
            new FieldDef("SoSeri",        "Số sê-ri chứng thư",         false),
            new FieldDef("BiMatTaiKhoan", "Bí mật tài khoản (TOTP)",    true,  null,
                "Chuỗi Base64 HMAC-SHA1 dùng để tạo OTP tự động 30 giây"),
            new FieldDef("UrlESeal",      "URL eSeal (tuỳ chọn)",       false),
            new FieldDef("UrlAuth",       "URL Auth (tuỳ chọn)",        false, null,
                "URL OAuth2 đầy đủ — chỉ điền nếu không dùng path mặc định. " +
                "VD: https://gwsca.vnpt.vn/sca/sp769/auth/v1/token. " +
                "Bỏ trống để hệ thống tự dò các path /auth/v1/token, /auth/token, /v1/auth/token."),
        }),

        ["Viettel"] = new("Viettel-CA", "fas fa-broadcast-tower", "#E53935", new[]
        {
            new FieldDef("MayChur",      "URL máy chủ",        false, "https://cas.viettel.vn"),
            new FieldDef("ProfileId",    "Profile ID",         false),
            new FieldDef("ClientId",     "Client ID",          false),
            new FieldDef("ClientSecret", "Client Secret",      true),
            new FieldDef("TenDangNhap",  "Tên đăng nhập",      false),
            new FieldDef("MatKhau",      "Mật khẩu",           true),
            new FieldDef("SoSeri",       "Số sê-ri chứng thư", false),
        }),

        ["Token"] = new("USB Token", "fas fa-key", "#6A1B9A", new[]
        {
            new FieldDef("ChuDeChungChi",  "Subject chứng thư (lọc)",  false, "CN=TEN_DON_VI, O=...",
                "Tên chủ thể trên chứng thư để nhận dạng đúng token khi có nhiều thiết bị"),
            new FieldDef("SoSeriChungChi", "Số sê-ri chứng thư (lọc)", false, null,
                "Lọc chứng thư theo sê-ri khi có nhiều chứng thư trên cùng token"),
            new FieldDef("TenKho",         "Kho chứng thư (Store)",    false, "My",
                "Mặc định: My. Có thể dùng Root hoặc CA"),
        }),

        ["FPT"] = new("FPT — eSignCloud", "fas fa-signature", "#1565C0", new[]
        {
            new FieldDef("MayChur",        "URL máy chủ",          false, "https://esigncloud.fpt.vn"),
            new FieldDef("AgreementUuid",  "Agreement UUID",       false),
            new FieldDef("MaPin",          "Mã PIN xác thực",      true),
            new FieldDef("RelyingParty",   "Relying Party",        false),
            new FieldDef("TenDangNhap_RP", "Tên đăng nhập RP",     false),
            new FieldDef("MatKhau_RP",     "Mật khẩu RP",          true),
            new FieldDef("ChuKy_RP",       "Chữ ký RP",            false, null,
                "Chuỗi chữ ký HMAC xác thực Relying Party với eSignCloud server"),
            new FieldDef("DuongDanKho",    "Đường dẫn file .p12",  false, "C:\\certs\\rp.p12"),
            new FieldDef("MatKhauKho",     "Mật khẩu file .p12",   true),
        }),

        ["FPTCloud"] = new("FPT — Cloud Sign", "fas fa-cloud-upload-alt", "#0277BD", new[]
        {
            new FieldDef("MayChur",        "URL máy chủ",               false, "https://fptesignxml.fpt.vn"),
            new FieldDef("AgreementUuid",  "Agreement UUID",            false),
            new FieldDef("MaXacThuc",      "Mã xác thực (Auth Code)",   true),
            new FieldDef("RelyingParty",   "Relying Party",             false),
            new FieldDef("TenDangNhap_RP", "Tên đăng nhập RP",          false),
            new FieldDef("MatKhau_RP",     "Mật khẩu RP",               true),
            new FieldDef("ChuKy_RP",       "Chữ ký RP",                 false),
            new FieldDef("DuongDanKho",    "Đường dẫn file .p12",       false, "C:\\certs\\rp.p12"),
            new FieldDef("MatKhauKho",     "Mật khẩu file .p12",        true),
        }),

        ["VIN"] = new("Visnam HSM", "fas fa-server", "#2E7D32", new[]
        {
            new FieldDef("MayChur",   "URL máy chủ HSM", false, "https://hsm.visnam.vn/",
                "Lưu ý: URL phải kết thúc bằng dấu /"),
            new FieldDef("ApiKey",    "API Key",         true),
            new FieldDef("SecretKey", "Secret Key",      true),
        }),

        ["SoftDream"] = new("SoftDream CA", "fas fa-moon", "#5E35B1", new[]
        {
            new FieldDef("MayChur",     "Server URL",          false, "https://ca.softdream.vn"),
            new FieldDef("TenDangNhap", "Username",            false),
            new FieldDef("MatKhau",     "Password",            true),
            new FieldDef("SoSeri",      "Serial chứng thư",    false),
            new FieldDef("MaPin",       "Mã PIN",              true),
        }),
    };

    public static HashSet<string> SensitiveKeys(string provider) =>
        Providers.TryGetValue(provider, out var def)
            ? def.Fields.Where(f => f.Sensitive).Select(f => f.Key).ToHashSet()
            : [];
}

// ── Controller ────────────────────────────────────────────────────────────────
[Authorize]   // user thường được phép sửa CKS cá nhân; ADMIN check thêm cho scope=org
public class ChuKySoController(AppDbContext db, ChuKySoService svc, IHttpClientFactory http) : Controller
{
    // ── Helper ──────────────────────────────────────────────────────────────
    /// <summary>
    /// scope = "org" → CKS doanh nghiệp (ADMIN only).
    /// scope = "me"  → CKS cá nhân của user đang đăng nhập.
    /// </summary>
    private string? OwnerFromScope(string? scope)
        => scope == "me"
            ? User.FindFirstValue(System.Security.Claims.ClaimTypes.NameIdentifier)
            : null;

    private bool ScopeAllowed(string? scope)
        => scope == "me"                                // mọi user → CKS cá nhân
           || FHC.XMLCheckData.Core.Security.RoleHelper
                  .HasPermission(User, "admin_cks");    // ADMIN bypass / cần claim admin_cks

    // ── Shortcut cho "Cấu hình của tôi" ─────────────────────────────────────
    [HttpGet]
    public IActionResult CauHinhCaNhan(string? tab)
        => RedirectToAction(nameof(CauHinh), new { tab, scope = "me" });

    // ── Trang cấu hình ──────────────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> CauHinh(string? tab, string? scope)
    {
        if (!ScopeAllowed(scope))
        {
            TempData["Error"] = "Bạn không có quyền cấu hình CKS doanh nghiệp.";
            return RedirectToAction(nameof(CauHinh), new { tab, scope = "me" });
        }

        var owner = OwnerFromScope(scope);

        var allValues   = new Dictionary<string, Dictionary<string, string?>>();
        var allSaved    = new Dictionary<string, HashSet<string>>();
        var lastUpdated = new Dictionary<string, DateTime?>();

        foreach (var provKey in ChuKySoSchema.Providers.Keys)
        {
            var (vals, saved) = await svc.GetDisplayAsync(provKey, owner);
            allValues[provKey] = vals;
            allSaved[provKey]  = saved;

            var lastRow = await db.ChuKySoCauHinhs
                .Where(x => x.OwnerUserId == owner && x.NhaCungCap == provKey)
                .OrderByDescending(x => x.UpdatedAt)
                .Select(x => (DateTime?)x.UpdatedAt)
                .FirstOrDefaultAsync();
            lastUpdated[provKey] = lastRow;
        }

        ViewBag.AllValues      = allValues;
        ViewBag.AllSaved       = allSaved;
        ViewBag.LastUpdated    = lastUpdated;
        ViewBag.ActiveTab      = tab ?? ChuKySoSchema.Providers.Keys.First();
        ViewBag.ActiveProvider = await svc.GetActiveProviderAsync(owner);
        ViewBag.Scope          = scope ?? "org";
        ViewBag.IsPersonal     = owner != null;
        return View();
    }

    // ── Đặt / huỷ NCC đang dùng ─────────────────────────────────────────────
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DatLamDangDung(string? nhaCungCap, string? scope)
    {
        if (!ScopeAllowed(scope))
            return Json(new { ok = false, error = "Không có quyền với scope này." });

        var owner = OwnerFromScope(scope);

        if (string.IsNullOrWhiteSpace(nhaCungCap))
        {
            await svc.SetActiveProviderAsync(null, User.Identity?.Name ?? "ADMIN", owner);
            return Json(new { ok = true, nhaCungCap = (string?)null, message = "Đã huỷ kích hoạt CKS." });
        }

        if (!ChuKySoSchema.Providers.TryGetValue(nhaCungCap, out var provDef))
            return Json(new { ok = false, error = "Nhà cung cấp không hợp lệ." });

        if (!await svc.HasConfigAsync(nhaCungCap, owner))
            return Json(new { ok = false, error = $"Chưa có cấu hình cho {provDef.Name}. Lưu cấu hình trước." });

        await svc.SetActiveProviderAsync(nhaCungCap, User.Identity?.Name ?? "ADMIN", owner);
        return Json(new { ok = true, nhaCungCap, message = $"Đã chọn {provDef.Name}." });
    }

    // ── Thông tin NCC đang dùng (dành cho AJAX từ trang khác) ───────────────
    [HttpGet]
    public async Task<IActionResult> ActiveProviderInfo(string? scope)
    {
        var owner = OwnerFromScope(scope);
        var key   = await svc.GetActiveProviderAsync(owner);
        if (string.IsNullOrWhiteSpace(key) || !ChuKySoSchema.Providers.TryGetValue(key, out var prov))
            return Json(new { active = false });

        return Json(new
        {
            active = true,
            key,
            name  = prov.Name,
            icon  = prov.Icon,
            color = prov.Color,
        });
    }

    // ── Lưu cấu hình provider ────────────────────────────────────────────────
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuCauHinh(string nhaCungCap, string? scope, [FromForm] IFormCollection form)
    {
        if (!ScopeAllowed(scope))
            return Json(new { ok = false, error = "Không có quyền với scope này." });
        if (!ChuKySoSchema.Providers.TryGetValue(nhaCungCap, out var provDef))
            return Json(new { ok = false, error = "Nhà cung cấp không hợp lệ." });

        var values = provDef.Fields.ToDictionary(
            f => f.Key,
            f => form[f.Key].FirstOrDefault());

        await svc.SaveProviderAsync(nhaCungCap, values,
            ChuKySoSchema.SensitiveKeys(nhaCungCap),
            User.Identity?.Name ?? "ADMIN",
            OwnerFromScope(scope));

        return Json(new { ok = true });
    }

    // ── Đặt lại cấu hình provider ────────────────────────────────────────────
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DatLaiCauHinh(string nhaCungCap, string? scope)
    {
        if (!ScopeAllowed(scope))
            return Json(new { ok = false, error = "Không có quyền với scope này." });
        if (!ChuKySoSchema.Providers.ContainsKey(nhaCungCap))
            return Json(new { ok = false, error = "Nhà cung cấp không hợp lệ." });

        await svc.ResetProviderAsync(nhaCungCap, OwnerFromScope(scope));
        return Json(new { ok = true });
    }

    // ── Kiểm tra kết nối ────────────────────────────────────────────────────
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> KiemTraKetNoi(string nhaCungCap, string? scope)
    {
        if (!ScopeAllowed(scope))
            return Json(new { ok = false, message = "Không có quyền." });
        if (!ChuKySoSchema.Providers.TryGetValue(nhaCungCap, out var provDef))
            return Json(new { ok = false, message = "Nhà cung cấp không hợp lệ." });

        var owner = OwnerFromScope(scope);
        if (!await svc.HasConfigAsync(nhaCungCap, owner))
            return Json(new { ok = false, message = "Chưa có cấu hình — vui lòng lưu cấu hình trước." });

        // USB Token — không thể test server-side
        if (nhaCungCap == "Token")
            return Json(new
            {
                ok      = true,
                message = "USB Token: Thiết bị token hoạt động phía client, không thể kiểm tra từ server. " +
                          "Vui lòng chạy thử kết xuất XML để xác nhận token hoạt động."
            });

        var config = await svc.GetDecryptedAsync(nhaCungCap, owner);
        if (!config.TryGetValue("MayChur", out var mayChur) || string.IsNullOrWhiteSpace(mayChur))
            return Json(new { ok = false, message = "Thiếu cấu hình URL máy chủ (MayChur)." });

        // Kiểm tra kết nối HTTP cơ bản đến server URL
        try
        {
            var client = http.CreateClient("ChuKySoTest");
            client.Timeout = TimeSpan.FromSeconds(10);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("QD4750-Validator/1.0");

            // Dùng HEAD để tránh tải nội dung; fallback GET nếu HEAD không hỗ trợ
            HttpResponseMessage resp;
            try
            {
                resp = await client.SendAsync(
                    new HttpRequestMessage(HttpMethod.Head, mayChur));
            }
            catch
            {
                resp = await client.GetAsync(mayChur);
            }

            var code = (int)resp.StatusCode;

            // Phân loại theo mã HTTP:
            //   2xx → kết nối + phản hồi bình thường
            //   3xx → chuyển hướng (URL chưa đúng)
            //   4xx → server chạy, nhưng endpoint/xác thực sai
            //   5xx → server lỗi nội bộ
            if (code >= 200 && code < 300)
                return Json(new
                {
                    ok = true, status = "success",
                    message = $"Kết nối đến {mayChur} thành công, máy chủ phản hồi HTTP {code}."
                });

            if (code >= 300 && code < 400)
                return Json(new
                {
                    ok = true, status = "warning",
                    message = $"Máy chủ đang chuyển hướng (HTTP {code}). Kiểm tra lại URL máy chủ — có thể thiếu đường dẫn hoặc dùng sai giao thức HTTP/HTTPS."
                });

            if (code >= 400 && code < 500)
                return Json(new
                {
                    ok = true, status = "warning",
                    message = $"Kết nối đến {mayChur} OK, nhưng server trả về HTTP {code}. " +
                              "Đường dẫn endpoint chưa đúng hoặc thiếu thông tin xác thực (Client ID, Secret). " +
                              "Xác thực đầy đủ sẽ tích hợp khi SDK được tích hợp."
                });

            // 5xx
            return Json(new
            {
                ok = true, status = "warning",
                message = $"Kết nối đến {mayChur} OK, nhưng máy chủ trả về lỗi HTTP {code} (lỗi phía server). " +
                          "Máy chủ đang hoạt động nhưng có vấn đề nội bộ — thử lại sau."
            });
        }
        catch (HttpRequestException ex)
        {
            return Json(new
            {
                ok = false, status = "error",
                message = $"Không thể kết nối đến {mayChur}: {ex.Message}"
            });
        }
        catch (TaskCanceledException)
        {
            return Json(new
            {
                ok = false, status = "error",
                message = $"Timeout khi kết nối đến {mayChur} (quá 10 giây). Kiểm tra lại địa chỉ URL và cài đặt firewall."
            });
        }
        catch (Exception ex)
        {
            return Json(new
            {
                ok = false, status = "error",
                message = $"Lỗi kiểm tra kết nối: {ex.Message}"
            });
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // Ảnh chữ ký — upload / preview / xoá
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>Upload ảnh chữ ký (PNG/JPG, tối đa ~500KB).</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadAnhChuKy(IFormFile? file, string? scope)
    {
        if (!ScopeAllowed(scope))
            return Json(new { ok = false, error = "Không có quyền." });

        if (file == null || file.Length == 0)
            return Json(new { ok = false, error = "Chưa chọn file." });

        if (file.Length > 500 * 1024)
            return Json(new { ok = false, error = "File quá lớn (tối đa 500KB)." });

        var ct = file.ContentType?.ToLowerInvariant() ?? "";
        if (ct != "image/png" && ct != "image/jpeg" && ct != "image/jpg")
            return Json(new { ok = false, error = "Chỉ chấp nhận PNG hoặc JPG." });

        using var ms = new MemoryStream();
        await file.CopyToAsync(ms);

        await svc.SaveSignatureImageAsync(
            OwnerFromScope(scope),
            ms.ToArray(),
            User.Identity?.Name ?? "");

        return Json(new { ok = true, message = "Đã lưu ảnh chữ ký." });
    }

    /// <summary>Lấy ảnh chữ ký hiện tại (để preview). Trả 204 nếu chưa có.</summary>
    [HttpGet]
    public async Task<IActionResult> AnhChuKy(string? scope)
    {
        if (!ScopeAllowed(scope)) return Forbid();
        var bytes = await svc.GetSignatureImageAsync(OwnerFromScope(scope));
        if (bytes == null || bytes.Length == 0) return NoContent();

        // Detect MIME từ magic bytes (PNG signature: 89 50 4E 47, JPEG: FF D8 FF)
        var mime = bytes.Length >= 4 && bytes[0] == 0x89 && bytes[1] == 0x50
                   ? "image/png"
                   : "image/jpeg";
        return File(bytes, mime);
    }

    /// <summary>
    /// Lấy ảnh chữ ký của 1 user cụ thể — dùng để hiển thị trên form 02/BH.
    /// Bất kỳ user đăng nhập nào cũng truy cập được (ảnh là public visual).
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> AnhChuKyByUser(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId)) return NotFound();
        var bytes = await svc.GetSignatureImageAsync(userId);
        if (bytes == null || bytes.Length == 0) return NoContent();
        var mime = bytes.Length >= 4 && bytes[0] == 0x89 && bytes[1] == 0x50
                   ? "image/png"
                   : "image/jpeg";
        return File(bytes, mime);
    }

    /// <summary>Xoá ảnh chữ ký.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> XoaAnhChuKy(string? scope)
    {
        if (!ScopeAllowed(scope))
            return Json(new { ok = false, error = "Không có quyền." });

        await svc.DeleteSignatureImageAsync(OwnerFromScope(scope));
        return Json(new { ok = true, message = "Đã xoá ảnh chữ ký." });
    }
}
