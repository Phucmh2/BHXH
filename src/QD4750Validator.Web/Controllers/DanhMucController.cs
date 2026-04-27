using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FHC.XMLCheckData.Core.Constants;
using FHC.XMLCheckData.Core.Entities;
using FHC.XMLCheckData.Web.Services;

namespace FHC.XMLCheckData.Web.Controllers;

[Authorize]
public class DanhMucController : Controller
{
    private readonly DanhMucService _svc;

    public DanhMucController(DanhMucService svc) { _svc = svc; }

    private bool HasPerm(string perm)
        => FHC.XMLCheckData.Core.Security.RoleHelper.HasPermission(User, perm);
    private string UserName => User.Identity!.Name!;

    // ── Landing page (redirect sang trang đầu tiên có quyền) ─────────────
    public IActionResult Index()
    {
        if (HasPerm(AppPermissions.DanhMuc01)) return RedirectToAction("Mau01");
        if (HasPerm(AppPermissions.DanhMuc02)) return RedirectToAction("Mau02");
        if (HasPerm(AppPermissions.DanhMuc03)) return RedirectToAction("Mau03");
        if (HasPerm(AppPermissions.DanhMuc04)) return RedirectToAction("Mau04");
        if (HasPerm(AppPermissions.DanhMuc05)) return RedirectToAction("Mau05");
        if (HasPerm(AppPermissions.DanhMuc06)) return RedirectToAction("Mau06");
        return Forbid();
    }

    // ════════════════════════════════════════════════════════════════════════
    // MAU_01 — Bộ phận chuyên môn
    // ════════════════════════════════════════════════════════════════════════

    [HttpGet]
    public async Task<IActionResult> Mau01()
    {
        if (!HasPerm(AppPermissions.DanhMuc01)) return Forbid();
        var data = await _svc.GetMau01Async();
        return View(data);
    }

    /// <summary>AJAX: trả về partial table HTML để reload sau CRUD</summary>
    [HttpGet]
    public async Task<IActionResult> Mau01Data()
    {
        if (!HasPerm(AppPermissions.DanhMuc01)) return Forbid();
        var data = await _svc.GetMau01Async();
        return PartialView("_Mau01Table", data);
    }

