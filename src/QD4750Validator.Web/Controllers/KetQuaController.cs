using System.Globalization;
using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using FHC.XMLCheckData.Core.Constants;
using FHC.XMLCheckData.Core.Interfaces;
using FHC.XMLCheckData.Web.Data;
using FHC.XMLCheckData.Web.Services;

namespace FHC.XMLCheckData.Web.Controllers;

[Authorize]
public class KetQuaController : Controller
{
    private readonly AppDbContext        _db;
    private readonly IWebHostEnvironment _env;
    private readonly IMemoryCache        _cache;
    private readonly ILogger<KetQuaController> _logger;

    public KetQuaController(AppDbContext db, IWebHostEnvironment env, IMemoryCache cache, ILogger<KetQuaController> logger)
    { _db = db; _env = env; _cache = cache; _logger = logger; }

    // ── Shared helper: load tables with 30-min memory cache ──────────────
    private async Task<List<NormalizedTable>?> GetOrLoadTablesAsync(Guid phienId)
    {
        var cacheKey = $"dg_tables_{phienId}";
        if (_cache.TryGetValue<List<NormalizedTable>>(cacheKey, out var cached) && cached != null)
            return cached;
        var tables = await SessionDataStore.LoadTablesFileAsync(_env, phienId);
        if (tables != null)
            _cache.Set(cacheKey, tables, TimeSpan.FromMinutes(30));
        return tables;
    }

    public async Task<IActionResult> Index(Guid id)
    {
        var phien = await _db.PhienKiemTras
            .Include(p => p.KetQuaBangs).ThenInclude(k => k.ChiTietLois)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (phien == null) return NotFound();
        if (!User.IsInRole("ADMIN") && phien.NguoiTao != User.Identity!.Name)
            return Forbid();
        return View(phien);
    }

    public async Task<IActionResult> ChiTiet(Guid bangId, string? mucDo, string? loai, int page = 1)
    {
        var kqBang = await _db.KetQuaBangs.Include(k => k.Phien).FirstOrDefaultAsync(k => k.Id == bangId);
        if (kqBang == null) return NotFound();
        if (!User.IsInRole("ADMIN") && kqBang.Phien?.NguoiTao != User.Identity!.Name)
            return Forbid();

        var query = _db.ChiTietLois.Where(e => e.KetQuaBangId == bangId);
        if (!string.IsNullOrEmpty(mucDo)) query = query.Where(e => e.MucDo == mucDo);
        if (!string.IsNullOrEmpty(loai))  query = query.Where(e => e.LoaiKiemTra == loai);

        const int pageSize = 100;
        var total  = await query.CountAsync();
        var errors = await query.OrderBy(e => e.SoDong).ThenBy(e => e.TenField)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        ViewBag.KetQuaBang = kqBang;
        ViewBag.Page       = page;
        ViewBag.TotalPages = (int)Math.Ceiling(total / (double)pageSize);
        ViewBag.Total      = total;
        ViewBag.MucDo      = mucDo;
        ViewBag.Loai       = loai;
        return View(errors);
    }

    // ── Data Grid — xem lại dữ liệu gốc ─────────────────────────────────────
    public async Task<IActionResult> DataGrid(Guid id)
    {
        var phien = await _db.PhienKiemTras.FirstOrDefaultAsync(p => p.Id == id);
        if (phien == null) return NotFound();
        if (!User.IsInRole("ADMIN") && phien.NguoiTao != User.Identity!.Name)
            return Forbid();

        var tables = await GetOrLoadTablesAsync(id);
        if (tables == null)
        {
            _logger.LogWarning("Không tìm thấy dữ liệu gốc phiên {PhienId}", id);
            TempData["Error"] = "Dữ liệu gốc không còn được lưu trữ (có thể đã bị xóa hoặc phiên này chạy trước khi có tính năng này).";
            return RedirectToAction("Index", new { id });
        }

        // Ordered metadata only — rows NOT sent to view (loaded per-tab via AJAX)
        var ordered = BangCode.All
            .Select(c => tables.FirstOrDefault(t => t.TenBang == c))
            .Where(t => t != null)
            .Concat(tables.Where(t => !BangCode.All.Contains(t.TenBang)))
            .ToList();

        // Pre-compute B1 financial sums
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

        ViewBag.PhienId      = id;
        ViewBag.TenPhien     = phien.TenPhien;
        ViewBag.SourceName   = phien.TenFile ?? phien.TenPhien;
        ViewBag.NgayTao      = phien.NgayTao;
        ViewBag.TotalRows    = tables.Sum(t => t.Rows.Count);
        ViewBag.TotalTables  = tables.Count;
        ViewBag.B1RowCount   = bang1?.Rows.Count ?? 0;
        ViewBag.B1Sums       = b1Sums;
        ViewBag.SumFields    = sumFields;
        ViewBag.SumLabels    = sumLabels;
        ViewBag.TableMetaJson = JsonSerializer.Serialize(ordered.Select((t, i) => new {
            index   = i,
            tenBang = t!.TenBang,
            rowCount= t.Rows.Count,
            title   = BangCode.TenBang.GetValueOrDefault(t.TenBang, t.TenBang)
        }));
        return View();   // no model — rows fetched per-tab via AJAX
    }

