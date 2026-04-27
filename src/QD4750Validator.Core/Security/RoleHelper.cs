using System.Security.Claims;
using FHC.XMLCheckData.Core.Constants;

namespace FHC.XMLCheckData.Core.Security;

/// <summary>
/// Quy tắc phân quyền tổng quát:
///   • ADMIN — bypass MỌI permission (bao gồm cả admin_*).
///   • MANAGER / VALIDATOR / VIEWER / role khác — phải có claim được Admin gán
///     trong màn Quản Lý Người Dùng → Edit. Không có claim → không thấy menu.
///
/// Nhãn role chỉ mang ý nghĩa định danh (hiển thị trong UI). Admin có thể gán
/// nhiều/ít quyền cho từng user bất kể role để phù hợp nghiệp vụ.
/// </summary>
public static class RoleHelper
{
    public const string Admin     = "ADMIN";
    public const string Manager   = "MANAGER";
    public const string Validator = "VALIDATOR";
    public const string Viewer    = "VIEWER";

    /// <summary>Các role hệ thống thường dùng — dùng cho seed + UI dropdown.</summary>
    public static readonly (string Code, string Label)[] AllRoles =
    [
        (Admin,     "ADMIN — Quản trị hệ thống"),
        (Manager,   "MANAGER — Quản lý nghiệp vụ"),
        (Validator, "VALIDATOR — Kiểm tra dữ liệu"),
        (Viewer,    "VIEWER — Chỉ xem báo cáo"),
    ];

    public static bool IsAdmin  (this ClaimsPrincipal u) => u.IsInRole(Admin);
    public static bool IsManager(this ClaimsPrincipal u) => u.IsInRole(Manager);

    /// <summary>True nếu user có quyền truy cập permission code (qua role ADMIN hoặc claim).</summary>
    public static bool HasPermission(this ClaimsPrincipal u, string permCode)
    {
        if (u.IsAdmin()) return true;
        return u.HasClaim(AppPermissions.ClaimType, permCode);
    }

    /// <summary>True nếu permCode thuộc nhóm admin_* (theo prefix).</summary>
    public static bool IsAdminPerm(string? permCode)
        => !string.IsNullOrEmpty(permCode)
           && permCode.StartsWith("admin_", StringComparison.OrdinalIgnoreCase);
}
