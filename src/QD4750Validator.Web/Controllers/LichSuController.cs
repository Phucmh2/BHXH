using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FHC.XMLCheckData.Web.Data;

namespace FHC.XMLCheckData.Web.Controllers;

[Authorize]
public class LichSuController : Controller
{
    private readonly AppDbContext _db;
    public LichSuController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index(int page = 1, string? nguon = null, string? trangThai = null)
    {
        const int pageSize = 20;
        var query = _db.PhienKiemTras.AsQueryable();

        // ADMIN xem tất cả; các vai trò khác chỉ xem phiên của chính mình
        if (!User.IsInRole("ADMIN"))
        {
            var currentUser = User.Identity!.Name!;
            query = query.Where(p => p.NguoiTao == currentUser);
        }

        if (!string.IsNullOrEmpty(nguon))     query = query.Where(p => p.NguonDuLieu == nguon);
        if (!string.IsNullOrEmpty(trangThai)) query = query.Where(p => p.TrangThai == trangThai);

        var total = await query.CountAsync();
        var items = await query
            .Include(p => p.KetQuaBangs)
            .OrderByDescending(p => p.NgayTao)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        ViewBag.Page       = page;
        ViewBag.TotalPages = (int)Math.Ceiling(total / (double)pageSize);
        ViewBag.Total      = total;
        ViewBag.Nguon      = nguon;
        ViewBag.TrangThai  = trangThai;
        ViewBag.IsAdmin    = User.IsInRole("ADMIN");
        return View(items);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var phien = await _db.PhienKiemTras.FindAsync(id);
        if (phien == null) return NotFound();
        _db.PhienKiemTras.Remove(phien);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Đã xóa phiên kiểm tra.";
        return RedirectToAction("Index");
    }
}
