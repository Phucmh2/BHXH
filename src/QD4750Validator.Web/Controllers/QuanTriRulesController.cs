using FHC.XMLCheckData.Core.Constants;
using FHC.XMLCheckData.Core.Entities;
using FHC.XMLCheckData.Core.Interfaces;
using FHC.XMLCheckData.Core.Services;
using FHC.XMLCheckData.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FHC.XMLCheckData.Web.Controllers;

[Authorize(Roles = "ADMIN")]
public class QuanTriRulesController : Controller
{
    private readonly RuleManagerService _svc;
    private readonly Dictionary<string, IValidationRuleProvider> _providers;

    public QuanTriRulesController(
        RuleManagerService svc,
        IEnumerable<IValidationRuleProvider> providers)
    {
        _svc       = svc;
        _providers = providers.ToDictionary(p => p.BangCode, p => p);
    }

    // ─── Trang chính ──────────────────────────────────────────────────────────

    public IActionResult Index(string tab = "trong-bang")
    {
        var vm = new QuanTriRulesViewModel
        {
            ActiveTab      = tab,
            QuyTacTrongBang = _svc.GetTatCaTrongBang(),
            QuyTacLienBang  = _svc.GetTatCaLienBang(),
            BuiltInLienBang = CrossTableValidator.GetBuiltInRules()
                .Select(r => new BuiltInRuleDto
                {
                    BangCon    = r.BangCon,
                    FieldCon   = r.FieldCon,
                    ToanTu     = r.Toan_Tu,
                    BangCha    = r.BangCha,
                    FieldCha   = r.FieldCha,
                    MoTa       = r.MoTa,
                    BoQuaField = r.BoQuaField,
                    BoQuaGiaTri = r.BoQuaGiaTri
                }).ToList()
        };
        return View(vm);
    }

    // ─── API: lấy danh sách fields của một bảng ───────────────────────────────

    [HttpGet]
    public JsonResult GetFields(string bangCode)
    {
        if (!_providers.TryGetValue(bangCode, out var provider))
            return Json(Array.Empty<object>());

        var fields = provider.GetFieldDefinitions()
            .Select(f => new { value = f.Name, label = $"{f.Name} — {f.Description}" })
            .ToList();

        return Json(fields);
    }

    // ─── CRUD: Quy tắc trong bảng ─────────────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TaoTrongBang(QuyTacTrongBang model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Dữ liệu không hợp lệ. Vui lòng kiểm tra lại.";
            return RedirectToAction(nameof(Index), new { tab = "trong-bang" });
        }

        model.NgayTao  = DateTime.UtcNow;
        model.NguoiTao = User.Identity?.Name ?? "";
        await _svc.TaoTrongBangAsync(model);
        TempData["Success"] = $"Đã thêm quy tắc nội bảng [{model.TenBang} · {model.TenField} {model.CompareOperator} {model.CompareField}].";
        return RedirectToAction(nameof(Index), new { tab = "trong-bang" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SuaTrongBang(QuyTacTrongBang model)
    {
        var existing = await _svc.GetTrongBangByIdAsync(model.Id);
        if (existing == null) return NotFound();

        existing.TenBang         = model.TenBang;
        existing.TenField        = model.TenField;
        existing.CompareOperator = model.CompareOperator;
        existing.CompareField    = model.CompareField;
        existing.MoTa            = model.MoTa;
        existing.MucDo           = model.MucDo;
        existing.IsActive        = model.IsActive;
        existing.NgaySua         = DateTime.UtcNow;
        existing.NguoiSua        = User.Identity?.Name ?? "";

        await _svc.CapNhatTrongBangAsync(existing);
        TempData["Success"] = "Đã cập nhật quy tắc nội bảng.";
        return RedirectToAction(nameof(Index), new { tab = "trong-bang" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> XoaTrongBang(int id)
    {
        await _svc.XoaTrongBangAsync(id);
        TempData["Success"] = "Đã xóa quy tắc nội bảng.";
        return RedirectToAction(nameof(Index), new { tab = "trong-bang" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleTrongBang(int id)
    {
        await _svc.ToggleActiveTrongBangAsync(id);
        return RedirectToAction(nameof(Index), new { tab = "trong-bang" });
    }

    // ─── CRUD: Quy tắc liên bảng ──────────────────────────────────────────────

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TaoLienBang(QuyTacLienBang model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Dữ liệu không hợp lệ. Vui lòng kiểm tra lại.";
            return RedirectToAction(nameof(Index), new { tab = "lien-bang" });
        }

        model.NgayTao  = DateTime.UtcNow;
        model.NguoiTao = User.Identity?.Name ?? "";
        await _svc.TaoLienBangAsync(model);
        TempData["Success"] = $"Đã thêm quy tắc liên bảng [{model.BangCon}.{model.FieldCon} {model.CompareOperator} {model.BangCha}.{model.FieldCha}].";
        return RedirectToAction(nameof(Index), new { tab = "lien-bang" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SuaLienBang(QuyTacLienBang model)
    {
        var existing = await _svc.GetLienBangByIdAsync(model.Id);
        if (existing == null) return NotFound();

        existing.BangCon         = model.BangCon;
        existing.FieldCon        = model.FieldCon;
        existing.BangCha         = model.BangCha;
        existing.FieldCha        = model.FieldCha;
        existing.LoaiKiemTra     = model.LoaiKiemTra;
        existing.CompareOperator = model.CompareOperator;
        existing.MoTa            = model.MoTa;
        existing.MucDo           = model.MucDo;
        existing.BoQuaField      = string.IsNullOrWhiteSpace(model.BoQuaField) ? null : model.BoQuaField;
        existing.BoQuaGiaTri     = string.IsNullOrWhiteSpace(model.BoQuaGiaTri) ? null : model.BoQuaGiaTri;
        existing.IsActive        = model.IsActive;
        existing.NgaySua         = DateTime.UtcNow;
        existing.NguoiSua        = User.Identity?.Name ?? "";

        await _svc.CapNhatLienBangAsync(existing);
        TempData["Success"] = "Đã cập nhật quy tắc liên bảng.";
        return RedirectToAction(nameof(Index), new { tab = "lien-bang" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> XoaLienBang(int id)
    {
        await _svc.XoaLienBangAsync(id);
        TempData["Success"] = "Đã xóa quy tắc liên bảng.";
        return RedirectToAction(nameof(Index), new { tab = "lien-bang" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleLienBang(int id)
    {
        await _svc.ToggleActiveLienBangAsync(id);
        return RedirectToAction(nameof(Index), new { tab = "lien-bang" });
    }
}

// ─── ViewModels ───────────────────────────────────────────────────────────────

public class QuanTriRulesViewModel
{
    public string                    ActiveTab       { get; set; } = "trong-bang";
    public List<QuyTacTrongBang>     QuyTacTrongBang { get; set; } = [];
    public List<QuyTacLienBang>      QuyTacLienBang  { get; set; } = [];
    public List<BuiltInRuleDto>      BuiltInLienBang { get; set; } = [];
}

public class BuiltInRuleDto
{
    public string BangCon    { get; set; } = "";
    public string FieldCon   { get; set; } = "";
    public string ToanTu     { get; set; } = "";
    public string BangCha    { get; set; } = "";
    public string FieldCha   { get; set; } = "";
    public string MoTa       { get; set; } = "";
    public string BoQuaField  { get; set; } = "";
    public string BoQuaGiaTri { get; set; } = "";
}
