using ClosedXML.Excel;
using FHC.XMLCheckData.Core.Constants;
using FHC.XMLCheckData.Core.Interfaces;

namespace FHC.XMLCheckData.Core.Adapters;

public class ExcelDataAdapter : IDataSourceAdapter
{
    private static readonly Dictionary<string, string> SheetNameMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Bang 1_Tong hop"]             = BangCode.Bang1,
        ["Bang1"]                       = BangCode.Bang1,
        ["Tong hop"]                    = BangCode.Bang1,
        ["Bang 2_Thuoc"]                = BangCode.Bang2,
        ["Bang2"]                       = BangCode.Bang2,
        ["Thuoc"]                       = BangCode.Bang2,
        ["Bang 3_DVKT, VTYT"]           = BangCode.Bang3,
        ["Bang3"]                       = BangCode.Bang3,
        ["Bang 4_Dich vu CLS"]          = BangCode.Bang4,
        ["Bang4"]                       = BangCode.Bang4,
        ["Bang 5_Dien bien lam sang"]   = BangCode.Bang5,
        ["Bang5"]                       = BangCode.Bang5,
        ["Bang 6_HIV.AIDS"]             = BangCode.Bang6,
        ["Bang6"]                       = BangCode.Bang6,
        ["Bang 7_Giay ra vien"]         = BangCode.Bang7,
        [" Bang 7_Giay ra vien"]        = BangCode.Bang7,
        ["Bang7"]                       = BangCode.Bang7,
        ["Bang 8_Tom tat HSBA"]         = BangCode.Bang8,
        ["Bang 8 _Tom tat HSBA"]        = BangCode.Bang8,
        ["Bang8"]                       = BangCode.Bang8,
        ["Bang 9_Giay chung sinh"]      = BangCode.Bang9,
        ["Bang9"]                       = BangCode.Bang9,
        ["Bang 10_Giay nghi duong thai"]= BangCode.Bang10,
        ["Bang10"]                      = BangCode.Bang10,
        ["Bang 11_Giay nghi huong BHXH"]= BangCode.Bang11,
        ["Bang11"]                      = BangCode.Bang11,
        ["bang 12_ du lieu giam dinh y kh"] = BangCode.Bang12,
        ["Bang12"]                      = BangCode.Bang12,
        ["Bang 13_Giay chuyen tuyen BHYT"] = BangCode.Bang13,
        ["Bang13"]                      = BangCode.Bang13,
        ["XML13"]                       = BangCode.Bang13,
        ["XML13 (Chi tieu du lieu giay ch"] = BangCode.Bang13,
        ["Bang 14_Giay hen kham lai"]   = BangCode.Bang14,
        ["Bang14"]                      = BangCode.Bang14,
        ["XML14"]                       = BangCode.Bang14,
        ["XML14_Chi tieu Giay Hen"]     = BangCode.Bang14,
        ["Bang 15_Lao"]                 = BangCode.Bang15,
        ["Bang15"]                      = BangCode.Bang15,
    };

    public async Task<List<NormalizedTable>> ReadAsync(DataSourceRequest request, CancellationToken ct = default)
    {
        var results = new List<NormalizedTable>();
        Stream stream;
        bool disposeStream = false;

        if (request.FileStream != null)
        {
            stream = request.FileStream;
        }
        else if (!string.IsNullOrEmpty(request.FilePath))
        {
            stream = File.OpenRead(request.FilePath);
            disposeStream = true;
        }
        else throw new ArgumentException("Cần FilePath hoặc FileStream");

        try
        {
            await Task.Run(() =>
            {
                using var wb = new XLWorkbook(stream);
                foreach (var ws in wb.Worksheets)
                {
                    var bangCode = MapSheetName(ws.Name);
                    if (bangCode == null) continue;

                    var table = ReadWorksheet(ws, bangCode);
                    if (table != null) results.Add(table);
                }
            }, ct);
        }
        finally
        {
            if (disposeStream) await stream.DisposeAsync();
        }

        return results;
    }

    private static NormalizedTable? ReadWorksheet(IXLWorksheet ws, string bangCode)
    {
        // Tìm dòng header (dòng đầu tiên có ít nhất 2 ô không trống)
        int headerRow = FindHeaderRow(ws);
        if (headerRow < 0) return null;

        var headers = new List<string>();
        var lastCol  = ws.LastColumnUsed()?.ColumnNumber() ?? 0;

        for (int col = 1; col <= lastCol; col++)
        {
            var cell = ws.Cell(headerRow, col);
            var val  = cell.GetString().Trim();
            headers.Add(string.IsNullOrWhiteSpace(val) ? $"COL_{col}" : val);
        }

        var rows = new List<Dictionary<string, string>>();
        int lastRow = ws.LastRowUsed()?.RowNumber() ?? 0;

        for (int r = headerRow + 1; r <= lastRow; r++)
        {
            var row = ws.Row(r);
            if (row.IsEmpty()) continue;

            var dict = new Dictionary<string, string>();
            for (int c = 1; c <= headers.Count; c++)
            {
                var val = ws.Cell(r, c).GetString().Trim();
                dict[headers[c - 1]] = val;
            }
            rows.Add(dict);
        }

        return new NormalizedTable { TenBang = bangCode, Headers = headers, Rows = rows };
    }

    private static int FindHeaderRow(IXLWorksheet ws)
    {
        int lastRow = Math.Min(ws.LastRowUsed()?.RowNumber() ?? 0, 10);
        for (int r = 1; r <= lastRow; r++)
        {
            int nonEmpty = 0;
            int lastCol  = ws.LastColumnUsed()?.ColumnNumber() ?? 0;
            for (int c = 1; c <= lastCol; c++)
                if (!string.IsNullOrWhiteSpace(ws.Cell(r, c).GetString())) nonEmpty++;
            if (nonEmpty >= 2) return r;
        }
        return -1;
    }

    private static string? MapSheetName(string name)
    {
        var trimmed = name.Trim();
        if (SheetNameMap.TryGetValue(trimmed, out var code)) return code;
        // Fuzzy: tìm key chứa tên sheet
        foreach (var kv in SheetNameMap)
            if (trimmed.Contains(kv.Key, StringComparison.OrdinalIgnoreCase) ||
                kv.Key.Contains(trimmed, StringComparison.OrdinalIgnoreCase))
                return kv.Value;
        return null;
    }
}
