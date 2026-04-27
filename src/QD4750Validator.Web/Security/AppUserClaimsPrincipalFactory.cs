using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using FHC.XMLCheckData.Core.Entities;

namespace FHC.XMLCheckData.Web.Security;

/// <summary>
/// Mở rộng claim principal để thêm FullName vào cookie —
/// không cần query DB mỗi request khi hiển thị tên ở header.
/// Các permission claim (app_permission) trong AspNetUserClaims
/// được base class đọc tự động qua UserManager.GetClaimsAsync().
/// </summary>
public class AppUserClaimsPrincipalFactory
    : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>
{
    public AppUserClaimsPrincipalFactory(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole>    roleManager,
        IOptions<IdentityOptions>    options)
        : base(userManager, roleManager, options) { }

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);   // bao gồm tất cả UserClaims từ DB

        if (!string.IsNullOrWhiteSpace(user.FullName))
            identity.AddClaim(new Claim("FullName", user.FullName));

        return identity;
    }
}
