using FHC.XMLCheckData.Core.Security;

namespace FHC.XMLCheckData.Web.Security;

/// <summary>
/// Extension methods hỗ trợ đọc các giá trị cấu hình đã mã hoá AES-256-CBC.
/// Các chuỗi có prefix "ENC:" sẽ được giải mã tự động bằng AppId trong appsettings.json.
/// Chuỗi không có prefix vẫn được trả về nguyên bản (backward-compatible).
/// </summary>
public static class EncryptedConfiguration
{
    /// <summary>
    /// Đọc connection string theo tên, tự động giải mã nếu có prefix "ENC:".
    /// AppId được lấy từ cấu hình <c>AppSettings:AppId</c>.
    /// </summary>
    public static string? GetDecryptedConnectionString(this IConfiguration config, string name)
    {
        var raw   = config.GetConnectionString(name);
        var appId = config["AppSettings:AppId"] ?? "FHC.XMLCheckData";
        return EncryptionHelper.Decrypt(raw, appId);
    }
}
