using Microsoft.EntityFrameworkCore;
using FHC.XMLCheckData.Core.Entities;
using FHC.XMLCheckData.Core.Security;
using FHC.XMLCheckData.Web.Data;

namespace FHC.XMLCheckData.Web.Services;

/// <summary>
/// Đọc / ghi cấu hình Chữ Ký Số từ bảng ChuKySoCauHinhs.
/// Hỗ trợ cấu hình theo phạm vi:
///   • Tổ chức (OwnerUserId = null) — dùng cho ký doanh nghiệp (TT12 danh mục, 01BH)
///   • Cá nhân (OwnerUserId = AspNetUsers.Id) — dùng cho ký 02BH (NLB/KTT/TT)
/// Các trường nhạy cảm được mã hoá AES-256-CBC (prefix "ENC:") bằng AppId.
/// </summary>
public class ChuKySoService(AppDbContext db, IConfiguration config)
{
    private string AppId => config["AppSettings:AppId"] ?? "FHC.XMLCheckData";

    // ── Đọc cấu hình hiển thị (KHÔNG giải mã giá trị nhạy cảm) ────────────
    public async Task<(Dictionary<string, string?> Values, HashSet<string> SavedKeys)>
        GetDisplayAsync(string nhaCungCap, string? ownerUserId = null)
    {
        var rows = await db.ChuKySoCauHinhs
            .Where(x => x.NhaCungCap == nhaCungCap && x.OwnerUserId == ownerUserId)
            .ToListAsync();

        var values    = new Dictionary<string, string?>();
        var savedKeys = new HashSet<string>();

        foreach (var row in rows)
        {
            values[row.TenKey] = row.LaNhayCam ? null : row.GiaTri;
            if (!string.IsNullOrEmpty(row.GiaTri))
                savedKeys.Add(row.TenKey);
        }

        return (values, savedKeys);
    }

    // ── Lưu cấu hình ─────────────────────────────────────────────────────────
    public async Task SaveProviderAsync(
        string nhaCungCap,
        Dictionary<string, string?> values,
        HashSet<string> sensitiveKeys,
        string updatedBy,
        string? ownerUserId = null)
    {
        foreach (var (key, rawValue) in values)
        {
            bool isSens = sensitiveKeys.Contains(key);

            // Trường nhạy cảm để trống → giữ nguyên giá trị đã lưu
            if (isSens && string.IsNullOrEmpty(rawValue)) continue;

            string? stored = string.IsNullOrEmpty(rawValue)
                ? null
                : isSens
                    ? EncryptionHelper.Encrypt(rawValue, AppId)
                    : rawValue;

            var row = await db.ChuKySoCauHinhs
                .FirstOrDefaultAsync(x => x.OwnerUserId == ownerUserId
                                       && x.NhaCungCap == nhaCungCap
                                       && x.TenKey == key);

            if (row == null)
            {
                db.ChuKySoCauHinhs.Add(new ChuKySoCauHinh
                {
                    OwnerUserId = ownerUserId,
                    NhaCungCap  = nhaCungCap,
                    TenKey      = key,
                    GiaTri      = stored,
                    LaNhayCam   = isSens,
                    UpdatedAt   = DateTime.UtcNow,
                    UpdatedBy   = updatedBy,
                });
            }
            else
            {
                row.GiaTri    = stored;
                row.LaNhayCam = isSens;
                row.UpdatedAt = DateTime.UtcNow;
                row.UpdatedBy = updatedBy;
            }
        }

        await db.SaveChangesAsync();
    }

    // ── Đặt lại (xoá toàn bộ cấu hình của provider) ─────────────────────────
    public async Task ResetProviderAsync(string nhaCungCap, string? ownerUserId = null)
    {
        var rows = await db.ChuKySoCauHinhs
            .Where(x => x.NhaCungCap == nhaCungCap && x.OwnerUserId == ownerUserId)
            .ToListAsync();
        db.ChuKySoCauHinhs.RemoveRange(rows);
        await db.SaveChangesAsync();
    }

    // ── Kiểm tra có cấu hình chưa ────────────────────────────────────────────
    public async Task<bool> HasConfigAsync(string nhaCungCap, string? ownerUserId = null) =>
        await db.ChuKySoCauHinhs.AnyAsync(x =>
            x.NhaCungCap == nhaCungCap && x.OwnerUserId == ownerUserId && x.GiaTri != null);

    // ── Active provider (chỉ 1 NCC được kích hoạt cho mỗi scope) ────────────
    private const string SysNcc    = "__SYSTEM__";
    private const string ActiveKey = "ActiveProvider";

