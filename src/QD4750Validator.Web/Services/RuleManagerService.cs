using FHC.XMLCheckData.Core.Entities;
using FHC.XMLCheckData.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace FHC.XMLCheckData.Web.Services;

/// <summary>
/// Dịch vụ quản lý quy tắc kiểm tra dữ liệu tùy chỉnh (trong bảng + liên bảng).
/// Được inject vào Controller và truyền dữ liệu cho ValidationOrchestrator.
/// </summary>
public class RuleManagerService
{
    private readonly AppDbContext _db;

    public RuleManagerService(AppDbContext db) => _db = db;

    // ─── Quy tắc trong bảng ────────────────────────────────────────────────────

    public List<QuyTacTrongBang> GetTatCaTrongBang() =>
        _db.QuyTacTrongBangs
           .OrderBy(q => q.TenBang).ThenBy(q => q.TenField)
           .ToList();

    public List<QuyTacTrongBang> GetTrongBangActive() =>
        _db.QuyTacTrongBangs.Where(q => q.IsActive).ToList();

    public Task<QuyTacTrongBang?> GetTrongBangByIdAsync(int id) =>
        _db.QuyTacTrongBangs.FindAsync(id).AsTask();

    public async Task<int> TaoTrongBangAsync(QuyTacTrongBang q)
    {
        _db.QuyTacTrongBangs.Add(q);
        await _db.SaveChangesAsync();
        return q.Id;
    }

    public async Task CapNhatTrongBangAsync(QuyTacTrongBang q)
    {
        _db.QuyTacTrongBangs.Update(q);
        await _db.SaveChangesAsync();
    }

    public async Task XoaTrongBangAsync(int id)
    {
        var q = await _db.QuyTacTrongBangs.FindAsync(id);
        if (q == null) return;
        _db.QuyTacTrongBangs.Remove(q);
        await _db.SaveChangesAsync();
    }

    public async Task ToggleActiveTrongBangAsync(int id)
    {
        var q = await _db.QuyTacTrongBangs.FindAsync(id);
        if (q == null) return;
        q.IsActive = !q.IsActive;
        await _db.SaveChangesAsync();
    }

    // ─── Quy tắc liên bảng ─────────────────────────────────────────────────────

    public List<QuyTacLienBang> GetTatCaLienBang() =>
        _db.QuyTacLienBangs
           .OrderBy(q => q.BangCon).ThenBy(q => q.FieldCon)
           .ToList();

    public List<QuyTacLienBang> GetLienBangActive() =>
        _db.QuyTacLienBangs.Where(q => q.IsActive).ToList();

    public Task<QuyTacLienBang?> GetLienBangByIdAsync(int id) =>
        _db.QuyTacLienBangs.FindAsync(id).AsTask();

    public async Task<int> TaoLienBangAsync(QuyTacLienBang q)
    {
        _db.QuyTacLienBangs.Add(q);
        await _db.SaveChangesAsync();
        return q.Id;
    }

    public async Task CapNhatLienBangAsync(QuyTacLienBang q)
    {
        _db.QuyTacLienBangs.Update(q);
        await _db.SaveChangesAsync();
    }

    public async Task XoaLienBangAsync(int id)
    {
        var q = await _db.QuyTacLienBangs.FindAsync(id);
        if (q == null) return;
        _db.QuyTacLienBangs.Remove(q);
        await _db.SaveChangesAsync();
    }

    public async Task ToggleActiveLienBangAsync(int id)
    {
        var q = await _db.QuyTacLienBangs.FindAsync(id);
        if (q == null) return;
        q.IsActive = !q.IsActive;
        await _db.SaveChangesAsync();
    }
}
