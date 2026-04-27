using System.Security.Cryptography;
using System.Text;

namespace FHC.XMLCheckData.Core.Security;

/// <summary>
/// Mã hoá / giải mã AES-256-CBC — tương thích CoreX.SecurityENC.
/// Key = SHA-256(appId). Giá trị mã hoá có prefix "ENC:".
/// </summary>
public static class EncryptionHelper
{
    private const string Prefix = "ENC:";

    /// <summary>Kiểm tra chuỗi có phải đã được mã hoá (bắt đầu bằng "ENC:") không.</summary>
    public static bool IsEncrypted(string? value)
        => !string.IsNullOrEmpty(value) && value.StartsWith(Prefix, StringComparison.Ordinal);

    /// <summary>
    /// Mã hoá plaintext bằng AES-256-CBC với key dẫn xuất từ appId.
    /// IV ngẫu nhiên được nhúng vào đầu payload (16 bytes đầu).
    /// Kết quả: "ENC:" + Base64([IV 16 bytes][Ciphertext]).
    /// </summary>
    public static string Encrypt(string plaintext, string appId)
    {
        if (string.IsNullOrEmpty(plaintext)) return plaintext;
        if (IsEncrypted(plaintext)) return plaintext; // đã mã hoá → giữ nguyên

        using var aes = Aes.Create();
        aes.Key = DeriveKey(appId);
        aes.GenerateIV();

        using var encryptor = aes.CreateEncryptor();
        var plain  = Encoding.UTF8.GetBytes(plaintext);
        var cipher = encryptor.TransformFinalBlock(plain, 0, plain.Length);

        // Ghép [IV (16 bytes)] + [Ciphertext]
        var combined = new byte[aes.IV.Length + cipher.Length];
        aes.IV.CopyTo(combined, 0);
        cipher.CopyTo(combined, aes.IV.Length);

        return Prefix + Convert.ToBase64String(combined);
    }

    /// <summary>
    /// Giải mã chuỗi có prefix "ENC:".
    /// Nếu chuỗi không có prefix → trả về nguyên bản (backward-compatible).
    /// </summary>
    public static string Decrypt(string? value, string appId)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        if (!IsEncrypted(value)) return value; // plaintext → giữ nguyên

        try
        {
            var combined = Convert.FromBase64String(value[Prefix.Length..]);
            if (combined.Length < 17) return string.Empty; // IV (16) + tối thiểu 1 byte cipher

            using var aes = Aes.Create();
            aes.Key = DeriveKey(appId);
            aes.IV  = combined[..16];

            using var decryptor = aes.CreateDecryptor();
            var cipher = combined[16..];
            var plain  = decryptor.TransformFinalBlock(cipher, 0, cipher.Length);
            return Encoding.UTF8.GetString(plain);
        }
        catch
        {
            return string.Empty;
        }
    }

    /// <summary>Dẫn xuất key 256-bit từ appId bằng SHA-256.</summary>
    private static byte[] DeriveKey(string appId)
        => SHA256.HashData(Encoding.UTF8.GetBytes(appId ?? "FHC.XMLCheckData"));
}