    public async Task<string?> GetActiveProviderAsync(string? ownerUserId = null)
    {
        var row = await db.ChuKySoCauHinhs
            .FirstOrDefaultAsync(x => x.OwnerUserId == ownerUserId
                                   && x.NhaCungCap == SysNcc
                                   && x.TenKey == ActiveKey);
        return string.IsNullOrWhiteSpace(row?.GiaTri) ? null : row.GiaTri;
    }

    public async Task SetActiveProviderAsync(string? nhaCungCap, string updatedBy, string? ownerUserId = null)
    {
        var row = await db.ChuKySoCauHinhs
            .FirstOrDefaultAsync(x => x.OwnerUserId == ownerUserId
                                   && x.NhaCungCap == SysNcc
                                   && x.TenKey == ActiveKey);

        if (row == null)
        {
            db.ChuKySoCauHinhs.Add(new ChuKySoCauHinh
            {
                OwnerUserId = ownerUserId,
                NhaCungCap  = SysNcc, TenKey = ActiveKey,
                GiaTri      = string.IsNullOrWhiteSpace(nhaCungCap) ? null : nhaCungCap,
                LaNhayCam   = false, UpdatedAt = DateTime.UtcNow, UpdatedBy = updatedBy,
            });
        }
        else
        {
            row.GiaTri    = string.IsNullOrWhiteSpace(nhaCungCap) ? null : nhaCungCap;
            row.UpdatedAt = DateTime.UtcNow;
            row.UpdatedBy = updatedBy;
        }
        await db.SaveChangesAsync();
    }

    // ── Đọc cấu hình đã giải mã (dùng nội bộ server để ký) ──────────────────
    public async Task<Dictionary<string, string?>> GetDecryptedAsync(string nhaCungCap, string? ownerUserId = null)
    {
        var rows = await db.ChuKySoCauHinhs
            .Where(x => x.OwnerUserId == ownerUserId && x.NhaCungCap == nhaCungCap)
            .ToListAsync();

        return rows.ToDictionary(
            x => x.TenKey,
            x => x.LaNhayCam
                ? EncryptionHelper.Decrypt(x.GiaTri, AppId)
                : x.GiaTri);
    }

    /// <summary>Lấy active CKS provider của user — fallback về tổ chức nếu user chưa cấu hình.</summary>
    public async Task<(string? Ncc, string? OwnerUserId)> GetEffectiveActiveAsync(string userId)
    {
        var personal = await GetActiveProviderAsync(userId);
        if (!string.IsNullOrEmpty(personal))
            return (personal, userId);

        var org = await GetActiveProviderAsync(null);
        return (org, null);
    }

    // ── Ảnh chữ ký (lưu base64 trong ChuKySoCauHinhs với key "AnhChuKy") ────
    private const string ImgKey = "AnhChuKy";

    public async Task<byte[]?> GetSignatureImageAsync(string? ownerUserId)
    {
        var row = await db.ChuKySoCauHinhs.FirstOrDefaultAsync(x =>
            x.OwnerUserId == ownerUserId && x.NhaCungCap == SysNcc && x.TenKey == ImgKey);
        if (string.IsNullOrEmpty(row?.GiaTri)) return null;
        try { return Convert.FromBase64String(row.GiaTri); }
        catch { return null; }
    }

    public async Task SaveSignatureImageAsync(string? ownerUserId, byte[] imageBytes, string updatedBy)
    {
        var row = await db.ChuKySoCauHinhs.FirstOrDefaultAsync(x =>
            x.OwnerUserId == ownerUserId && x.NhaCungCap == SysNcc && x.TenKey == ImgKey);
        if (row == null)
        {
            row = new ChuKySoCauHinh
            {
                OwnerUserId = ownerUserId,
                NhaCungCap  = SysNcc,
                TenKey      = ImgKey,
                LaNhayCam   = false,
            };
            db.ChuKySoCauHinhs.Add(row);
        }
        row.GiaTri    = Convert.ToBase64String(imageBytes);
        row.UpdatedAt = DateTime.UtcNow;
        row.UpdatedBy = updatedBy;
        await db.SaveChangesAsync();
    }

    public async Task DeleteSignatureImageAsync(string? ownerUserId)
    {
        var row = await db.ChuKySoCauHinhs.FirstOrDefaultAsync(x =>
            x.OwnerUserId == ownerUserId && x.NhaCungCap == SysNcc && x.TenKey == ImgKey);
        if (row != null)
        {
            db.ChuKySoCauHinhs.Remove(row);
            await db.SaveChangesAsync();
        }
    }
}
