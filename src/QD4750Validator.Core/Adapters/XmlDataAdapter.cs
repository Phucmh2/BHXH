using System.Xml.Linq;
using FHC.XMLCheckData.Core.Constants;
using FHC.XMLCheckData.Core.Interfaces;

namespace FHC.XMLCheckData.Core.Adapters;

/// <summary>
/// Hỗ trợ 2 định dạng XML:
/// 1. Chuẩn GIAMDINHHS (BangKe02.XML): GIAMDINHHS > DANHSACHHOSO > HOSO > FILEHOSO > LOAIHOSO + NOIDUNGFILE
/// 2. Định dạng đơn giản: root element hoặc các node con map trực tiếp sang BangCode
/// </summary>
public class XmlDataAdapter : IDataSourceAdapter
{
    // LOAIHOSO / tên node → BangCode
    private static readonly Dictionary<string, string> NodeMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["BANG1"]     = BangCode.Bang1,  ["XML1"]  = BangCode.Bang1,  ["TONG_HOP"]             = BangCode.Bang1,
        ["BANG2"]     = BangCode.Bang2,  ["XML2"]  = BangCode.Bang2,  ["CHI_TIET_THUOC"]       = BangCode.Bang2,
        ["BANG3"]     = BangCode.Bang3,  ["XML3"]  = BangCode.Bang3,  ["CHI_TIET_DVKT"]        = BangCode.Bang3,
        ["BANG4"]     = BangCode.Bang4,  ["XML4"]  = BangCode.Bang4,  ["CHI_TIET_CLS"]         = BangCode.Bang4,
        ["BANG5"]     = BangCode.Bang5,  ["XML5"]  = BangCode.Bang5,  ["DIEN_BIEN_LAM_SANG"]   = BangCode.Bang5,
        ["BANG6"]     = BangCode.Bang6,  ["XML6"]  = BangCode.Bang6,  ["HIV_AIDS"]             = BangCode.Bang6,
        ["BANG7"]     = BangCode.Bang7,  ["XML7"]  = BangCode.Bang7,  ["GIAY_RA_VIEN"]         = BangCode.Bang7,
        ["BANG8"]     = BangCode.Bang8,  ["XML8"]  = BangCode.Bang8,  ["TOM_TAT_HSBA"]         = BangCode.Bang8,
        ["BANG9"]     = BangCode.Bang9,  ["XML9"]  = BangCode.Bang9,  ["GIAY_CHUNG_SINH"]      = BangCode.Bang9,
        ["BANG10"]    = BangCode.Bang10, ["XML10"] = BangCode.Bang10, ["NGHI_DUONG_THAI"]      = BangCode.Bang10,
        ["BANG11"]    = BangCode.Bang11, ["XML11"] = BangCode.Bang11, ["NGHI_VIEC_BHXH"]       = BangCode.Bang11,
        ["BANG12"]    = BangCode.Bang12, ["XML12"] = BangCode.Bang12, ["GIAM_DINH_Y_KHOA"]     = BangCode.Bang12,
        ["BANG13"]    = BangCode.Bang13, ["XML13"] = BangCode.Bang13, ["CHUYEN_TUYEN"]          = BangCode.Bang13,
        ["BANG14"]    = BangCode.Bang14, ["XML14"] = BangCode.Bang14, ["GIAY_HEN"]              = BangCode.Bang14,
        ["BANG15"]    = BangCode.Bang15, ["XML15"] = BangCode.Bang15, ["CHI_TIET_LAO"]          = BangCode.Bang15,
    };

    public async Task<List<NormalizedTable>> ReadAsync(DataSourceRequest request, CancellationToken ct = default)
    {
        Stream stream;
        bool disposeStream = false;
        if (request.FileStream != null)
            stream = request.FileStream;
        else if (!string.IsNullOrEmpty(request.FilePath))
        { stream = File.OpenRead(request.FilePath); disposeStream = true; }
        else throw new ArgumentException("Cần FilePath hoặc FileStream");

        try
        {
            return await Task.Run(() =>
            {
                var doc  = XDocument.Load(stream);
                var root = doc.Root ?? throw new InvalidDataException("File XML không hợp lệ");

                // ── Định dạng GIAMDINHHS (BangKe02.XML) ──────────────────────
                if (root.Name.LocalName.Equals("GIAMDINHHS", StringComparison.OrdinalIgnoreCase))
                    return ParseGiamDinhHs(root);

                // ── Định dạng đơn giản (fallback) ────────────────────────────
                return ParseSimple(root);
            }, ct);
        }
        finally
        {
            if (disposeStream) await stream.DisposeAsync();
        }
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Định dạng GIAMDINHHS
    // ═══════════════════════════════════════════════════════════════════════════

    private static List<NormalizedTable> ParseGiamDinhHs(XElement root)
    {
        // Gom hàng theo BangCode từ TẤT CẢ bệnh nhân (HOSO)
        var tableMap = new Dictionary<string, List<Dictionary<string, string>>>();

        foreach (var filehoso in root.Descendants("FILEHOSO"))
        {
            var loai  = filehoso.Element("LOAIHOSO")?.Value.Trim() ?? "";
            var noidung = filehoso.Element("NOIDUNGFILE")?.Value ?? "";

            if (string.IsNullOrWhiteSpace(loai) || string.IsNullOrWhiteSpace(noidung))
                continue;

            if (!NodeMap.TryGetValue(loai, out var bangCode)) continue;

            var rows = ExtractRowsFromNoidungFile(noidung);
            if (rows.Count == 0) continue;

            if (!tableMap.ContainsKey(bangCode))
                tableMap[bangCode] = [];
            tableMap[bangCode].AddRange(rows);
        }

        // Chuyển sang NormalizedTable
        var results = new List<NormalizedTable>();
        foreach (var (bangCode, rows) in tableMap)
        {
            if (rows.Count == 0) continue;
            var headers = rows[0].Keys.ToList();
            results.Add(new NormalizedTable { TenBang = bangCode, Headers = headers, Rows = rows });
        }
        return results;
    }

    /// <summary>
    /// Phân tích nội dung NOIDUNGFILE.
    /// Hỗ trợ 2 dạng:
    ///   • Base64-encoded XML (mới): nội dung không bắt đầu bằng '&lt;'
    ///   • Raw XML string (cũ):      nội dung bắt đầu bằng '&lt;' hoặc '&lt;?xml'
    /// </summary>
    private static List<Dictionary<string, string>> ExtractRowsFromNoidungFile(string raw)
    {
        try
        {
            var trimmed = raw.Trim();
            if (string.IsNullOrWhiteSpace(trimmed)) return [];

            // ── Xác định dạng nội dung ─────────────────────────────────────
            string xmlContent;
            if (trimmed[0] == '<')
            {
                // Raw XML (BangKe02.XML không mã hóa)
                xmlContent = trimmed;
            }
            else
            {
                // Base64-encoded — decode ra bytes rồi chuyển sang UTF-8 string
                var bytes = Convert.FromBase64String(trimmed);
                xmlContent = System.Text.Encoding.UTF8.GetString(bytes);
            }

            // ── Bỏ XML declaration nếu có (<?xml ... ?>) ──────────────────
            var xml = xmlContent.TrimStart();
            if (xml.StartsWith("<?", StringComparison.Ordinal))
            {
                int end = xml.IndexOf("?>", 2, StringComparison.Ordinal);
                if (end >= 0) xml = xml[(end + 2)..].TrimStart();
            }
            if (string.IsNullOrWhiteSpace(xml)) return [];

            var innerDoc = XDocument.Parse(xml, LoadOptions.None);
            if (innerDoc.Root == null) return [];

            var records = FindRecordElements(innerDoc.Root);
            return records.Select(ElementToRow).ToList();
        }
        catch
        {
            return [];
        }
    }

    /// <summary>
    /// Tìm danh sách record elements trong một XElement.
    /// Record = element có child là các leaf element (text-only).
    /// Hỗ trợ: root là record đơn (XML1) hoặc root chứa container chứa nhiều record (XML2+).
    /// </summary>
    private static List<XElement> FindRecordElements(XElement element)
    {
        var children = element.Elements().ToList();
        if (children.Count == 0) return [element]; // edge case

        // Kiểm tra các child có phải là leaf không (không có sub-element)
        bool allLeaf = children.All(c => !c.Elements().Any());

        // Nếu tất cả con là leaf → element chính là record
        if (allLeaf) return [element];

        // Lọc child có sub-elements (non-leaf)
        var nonLeafChildren = children.Where(c => c.Elements().Any()).ToList();

        // Nhiều child cùng tên, mỗi child có sub-elements → chính là các record (bảng nhiều dòng)
        var grouped = nonLeafChildren.GroupBy(c => c.Name.LocalName).ToList();
        if (grouped.Any(g => g.Count() > 1))
        {
            // Lấy những element thuộc nhóm có nhiều hơn 1 phần tử
            var multiNames = grouped.Where(g => g.Count() > 1)
                                    .Select(g => g.Key)
                                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
            return children.Where(c => multiNames.Contains(c.Name.LocalName)).ToList();
        }

        // Chỉ có 1 non-leaf child (container) → drill down
        if (nonLeafChildren.Count == 1)
            return FindRecordElements(nonLeafChildren[0]);

        // Nhiều non-leaf children khác tên → element chính là record phức hợp
        return [element];
    }

    private static Dictionary<string, string> ElementToRow(XElement el)
    {
        var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var child in el.Elements())
            dict[child.Name.LocalName] = child.Value.Trim();
        return dict;
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Định dạng đơn giản (fallback — không phải GIAMDINHHS)
    // ═══════════════════════════════════════════════════════════════════════════

    private static List<NormalizedTable> ParseSimple(XElement root)
    {
        var results = new List<NormalizedTable>();

        foreach (var section in root.Elements())
        {
            var bangCode = MapNode(section.Name.LocalName);
            if (bangCode == null) continue;
            var table = BuildTable(section, bangCode);
            if (table.Rows.Count > 0) results.Add(table);
        }

        // Root chính là bảng
        if (results.Count == 0)
        {
            var bangCode = MapNode(root.Name.LocalName);
            if (bangCode != null)
            {
                var table = BuildTable(root, bangCode);
                if (table.Rows.Count > 0) results.Add(table);
            }
        }

        return results;
    }

    private static NormalizedTable BuildTable(XElement section, string bangCode)
    {
        var records = FindRecordElements(section);
        if (records.Count == 0) return new NormalizedTable { TenBang = bangCode };

        // Nếu record duy nhất chính là section, thử lấy children
        if (records.Count == 1 && records[0] == section)
        {
            var childRecords = section.Elements()
                .Where(c => c.Elements().Any())
                .ToList();
            if (childRecords.Count > 0) records = childRecords;
        }

        var headers = records[0].Elements().Select(e => e.Name.LocalName).ToList();
        var rows    = records.Select(ElementToRow).ToList();
        return new NormalizedTable { TenBang = bangCode, Headers = headers, Rows = rows };
    }

    private static string? MapNode(string name) =>
        NodeMap.TryGetValue(name, out var code) ? code : null;
}
