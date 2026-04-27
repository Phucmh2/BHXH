using System.Globalization;
using System.IO.Compression;
using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using FHC.XMLCheckData.Core.Adapters;
using FHC.XMLCheckData.Core.Constants;
using FHC.XMLCheckData.Core.Interfaces;
using FHC.XMLCheckData.Core.Security;
using FHC.XMLCheckData.Web.Config;
using FHC.XMLCheckData.Web.Services;

namespace FHC.XMLCheckData.Web.Controllers;

[Authorize(Roles = "ADMIN,MANAGER,VALIDATOR")]
public class ValidatorController : Controller
{
    private readonly ValidationService  _svc;
    private readonly IWebHostEnvironment _env;
    private readonly IConfiguration     _cfg;
    private readonly IMemoryCache       _cache;
    private readonly ILogger<ValidatorController> _logger;
    private readonly DataSourceConfig   _dsCfg;

    public ValidatorController(
        ValidationService svc, IWebHostEnvironment env,
        IConfiguration cfg, IMemoryCache cache,
        ILogger<ValidatorController> logger,
        DataSourceConfig dsCfg)
    { _svc = svc; _env = env; _cfg = cfg; _cache = cache; _logger = logger; _dsCfg = dsCfg; }

    // ── Helper: kiểm tra quyền. ADMIN bypass tất cả; MANAGER bypass non-admin. ──
    private bool HasPerm(string perm)
        => FHC.XMLCheckData.Core.Security.RoleHelper.HasPermission(User, perm);

    public IActionResult Index()
    {
        ViewBag.CanXmlFile   = HasPerm(AppPermissions.XmlFile);
        ViewBag.CanXmlFolder = HasPerm(AppPermissions.XmlFolder);
        ViewBag.CanExcel     = HasPerm(AppPermissions.Excel);
        ViewBag.CanHIS       = HasPerm(AppPermissions.HIS);
        ViewBag.HisSpName    = _dsCfg.StoredProcedure.StoredProcName;
        return View();
    }

