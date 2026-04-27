using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FHC.XMLCheckData.Core.Constants;
using FHC.XMLCheckData.Core.Entities;
using FHC.XMLCheckData.Core.Interfaces;
using FHC.XMLCheckData.Core.Security;
using FHC.XMLCheckData.Core.ValidationRules.Base;
using FHC.XMLCheckData.Web.Config;
using FHC.XMLCheckData.Web.Data;
using System.Text.Json;

namespace FHC.XMLCheckData.Web.Controllers;

[Authorize(Roles = "ADMIN")]
public class CauHinhController : Controller
{
    private readonly AppDbContext    _db;
    private readonly DataSourceConfig _cfg;
    private readonly IWebHostEnvironment _env;
    private readonly IConfiguration _appCfg;
    private readonly IEnumerable<IValidationRuleProvider> _providers;

    public CauHinhController(AppDbContext db, DataSourceConfig cfg,
        IWebHostEnvironment env, IConfiguration appCfg,
        IEnumerable<IValidationRuleProvider> providers)
    { _db = db; _cfg = cfg; _env = env; _appCfg = appCfg; _providers = providers; }

    /// <summary>AppId dùng để giải mã các giá trị cấu hình AES-256-CBC.</summary>
    private string AppId => _appCfg["AppSettings:AppId"] ?? "FHC.XMLCheckData";

    public IActionResult StoredProc()
    {
        ViewBag.ConnectionString  = _cfg.StoredProcedure.ConnectionString;
        ViewBag.Timeout           = _cfg.StoredProcedure.CommandTimeoutSeconds;
        ViewBag.StoredProcName    = _cfg.StoredProcedure.StoredProcName;
        ViewBag.ResultSetMapping  = _cfg.StoredProcedure.ResultSetMapping;
        ViewBag.AllBangCodes      = FHC.XMLCheckData.Core.Constants.BangCode.TenBang;
        return View();
    }

