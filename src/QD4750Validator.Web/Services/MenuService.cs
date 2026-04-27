using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using FHC.XMLCheckData.Core.Entities;
using FHC.XMLCheckData.Web.Data;

namespace FHC.XMLCheckData.Web.Services;

public class MenuService(AppDbContext db, IMemoryCache cache)
{
    private const string CacheKey = "__app_sidebar_menu__";

    public async Task<List<MenuGroup>> GetMenuAsync()
    {
        if (cache.TryGetValue(CacheKey, out List<MenuGroup>? hit) && hit != null)
            return hit;

        var groups = await db.MenuGroups
            .Include(g => g.Items.OrderBy(i => i.SortOrder))
            .Where(g => g.IsVisible)
            .OrderBy(g => g.SortOrder)
            .ToListAsync();

        cache.Set(CacheKey, groups, TimeSpan.FromMinutes(10));
        return groups;
    }

    /// <summary>Lấy toàn bộ (kể cả IsVisible=false) để trang quản lý hiển thị</summary>
    public async Task<List<MenuGroup>> GetAllGroupsAsync() =>
        await db.MenuGroups
            .Include(g => g.Items.OrderBy(i => i.SortOrder))
            .OrderBy(g => g.SortOrder)
            .ToListAsync();

    public void InvalidateCache() => cache.Remove(CacheKey);
}