    // ── AJAX: trả về HTML một bảng cho lazy tab loading ──────────────────
    [HttpGet]
    public async Task<IActionResult> GetTablePane(Guid id, string tableName)
    {
        var phien = await _db.PhienKiemTras.FirstOrDefaultAsync(p => p.Id == id);
        if (phien == null) return NotFound();
        if (!User.IsInRole("ADMIN") && phien.NguoiTao != User.Identity!.Name) return Forbid();

        var tables = await GetOrLoadTablesAsync(id);
        if (tables == null)
        {
            _logger.LogWarning("Không tìm thấy dữ liệu gốc phiên {PhienId}", id);
            return Content("<div class='alert alert-warning m-3'><i class='fas fa-exclamation-triangle me-2'></i>Dữ liệu gốc không còn lưu trữ.</div>", "text/html");
        }

        var table = tables.FirstOrDefault(t => t.TenBang == tableName);
        if (table == null)
            return Content($"<div class='alert alert-warning m-3'>Không tìm thấy bảng <strong>{tableName}</strong>.</div>", "text/html");

        return PartialView("_TablePanePartial", table);
    }

    // ── Export Excel dữ liệu gốc từ DataGrid ─────────────────────────────────
    public async Task<IActionResult> ExportDataGridExcel(Guid id)
    {
        var phien = await _db.PhienKiemTras.FirstOrDefaultAsync(p => p.Id == id);
        if (phien == null) return NotFound();
        if (!User.IsInRole("ADMIN") && phien.NguoiTao != User.Identity!.Name)
            return Forbid();

        var tables = await SessionDataStore.LoadTablesFileAsync(_env, id);
        if (tables == null)
        {
            _logger.LogWarning("Không tìm thấy dữ liệu gốc phiên {PhienId} khi xuất Excel", id);
            TempData["Error"] = "Dữ liệu gốc không còn lưu trữ.";
            return RedirectToAction("Index", new { id });
        }

        using var wb = new XLWorkbook();
        const int maxRows = 100_000;

        // Sheet tổng hợp Bảng 1
        var bang1 = tables.FirstOrDefault(t => t.TenBang == BangCode.Bang1);
        if (bang1 != null)
        {
            var sumFields = new[] { "T_TONGCHI_BV","T_TONGCHI_BH","T_BNTT","T_BNCCT","T_BHTT","T_NGUONKHAC" };
            var ws = wb.Worksheets.Add("Tong hop B1");
            ws.Cell(1,1).Value = "Chỉ tiêu"; ws.Cell(1,2).Value = "Tổng";
            ws.Cell(1,1).Style.Font.Bold = ws.Cell(1,2).Style.Font.Bold = true;
            int sr = 2;
            foreach (var f in sumFields)
            {
                double sum = bang1.Rows.Sum(r => r.TryGetValue(f, out var v) &&
                    double.TryParse(v, System.Globalization.NumberStyles.Any,
                        System.Globalization.CultureInfo.InvariantCulture, out var d) ? d : 0);
                ws.Cell(sr,1).Value = f; ws.Cell(sr,2).Value = sum;
                ws.Cell(sr,2).Style.NumberFormat.Format = "#,##0.00"; sr++;
            }
            ws.Columns().AdjustToContents();
        }

        var ordered = BangCode.All
            .Select(c => tables.FirstOrDefault(t => t.TenBang == c))
            .Where(t => t != null)
            .Concat(tables.Where(t => !BangCode.All.Contains(t.TenBang)))
            .ToList();

        foreach (var table in ordered)
        {
            var name = table!.TenBang.Length > 31 ? table.TenBang[..31] : table.TenBang;
            var ws   = wb.Worksheets.Add(name);
            for (int c = 0; c < table.Headers.Count; c++)
            {
                var cell = ws.Cell(1, c+1);
                cell.Value = table.Headers[c];
                cell.Style.Font.Bold = true;
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#1565C0");
                cell.Style.Font.FontColor       = XLColor.White;
            }
            var rows = table.Rows.Take(maxRows).ToList();
            for (int r = 0; r < rows.Count; r++)
                for (int c = 0; c < table.Headers.Count; c++)
                {
                    var val = rows[r].TryGetValue(table.Headers[c], out var v) ? v : "";
                    ws.Cell(r+2, c+1).Value = val;
                }
            if (rows.Count < table.Rows.Count)
                ws.Cell(rows.Count+2, 1).Value = $"[Hiển thị {maxRows:N0}/{table.Rows.Count:N0} dòng]";
            ws.SheetView.FreezeRows(1);
            ws.Columns().AdjustToContents();
        }

        using var ms = new MemoryStream();
        wb.SaveAs(ms); ms.Position = 0;
        var fileName = $"DuLieuGoc_{phien.NgayTao:yyyyMMdd_HHmm}.xlsx";
        return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
    }

