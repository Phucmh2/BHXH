using FHC.XMLCheckData.Core.Constants;
using FHC.XMLCheckData.Core.Entities;
using FHC.XMLCheckData.Core.Interfaces;
using FHC.XMLCheckData.Core.ValidationRules.Base;

namespace FHC.XMLCheckData.Core.Services;

public class ValidationOrchestrator
{
    private readonly StructureValidator  _structureValidator = new();
    private readonly DataFormatValidator _formatValidator    = new();
    private readonly CrossTableValidator _crossValidator     = new();
    private readonly Dictionary<string, IValidationRuleProvider> _providers;

    public ValidationOrchestrator(IEnumerable<IValidationRuleProvider> providers)
    {
        _providers = providers.ToDictionary(p => p.BangCode, p => p);
    }

    /// <summary>bangCode, current, total, message</summary>
    public event Action<string, int, int, string>? OnProgress;

    public async Task<List<BangValidationResult>> ValidateAsync(
        List<NormalizedTable> tables,
        Dictionary<string, List<FieldOverride>>? overrides = null,
        List<QuyTacTrongBang>? dbCrossFieldRules = null,
        List<QuyTacLienBang>?  dbCrossTableRules = null,
        CancellationToken ct = default)
    {
        var results = new List<BangValidationResult>();
        int total   = tables.Count + 1; // +1 cho bước cross-table
        int current = 0;

        // ── Bước 1: validate từng bảng độc lập ──────────────────────────────
        foreach (var table in tables)
        {
            ct.ThrowIfCancellationRequested();
            current++;
            OnProgress?.Invoke(table.TenBang, current, total,
                $"Đang kiểm tra {BangCode.TenBang.GetValueOrDefault(table.TenBang, table.TenBang)}...");

            List<FieldOverride>? bangOverrides = null;
            overrides?.TryGetValue(table.TenBang, out bangOverrides);
            var result = await Task.Run(() => ValidateTable(table, bangOverrides, dbCrossFieldRules), ct);
            results.Add(result);
        }

        // ── Bước 2: cross-table validation (liên kết MA_LK giữa các bảng) ──
        ct.ThrowIfCancellationRequested();
        current++;
        OnProgress?.Invoke("CROSS_TABLE", current, total, "Đang kiểm tra ràng buộc liên bảng...");

        var crossErrors = await Task.Run(() => _crossValidator.Validate(tables, dbCrossTableRules), ct);

        // Phân phối lỗi cross-table vào BangValidationResult tương ứng
        foreach (var (bangCode, error) in crossErrors)
        {
            var bangResult = results.FirstOrDefault(r => r.TenBang == bangCode);
            if (bangResult == null)
            {
                // Tạo mới nếu chưa có (hiếm nhưng có thể xảy ra)
                bangResult = new BangValidationResult { TenBang = bangCode };
                results.Add(bangResult);
            }
            bangResult.Errors.Add(error);
        }

        // Cập nhật lại TrangThai sau khi có thêm lỗi cross-table
        // Đồng thời prefix tên bảng vào đầu mỗi mô tả lỗi để dễ nhận biết trong báo cáo tổng hợp
        foreach (var r in results)
        {
            r.TrangThai = r.Errors.Any(e => e.MucDo == MucDo.Loi)
                ? TrangThaiKiemTra.Fail
                : r.Errors.Any(e => e.MucDo == MucDo.CanhBao)
                    ? TrangThaiKiemTra.Warning
                    : TrangThaiKiemTra.Pass;

            // Prefix: ví dụ "BANG3 - Vượt quá độ dài..."
            var bangLabel = BangCode.TenBang.GetValueOrDefault(r.TenBang, r.TenBang);
            foreach (var err in r.Errors)
                err.MoTaLoi = $"{bangLabel} - {err.MoTaLoi}";
        }

        return results;
    }

