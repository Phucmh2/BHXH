using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FHC.XMLCheckData.Core.Entities;
using FHC.XMLCheckData.Web.Data;
using FHC.XMLCheckData.Web.Services;

namespace FHC.XMLCheckData.Web.Controllers;

[Authorize(Roles = "ADMIN")]
public class MenuManagerController(AppDbContext db, MenuService menuSvc) : Controller
{
    // ── Index ────────────────────────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var groups = await menuSvc.GetAllGroupsAsync();
        return View(groups);
    }

    // ── Group CRUD ───────────────────────────────────────────────────────────
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveGroup(int id, string name, bool isVisible)
    {
        if (string.IsNullOrWhiteSpace(name))
            return Json(new { ok = false, error = "Tên nhóm không được để trống." });

        if (id == 0)
        {
            var maxOrd = await db.MenuGroups.MaxAsync(g => (int?)g.SortOrder) ?? 0;
            db.MenuGroups.Add(new MenuGroup { Name = name.Trim(), SortOrder = maxOrd + 10, IsVisible = isVisible });
        }
        else
        {
            var g = await db.MenuGroups.FindAsync(id);
            if (g == null) return Json(new { ok = false, error = "Không tìm thấy nhóm." });
            g.Name = name.Trim();
            g.IsVisible = isVisible;
        }
        await db.SaveChangesAsync();
        menuSvc.InvalidateCache();
        return Json(new { ok = true });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteGroup(int id)
    {
        var g = await db.MenuGroups.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id);
        if (g == null) return Json(new { ok = false, error = "Không tìm thấy nhóm." });
        if (g.Items.Count > 0)
            return Json(new { ok = false, error = $"Nhóm còn {g.Items.Count} menu con. Xóa hết menu con trước." });
        db.MenuGroups.Remove(g);
        await db.SaveChangesAsync();
        menuSvc.InvalidateCache();
        return Json(new { ok = true });
    }

    // ── Item CRUD ────────────────────────────────────────────────────────────
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveItem(
        int id, int groupId, string name, string icon,
        string controller, string action,
        bool isVisible, bool isSubItem,
        string? requiredPermission, string? requiredRole)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(controller))
            return Json(new { ok = false, error = "Tên và Controller không được để trống." });

        if (id == 0)
        {
            var maxOrd = await db.MenuItems.Where(i => i.GroupId == groupId).MaxAsync(i => (int?)i.SortOrder) ?? 0;
            db.MenuItems.Add(new MenuItem
            {
                GroupId            = groupId,
                Name               = name.Trim(),
                Icon               = string.IsNullOrWhiteSpace(icon) ? "fas fa-circle" : icon.Trim(),
                Controller         = controller.Trim(),
                Action             = string.IsNullOrWhiteSpace(action) ? "Index" : action.Trim(),
                SortOrder          = maxOrd + 10,
                IsVisible          = isVisible,
                IsSubItem          = isSubItem,
                RequiredPermission = string.IsNullOrWhiteSpace(requiredPermission) ? null : requiredPermission.Trim(),
                RequiredRole       = string.IsNullOrWhiteSpace(requiredRole) ? null : requiredRole.Trim(),
            });
        }
        else
        {
            var item = await db.MenuItems.FindAsync(id);
            if (item == null) return Json(new { ok = false, error = "Không tìm thấy menu." });
            item.GroupId            = groupId;
            item.Name               = name.Trim();
            item.Icon               = string.IsNullOrWhiteSpace(icon) ? "fas fa-circle" : icon.Trim();
            item.Controller         = controller.Trim();
            item.Action             = string.IsNullOrWhiteSpace(action) ? "Index" : action.Trim();
            item.IsVisible          = isVisible;
            item.IsSubItem          = isSubItem;
            item.RequiredPermission = string.IsNullOrWhiteSpace(requiredPermission) ? null : requiredPermission.Trim();
            item.RequiredRole       = string.IsNullOrWhiteSpace(requiredRole) ? null : requiredRole.Trim();
        }
        await db.SaveChangesAsync();
        menuSvc.InvalidateCache();
        return Json(new { ok = true });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteItem(int id)
    {
        var item = await db.MenuItems.FindAsync(id);
        if (item == null) return Json(new { ok = false, error = "Không tìm thấy." });
        db.MenuItems.Remove(item);
        await db.SaveChangesAsync();
        menuSvc.InvalidateCache();
        return Json(new { ok = true });
    }

    // ── Reorder ──────────────────────────────────────────────────────────────
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ReorderGroups([FromBody] List<ReorderDto> items)
    {
        foreach (var dto in items)
        {
            var g = await db.MenuGroups.FindAsync(dto.Id);
            if (g != null) g.SortOrder = dto.Order;
        }
        await db.SaveChangesAsync();
        menuSvc.InvalidateCache();
        return Json(new { ok = true });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ReorderItems([FromBody] List<ReorderItemDto> items)
    {
        foreach (var dto in items)
        {
            var item = await db.MenuItems.FindAsync(dto.Id);
            if (item != null) { item.GroupId = dto.GroupId; item.SortOrder = dto.Order; }
        }
        await db.SaveChangesAsync();
        menuSvc.InvalidateCache();
        return Json(new { ok = true });
    }

    public record ReorderDto(int Id, int Order);
    public record ReorderItemDto(int Id, int GroupId, int Order);
}