    // ── Excel ────────────────────────────────────────────────────────────────
    [HttpPost] [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadExcel(IFormFile file)
    {
        if (!HasPerm(AppPermissions.Excel))
        { TempData["Error"] = "Bạn không có quyền kiểm tra từ file Excel."; return RedirectToAction("Index"); }

        if (file == null || file.Length == 0)
        { TempData["Error"] = "Vui lòng chọn file Excel."; return RedirectToAction("Index"); }

        var maxMb = int.Parse(_cfg["AppSettings:MaxUploadSizeMB"] ?? "50");
        if (file.Length > maxMb * 1024 * 1024)
        { TempData["Error"] = $"File vượt quá {maxMb}MB."; return RedirectToAction("Index"); }

        var req = new DataSourceRequest
        {
            SourceType = NguonDuLieu.Excel,
            FileStream = file.OpenReadStream(),
            FileName   = file.FileName
        };
        var phienId = await _svc.RunValidationAsync(req, User.Identity!.Name!);
        return RedirectToAction("Index", "KetQua", new { id = phienId });
    }

    // ── XML: Load (file / nhiều file / folder) → Preview ────────────────────
    // Giới hạn upload được cấu hình toàn cục trong Program.cs (FormOptions + Kestrel)
    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(1_073_741_824)] // 1GB
    public async Task<IActionResult> LoadXml(List<IFormFile>? files, string? folderPath)
    {
        var validFiles = files?.Where(f => f.Length > 0).ToList();
        bool isFileMode   = validFiles != null && validFiles.Count > 0;
        bool isFolderMode = !isFileMode && !string.IsNullOrWhiteSpace(folderPath);

        // Kiểm tra quyền tương ứng với nguồn được sử dụng
        if (isFileMode   && !HasPerm(AppPermissions.XmlFile))
        { TempData["Error"] = "Bạn không có quyền kiểm tra từ file XML."; return RedirectToAction("Index"); }
        if (isFolderMode && !HasPerm(AppPermissions.XmlFolder))
        { TempData["Error"] = "Bạn không có quyền kiểm tra XML từ thư mục."; return RedirectToAction("Index"); }
        if (!isFileMode && !isFolderMode)
        { TempData["Error"] = "Vui lòng chọn file hoặc nhập đường dẫn thư mục."; return RedirectToAction("Index"); }

        List<NormalizedTable> tables = [];
        string sourceName = "";
        var adapter = new XmlDataAdapter();

        if (validFiles != null && validFiles.Count > 0)
        {
            bool isZip = validFiles.Count == 1
                && Path.GetExtension(validFiles[0].FileName).Equals(".zip", StringComparison.OrdinalIgnoreCase);

            if (isZip)
            {
                // ── Xử lý file ZIP: giải nén, đọc tất cả XML bên trong ──────────
                var zipFile = validFiles[0];
                ZipArchive zip;
                try
                {
                    zip = new ZipArchive(zipFile.OpenReadStream(), ZipArchiveMode.Read);
                }
                catch (InvalidDataException ex)
                {
                    _logger.LogWarning(ex, "File ZIP không hợp lệ: {File}", zipFile.FileName);
                    TempData["Error"] = "File ZIP không hợp lệ hoặc bị hỏng.";
                    return RedirectToAction("Index");
                }

                using (zip)
                {
                    var xmlEntries = zip.Entries
                        .Where(e => Path.GetExtension(e.Name)
                                        .Equals(".xml", StringComparison.OrdinalIgnoreCase)
                                    && e.Length > 0)
                        .ToList();

                    if (xmlEntries.Count == 0)
                    { TempData["Error"] = "File ZIP không chứa file .xml nào."; return RedirectToAction("Index"); }

                    var tableMap  = new Dictionary<string, List<Dictionary<string, string>>>(StringComparer.OrdinalIgnoreCase);
                    var errorFiles = new List<string>();

                    foreach (var entry in xmlEntries)
                    {
                        // Copy sang MemoryStream vì ZipArchiveEntry stream không hỗ trợ seek
                        using var ms = new MemoryStream((int)Math.Min(entry.Length, 64 * 1024 * 1024));
                        using (var es = entry.Open())
                            await es.CopyToAsync(ms);
                        ms.Position = 0;

                        var req = new DataSourceRequest
                        {
                            SourceType = NguonDuLieu.Xml,
                            FileStream = ms,
                            FileName   = entry.Name
                        };
                        List<NormalizedTable> part;
                        try   { part = await adapter.ReadAsync(req); }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Bỏ qua XML lỗi trong ZIP: {Entry}", entry.FullName);
                            errorFiles.Add(entry.Name);
                            continue;
                        }
                        foreach (var t in part)
                        {
                            if (!tableMap.ContainsKey(t.TenBang)) tableMap[t.TenBang] = [];
                            tableMap[t.TenBang].AddRange(t.Rows);
                        }
                    }

                    if (tableMap.Count == 0)
                    { TempData["Error"] = "Không đọc được dữ liệu XML từ file ZIP."; return RedirectToAction("Index"); }

                    tables = tableMap.Select(kv =>
                    {
                        var h = kv.Value.Count > 0 ? kv.Value[0].Keys.ToList() : new List<string>();
                        return new NormalizedTable { TenBang = kv.Key, Headers = h, Rows = kv.Value };
                    }).ToList();

                    sourceName = $"{zipFile.FileName} ({xmlEntries.Count} files XML)";
                    if (errorFiles.Count > 0)
                        TempData["Info"] = $"Bỏ qua {errorFiles.Count} XML lỗi trong ZIP.";
                }
            }
            else
            {
                // ── Xử lý nhiều file XML (chọn trực tiếp hoặc qua folder picker) ──
                var tableMap  = new Dictionary<string, List<Dictionary<string, string>>>(StringComparer.OrdinalIgnoreCase);
                var errorFiles = new List<string>();

                foreach (var f in validFiles)
                {
                    var req = new DataSourceRequest
                    {
                        SourceType = NguonDuLieu.Xml,
                        FileStream = f.OpenReadStream(),
                        FileName   = f.FileName
                    };
                    List<NormalizedTable> part;
                    try   { part = await adapter.ReadAsync(req); }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Bỏ qua file XML lỗi: {File}", f.FileName);
                        errorFiles.Add(f.FileName);
                        continue;
                    }
                    foreach (var t in part)
                    {
                        if (!tableMap.ContainsKey(t.TenBang)) tableMap[t.TenBang] = [];
                        tableMap[t.TenBang].AddRange(t.Rows);
                    }
                }

                if (tableMap.Count == 0)
                {
                    TempData["Error"] = errorFiles.Count > 0
                        ? $"Không đọc được dữ liệu từ {errorFiles.Count} file: {string.Join(", ", errorFiles.Take(3))}"
                        : "Không đọc được dữ liệu từ các file XML.";
                    return RedirectToAction("Index");
                }

                tables = tableMap.Select(kv =>
                {
                    var h = kv.Value.Count > 0 ? kv.Value[0].Keys.ToList() : new List<string>();
                    return new NormalizedTable { TenBang = kv.Key, Headers = h, Rows = kv.Value };
                }).ToList();

                sourceName = validFiles.Count == 1
                    ? validFiles[0].FileName
                    : $"{validFiles[0].FileName} (+{validFiles.Count - 1} file)";
                if (errorFiles.Count > 0)
                    TempData["Info"] = $"Đã bỏ qua {errorFiles.Count} file lỗi: {string.Join(", ", errorFiles.Take(3))}.";
            }
        }
        else if (!string.IsNullOrWhiteSpace(folderPath))
        {
            // Đọc tất cả file XML trong thư mục — gộp dữ liệu
            if (!Directory.Exists(folderPath))
            { TempData["Error"] = $"Thư mục không tồn tại: {folderPath}"; return RedirectToAction("Index"); }

            var xmlFiles = Directory.GetFiles(folderPath, "*.xml", SearchOption.TopDirectoryOnly);
            if (xmlFiles.Length == 0)
            { TempData["Error"] = "Thư mục không chứa file XML nào."; return RedirectToAction("Index"); }

            // Gộp tất cả bảng từ các file
            var tableMap = new Dictionary<string, List<Dictionary<string, string>>>(StringComparer.OrdinalIgnoreCase);
            foreach (var xmlFile in xmlFiles)
            {
                var req  = new DataSourceRequest { SourceType = NguonDuLieu.Xml, FilePath = xmlFile };
                List<NormalizedTable> part;
                try
                {
                    part = await adapter.ReadAsync(req);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Bỏ qua file XML lỗi trong thư mục: {File}", xmlFile);
                    continue;
                }
                foreach (var t in part)
                {
                    if (!tableMap.ContainsKey(t.TenBang)) tableMap[t.TenBang] = [];
                    tableMap[t.TenBang].AddRange(t.Rows);
                }
            }
            tables = tableMap.Select(kv =>
            {
                var headers = kv.Value.Count > 0 ? kv.Value[0].Keys.ToList() : new List<string>();
                return new NormalizedTable { TenBang = kv.Key, Headers = headers, Rows = kv.Value };
            }).ToList();

            sourceName = $"{Path.GetFileName(folderPath.TrimEnd('\\','/'))} ({xmlFiles.Length} files)";
        }
        if (tables.Count == 0)
        { TempData["Error"] = "Không đọc được dữ liệu từ XML. Kiểm tra lại định dạng file."; return RedirectToAction("Index"); }

        // Lưu vào cache (60 phút)
        var key = Guid.NewGuid().ToString("N");
        _cache.Set($"xp_{key}", new XmlPreviewCache(tables, sourceName, NguonDuLieu.Xml), TimeSpan.FromMinutes(60));

        return RedirectToAction("PreviewXml", new { key });
    }

    // ── XML: Preview ─────────────────────────────────────────────────────────
    [HttpGet]
    public IActionResult PreviewXml(string key)
    {
        if (!_cache.TryGetValue<XmlPreviewCache>($"xp_{key}", out var cached) || cached is null)
        { TempData["Error"] = "Dữ liệu preview đã hết hạn. Vui lòng tải lại."; return RedirectToAction("Index"); }

        var tables  = cached.Tables;
        var ordered = BangCode.All
            .Select(c => tables.FirstOrDefault(t => t.TenBang == c))
            .Where(t => t != null)
            .Concat(tables.Where(t => !BangCode.All.Contains(t.TenBang)))
            .ToList();

        var bang1     = tables.FirstOrDefault(t => t.TenBang == BangCode.Bang1);
        var sumFields = new[] { "T_TONGCHI_BV","T_TONGCHI_BH","T_BNTT","T_BNCCT","T_BHTT","T_NGUONKHAC" };
        var sumLabels = new Dictionary<string,string>
        {
            ["T_TONGCHI_BV"] = "Tổng tiền BV",   ["T_TONGCHI_BH"] = "Tổng tiền BH",
            ["T_BNTT"]       = "BN Tự trả",       ["T_BNCCT"]      = "BN Cùng chi trả",
            ["T_BHTT"]       = "BHYT thanh toán", ["T_NGUONKHAC"]  = "Nguồn khác",
        };
        var b1Sums = bang1 == null ? null : sumFields.ToDictionary(f => f, f =>
            bang1.Rows.Sum(r => r.TryGetValue(f, out var v) &&
                double.TryParse(v, NumberStyles.Any, CultureInfo.InvariantCulture, out var d) ? d : 0));

        var isHIS = cached.SourceType == NguonDuLieu.StoredProc;
        ViewBag.Key           = key;
        ViewBag.SourceName    = cached.SourceName;
        ViewBag.SourceType    = cached.SourceType;
        ViewBag.SourceLabel   = isHIS ? "HIS" : "XML";
        ViewBag.SourceIcon    = isHIS ? "fas fa-hospital text-primary" : "fas fa-file-code text-warning";
        ViewBag.TotalRows     = tables.Sum(t => t.Rows.Count);
        ViewBag.TotalTables   = tables.Count;
        ViewBag.B1RowCount    = bang1?.Rows.Count ?? 0;
        ViewBag.B1Sums        = b1Sums;
        ViewBag.SumFields     = sumFields;
        ViewBag.SumLabels     = sumLabels;
        ViewBag.TableMetaJson = JsonSerializer.Serialize(ordered.Select((t, i) => new {
            index    = i,
            tenBang  = t!.TenBang,
            rowCount = t.Rows.Count,
            title    = BangCode.TenBang.GetValueOrDefault(t.TenBang, t.TenBang)
        }));
        return View();   // no model — rows fetched per-tab via AJAX
    }

    // ── XML: AJAX — một bảng cho lazy tab ────────────────────────────────
    [HttpGet]
    public IActionResult GetXmlPreviewPane(string key, string tableName)
    {
        if (!_cache.TryGetValue<XmlPreviewCache>($"xp_{key}", out var cached) || cached is null)
            return Content("<div class='alert alert-warning m-3'><i class='fas fa-exclamation-triangle me-2'></i>Dữ liệu preview đã hết hạn. Vui lòng tải lại file.</div>", "text/html");

        var table = cached.Tables.FirstOrDefault(t => t.TenBang == tableName);
        if (table == null)
            return Content($"<div class='alert alert-warning m-3'>Không tìm thấy bảng <strong>{tableName}</strong>.</div>", "text/html");

        return PartialView("_TablePanePartial", table);
    }

    // ── XML: Chạy kiểm tra từ Preview ────────────────────────────────────────
    [HttpPost] [ValidateAntiForgeryToken]
    public async Task<IActionResult> RunValidationFromPreview(string key, string? tenPhien)
    {
        if (!_cache.TryGetValue<XmlPreviewCache>($"xp_{key}", out var cached) || cached is null)
        { TempData["Error"] = "Dữ liệu preview đã hết hạn. Vui lòng tải lại."; return RedirectToAction("Index"); }

        _logger.LogInformation("Bắt đầu kiểm tra XML {Key}, người dùng: {User}", key, User.Identity?.Name);

        var phienName = string.IsNullOrWhiteSpace(tenPhien)
            ? $"Kiểm tra XML {DateTime.Now:dd/MM/yyyy HH:mm}"
            : tenPhien;

        var phienId = await _svc.RunValidationFromTablesAsync(
            cached.Tables, cached.SourceType, phienName,
            cached.SourceName, User.Identity!.Name!);

        return RedirectToAction("Index", "KetQua", new { id = phienId });
    }

    // ── XML: Xuất Excel dữ liệu thô từ Preview ───────────────────────────────
    [HttpGet]
    public IActionResult ExportPreviewExcel(string key)
    {
        if (!_cache.TryGetValue<XmlPreviewCache>($"xp_{key}", out var cached) || cached is null)
        { TempData["Error"] = "Dữ liệu preview đã hết hạn."; return RedirectToAction("Index"); }

        using var wb = new XLWorkbook();

        // Sheet tổng hợp Bảng 1 nếu có
        var bang1 = cached.Tables.FirstOrDefault(t => t.TenBang == BangCode.Bang1);
        if (bang1 != null)
        {
            var sumFields = new[] { "T_TONGCHI_BV","T_TONGCHI_BH","T_BNTT","T_BNCCT","T_BHTT","T_NGUONKHAC" };
            var wsSum = wb.Worksheets.Add("Tong hop B1");
            wsSum.Cell(1, 1).Value = "Chỉ tiêu";
            wsSum.Cell(1, 2).Value = "Tổng";
            wsSum.Cell(1, 1).Style.Font.Bold = true;
            wsSum.Cell(1, 2).Style.Font.Bold = true;
            int sr = 2;
            foreach (var f in sumFields)
            {
                double sum = bang1.Rows
                    .Sum(r => r.TryGetValue(f, out var v) && double.TryParse(v, out var d) ? d : 0);
                wsSum.Cell(sr, 1).Value = f;
                wsSum.Cell(sr, 2).Value = sum;
                wsSum.Cell(sr, 2).Style.NumberFormat.Format = "#,##0.00";
                sr++;
            }
            wsSum.Columns().AdjustToContents();
        }

        // Một sheet cho mỗi bảng (giới hạn 100k dòng/sheet)
        const int maxRows = 100_000;
        foreach (var table in cached.Tables.OrderBy(t => t.TenBang))
        {
            var sheetName = table.TenBang.Length > 31 ? table.TenBang[..31] : table.TenBang;
            var ws = wb.Worksheets.Add(sheetName);

            // Header
            for (int c = 0; c < table.Headers.Count; c++)
            {
                var cell = ws.Cell(1, c + 1);
                cell.Value = table.Headers[c];
                cell.Style.Font.Bold = true;
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#1565C0");
                cell.Style.Font.FontColor       = XLColor.White;
            }

            // Data (giới hạn maxRows)
            var rows = table.Rows.Take(maxRows).ToList();
            for (int r = 0; r < rows.Count; r++)
            {
                for (int c = 0; c < table.Headers.Count; c++)
                {
                    var field = table.Headers[c];
                    var val   = rows[r].TryGetValue(field, out var v) ? v : "";
                    ws.Cell(r + 2, c + 1).Value = val;
                }
            }

            if (rows.Count < table.Rows.Count)
                ws.Cell(rows.Count + 2, 1).Value = $"[Hiển thị {maxRows:N0}/{table.Rows.Count:N0} dòng]";

            ws.SheetView.FreezeRows(1);
            ws.Columns().AdjustToContents();
        }

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        ms.Position = 0;
        var fileName = $"XmlData_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
        return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
    }

    // ── Folder Browser API ───────────────────────────────────────────────────
    [HttpGet]
    public IActionResult BrowseFolders(string? path)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                // Trả về danh sách ổ đĩa
                var drives = DriveInfo.GetDrives()
                    .Where(d => d.IsReady)
                    .Select(d => new
                    {
                        name        = d.Name,
                        path        = d.RootDirectory.FullName,
                        type        = "drive",
                        hasChildren = true,
                        xmlCount    = 0
                    }).ToList<object>();
                return Json(new { ok = true, items = drives, current = (string?)null, parent = (string?)null, xmlCount = 0 });
            }

            if (!Directory.Exists(path))
                return Json(new { ok = false, error = "Thư mục không tồn tại." });

            var parentPath = Directory.GetParent(path)?.FullName;

            var dirs = Directory.GetDirectories(path)
                .OrderBy(d => d)
                .Select(d =>
                {
                    var info = new DirectoryInfo(d);
                    bool hasSub = false;
                    try { hasSub = Directory.EnumerateDirectories(d).Any(); } catch { }
                    return (object)new
                    {
                        name        = info.Name,
                        path        = d,
                        type        = "folder",
                        hasChildren = hasSub,
                        xmlCount    = 0
                    };
                }).ToList();

            int xmlCount = 0;
            try { xmlCount = Directory.GetFiles(path, "*.xml", SearchOption.TopDirectoryOnly).Length; } catch { }

            return Json(new { ok = true, items = dirs, current = path, parent = parentPath, xmlCount });
        }
        catch (UnauthorizedAccessException uaex)
        {
            _logger.LogWarning(uaex, "Không có quyền truy cập thư mục: {Path}", path);
            return Json(new { ok = false, error = "Không có quyền truy cập thư mục này." });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Lỗi duyệt thư mục: {Path}", path);
            return Json(new { ok = false, error = ex.Message });
        }
    }

    // ── HIS: Load dữ liệu từ SP → Preview (giống XML flow) ──────────────────
    [HttpPost] [ValidateAntiForgeryToken]
    public async Task<IActionResult> LoadFromHIS(string tuNgay, string denNgay, string? maBV)
    {
        if (!HasPerm(AppPermissions.HIS))
        { TempData["Error"] = "Bạn không có quyền lấy dữ liệu từ hệ thống HIS."; return RedirectToAction("Index"); }

        if (string.IsNullOrWhiteSpace(tuNgay) || string.IsNullOrWhiteSpace(denNgay))
        { TempData["Error"] = "Vui lòng nhập đầy đủ Từ ngày và Đến ngày."; return RedirectToAction("Index"); }

        var spCfg  = _dsCfg.StoredProcedure;
        var spName = spCfg.StoredProcName;

        if (string.IsNullOrWhiteSpace(spName))
        { TempData["Error"] = "Chưa cấu hình tên Stored Procedure. Vui lòng vào Cấu Hình → Stored Procedure."; return RedirectToAction("Index"); }

        if (string.IsNullOrWhiteSpace(spCfg.ConnectionString))
        { TempData["Error"] = "Chưa cấu hình Connection String cho HIS. Vui lòng vào Cấu Hình → Stored Procedure."; return RedirectToAction("Index"); }

        if (spCfg.ResultSetMapping.Count == 0)
        { TempData["Error"] = "Chưa cấu hình ánh xạ result set. Vui lòng vào Cấu Hình → Stored Procedure để thiết lập thứ tự các bảng."; return RedirectToAction("Index"); }

        _logger.LogInformation(
            "Bắt đầu lấy dữ liệu HIS | SP='{SpName}' | {TuNgay}→{DenNgay} | MaBV={MaBV} | Mapping={Mapping} bảng | User={User}",
            spName, tuNgay, denNgay, maBV, spCfg.ResultSetMapping.Count, User.Identity?.Name);

        List<NormalizedTable> tables;
        try
        {
            var spLogger = HttpContext.RequestServices
                .GetService(typeof(ILogger<StoredProcAdapter>)) as ILogger<StoredProcAdapter>;

            var adapter = new StoredProcAdapter(new StoredProcAdapterConfig
            {
                ConnectionString      = EncryptionHelper.Decrypt(spCfg.ConnectionString, _cfg["AppSettings:AppId"] ?? "FHC.XMLCheckData"),
                CommandTimeoutSeconds = spCfg.CommandTimeoutSeconds,
                StoredProcName        = spName,
                ResultSetMapping      = spCfg.ResultSetMapping
            }, spLogger);

            tables = await adapter.ReadAsync(new DataSourceRequest
            {
                SourceType = NguonDuLieu.StoredProc,
                TuNgay     = tuNgay,
                DenNgay    = denNgay,
                MaBV       = maBV
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi lấy dữ liệu HIS SP '{SpName}'", spName);
            TempData["Error"] = $"Lỗi kết nối HIS: {ex.Message}";
            return RedirectToAction("Index");
        }

        if (tables.Count == 0)
        {
            TempData["Error"] = "Stored Procedure không trả về dữ liệu. Kiểm tra lại tham số hoặc cấu hình mapping.";
            return RedirectToAction("Index");
        }

        // Cảnh báo nếu thiếu bảng so với mapping đã cấu hình
        if (tables.Count < spCfg.ResultSetMapping.Count)
        {
            var missingCodes = spCfg.ResultSetMapping
                .Where(c => tables.All(t => t.TenBang != c))
                .ToList();
            TempData["Info"] = $"SP trả về {tables.Count}/{spCfg.ResultSetMapping.Count} bảng. " +
                               $"Thiếu: {string.Join(", ", missingCodes)}.";
        }

        var maBVLabel  = string.IsNullOrWhiteSpace(maBV) ? "" : $" | MaBV: {maBV}";
        var sourceName = $"{spName} | {tuNgay} → {denNgay}{maBVLabel}";
        var key        = Guid.NewGuid().ToString("N");
        _cache.Set($"xp_{key}",
            new XmlPreviewCache(tables, sourceName, NguonDuLieu.StoredProc),
            TimeSpan.FromMinutes(60));

        return RedirectToAction("PreviewXml", new { key });
    }
}

/// <summary>Cache entry cho preview data (XML hoặc HIS)</summary>
internal record XmlPreviewCache(
    List<NormalizedTable> Tables,
    string SourceName,
    string SourceType = NguonDuLieu.Xml);