    private BangValidationResult ValidateTable(NormalizedTable table,
        List<FieldOverride>? overrides = null,
        List<QuyTacTrongBang>? dbCrossFieldRules = null)
    {
        var result = new BangValidationResult
        {
            TenBang  = table.TenBang,
            TongDong = table.Rows.Count
        };

        // Bảng không có dữ liệu → bỏ qua toàn bộ kiểm tra, coi là PASS
        // (ví dụ: Bảng 6 HIV/AIDS không phát sinh hồ sơ trong kỳ)
        if (table.Rows.Count == 0)
        {
            result.TrangThai = TrangThaiKiemTra.Pass;
            return result;
        }

        if (!_providers.TryGetValue(table.TenBang, out var provider))
        {
            result.Errors.Add(new FieldError
            {
                LoaiKiemTra = LoaiKiemTra.CauTruc,
                MucDo       = MucDo.CanhBao,
                MoTaLoi     = $"Không tìm thấy rule cho bảng '{table.TenBang}' — bỏ qua kiểm tra chi tiết",
                QuyTac      = "NoProvider"
            });
            result.TrangThai = TrangThaiKiemTra.Warning;
            return result;
        }

        var definitions = ApplyOverrides(provider.GetFieldDefinitions(), overrides);

        // Merge thêm cross-field rules từ DB vào danh sách definitions
        if (dbCrossFieldRules is { Count: > 0 })
            definitions = MergeDbCrossFieldRules(table.TenBang, definitions, dbCrossFieldRules);

        // 1. Kiểm tra cấu trúc
        var structErrors = _structureValidator.Validate(table, definitions);
        result.Errors.AddRange(structErrors);

        // 2. Kiểm tra định dạng (chỉ khi không có lỗi cấu trúc nghiêm trọng)
        bool hasCriticalStructError = structErrors.Any(e =>
            e.MucDo == MucDo.Loi && e.LoaiKiemTra == LoaiKiemTra.CauTruc);

        if (!hasCriticalStructError)
        {
            var formatErrors = _formatValidator.Validate(table, definitions);
            result.Errors.AddRange(formatErrors);
        }

        // TrangThai tạm thời — sẽ được cập nhật lại sau khi có lỗi cross-table
        result.TrangThai = result.Errors.Any(e => e.MucDo == MucDo.Loi)
            ? TrangThaiKiemTra.Fail
            : result.Errors.Any(e => e.MucDo == MucDo.CanhBao)
                ? TrangThaiKiemTra.Warning
                : TrangThaiKiemTra.Pass;

        return result;
    }

    /// <summary>Merge các cross-field rule từ DB vào Rules list của từng FieldDefinition.</summary>
    private static List<FieldDefinition> MergeDbCrossFieldRules(
        string bangCode, List<FieldDefinition> defs, List<QuyTacTrongBang> dbRules)
    {
        var bangRules = dbRules
            .Where(r => string.Equals(r.TenBang, bangCode, StringComparison.OrdinalIgnoreCase) && r.IsActive)
            .GroupBy(r => r.TenField, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

        if (bangRules.Count == 0) return defs;

        return defs.Select(def =>
        {
            if (!bangRules.TryGetValue(def.Name, out var rules)) return def;
            var extra = rules.Select(r => new FieldRule
            {
                FieldName       = def.Name,
                RuleType        = LoaiRule.CrossField,
                CompareField    = r.CompareField,
                CompareOperator = r.CompareOperator,
                Description     = r.MoTa,
                MucDo           = r.MucDo
            }).ToList();

            return new FieldDefinition
            {
                Name          = def.Name,
                DataType      = def.DataType,
                MaxLength     = def.MaxLength,
                IsRequired    = def.IsRequired,
                Format        = def.Format,
                Description   = def.Description,
                AllowedValues = def.AllowedValues,
                Rules         = [..def.Rules, ..extra],
                MucDoMacDinh  = def.MucDoMacDinh
            };
        }).ToList();
    }

    /// <summary>Tạo danh sách FieldDefinition mới với override từ DB chồng lên mặc định từ Rules.cs</summary>
    private static List<FieldDefinition> ApplyOverrides(
        List<FieldDefinition> definitions, List<FieldOverride>? overrides)
    {
        if (overrides == null || overrides.Count == 0) return definitions;

        var map = overrides.ToDictionary(
            o => o.TenField, o => o, StringComparer.OrdinalIgnoreCase);

        return definitions.Select(def =>
        {
            if (!map.TryGetValue(def.Name, out var ov)) return def;
            return new FieldDefinition
            {
                Name          = def.Name,
                DataType      = ov.DataType      ?? def.DataType,
                MaxLength     = ov.MaxLength      ?? def.MaxLength,
                IsRequired    = ov.IsRequired     ?? def.IsRequired,
                Format        = ov.DateFormat     ?? def.Format,
                Description   = def.Description,
                AllowedValues = ov.AllowedValues  ?? def.AllowedValues,
                Rules         = def.Rules,
                MucDoMacDinh  = ov.MucDo          ?? def.MucDoMacDinh,
            };
        }).ToList();
    }
}