    /// <summary>Cập nhật tên SP và thứ tự result set mapping.</summary>
    [HttpPost] [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateSP(string storedProcName, string resultSetMappingJson)
    {
        if (string.IsNullOrWhiteSpace(storedProcName))
        { TempData["Error"] = "Tên Stored Procedure không được để trống."; return RedirectToAction("StoredProc"); }

        List<string> mapping;
        try
        {
            mapping = JsonSerializer.Deserialize<List<string>>(resultSetMappingJson)
                      ?? new List<string>();
        }
        catch
        {
            TempData["Error"] = "Dữ liệu ánh xạ result set không hợp lệ.";
            return RedirectToAction("StoredProc");
        }

        _cfg.StoredProcedure.StoredProcName   = storedProcName.Trim();
        _cfg.StoredProcedure.ResultSetMapping = mapping;
        await SyncToFile();
        TempData["Success"] = $"Đã cập nhật Stored Procedure: {storedProcName}";
        return RedirectToAction("StoredProc");
    }

    [HttpPost] [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateConnection(string connectionString, int timeout)
    {
        _cfg.StoredProcedure.ConnectionString      = connectionString;
        _cfg.StoredProcedure.CommandTimeoutSeconds = timeout;
        await SyncToFile();
        TempData["Success"] = "Cập nhật connection string thành công.";
        return RedirectToAction("StoredProc");
    }

    [HttpPost]
    public async Task<IActionResult> TestConnection([FromBody] string connectionString)
    {
        try
        {
            // Giải mã nếu chuỗi có prefix "ENC:" (người dùng có thể paste chuỗi đã mã hoá)
            var decrypted = EncryptionHelper.Decrypt(connectionString, AppId);
            await using var conn = new Microsoft.Data.SqlClient.SqlConnection(decrypted);
            await conn.OpenAsync();
            return Ok(new { success = true, message = "Kết nối thành công!" });
        }
        catch (Exception ex)
        {
            return Ok(new { success = false, message = ex.Message });
        }
    }

    /// <summary>
    /// Thử gọi SP với tham số mẫu (ngày hiện tại ±1 tháng).
    /// Đọc THỰC SỰ từng result set để kiểm tra cả kết nối lẫn logic SP.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> TestSP([FromBody] string spName)
    {
        if (string.IsNullOrWhiteSpace(spName))
            return Ok(new { success = false, message = "Tên SP không được để trống." });

        if (string.IsNullOrWhiteSpace(_cfg.StoredProcedure.ConnectionString))
            return Ok(new { success = false, message = "Chưa cấu hình Connection String." });

        try
        {
            // Giải mã connection string nếu đang lưu dạng "ENC:..."
            var connStr = EncryptionHelper.Decrypt(_cfg.StoredProcedure.ConnectionString, AppId);
            await using var conn = new Microsoft.Data.SqlClient.SqlConnection(connStr);
            await conn.OpenAsync();
            await using var cmd = new Microsoft.Data.SqlClient.SqlCommand(spName, conn)
            {
                CommandType    = System.Data.CommandType.StoredProcedure,
                CommandTimeout = 30  // timeout ngắn hơn khi test
            };

            // Truyền tham số mẫu — SP phải handle được ngay cả khi không có dữ liệu trong khoảng này
            var today    = DateTime.Today;
            var tuNgay   = today.AddMonths(-1).ToString("yyyy-MM-dd");
            var denNgay  = today.ToString("yyyy-MM-dd");
            cmd.Parameters.AddWithValue("@TuNgay",  tuNgay);
            cmd.Parameters.AddWithValue("@DenNgay", denNgay);
            // @MaBV là optional — thêm nếu SP yêu cầu (thử không truyền trước)

            await using var reader = await cmd.ExecuteReaderAsync();

            int rsSets    = 0;
            int totalRows = 0;
            var rsInfo    = new List<string>();

            do
            {
                rsSets++;
                int cols   = reader.FieldCount;
                int rows   = 0;
                // Chỉ đọc tối đa 3 dòng mỗi result set để kiểm tra — không tải toàn bộ
                while (await reader.ReadAsync() && rows < 3) rows++;
                // Drain remaining rows
                while (await reader.ReadAsync()) { }

                if (cols > 0)
                {
                    var bangCode = (rsSets - 1) < _cfg.StoredProcedure.ResultSetMapping.Count
                        ? _cfg.StoredProcedure.ResultSetMapping[rsSets - 1]
                        : $"RS{rsSets}";
                    rsInfo.Add($"{bangCode}({cols} cột)");
                    totalRows += rows;
                }
            }
            while (await reader.NextResultAsync());

            var mappingCount = _cfg.StoredProcedure.ResultSetMapping.Count;
            var statusMsg    = rsSets == mappingCount
                ? $"✓ Khớp mapping ({rsSets}/{mappingCount} result sets)"
                : $"⚠ {rsSets} result sets, mapping có {mappingCount}";

            return Ok(new
            {
                success = true,
                message = $"SP '{spName}' hoạt động — {rsSets} result set(s). {statusMsg}. " +
                          $"Mẫu: {string.Join(", ", rsInfo.Take(5))}" +
                          (rsInfo.Count > 5 ? $" ... +{rsInfo.Count - 5}" : "") +
                          $" | Tham số test: {tuNgay}→{denNgay}"
            });
        }
        catch (Microsoft.Data.SqlClient.SqlException sqlex)
            when (sqlex.Number == 2812) // Could not find stored procedure
        {
            return Ok(new { success = false, message = $"Không tìm thấy SP '{spName}'. Kiểm tra lại tên SP và database." });
        }
        catch (Microsoft.Data.SqlClient.SqlException sqlex)
            when (sqlex.Number == 8144 || sqlex.Number == 201) // Wrong/missing parameter
        {
            return Ok(new
            {
                success = false,
                message = $"SP '{spName}' tồn tại nhưng lỗi tham số: {sqlex.Message}. " +
                          "SP có thể yêu cầu tham số khác @TuNgay/@DenNgay/@MaBV."
            });
        }
        catch (Exception ex)
        {
            return Ok(new { success = false, message = ex.Message });
        }
    }

    private async Task SyncToFile()
    {
        var filePath = Path.Combine(_env.ContentRootPath,
            _appCfg["DataSourceConfigPath"] ?? "datasource-config.json");
        var json = JsonSerializer.Serialize(
            new { DataSourceConfig = new { StoredProcedure = _cfg.StoredProcedure } },
            new JsonSerializerOptions { WriteIndented = true });
        await System.IO.File.WriteAllTextAsync(filePath, json);
    }

    // ── Cấu hình định dạng field ─────────────────────────────────────────────

    /// <summary>Trang danh sách field của 1 bảng, kèm override hiện tại</summary>
    public async Task<IActionResult> Fields(string bangCode = "")
    {
        var providerMap = _providers.ToDictionary(p => p.BangCode);

        // Nếu chưa chọn bảng, mặc định bảng đầu tiên
        if (string.IsNullOrEmpty(bangCode) || !providerMap.ContainsKey(bangCode))
            bangCode = BangCode.All.FirstOrDefault(c => providerMap.ContainsKey(c))
                       ?? providerMap.Keys.FirstOrDefault() ?? "";

        ViewBag.BangCode    = bangCode;
        ViewBag.TenBang     = BangCode.TenBang.GetValueOrDefault(bangCode, bangCode);
        ViewBag.AllBangs    = BangCode.All
            .Where(c => providerMap.ContainsKey(c))
            .Select(c => (Code: c, Ten: BangCode.TenBang.GetValueOrDefault(c, c)))
            .ToList();

        List<FieldDefinition> defaults = [];
        if (providerMap.TryGetValue(bangCode, out var prov))
            defaults = prov.GetFieldDefinitions();

        // Overrides từ DB cho bảng này
        var overrides = await _db.CauHinhFields
            .Where(f => f.TenBang == bangCode)
            .ToListAsync();
        var overrideMap = overrides.ToDictionary(o => o.TenField, StringComparer.OrdinalIgnoreCase);

        ViewBag.Defaults    = defaults;
        ViewBag.OverrideMap = overrideMap;
        return View();
    }

    [HttpPost] [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveField(
        string bangCode, string tenField,
        bool? isRequired, string? dataType, int? maxLength,
        string? dateFormat, string? allowedValues, string? regexPattern, string? mucDo)
    {
        var existing = await _db.CauHinhFields
            .FirstOrDefaultAsync(f => f.TenBang == bangCode && f.TenField == tenField);

        // Parse allowedValues: dạng "1,2,3" → JSON ["1","2","3"]
        string? avJson = null;
        if (!string.IsNullOrWhiteSpace(allowedValues))
        {
            var arr = allowedValues.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            avJson  = JsonSerializer.Serialize(arr);
        }

        if (existing == null)
        {
            _db.CauHinhFields.Add(new CauHinhField
            {
                TenBang       = bangCode,
                TenField      = tenField,
                IsRequired    = isRequired,
                DataType      = dataType,
                MaxLength     = maxLength,
                DateFormat    = dateFormat,
                AllowedValues = avJson,
                RegexPattern  = regexPattern,
                MucDo         = mucDo,
                UpdatedAt     = DateTime.UtcNow,
                UpdatedBy     = User.Identity!.Name!
            });
        }
        else
        {
            existing.IsRequired    = isRequired;
            existing.DataType      = dataType;
            existing.MaxLength     = maxLength;
            existing.DateFormat    = dateFormat;
            existing.AllowedValues = avJson;
            existing.RegexPattern  = regexPattern;
            existing.MucDo         = mucDo;
            existing.UpdatedAt     = DateTime.UtcNow;
            existing.UpdatedBy     = User.Identity!.Name!;
        }

        await _db.SaveChangesAsync();
        return Ok(new { success = true });
    }

    [HttpPost] [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetField(string bangCode, string tenField)
    {
        var existing = await _db.CauHinhFields
            .FirstOrDefaultAsync(f => f.TenBang == bangCode && f.TenField == tenField);
        if (existing != null)
        {
            _db.CauHinhFields.Remove(existing);
            await _db.SaveChangesAsync();
        }
        return Ok(new { success = true });
    }

    [HttpPost] [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetAllFields(string bangCode)
    {
        var rows = _db.CauHinhFields.Where(f => f.TenBang == bangCode);
        _db.CauHinhFields.RemoveRange(rows);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Đã reset toàn bộ cấu hình field về mặc định cho bảng {bangCode}.";
        return RedirectToAction("Fields", new { bangCode });
    }

}

// ── Thông Tin Đơn Vị (controller riêng để cho phép MANAGER có claim admin_don_vi) ──
[Authorize]
public class DonViController : Controller
{
    private readonly AppDbContext _db;
    public DonViController(AppDbContext db) { _db = db; }

    private bool CanManage()
        => RoleHelper.HasPermission(User, AppPermissions.AdminDonVi);

    [HttpGet]
    public async Task<IActionResult> ThongTinDonVi()
    {
        if (!CanManage())
        {
            TempData["Error"] = "Bạn không có quyền cấu hình thông tin đơn vị.";
            return RedirectToAction("Index", "Home");
        }
        var donVi = await _db.DonViThongTins.FirstOrDefaultAsync()
                    ?? new DonViThongTin();   // không set Id — chỉ dùng cho render mặc định
        return View(donVi);
    }

    [HttpPost] [ValidateAntiForgeryToken]
    public async Task<IActionResult> ThongTinDonVi(
        string soYTe, string tenBenhVien, string maBenhVien, string diaChi)
    {
        if (!CanManage()) return Forbid();

        var donVi = await _db.DonViThongTins.FirstOrDefaultAsync();
        if (donVi == null)
        {
            donVi = new DonViThongTin();      // EF tự sinh Id (IDENTITY)
            _db.DonViThongTins.Add(donVi);
        }
        donVi.SoYTe       = (soYTe       ?? "").Trim();
        donVi.TenBenhVien = (tenBenhVien ?? "").Trim();
        donVi.MaBenhVien  = (maBenhVien  ?? "").Trim();
        donVi.DiaChi      = (diaChi      ?? "").Trim();
        donVi.UpdatedAt   = DateTime.UtcNow;
        donVi.UpdatedBy   = User.Identity?.Name ?? "";
        await _db.SaveChangesAsync();

        TempData["Success"] = "Đã lưu thông tin đơn vị.";
        return RedirectToAction(nameof(ThongTinDonVi));
    }
}

