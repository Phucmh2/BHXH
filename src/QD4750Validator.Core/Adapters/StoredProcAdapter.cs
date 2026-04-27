using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using FHC.XMLCheckData.Core.Interfaces;

namespace FHC.XMLCheckData.Core.Adapters;

public class StoredProcAdapterConfig
{
    public string ConnectionString      { get; set; } = "";
    public int    CommandTimeoutSeconds { get; set; } = 120;

    /// <summary>Tên SP duy nhất trả về nhiều result sets.</summary>
    public string       StoredProcName   { get; set; } = "";

    /// <summary>
    /// Ánh xạ result set theo thứ tự → bang code.
    /// ResultSetMapping[0] là bang code của result set thứ nhất, v.v.
    /// </summary>
    public List<string> ResultSetMapping { get; set; } = [];
}

/// <summary>
/// Adapter gọi một Stored Procedure duy nhất với tham số TuNgay / DenNgay / MaBV.
/// SP trả về nhiều result sets; mỗi result set được ánh xạ sang một NormalizedTable
/// theo thứ tự trong ResultSetMapping.
/// </summary>
public class StoredProcAdapter : IDataSourceAdapter
{
    private readonly StoredProcAdapterConfig _config;
    private readonly ILogger<StoredProcAdapter>? _logger;

    public StoredProcAdapter(StoredProcAdapterConfig config, ILogger<StoredProcAdapter>? logger = null)
    {
        _config = config;
        _logger = logger;
    }

