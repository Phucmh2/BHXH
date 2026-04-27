using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FHC.XMLCheckData.Core.Constants;
using FHC.XMLCheckData.Web.Data;

namespace FHC.XMLCheckData.Web.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly AppDbContext _db;
    public HomeController(AppDbContext db) => _db = db;

    /// <summary>
    /// Trang mặc định sau khi đăng nhập — để rỗng, không hiển thị Dashboard.
    /// Dashboard (<see cref="Index"/>) vẫn truy cập được qua menu "Tổng Quan → Dashboard".
    /// </summary>
    public IActionResult Welcome() => View();

    public async Task<IActionResult> Index()
    {
        ViewBag.TongPhien   = await _db.PhienKiemTras.CountAsync();
        ViewBag.PhienHomNay = await _db.PhienKiemTras.CountAsync(p => p.NgayTao >= DateTime.UtcNow.Date);
        ViewBag.TongLoi     = await _db.ChiTietLois.CountAsync(e => e.MucDo == MucDo.Loi);
        ViewBag.TongCanhBao = await _db.ChiTietLois.CountAsync(e => e.MucDo == MucDo.CanhBao);
        ViewBag.PhienGan    = await _db.PhienKiemTras.OrderByDescending(p => p.NgayTao).Take(5).ToListAsync();
        ViewBag.LoiBangTop  = await _db.KetQuaBangs
            .Where(k => k.SoDongLoi > 0)
            .GroupBy(k => k.TenBang)
            .Select(g => new { TenBang = g.Key, TongLoi = g.Sum(x => x.SoDongLoi) })
            .OrderByDescending(x => x.TongLoi).Take(6).ToListAsync();
        return View();
    }

    public IActionResult Error() => View();
}
