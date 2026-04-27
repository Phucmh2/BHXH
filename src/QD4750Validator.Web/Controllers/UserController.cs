using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using FHC.XMLCheckData.Core.Constants;
using FHC.XMLCheckData.Core.Entities;

namespace FHC.XMLCheckData.Web.Controllers;

[Authorize(Roles = "ADMIN")]
public class UserController : Controller
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly RoleManager<IdentityRole> _roles;

    public UserController(UserManager<ApplicationUser> users, RoleManager<IdentityRole> roles)
    {
        _users = users;
        _roles = roles;
    }

    // GET /User
    public async Task<IActionResult> Index()
    {
        var users = _users.Users.OrderBy(u => u.UserName).ToList();
        var result = new List<(ApplicationUser User, string Role)>();
        foreach (var u in users)
        {
            var roles = await _users.GetRolesAsync(u);
            result.Add((u, roles.FirstOrDefault() ?? "—"));
        }
        return View(result);
    }

    // GET /User/Create
    public IActionResult Create() => View();

    // POST /User/Create
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        string userName, string fullName, string password, string role,
        bool isActive = true, string? chucDanh = null,
        bool isDieuDuongTruong = false, bool isKeToanTruong = false,
        bool isTruongKhoa = false,      bool isThuTruongDonVi = false)
    {
        if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password))
        {
            TempData["Error"] = "UserName và mật khẩu không được để trống.";
            return View();
        }

        var existing = await _users.FindByNameAsync(userName.Trim());
        if (existing != null)
        {
            TempData["Error"] = $"Tên đăng nhập '{userName}' đã tồn tại.";
            return View();
        }

        var user = new ApplicationUser
        {
            UserName            = userName.Trim(),
            Email               = userName.Trim() + "@local",
            FullName            = fullName?.Trim() ?? "",
            IsActive            = isActive,
            CreatedAt           = DateTime.UtcNow,
            ChucDanh            = chucDanh?.Trim() ?? "",
            IsDieuDuongTruong   = isDieuDuongTruong,
            IsKeToanTruong      = isKeToanTruong,
            IsTruongKhoa        = isTruongKhoa,
            IsThuTruongDonVi    = isThuTruongDonVi,
        };

        var result = await _users.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            TempData["Error"] = string.Join("; ", result.Errors.Select(e => e.Description));
            return View();
        }

        if (!string.IsNullOrEmpty(role))
            await _users.AddToRoleAsync(user, role.ToUpper());

        TempData["Success"] = $"Đã tạo tài khoản '{userName}'.";
        return RedirectToAction("Index");
    }

    // GET /User/Edit/{id}
    public async Task<IActionResult> Edit(string id)
    {
        var user = await _users.FindByIdAsync(id);
        if (user == null) return NotFound();

        var roles  = await _users.GetRolesAsync(user);
        var claims = await _users.GetClaimsAsync(user);

        ViewBag.CurrentRole        = roles.FirstOrDefault() ?? "";
        ViewBag.CurrentPermissions = claims
            .Where(c => c.Type == AppPermissions.ClaimType)
            .Select(c => c.Value)
            .ToHashSet();
        ViewBag.AllPermissions     = AppPermissions.All;
        return View(user);
    }

    // POST /User/Edit/{id}
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, string fullName, string role,
                                          bool isActive, List<string>? permissions,
                                          string? chucDanh = null,
                                          bool isDieuDuongTruong = false,
                                          bool isKeToanTruong    = false,
                                          bool isTruongKhoa      = false,
                                          bool isThuTruongDonVi  = false)
    {
        var user = await _users.FindByIdAsync(id);
        if (user == null) return NotFound();

        user.FullName          = fullName?.Trim() ?? "";
        user.ChucDanh          = chucDanh?.Trim() ?? "";
        user.IsActive          = isActive;
        user.IsDieuDuongTruong = isDieuDuongTruong;
        user.IsKeToanTruong    = isKeToanTruong;
        user.IsTruongKhoa      = isTruongKhoa;
        user.IsThuTruongDonVi  = isThuTruongDonVi;
        await _users.UpdateAsync(user);

        // ── Cập nhật vai trò ──────────────────────────────────────────────
        var currentRoles = await _users.GetRolesAsync(user);
        var newRole      = role?.ToUpper() ?? "";
        bool roleChanged = !currentRoles.Contains(newRole);

        if (currentRoles.Any()) await _users.RemoveFromRolesAsync(user, currentRoles);
        if (!string.IsNullOrEmpty(newRole)) await _users.AddToRoleAsync(user, newRole);

        // ── Cập nhật quyền chi tiết ───────────────────────────────────────
        // ADMIN: luôn bypass (không cần claim).
        // MANAGER / VALIDATOR / VIEWER / role khác: gán claim chi tiết.
        var existingPermClaims = (await _users.GetClaimsAsync(user))
            .Where(c => c.Type == AppPermissions.ClaimType)
            .ToList();

        bool permChanged = false;
        if (existingPermClaims.Any())
        {
            await _users.RemoveClaimsAsync(user, existingPermClaims);
            permChanged = true;
        }

        // ADMIN không cần claim. Mọi role khác (kể cả VIEWER nếu admin muốn) cho phép gán claim.
        if (newRole != "ADMIN" && permissions != null && permissions.Count > 0)
        {
            var validCodes = AppPermissions.All.Select(a => a.Code).ToHashSet();
            foreach (var perm in permissions.Where(p => validCodes.Contains(p)))
                await _users.AddClaimAsync(user, new Claim(AppPermissions.ClaimType, perm));
            permChanged = true;
        }

        // Invalidate security stamp → user phải login lại để nhận claim mới
        if (roleChanged || permChanged)
            await _users.UpdateSecurityStampAsync(user);

        TempData["Success"] = "Đã cập nhật tài khoản.";
        return RedirectToAction("Index");
    }

    // POST /User/ResetPassword
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(string id, string newPassword)
    {
        var user = await _users.FindByIdAsync(id);
        if (user == null) return NotFound();

        var token = await _users.GeneratePasswordResetTokenAsync(user);
        var result = await _users.ResetPasswordAsync(user, token, newPassword);

        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
            ? $"Đã reset mật khẩu cho '{user.UserName}'."
            : string.Join("; ", result.Errors.Select(e => e.Description));

        return RedirectToAction("Index");
    }

    // POST /User/ToggleActive
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(string id)
    {
        var user = await _users.FindByIdAsync(id);
        if (user == null) return NotFound();

        // Prevent deactivating self
        if (id == _users.GetUserId(User))
        {
            TempData["Error"] = "Không thể vô hiệu hóa tài khoản của chính mình.";
            return RedirectToAction("Index");
        }

        user.IsActive = !user.IsActive;
        await _users.UpdateAsync(user);
        TempData["Success"] = $"Tài khoản '{user.UserName}' đã {(user.IsActive ? "kích hoạt" : "vô hiệu hóa")}.";
        return RedirectToAction("Index");
    }

    // POST /User/Delete
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id)
    {
        if (id == _users.GetUserId(User))
        {
            TempData["Error"] = "Không thể tự xóa tài khoản của mình.";
            return RedirectToAction("Index");
        }

        var user = await _users.FindByIdAsync(id);
        if (user == null) return NotFound();

        // Prevent deleting the last ADMIN
        var admins = await _users.GetUsersInRoleAsync("ADMIN");
        var userRoles = await _users.GetRolesAsync(user);
        if (userRoles.Contains("ADMIN") && admins.Count <= 1)
        {
            TempData["Error"] = "Không thể xóa tài khoản ADMIN duy nhất trong hệ thống.";
            return RedirectToAction("Index");
        }

        await _users.DeleteAsync(user);
        TempData["Success"] = $"Đã xóa tài khoản '{user.UserName}'.";
        return RedirectToAction("Index");
    }
}