    public async Task<List<NormalizedTable>> ReadAsync(
        DataSourceRequest request, CancellationToken ct = default)
    {
        // ── Validate cấu hình trước khi kết nối ──────────────────────────────
        if (string.IsNullOrWhiteSpace(_config.StoredProcName))
            throw new InvalidOperationException(
                "Chưa cấu hình tên Stored Procedure (StoredProcName). " +
                "Vui lòng vào Cấu Hình → Stored Procedure để thiết lập.");

        if (string.IsNullOrWhiteSpace(_config.ConnectionString))
            throw new InvalidOperationException(
                "Chưa cấu hình Connection String. " +
                "Vui lòng vào Cấu Hình → Stored Procedure để thiết lập.");

        if (_config.ResultSetMapping.Count == 0)
            throw new InvalidOperationException(
                "Chưa cấu hình ánh xạ result set (ResultSetMapping). " +
                "Vui lòng vào Cấu Hình → Stored Procedure để thiết lập thứ tự các bảng.");

        // ── Kết nối và thực thi SP ────────────────────────────────────────────
        var results = new List<NormalizedTable>();

        await using var conn = new SqlConnection(_config.ConnectionString);
        await conn.OpenAsync(ct);

        await using var cmd = new SqlCommand(_config.StoredProcName, conn)
        {
            CommandType    = CommandType.StoredProcedure,
            CommandTimeout = _config.CommandTimeoutSeconds
        };

        // Truyền tham số nếu có giá trị
        // Ngày được truyền dưới dạng string từ HTML date input (yyyy-MM-dd)
        // hoặc có thể là dd/MM/yyyy — parse an toàn trước khi truyền vào SP
        if (!string.IsNullOrEmpty(request.TuNgay))
        {
            var tuNgay = ParseDate(request.TuNgay);
            var p = cmd.Parameters.Add("@TuNgay", SqlDbType.Date);
            p.Value = tuNgay.HasValue ? (object)tuNgay.Value : DBNull.Value;
        }
        if (!string.IsNullOrEmpty(request.DenNgay))
        {
            var denNgay = ParseDate(request.DenNgay);
            var p = cmd.Parameters.Add("@DenNgay", SqlDbType.Date);
            p.Value = denNgay.HasValue ? (object)denNgay.Value : DBNull.Value;
        }
        if (!string.IsNullOrEmpty(request.MaBV))    cmd.Parameters.AddWithValue("@MaBV", request.MaBV);

        await using var reader = await cmd.ExecuteReaderAsync(ct);

        int rsIndex = 0;
        do
        {
            ct.ThrowIfCancellationRequested();

            // Xác định bang code theo thứ tự result set
            var bangCode = rsIndex < _config.ResultSetMapping.Count
                ? _config.ResultSetMapping[rsIndex]
                : $"RESULT_SET_{rsIndex + 1}";

            // Đọc headers từ schema của result set hiện tại
            var headers = Enumerable.Range(0, reader.FieldCount)
                .Select(i => reader.GetName(i))
                .ToList();

            // Đọc dữ liệu
            var rows = new List<Dictionary<string, string>>();
            while (await reader.ReadAsync(ct))
            {
                var row = new Dictionary<string, string>(headers.Count);
                for (int i = 0; i < headers.Count; i++)
                    row[headers[i]] = reader.IsDBNull(i) ? "" : (reader.GetValue(i)?.ToString() ?? "");
                rows.Add(row);
            }

            // Thêm bảng nếu result set có cột (kể cả 0 dòng — cấu trúc bảng vẫn cần kiểm tra)
            // Bỏ qua result set không có cột (ví dụ: SP trả về PRINT hoặc status code)
            if (headers.Count > 0)
            {
                results.Add(new NormalizedTable
                {
                    TenBang = bangCode,
                    Headers = headers,
                    Rows    = rows
                });
            }
            else
            {
                _logger?.LogDebug(
                    "SP '{SpName}': result set #{Index} ({BangCode}) không có cột — bỏ qua.",
                    _config.StoredProcName, rsIndex + 1, bangCode);
            }

            rsIndex++;
        }
        while (await reader.NextResultAsync(ct));

        // ── Cảnh báo nếu số result set không khớp với mapping ────────────────
        var rsReceived = rsIndex; // tổng số result sets nhận được (kể cả 0-cột)
        var rsExpected = _config.ResultSetMapping.Count;

        if (rsReceived < rsExpected)
        {
            var missingCodes = _config.ResultSetMapping.Skip(rsReceived).ToList();
            _logger?.LogWarning(
                "SP '{SpName}' trả về {Received} result set(s), ít hơn mapping cấu hình ({Expected}). " +
                "Các bảng thiếu: {Missing}",
                _config.StoredProcName, rsReceived, rsExpected,
                string.Join(", ", missingCodes));
        }
        else if (rsReceived > rsExpected)
        {
            _logger?.LogInformation(
                "SP '{SpName}' trả về {Received} result set(s), nhiều hơn mapping ({Expected}). " +
                "Các result set dư được đặt tên RESULT_SET_N.",
                _config.StoredProcName, rsReceived, rsExpected);
        }

        _logger?.LogInformation(
            "SP '{SpName}' hoàn thành: {Tables} bảng, tổng {Rows} dòng.",
            _config.StoredProcName,
            results.Count,
            results.Sum(t => t.Rows.Count));

        return results;
    }

    /// <summary>
    /// Parse chuỗi ngày từ nhiều định dạng phổ biến thành DateTime.
    /// Hỗ trợ: yyyy-MM-dd (HTML date input), dd/MM/yyyy, yyyy/MM/dd.
    /// </summary>
    private static DateTime? ParseDate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;

        var formats = new[]
        {
            "yyyy-MM-dd",   // HTML <input type="date"> — định dạng chuẩn
            "dd/MM/yyyy",   // dd/MM/yyyy — người dùng nhập thủ công
            "d/M/yyyy",
            "yyyy/MM/dd",
            "dd-MM-yyyy",
            "MM/dd/yyyy",
        };

        if (DateTime.TryParseExact(value.Trim(), formats,
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var dt))
            return dt;

        // Fallback: thử parse tự do
        if (DateTime.TryParse(value.Trim(), out dt))
            return dt;

        return null;
    }
}
