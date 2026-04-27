using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using FHC.XMLCheckData.Core.Entities;

namespace FHC.XMLCheckData.Web.Controllers;

public class AccountController : Controller
{
    private readonly SignInManager<ApplicationUser> _signIn;
    private readonly UserManager<ApplicationUser>   _users;
    private readonly ILogger<AccountController>     _logger;

    public AccountController(
        SignInManager<ApplicationUser> signIn,
        UserManager<ApplicationUser> users,
        ILogger<AccountController> logger)
    { _signIn = signIn; _users = users; _logger = logger; }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Welcome", "Home");
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string userName, string password, bool rememberMe, string? returnUrl)
    {
        if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password))
        {
            ModelState.AddModelError("", "Vui lòng nhập tên đăng nhập và mật khẩu.");
            return View();
        }

        var result = await _signIn.PasswordSignInAsync(userName.Trim(), password, rememberMe, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            _logger.LogInformation("Đăng nhập thành công: {UserName} từ {IP}", userName.Trim(), HttpContext.Connection.RemoteIpAddress);
            var user = await _users.FindByNameAsync(userName.Trim());
            if (user != null) { user.LastLoginAt = DateTime.UtcNow; await _users.UpdateAsync(user); }
            return LocalRedirect(returnUrl ?? "/");
        }
        if (result.IsLockedOut)
        {
            _logger.LogWarning("Tài khoản bị khóa khi đăng nhập: {UserName}", userName.Trim());
            ModelState.AddModelError("", "Tài khoản bị khóa. Thử lại sau 30 phút.");
        }
        else
        {
            _logger.LogWarning("Đăng nhập thất bại cho tài khoản: {UserName} từ {IP}", userName.Trim(), HttpContext.Connection.RemoteIpAddress);
            ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không đúng.");
        }
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        _logger.LogInformation("Đăng xuất: {UserName}", User.Identity?.Name);
        await _signIn.SignOutAsync();
        return RedirectToAction("Login");
    }

    [Authorize, HttpGet]
    public IActionResult ChangePassword() => View();

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(string currentPassword, string newPassword, string confirmPassword)
    {
        if (newPassword != confirmPassword)
        { TempData["Error"] = "Mật khẩu mới không khớp."; return View(); }
        var user = await _users.GetUserAsync(User);
        if (user == null) return RedirectToAction("Login");
        var result = await _users.ChangePasswordAsync(user, currentPassword, newPassword);
        if (result.Succeeded)
        {
            _logger.LogInformation("Đổi mật khẩu thành công: {UserName}", user.UserName);
            TempData["Success"] = "Đổi mật khẩu thành công.";
            return View();
        }
        _logger.LogWarning("Đổi mật khẩu thất bại: {UserName}. Lỗi: {Errors}", user.UserName, string.Join("; ", result.Errors.Select(e => e.Description)));
        TempData["Error"] = string.Join(", ", result.Errors.Select(e => e.Description));
        return View();
    }

    public IActionResult AccessDenied() => View();
}