    // ── Export Excel báo cáo ─────────────────────────────────────────────────
    public async Task<IActionResult> ExportExcel(Guid id)
    {
        var phien = await _db.PhienKiemTras
            .Include(p => p.KetQuaBangs).ThenInclude(k => k.ChiTietLois)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (phien == null) return NotFound();
        if (!User.IsInRole("ADMIN") && phien.NguoiTao != User.Identity!.Name)
            return Forbid();

        using var wb = new XLWorkbook();

        // Sheet tổng hợp
        var wsSum = wb.AddWorksheet("Tổng hợp");
        wsSum.Cell("A1").Value = "FHC.XMLCheckData — Báo cáo kiểm tra dữ liệu KCB BHYT";
        wsSum.Cell("A1").Style.Font.Bold = true; wsSum.Cell("A1").Style.Font.FontSize = 14;
        wsSum.Cell("A3").Value = "Phiên kiểm tra:"; wsSum.Cell("B3").Value = phien.TenPhien;
        wsSum.Cell("A4").Value = "Ngày kiểm tra:";  wsSum.Cell("B4").Value = phien.NgayTao.ToString("dd/MM/yyyy HH:mm");
        wsSum.Cell("A5").Value = "Người kiểm tra:"; wsSum.Cell("B5").Value = phien.NguoiTao;
        wsSum.Cell("A6").Value = "Nguồn dữ liệu:";  wsSum.Cell("B6").Value = phien.NguonDuLieu;

        var headers = new[] { "Tên Bảng", "Tổng Dòng", "Lỗi", "Cảnh Báo", "Lỗi Cấu Trúc", "Lỗi Dữ Liệu", "Trạng Thái" };
        for (int c = 0; c < headers.Length; c++)
        {
            wsSum.Cell(8, c + 1).Value = headers[c];
            wsSum.Cell(8, c + 1).Style.Font.Bold = true;
            wsSum.Cell(8, c + 1).Style.Fill.BackgroundColor = XLColor.FromHtml("#1565C0");
            wsSum.Cell(8, c + 1).Style.Font.FontColor = XLColor.White;
        }
        int row = 9;
        foreach (var k in phien.KetQuaBangs.OrderBy(x => x.TenBang))
        {
            wsSum.Cell(row, 1).Value = BangCode.TenBang.GetValueOrDefault(k.TenBang, k.TenBang);
            wsSum.Cell(row, 2).Value = k.TongDong;
            wsSum.Cell(row, 3).Value = k.SoDongLoi;
            wsSum.Cell(row, 4).Value = k.SoDongCanhBao;
            wsSum.Cell(row, 5).Value = k.SoLoiCauTruc;
            wsSum.Cell(row, 6).Value = k.SoLoiDuLieu;
            wsSum.Cell(row, 7).Value = k.TrangThai;
            var color = k.TrangThai == TrangThaiKiemTra.Pass ? XLColor.FromHtml("#E8F5E9")
                : k.TrangThai == TrangThaiKiemTra.Fail ? XLColor.FromHtml("#FFEBEE")
                : XLColor.FromHtml("#FFF8E1");
            wsSum.Row(row).Style.Fill.BackgroundColor = color;
            row++;
        }
        wsSum.Columns().AdjustToContents();

        // Sheet chi tiết từng bảng
        foreach (var kq in phien.KetQuaBangs)
        {
            var sheetName = kq.TenBang.Length > 31 ? kq.TenBang[..31] : kq.TenBang;
            var ws = wb.AddWorksheet(sheetName);
            var cols = new[] { "Dòng", "Loại Kiểm Tra", "Mức Độ", "Field", "Giá Trị", "Mô Tả Lỗi", "Quy Tắc" };
            for (int c = 0; c < cols.Length; c++)
            {
                ws.Cell(1, c + 1).Value = cols[c];
                ws.Cell(1, c + 1).Style.Font.Bold = true;
                ws.Cell(1, c + 1).Style.Fill.BackgroundColor = XLColor.FromHtml("#1565C0");
                ws.Cell(1, c + 1).Style.Font.FontColor = XLColor.White;
            }
            int r = 2;
            foreach (var e in kq.ChiTietLois.OrderBy(x => x.SoDong))
            {
                ws.Cell(r, 1).Value = e.SoDong;
                ws.Cell(r, 2).Value = e.LoaiKiemTra;
                ws.Cell(r, 3).Value = e.MucDo;
                ws.Cell(r, 4).Value = e.TenField;
                ws.Cell(r, 5).Value = e.GiaTriHienTai;
                ws.Cell(r, 6).Value = e.MoTaLoi;
                ws.Cell(r, 7).Value = e.QuyTac;
                if (e.MucDo == MucDo.Loi)
                    ws.Row(r).Style.Fill.BackgroundColor = XLColor.FromHtml("#FFEBEE");
                r++;
            }
            ws.Columns().AdjustToContents();
        }

        var ms = new MemoryStream();
        wb.SaveAs(ms); ms.Seek(0, SeekOrigin.Begin);
        var fileName = $"BaoCao_QD4750_{phien.NgayTao:yyyyMMdd_HHmm}.xlsx";
        return File(ms, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
    }
}
