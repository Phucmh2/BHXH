namespace FHC.XMLCheckData.Web.Services;

/// <summary>
/// Lưu trữ file XML / XML đã ký cho chức năng Kết Xuất XML (Thông Tư 12).
/// Đường dẫn gốc đọc từ <c>AppSettings:Tt12ExportPath</c> (mặc định:
/// <c>{ContentRoot}/App_Data/Tt12Exports</c>). Thư mục tự động được tạo
/// nếu chưa tồn tại.
/// </summary>
public class Tt12ExportStorage
{
    private readonly string _root;

    public Tt12ExportStorage(IWebHostEnvironment env, IConfiguration cfg)
    {
        var configured = cfg["AppSettings:Tt12ExportPath"];
        _root = !string.IsNullOrWhiteSpace(configured)
            ? configured
            : Path.Combine(env.ContentRootPath, "App_Data", "Tt12Exports");

        Directory.CreateDirectory(_root);
    }

    public string Root => _root;

    /// <summary>Lưu 1 file và trả về (fileName, fullPath, size).</summary>
    public async Task<(string FileName, string FullPath, long Size)> SaveAsync(
        string fileName, byte[] bytes, CancellationToken ct = default)
    {
        // Đảm bảo không bị trùng tên — nếu trùng thì thêm hậu tố đếm
        var safeName = MakeUnique(fileName);
        var path     = Path.Combine(_root, safeName);
        await File.WriteAllBytesAsync(path, bytes, ct);
        return (safeName, path, bytes.LongLength);
    }

    public string ResolvePath(string fileName)
    {
        var normalized = Path.GetFileName(fileName); // chống path traversal
        return Path.Combine(_root, normalized);
    }

    public bool Exists(string fileName) => File.Exists(ResolvePath(fileName));

    public Task<byte[]> ReadAllBytesAsync(string fileName, CancellationToken ct = default)
        => File.ReadAllBytesAsync(ResolvePath(fileName), ct);

    private string MakeUnique(string fileName)
    {
        if (!File.Exists(Path.Combine(_root, fileName))) return fileName;

        var name = Path.GetFileNameWithoutExtension(fileName);
        var ext  = Path.GetExtension(fileName);
        for (int i = 1; i < 1000; i++)
        {
            var candidate = $"{name}_{i}{ext}";
            if (!File.Exists(Path.Combine(_root, candidate))) return candidate;
        }
        // Fallback — dùng timestamp
        return $"{name}_{DateTime.Now:HHmmssfff}{ext}";
    }
}