    [HttpGet]
    public async Task<IActionResult> Mau01Edit(int? id)
    {
        if (!HasPerm(AppPermissions.DanhMuc01)) return Forbid();
        if (id == null) return PartialView("_Mau01Form", new DmBoPhanChuyenMon());
        var item = await _svc.GetMau01ByIdAsync(id.Value);
        return item == null ? NotFound() : PartialView("_Mau01Form", item);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Mau01Save(DmBoPhanChuyenMon model)
    {
        if (!HasPerm(AppPermissions.DanhMuc01)) return Forbid();
        if (!ModelState.IsValid) return PartialView("_Mau01Form", model);
        if (model.Id == 0) await _svc.CreateMau01Async(model, UserName);
        else                await _svc.UpdateMau01Async(model, UserName);
        return Content("ok");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Mau01Delete(int id)
    {
        if (!HasPerm(AppPermissions.DanhMuc01)) return Forbid();
        await _svc.DeleteMau01Async(id);
        return Ok();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Mau01Import(IFormFile file, string fmt)
    {
        if (!HasPerm(AppPermissions.DanhMuc01)) return Forbid();
        if (file == null || file.Length == 0) { TempData["Error"] = "Chưa chọn file."; return RedirectToAction("Mau01"); }
        using var stream = file.OpenReadStream();
        var (added, _) = fmt == "xml"
            ? await _svc.ImportMau01FromXmlAsync(stream, UserName)
            : await _svc.ImportMau01FromExcelAsync(stream, UserName);
        TempData["Success"] = $"Import thành công {added} bản ghi.";
        return RedirectToAction("Mau01");
    }

    [HttpGet]
    public async Task<IActionResult> Mau01Export()
    {
        if (!HasPerm(AppPermissions.DanhMuc01)) return Forbid();
        var data = await _svc.GetMau01Async();
        using var wb = _svc.ExportMau01ToExcel(data);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "MAU_01_BoPhanChuyenMon.xlsx");
    }

    // ════════════════════════════════════════════════════════════════════════
    // MAU_02 — Nhân lực KCB
    // ════════════════════════════════════════════════════════════════════════

    [HttpGet]
    public async Task<IActionResult> Mau02()
    {
        if (!HasPerm(AppPermissions.DanhMuc02)) return Forbid();
        var data = await _svc.GetMau02Async();
        return View(data);
    }

    [HttpGet]
    public async Task<IActionResult> Mau02Data()
    {
        if (!HasPerm(AppPermissions.DanhMuc02)) return Forbid();
        var data = await _svc.GetMau02Async();
        return PartialView("_Mau02Table", data);
    }

    [HttpGet]
    public async Task<IActionResult> Mau02Edit(int? id)
    {
        if (!HasPerm(AppPermissions.DanhMuc02)) return Forbid();
        if (id == null) return PartialView("_Mau02Form", new DmNhanLucKCB());
        var item = await _svc.GetMau02ByIdAsync(id.Value);
        return item == null ? NotFound() : PartialView("_Mau02Form", item);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Mau02Save(DmNhanLucKCB model)
    {
        if (!HasPerm(AppPermissions.DanhMuc02)) return Forbid();
        if (!ModelState.IsValid) return PartialView("_Mau02Form", model);
        if (model.Id == 0) await _svc.CreateMau02Async(model, UserName);
        else                await _svc.UpdateMau02Async(model, UserName);
        return Content("ok");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Mau02Delete(int id)
    {
        if (!HasPerm(AppPermissions.DanhMuc02)) return Forbid();
        await _svc.DeleteMau02Async(id);
        return Ok();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Mau02Import(IFormFile file, string fmt)
    {
        if (!HasPerm(AppPermissions.DanhMuc02)) return Forbid();
        if (file == null || file.Length == 0) { TempData["Error"] = "Chưa chọn file."; return RedirectToAction("Mau02"); }
        using var stream = file.OpenReadStream();
        var (added, _) = fmt == "xml"
            ? await _svc.ImportMau02FromXmlAsync(stream, UserName)
            : await _svc.ImportMau02FromExcelAsync(stream, UserName);
        TempData["Success"] = $"Import thành công {added} bản ghi.";
        return RedirectToAction("Mau02");
    }

    [HttpGet]
    public async Task<IActionResult> Mau02Export()
    {
        if (!HasPerm(AppPermissions.DanhMuc02)) return Forbid();
        var data = await _svc.GetMau02Async();
        using var wb = _svc.ExportMau02ToExcel(data);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "MAU_02_NhanLucKCB.xlsx");
    }

    // ════════════════════════════════════════════════════════════════════════
    // MAU_03 — Thuốc / Chế phẩm máu
    // ════════════════════════════════════════════════════════════════════════

    [HttpGet]
    public async Task<IActionResult> Mau03()
    {
        if (!HasPerm(AppPermissions.DanhMuc03)) return Forbid();
        var data = await _svc.GetMau03Async();
        return View(data);
    }

    [HttpGet]
    public async Task<IActionResult> Mau03Data()
    {
        if (!HasPerm(AppPermissions.DanhMuc03)) return Forbid();
        var data = await _svc.GetMau03Async();
        return PartialView("_Mau03Table", data);
    }

    [HttpGet]
    public async Task<IActionResult> Mau03Edit(int? id)
    {
        if (!HasPerm(AppPermissions.DanhMuc03)) return Forbid();
        if (id == null) return PartialView("_Mau03Form", new DmThuocChePhamMau());
        var item = await _svc.GetMau03ByIdAsync(id.Value);
        return item == null ? NotFound() : PartialView("_Mau03Form", item);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Mau03Save(DmThuocChePhamMau model)
    {
        if (!HasPerm(AppPermissions.DanhMuc03)) return Forbid();
        if (!ModelState.IsValid) return PartialView("_Mau03Form", model);
        if (model.Id == 0) await _svc.CreateMau03Async(model, UserName);
        else                await _svc.UpdateMau03Async(model, UserName);
        return Content("ok");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Mau03Delete(int id)
    {
        if (!HasPerm(AppPermissions.DanhMuc03)) return Forbid();
        await _svc.DeleteMau03Async(id);
        return Ok();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Mau03Import(IFormFile file, string fmt)
    {
        if (!HasPerm(AppPermissions.DanhMuc03)) return Forbid();
        if (file == null || file.Length == 0) { TempData["Error"] = "Chưa chọn file."; return RedirectToAction("Mau03"); }
        using var stream = file.OpenReadStream();
        var (added, _) = fmt == "xml"
            ? await _svc.ImportMau03FromXmlAsync(stream, UserName)
            : await _svc.ImportMau03FromExcelAsync(stream, UserName);
        TempData["Success"] = $"Import thành công {added} bản ghi.";
        return RedirectToAction("Mau03");
    }

    [HttpGet]
    public async Task<IActionResult> Mau03Export()
    {
        if (!HasPerm(AppPermissions.DanhMuc03)) return Forbid();
        var data = await _svc.GetMau03Async();
        using var wb = _svc.ExportMau03ToExcel(data);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "MAU_03_Thuoc.xlsx");
    }

    // ════════════════════════════════════════════════════════════════════════
    // MAU_04 — Trang thiết bị y tế
    // ════════════════════════════════════════════════════════════════════════

    [HttpGet]
    public async Task<IActionResult> Mau04()
    {
        if (!HasPerm(AppPermissions.DanhMuc04)) return Forbid();
        var data = await _svc.GetMau04Async();
        return View(data);
    }

    [HttpGet]
    public async Task<IActionResult> Mau04Data()
    {
        if (!HasPerm(AppPermissions.DanhMuc04)) return Forbid();
        var data = await _svc.GetMau04Async();
        return PartialView("_Mau04Table", data);
    }

    [HttpGet]
    public async Task<IActionResult> Mau04Edit(int? id)
    {
        if (!HasPerm(AppPermissions.DanhMuc04)) return Forbid();
        if (id == null) return PartialView("_Mau04Form", new DmTrangThietBiYT());
        var item = await _svc.GetMau04ByIdAsync(id.Value);
        return item == null ? NotFound() : PartialView("_Mau04Form", item);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Mau04Save(DmTrangThietBiYT model)
    {
        if (!HasPerm(AppPermissions.DanhMuc04)) return Forbid();
        if (!ModelState.IsValid) return PartialView("_Mau04Form", model);
        if (model.Id == 0) await _svc.CreateMau04Async(model, UserName);
        else                await _svc.UpdateMau04Async(model, UserName);
        return Content("ok");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Mau04Delete(int id)
    {
        if (!HasPerm(AppPermissions.DanhMuc04)) return Forbid();
        await _svc.DeleteMau04Async(id);
        return Ok();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Mau04Import(IFormFile file, string fmt)
    {
        if (!HasPerm(AppPermissions.DanhMuc04)) return Forbid();
        if (file == null || file.Length == 0) { TempData["Error"] = "Chưa chọn file."; return RedirectToAction("Mau04"); }
        using var stream = file.OpenReadStream();
        var (added, _) = fmt == "xml"
            ? await _svc.ImportMau04FromXmlAsync(stream, UserName)
            : await _svc.ImportMau04FromExcelAsync(stream, UserName);
        TempData["Success"] = $"Import thành công {added} bản ghi.";
        return RedirectToAction("Mau04");
    }

    [HttpGet]
    public async Task<IActionResult> Mau04Export()
    {
        if (!HasPerm(AppPermissions.DanhMuc04)) return Forbid();
        var data = await _svc.GetMau04Async();
        using var wb = _svc.ExportMau04ToExcel(data);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "MAU_04_TrangThietBiYT.xlsx");
    }

    // ════════════════════════════════════════════════════════════════════════
    // MAU_05 — Dịch vụ KCB
    // ════════════════════════════════════════════════════════════════════════

    [HttpGet]
    public async Task<IActionResult> Mau05()
    {
        if (!HasPerm(AppPermissions.DanhMuc05)) return Forbid();
        var data = await _svc.GetMau05Async();
        return View(data);
    }

    [HttpGet]
    public async Task<IActionResult> Mau05Data()
    {
        if (!HasPerm(AppPermissions.DanhMuc05)) return Forbid();
        var data = await _svc.GetMau05Async();
        return PartialView("_Mau05Table", data);
    }

    [HttpGet]
    public async Task<IActionResult> Mau05Edit(int? id)
    {
        if (!HasPerm(AppPermissions.DanhMuc05)) return Forbid();
        if (id == null) return PartialView("_Mau05Form", new DmDichVuKCB());
        var item = await _svc.GetMau05ByIdAsync(id.Value);
        return item == null ? NotFound() : PartialView("_Mau05Form", item);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Mau05Save(DmDichVuKCB model)
    {
        if (!HasPerm(AppPermissions.DanhMuc05)) return Forbid();
        if (!ModelState.IsValid) return PartialView("_Mau05Form", model);
        if (model.Id == 0) await _svc.CreateMau05Async(model, UserName);
        else                await _svc.UpdateMau05Async(model, UserName);
        return Content("ok");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Mau05Delete(int id)
    {
        if (!HasPerm(AppPermissions.DanhMuc05)) return Forbid();
        await _svc.DeleteMau05Async(id);
        return Ok();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Mau05Import(IFormFile file, string fmt)
    {
        if (!HasPerm(AppPermissions.DanhMuc05)) return Forbid();
        if (file == null || file.Length == 0) { TempData["Error"] = "Chưa chọn file."; return RedirectToAction("Mau05"); }
        using var stream = file.OpenReadStream();
        var (added, _) = fmt == "xml"
            ? await _svc.ImportMau05FromXmlAsync(stream, UserName)
            : await _svc.ImportMau05FromExcelAsync(stream, UserName);
        TempData["Success"] = $"Import thành công {added} bản ghi.";
        return RedirectToAction("Mau05");
    }

    [HttpGet]
    public async Task<IActionResult> Mau05Export()
    {
        if (!HasPerm(AppPermissions.DanhMuc05)) return Forbid();
        var data = await _svc.GetMau05Async();
        using var wb = _svc.ExportMau05ToExcel(data);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "MAU_05_DichVuKCB.xlsx");
    }

    // ════════════════════════════════════════════════════════════════════════
    // MAU_06 — Thiết bị y tế thực hiện DV
    // ════════════════════════════════════════════════════════════════════════

    [HttpGet]
    public async Task<IActionResult> Mau06()
    {
        if (!HasPerm(AppPermissions.DanhMuc06)) return Forbid();
        var data = await _svc.GetMau06Async();
        return View(data);
    }

    [HttpGet]
    public async Task<IActionResult> Mau06Data()
    {
        if (!HasPerm(AppPermissions.DanhMuc06)) return Forbid();
        var data = await _svc.GetMau06Async();
        return PartialView("_Mau06Table", data);
    }

    [HttpGet]
    public async Task<IActionResult> Mau06Edit(int? id)
    {
        if (!HasPerm(AppPermissions.DanhMuc06)) return Forbid();
        if (id == null) return PartialView("_Mau06Form", new DmThietBiYTThucHienDV());
        var item = await _svc.GetMau06ByIdAsync(id.Value);
        return item == null ? NotFound() : PartialView("_Mau06Form", item);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Mau06Save(DmThietBiYTThucHienDV model)
    {
        if (!HasPerm(AppPermissions.DanhMuc06)) return Forbid();
        if (!ModelState.IsValid) return PartialView("_Mau06Form", model);
        if (model.Id == 0) await _svc.CreateMau06Async(model, UserName);
        else                await _svc.UpdateMau06Async(model, UserName);
        return Content("ok");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Mau06Delete(int id)
    {
        if (!HasPerm(AppPermissions.DanhMuc06)) return Forbid();
        await _svc.DeleteMau06Async(id);
        return Ok();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Mau06Import(IFormFile file, string fmt)
    {
        if (!HasPerm(AppPermissions.DanhMuc06)) return Forbid();
        if (file == null || file.Length == 0) { TempData["Error"] = "Chưa chọn file."; return RedirectToAction("Mau06"); }
        using var stream = file.OpenReadStream();
        var (added, _) = fmt == "xml"
            ? await _svc.ImportMau06FromXmlAsync(stream, UserName)
            : await _svc.ImportMau06FromExcelAsync(stream, UserName);
        TempData["Success"] = $"Import thành công {added} bản ghi.";
        return RedirectToAction("Mau06");
    }

    [HttpGet]
    public async Task<IActionResult> Mau06Export()
    {
        if (!HasPerm(AppPermissions.DanhMuc06)) return Forbid();
        var data = await _svc.GetMau06Async();
        using var wb = _svc.ExportMau06ToExcel(data);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "MAU_06_ThietBiYT.xlsx");
    }
}
