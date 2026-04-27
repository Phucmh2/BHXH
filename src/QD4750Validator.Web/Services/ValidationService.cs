using System.IO.Compression;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Serilog;
using FHC.XMLCheckData.Core.Adapters;
using FHC.XMLCheckData.Core.Constants;
using FHC.XMLCheckData.Core.Entities;
using FHC.XMLCheckData.Core.Interfaces;
using FHC.XMLCheckData.Core.Services;
using FHC.XMLCheckData.Core.ValidationRules.Base;
using FHC.XMLCheckData.Web.Config;
using FHC.XMLCheckData.Web.Data;
using FHC.XMLCheckData.Web.Hubs;

namespace FHC.XMLCheckData.Web.Services;

public class ValidationService
{
    private readonly AppDbContext        _db;
    private readonly IHubContext<ValidationHub> _hub;
    private readonly DataSourceConfig    _config;
    private readonly ValidationOrchestrator _orchestrator;
    private readonly IWebHostEnvironment _env;
    private readonly RuleManagerService  _ruleSvc;
    private readonly ILogger<ValidationService>   _logger;
    private readonly ILogger<StoredProcAdapter>?  _spLogger;

    public ValidationService(
        AppDbContext db,
        IHubContext<ValidationHub> hub,
        DataSourceConfig config,
        IWebHostEnvironment env,
        IEnumerable<IValidationRuleProvider> providers,
        RuleManagerService ruleSvc,
        ILogger<ValidationService> logger,
        ILogger<StoredProcAdapter>? spLogger = null)
    {
        _db           = db;
        _hub          = hub;
        _config       = config;
        _env          = env;
        _ruleSvc      = ruleSvc;
        _logger       = logger;
        _spLogger     = spLogger;
        _orchestrator = new ValidationOrchestrator(providers);

        _orchestrator.OnProgress += async (bang, cur, total, msg) =>
            await _hub.Clients.All.SendAsync("ReceiveProgress", bang, cur, total, msg);
    }

    public async Task<Guid> RunValidationAsync(
        Core.Interfaces.DataSourceRequest request, string nguoiTao, CancellationToken ct = default)
    {
        var phien = new PhienKiemTra
        {
            TenPhien    = $"Kiểm tra {DateTime.Now:dd/MM/yyyy HH:mm}",
            NguonDuLieu = request.SourceType,
            TenFile     = request.FileName,
            TuNgay      = request.TuNgay,
            DenNgay     = request.DenNgay,
            MaBV        = request.MaBV,
            NguoiTao    = nguoiTao,
            TrangThai   = TrangThaiPhien.DangChay
        };
        _db.PhienKiemTras.Add(phien);
        await _db.SaveChangesAsync(ct);

        var sw = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            IDataSourceAdapter adapter = request.SourceType switch
            {
                NguonDuLieu.Excel      => new ExcelDataAdapter(),
                NguonDuLieu.Xml        => new XmlDataAdapter(),
                NguonDuLieu.StoredProc => new StoredProcAdapter(new StoredProcAdapterConfig
                {
                    ConnectionString      = _config.StoredProcedure.ConnectionString,
                    CommandTimeoutSeconds = _config.StoredProcedure.CommandTimeoutSeconds,
                    StoredProcName        = _config.StoredProcedure.StoredProcName,
                    ResultSetMapping      = _config.StoredProcedure.ResultSetMapping
                }, _spLogger),
                _ => throw new ArgumentException("Nguồn dữ liệu không hợp lệ")
            };

            var tables = await adapter.ReadAsync(request, ct);
            await SaveValidationAsync(phien, tables, sw, ct);
            _logger.LogInformation("Phiên {PhienId} hoàn thành. Nguồn: {Nguon}, Người tạo: {NguoiTao}", phien.Id, request.SourceType, nguoiTao);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi kiểm tra dữ liệu phiên {PhienId} từ nguồn {Nguon}", phien.Id, request.SourceType);
            phien.TrangThai    = TrangThaiPhien.Loi;
            phien.ThoiGianChay = (int)sw.ElapsedMilliseconds;
            await _db.SaveChangesAsync(CancellationToken.None);
            await _hub.Clients.All.SendAsync("ValidationError", ex.Message);
            throw;
        }

        return phien.Id;
    }

    /// <summary>
    /// Chạy kiểm tra trực tiếp từ danh sách NormalizedTable đã đọc trước (ví dụ từ XML preview cache).
    /// </summary>
    public async Task<Guid> RunValidationFromTablesAsync(
        List<Core.Interfaces.NormalizedTable> tables,
        string nguonDuLieu, string tenPhien, string tenFile,
        string nguoiTao, CancellationToken ct = default)
    {
        var phien = new PhienKiemTra
        {
            TenPhien    = tenPhien,
            NguonDuLieu = nguonDuLieu,
            TenFile     = tenFile,
            NguoiTao    = nguoiTao,
            TrangThai   = TrangThaiPhien.DangChay
        };
        _db.PhienKiemTras.Add(phien);
        await _db.SaveChangesAsync(ct);

        var sw = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            await SaveValidationAsync(phien, tables, sw, ct);
            _logger.LogInformation("Phiên {PhienId} hoàn thành. Nguồn: {Nguon}, Người tạo: {NguoiTao}", phien.Id, nguonDuLieu, nguoiTao);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi kiểm tra dữ liệu phiên {PhienId} (từ tables). Người tạo: {NguoiTao}", phien.Id, nguoiTao);
            phien.TrangThai    = TrangThaiPhien.Loi;
            phien.ThoiGianChay = (int)sw.ElapsedMilliseconds;
            await _db.SaveChangesAsync(CancellationToken.None);
            await _hub.Clients.All.SendAsync("ValidationError", ex.Message);
            throw;
        }

        return phien.Id;
    }

    /// <summary>Nạp overrides từ DB, nhóm theo TenBang</summary>
    private async Task<Dictionary<string, List<FieldOverride>>> LoadOverridesAsync(CancellationToken ct)
    {
        var rows = await _db.CauHinhFields.ToListAsync(ct);
        return rows
            .GroupBy(r => r.TenBang)
            .ToDictionary(
                g => g.Key,
                g => g.Select(r => new FieldOverride
                {
                    TenField      = r.TenField,
                    IsRequired    = r.IsRequired,
                    DataType      = r.DataType,
                    MaxLength     = r.MaxLength,
                    DateFormat    = r.DateFormat,
                    AllowedValues = r.AllowedValues == null ? null
                        : System.Text.Json.JsonSerializer.Deserialize<string[]>(r.AllowedValues),
                    RegexPattern  = r.RegexPattern,
                    MucDo         = r.MucDo
                }).ToList());
    }

    private async Task SaveValidationAsync(
        PhienKiemTra phien,
        List<Core.Interfaces.NormalizedTable> tables,
        System.Diagnostics.Stopwatch sw,
        CancellationToken ct)
    {
        // Lưu raw data để xem lại sau (không await — chạy song song với validate)
        _ = SaveTablesFileAsync(_env, phien.Id, tables);

        var overrides       = await LoadOverridesAsync(ct);
        var dbCrossField    = _ruleSvc.GetTrongBangActive();
        var dbCrossTable    = _ruleSvc.GetLienBangActive();
        var results         = await _orchestrator.ValidateAsync(tables, overrides, dbCrossField, dbCrossTable, ct);

        foreach (var r in results)
        {
            var kqBang = new KetQuaBang
            {
                PhienId       = phien.Id,
                TenBang       = r.TenBang,
                TongDong      = r.TongDong,
                SoDongLoi     = r.SoDongLoi,
                SoDongCanhBao = r.SoDongCanhBao,
                SoLoiCauTruc  = r.SoLoiCauTruc,
                SoLoiDuLieu   = r.SoLoiDuLieu,
                SoLoiLienBang = r.SoLoiLienBang,
                TrangThai     = r.TrangThai
            };
            _db.KetQuaBangs.Add(kqBang);
            await _db.SaveChangesAsync(ct);

            // Lưu chi tiết lỗi (giới hạn 5000 dòng/bảng để tránh DB quá lớn)
            var errors = r.Errors.Take(5000).Select(e => new ChiTietLoi
            {
                KetQuaBangId  = kqBang.Id,
                LoaiKiemTra   = e.LoaiKiemTra,
                MucDo         = e.MucDo,
                SoDong        = e.SoDong,
                TenField      = e.TenField,
                GiaTriHienTai = e.GiaTriHienTai[..Math.Min(e.GiaTriHienTai.Length, 500)],
                MoTaLoi       = e.MoTaLoi,
                QuyTac        = e.QuyTac
            });
            await _db.ChiTietLois.AddRangeAsync(errors, ct);
        }

        phien.TrangThai    = TrangThaiPhien.HoanThanh;
        phien.ThoiGianChay = (int)sw.ElapsedMilliseconds;
        await _db.SaveChangesAsync(ct);
        await _hub.Clients.All.SendAsync("ValidationComplete", phien.Id);
    }

    // ── helpers gọi vào SessionDataStore ─────────────────────────────────────
    private Task SaveTablesFileAsync(IWebHostEnvironment env, Guid phienId, List<NormalizedTable> tables)
        => SessionDataStore.SaveTablesFileAsync(env, phienId, tables);
}

// ── Lưu / đọc raw NormalizedTable của một phiên ra file .json.gz ───────────
public static class SessionDataStore
{
    private static string FilePath(IWebHostEnvironment env, Guid phienId)
    {
        var dir = Path.Combine(env.ContentRootPath, "upload", "sessions");
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, $"{phienId}.json.gz");
    }

    public static async Task SaveTablesFileAsync(IWebHostEnvironment env, Guid phienId, List<NormalizedTable> tables)
    {
        try
        {
            var json = JsonSerializer.SerializeToUtf8Bytes(tables);
            var path = FilePath(env, phienId);
            await using var fs = File.Create(path);
            await using var gz = new GZipStream(fs, CompressionLevel.Fastest);
            await gz.WriteAsync(json);
        }
        catch (Exception ex) { Log.Warning(ex, "Không thể lưu file dữ liệu gốc cho phiên {PhienId}", phienId); }
    }

    public static async Task<List<NormalizedTable>?> LoadTablesFileAsync(IWebHostEnvironment env, Guid phienId)
    {
        var path = FilePath(env, phienId);
        if (!File.Exists(path)) return null;
        try
        {
            await using var fs = File.OpenRead(path);
            await using var gz = new GZipStream(fs, CompressionMode.Decompress);
            using  var ms = new MemoryStream();
            await gz.CopyToAsync(ms);
            return JsonSerializer.Deserialize<List<NormalizedTable>>(ms.ToArray());
        }
        catch (Exception ex) { Log.Warning(ex, "Không thể đọc file dữ liệu gốc cho phiên {PhienId}", phienId); return null; }
    }

    public static bool Exists(IWebHostEnvironment env, Guid phienId)
        => File.Exists(FilePath(env, phienId));
}
