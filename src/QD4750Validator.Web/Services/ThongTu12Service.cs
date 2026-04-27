using System.Text;
using System.Xml.Linq;
using ClosedXML.Excel;

namespace FHC.XMLCheckData.Web.Services;

/// <summary>
/// Service kết xuất file XML theo chuẩn Thông Tư 12 từ file Excel đầu vào.
/// Hỗ trợ 7 loại mẫu: MAU_01 → MAU_06 + MAU_01BH.
/// </summary>
public class ThongTu12Service
{
    // ── Danh sách MAU ────────────────────────────────────────────────────────
    public static readonly Dictionary<string, string> MauLabels = new()
    {
        ["mau01"]   = "01 — Bộ phận chuyên môn",
        ["mau02"]   = "02 — Nhân lực KCB",
        ["mau03"]   = "03 — Thuốc / Chế phẩm máu",
        ["mau04"]   = "04 — Trang thiết bị y tế",
        ["mau05"]   = "05 — Dịch vụ KCB",
        ["mau06"]   = "06 — Thiết bị y tế thực hiện DV",
        ["mau01bh"] = "07 — Mẫu 01BH — Chi phí KCB chi tiết",
    };

    // ── Preview ──────────────────────────────────────────────────────────────

    public record ExcelPreviewResult(
        string SheetName,
        List<string> Headers,
        List<List<string>> Rows,
        int TotalRows
    );

    /// <summary>
    /// Đọc sheet đầu tiên của Excel, trả về headers + tối đa <paramref name="maxRows"/> dòng dữ liệu.
    /// </summary>
    public Task<ExcelPreviewResult> PreviewExcelAsync(Stream excelStream, int maxRows = 1000)
    {
        var (ws, headers) = OpenSheet(excelStream);
        var allRows = Rows(ws).ToList();
        var preview = allRows
            .Take(maxRows)
            .Select(t => headers
                .Select((_, i) => t.Row.Cell(i + 1).GetString().Trim())
                .ToList())
            .ToList();

        return Task.FromResult(new ExcelPreviewResult(
            ws.Name, headers, preview, allRows.Count));
    }

    // ── Entry point ──────────────────────────────────────────────────────────

    /// <summary>Chuyển đổi Excel → XML theo mẫu được chọn.</summary>
    public async Task<(byte[] Bytes, string FileName)> ConvertAsync(
        string mauType, Stream excelStream, bool kySo)
    {
        XDocument doc = mauType.ToLower() switch
        {
            "mau01"   => await BuildMau01Async(excelStream),
            "mau02"   => await BuildMau02Async(excelStream),
            "mau03"   => await BuildMau03Async(excelStream),
            "mau04"   => await BuildMau04Async(excelStream),
            "mau05"   => await BuildMau05Async(excelStream),
            "mau06"   => await BuildMau06Async(excelStream),
            "mau01bh" => await BuildMau01BhAsync(excelStream),
            _         => throw new ArgumentException($"Loại mẫu không hợp lệ: {mauType}")
        };

        // ── XML xuất ra trên CÙNG MỘT DÒNG (không xuống hàng/indent) ──
        // Cổng giám định BHXH yêu cầu XML không có whitespace giữa các thẻ.
        var settings = new System.Xml.XmlWriterSettings
        {
            Indent             = false,
            NewLineHandling    = System.Xml.NewLineHandling.None,
            NewLineChars       = "",
            OmitXmlDeclaration = false,
            Encoding           = new UTF8Encoding(false),  // UTF-8 không BOM
            Async              = true,
        };
        using var ms = new MemoryStream();
        using (var writer = System.Xml.XmlWriter.Create(ms, settings))
            await doc.SaveAsync(writer, CancellationToken.None);

        string suffix = kySo ? "_KySo" : "";
        string fileName = $"{mauType.ToUpper()}{suffix}_{DateTime.Now:yyyyMMddHHmm}.xml";
        return (ms.ToArray(), fileName);
    }

    // ═════════════════════════════════════════════════════════════════════════
    // MAU_01 — Bộ phận chuyên môn
    // Root: HSDANHMUC/DANHSACH_DMBOPHANCHUYENMON/DMBOPHANCHUYENMON
    // ═════════════════════════════════════════════════════════════════════════
    private Task<XDocument> BuildMau01Async(Stream s)
    {
        var (ws, hdrs) = OpenSheet(s);
        var list = new XElement("DANHSACH_DMBOPHANCHUYENMON");
        foreach (var (row, _) in Rows(ws))
        {
            string Get(string c) => Cell(row, hdrs, c);
            list.Add(new XElement("DMBOPHANCHUYENMON",
                Xe("STT",          Get("STT")),
                Xe("MA_KHOA",      Get("MA_KHOA")),
                Xe("TEN_KHOA",     Get("TEN_KHOA")),
                Xe("BAN_KHAM",     Get("BAN_KHAM")),
                Xe("GIUONG_PD",    Get("GIUONG_PD")),
                Xe("GIUONG_TK",    Get("GIUONG_TK")),
                Xe("GIUONG_HSTC",  Get("GIUONG_HSTC")),
                Xe("GIUONG_HSCC",  Get("GIUONG_HSCC")),
                Xe("TU_NGAY",      Get("TU_NGAY")),
                Xe("DEN_NGAY",     Get("DEN_NGAY")),
                Xe("MA_CSKCB",     Get("MA_CSKCB"))
            ));
        }
        return Task.FromResult(HsDoc(list));
    }

    // ═════════════════════════════════════════════════════════════════════════
    // MAU_02 — Nhân lực KCB
    // Root: HSDANHMUC/DANHSACH_DMNHANLUCKBCB/DMNHANLUCKBCB
    // ═════════════════════════════════════════════════════════════════════════
    private Task<XDocument> BuildMau02Async(Stream s)
    {
        var (ws, hdrs) = OpenSheet(s);
        var list = new XElement("DANHSACH_DMNHANLUCKBCB");
        foreach (var (row, _) in Rows(ws))
        {
            string Get(string c) => Cell(row, hdrs, c);
            list.Add(new XElement("DMNHANLUCKBCB",
                Xe("STT",            Get("STT")),
                Xe("MA_KHOA",        Get("MA_KHOA")),
                Xe("TEN_KHOA",       Get("TEN_KHOA")),
                Xe("HO_TEN",         Get("HO_TEN")),
                Xe("GIOI_TINH",      Get("GIOI_TINH")),
                Xe("SO_DINH_DANH",   Get("SO_DINH_DANH")),
                Xe("CHUCDANH_NN",    Get("CHUCDANH_NN")),
                Xe("VI_TRI",         Get("VI_TRI")),
                Xe("MACCHN",         Get("MACCHN")),
                Xe("NGAYCAP_CCHN",   Get("NGAYCAP_CCHN")),
                Xe("NOICAP_CCHN",    Get("NOICAP_CCHN")),
                Xe("PHAMVI_CM",      Get("PHAMVI_CM")),
                Xe("PHAMVI_CMBS",    Get("PHAMVI_CMBS")),
                Xe("DVKT_KHAC",      Get("DVKT_KHAC")),
                Xe("VB_PHANCONG",    Get("VB_PHANCONG")),
                Xe("THOIGIAN_DK",    Get("THOIGIAN_DK")),
                Xe("THOIGIAN_NGAY",  Get("THOIGIAN_NGAY")),
                Xe("THOIGIAN_TUAN",  Get("THOIGIAN_TUAN")),
                Xe("CSKCB_KHAC",     Get("CSKCB_KHAC")),
                Xe("CSKCB_CGKT",     Get("CSKCB_CGKT")),
                Xe("QD_CGKT",        Get("QD_CGKT")),
                Xe("TU_NGAY",        Get("TU_NGAY")),
                Xe("DEN_NGAY",       Get("DEN_NGAY")),
                Xe("MA_CSKCB",       Get("MA_CSKCB"))
            ));
        }
        return Task.FromResult(HsDoc(list));
    }

    // ═════════════════════════════════════════════════════════════════════════
    // MAU_03 — Thuốc / Chế phẩm máu
    // Root: HSDANHMUC/DANHSACH_DMTHUOCMAUCHEPHAMMAU/DMTHUOCMAUCHEPHAMMAU
    // ═════════════════════════════════════════════════════════════════════════
    private Task<XDocument> BuildMau03Async(Stream s)
    {
        var (ws, hdrs) = OpenSheet(s);
        var list = new XElement("DANHSACH_DMTHUOCMAUCHEPHAMMAU");
        foreach (var (row, _) in Rows(ws))
        {
            string Get(string c) => Cell(row, hdrs, c);
            list.Add(new XElement("DMTHUOCMAUCHEPHAMMAU",
                Xe("STT",             Get("STT")),
                Xe("MA_THUOC",        Get("MA_THUOC")),
                Xe("TEN_HOAT_CHAT",   Get("TEN_HOAT_CHAT")),
                Xe("TEN_THUOC",       Get("TEN_THUOC")),
                Xe("DON_VI_TINH",     Get("DON_VI_TINH")),
                Xe("HAM_LUONG",       Get("HAM_LUONG")),
                Xe("DUONG_DUNG",      Get("DUONG_DUNG")),
                Xe("MA_DUONG_DUNG",   Get("MA_DUONG_DUNG")),
                Xe("DANG_BAO_CHE",    Get("DANG_BAO_CHE")),
                Xe("SO_DANG_KY",      Get("SO_DANG_KY")),
                Xe("SO_LUONG",        Get("SO_LUONG")),
                Xe("DON_GIA",         Get("DON_GIA")),
                Xe("DON_GIA_BH",      Get("DON_GIA_BH")),
                Xe("QUY_CACH",        Get("QUY_CACH")),
                Xe("NHA_SX",          Get("NHA_SX")),
                Xe("NUOC_SX",         Get("NUOC_SX")),
                Xe("NHA_THAU",        Get("NHA_THAU")),
                Xe("TT_THAU",         Get("TT_THAU")),
                Xe("TU_NGAY_HD",      Get("TU_NGAY_HD")),
                Xe("DEN_NGAY_HD",     Get("DEN_NGAY_HD")),
                Xe("MA_CSKCB",        Get("MA_CSKCB")),
                Xe("LOAI_THUOC",      Get("LOAI_THUOC")),
                Xe("LOAI_THAU",       Get("LOAI_THAU")),
                Xe("HT_THAU",         Get("HT_THAU")),
                Xe("MA_DVKT",         Get("MA_DVKT")),
                Xe("TCCL",            Get("TCCL")),
                Xe("BO_PHAN_VT",      Get("BO_PHAN_VT")),
                Xe("TEN_KHOA_HOC",    Get("TEN_KHOA_HOC")),
                Xe("NGUON_GOC",       Get("NGUON_GOC")),
                Xe("PP_CHEBIEN",      Get("PP_CHEBIEN")),
                Xe("MA_DL_NHAP",      Get("MA_DL_NHAP")),
                Xe("MA_DL_CB",        Get("MA_DL_CB")),
                Xe("TLHH_CB",         Get("TLHH_CB")),
                Xe("TLHH_BQ",         Get("TLHH_BQ")),
                Xe("MA_CSKCB_THUOC",  Get("MA_CSKCB_THUOC")),
                Xe("TU_NGAY",         Get("TU_NGAY")),
                Xe("DEN_NGAY",        Get("DEN_NGAY"))
            ));
        }
        return Task.FromResult(HsDoc(list));
    }

    // ═════════════════════════════════════════════════════════════════════════
    // MAU_04 — Trang thiết bị y tế
    // Root: HSDANHMUC/DSACH_TBYT/DM_TBYT
    // ═════════════════════════════════════════════════════════════════════════
    private Task<XDocument> BuildMau04Async(Stream s)
    {
        var (ws, hdrs) = OpenSheet(s);
        var list = new XElement("DSACH_TBYT");
        foreach (var (row, _) in Rows(ws))
        {
            string Get(string c) => Cell(row, hdrs, c);
            list.Add(new XElement("DM_TBYT",
                Xe("STT",            Get("STT")),
                Xe("MA_VAT_TU",      Get("MA_VAT_TU")),
                Xe("NHOM_VAT_TU",    Get("NHOM_VAT_TU")),
                Xe("TEN_VAT_TU",     Get("TEN_VAT_TU")),
                Xe("MA_HIEU",        Get("MA_HIEU")),
                Xe("SO_LUU_HANH",    Get("SO_LUU_HANH")),
                Xe("TINHNANG_KT",    Get("TINHNANG_KT")),
                Xe("QUY_CACH",       Get("QUY_CACH")),
                Xe("HANG_SX",        Get("HANG_SX")),
                Xe("NUOC_SX",        Get("NUOC_SX")),
                Xe("DON_VI_TINH",    Get("DON_VI_TINH")),
                Xe("DON_GIA",        Get("DON_GIA")),
                Xe("DON_GIA_BH",     Get("DON_GIA_BH")),
                Xe("TYLE_TT_BH",     Get("TYLE_TT_BH")),
                Xe("SO_LUONG",       Get("SO_LUONG")),
                Xe("DINH_MUC",       Get("DINH_MUC")),
                Xe("NHA_THAU",       Get("NHA_THAU")),
                Xe("TT_THAU",        Get("TT_THAU")),
                Xe("TU_NGAY_HD",     Get("TU_NGAY_HD")),
                Xe("DEN_NGAY_HD",    Get("DEN_NGAY_HD")),
                Xe("MA_CSKCB",       Get("MA_CSKCB")),
                Xe("LOAI_THAU",      Get("LOAI_THAU")),
                Xe("HT_THAU",        Get("HT_THAU")),
                Xe("MA_CSKCB_TBYT",  Get("MA_CSKCB_TBYT")),
                Xe("TU_NGAY",        Get("TU_NGAY")),
                Xe("DEN_NGAY",       Get("DEN_NGAY"))
            ));
        }
        return Task.FromResult(HsDoc(list));
    }

    // ═════════════════════════════════════════════════════════════════════════
    // MAU_05 — Dịch vụ KCB (có DS_THUOCPX lồng nhau)
    // Root: HSDANHMUC/DANHSACH_DMDICHVUKBCB/DMDICHVUKBCB
    //
    // Quy ước Excel:
    //   Cột chính  : STT, MA_DICH_VU, TEN_DICH_VU, ...
    //   Cột thuốc PX: PX_STT, PX_MA_THUOC, PX_TEN_THUOC, PX_SO_DANG_KY,
    //                 PX_DON_VI_TINH, PX_TT_THAU, PX_DON_GIA_THUOC,
    //                 PX_DM_NSX_CDD, PX_DM_THUCTE_CDD, PX_LIEU_BQ_PX,
    //                 PX_TL_THUCTE_BQ_PX, PX_THANH_TIEN_THUOC
    //   Nếu cùng một dịch vụ có nhiều dòng thuốc PX → gộp theo MA_DICH_VU
    // ═════════════════════════════════════════════════════════════════════════
    private Task<XDocument> BuildMau05Async(Stream s)
    {
        var (ws, hdrs) = OpenSheet(s);
        var list = new XElement("DANHSACH_DMDICHVUKBCB");

        // Gom nhóm theo MA_DICH_VU
        var groups = new List<(IXLRow Row, List<IXLRow> PxRows)>();
        IXLRow? currentMain = null;
        List<IXLRow> currentPx = new();

        foreach (var (row, _) in Rows(ws))
        {
            string maDv = Cell(row, hdrs, "MA_DICH_VU");
            bool hasPx  = !string.IsNullOrWhiteSpace(Cell(row, hdrs, "PX_MA_THUOC"));

            if (!string.IsNullOrWhiteSpace(maDv))
            {
                // Lưu nhóm trước
                if (currentMain != null) groups.Add((currentMain, currentPx));
                currentMain = row;
                currentPx = new List<IXLRow>();
                if (hasPx) currentPx.Add(row);
            }
            else if (hasPx && currentMain != null)
            {
                currentPx.Add(row);
            }
        }
        if (currentMain != null) groups.Add((currentMain, currentPx));

        foreach (var (mainRow, pxRows) in groups)
        {
            string Get(string c) => Cell(mainRow, hdrs, c);
            var dvEl = new XElement("DMDICHVUKBCB",
                Xe("STT",             Get("STT")),
                Xe("MA_DICH_VU",      Get("MA_DICH_VU")),
                Xe("TEN_DICH_VU",     Get("TEN_DICH_VU")),
                Xe("TEN_DVKT_GIA",    Get("TEN_DVKT_GIA")),
                Xe("DON_GIA",         Get("DON_GIA")),
                Xe("QUY_TRINH",       Get("QUY_TRINH")),
                Xe("SO_LUONG_CGKT",   Get("SO_LUONG_CGKT")),
                Xe("CSKCB_CGKT",      Get("CSKCB_CGKT")),
                Xe("CSKCB_CLS",       Get("CSKCB_CLS")),
                Xe("QD_DVKT",         Get("QD_DVKT")),
                Xe("QD_PD_GIA",       Get("QD_PD_GIA")),
                Xe("GHI_CHU",         Get("GHI_CHU")),
                Xe("TU_NGAY",         Get("TU_NGAY")),
                Xe("DEN_NGAY",        Get("DEN_NGAY")),
                Xe("MA_CSKCB",        Get("MA_CSKCB")),
                Xe("GIA_THANH_TOAN",  Get("GIA_THANH_TOAN"))
            );

            // DS_THUOCPX — schema cổng giám định yêu cầu PHẢI có ≥ 1 <TT_THUOCPX>.
            // Nếu DV không có thuốc kèm → vẫn phải tạo 1 <TT_THUOCPX> rỗng (12 ô tự đóng).
            var dsPx = new XElement("DS_THUOCPX");
            if (pxRows.Count == 0)
            {
                // Stub TT_THUOCPX rỗng — khớp cấu trúc MAU_05.signed.xml
                dsPx.Add(new XElement("TT_THUOCPX",
                    new XElement("STT"),
                    new XElement("MA_THUOC"),
                    new XElement("TEN_THUOC"),
                    new XElement("SO_DANG_KY"),
                    new XElement("DON_VI_TINH"),
                    new XElement("TT_THAU"),
                    new XElement("DON_GIA_THUOC"),
                    new XElement("DM_NSX_CDD"),
                    new XElement("DM_THUCTE_CDD"),
                    new XElement("LIEU_BQ_PX"),
                    new XElement("TL_THUCTE_BQ_PX"),
                    new XElement("THANH_TIEN_THUOC")
                ));
            }
            else
            {
                foreach (var pxRow in pxRows)
                {
                    string Px(string c) => Cell(pxRow, hdrs, c);
                    dsPx.Add(new XElement("TT_THUOCPX",
                        Xe("STT",               Px("PX_STT")),
                        Xe("MA_THUOC",          Px("PX_MA_THUOC")),
                        Xe("TEN_THUOC",         Px("PX_TEN_THUOC")),
                        Xe("SO_DANG_KY",        Px("PX_SO_DANG_KY")),
                        Xe("DON_VI_TINH",       Px("PX_DON_VI_TINH")),
                        Xe("TT_THAU",           Px("PX_TT_THAU")),
                        Xe("DON_GIA_THUOC",     Px("PX_DON_GIA_THUOC")),
                        Xe("DM_NSX_CDD",        Px("PX_DM_NSX_CDD")),
                        Xe("DM_THUCTE_CDD",     Px("PX_DM_THUCTE_CDD")),
                        Xe("LIEU_BQ_PX",        Px("PX_LIEU_BQ_PX")),
                        Xe("TL_THUCTE_BQ_PX",   Px("PX_TL_THUCTE_BQ_PX")),
                        Xe("THANH_TIEN_THUOC",  Px("PX_THANH_TIEN_THUOC"))
                    ));
                }
            }
            dvEl.Add(dsPx);
            list.Add(dvEl);
        }
        return Task.FromResult(HsDoc(list));
    }

    // ═════════════════════════════════════════════════════════════════════════
    // MAU_06 — Thiết bị y tế thực hiện DV
    // Root: HSDANHMUC/DSACH_TBYTTHDV/DM_TBYTTHDV
    // ═════════════════════════════════════════════════════════════════════════
    private Task<XDocument> BuildMau06Async(Stream s)
    {
        var (ws, hdrs) = OpenSheet(s);
        var list = new XElement("DSACH_TBYTTHDV");
        foreach (var (row, _) in Rows(ws))
        {
            string Get(string c) => Cell(row, hdrs, c);
            list.Add(new XElement("DM_TBYTTHDV",
                Xe("STT",          Get("STT")),
                Xe("TEN_TB",       Get("TEN_TB")),
                Xe("KY_HIEU",      Get("KY_HIEU")),
                Xe("CONGTY_SX",    Get("CONGTY_SX")),
                Xe("NUOC_SX",      Get("NUOC_SX")),
                Xe("NAM_SX",       Get("NAM_SX")),
                Xe("NAM_SD",       Get("NAM_SD")),
                Xe("MA_MAY",       Get("MA_MAY")),
                Xe("SO_LUU_HANH",  Get("SO_LUU_HANH")),
                Xe("HD_TU",        Get("HD_TU")),
                Xe("HD_DEN",       Get("HD_DEN")),
                Xe("TU_NGAY",      Get("TU_NGAY")),
                Xe("DEN_NGAY",     Get("DEN_NGAY")),
                Xe("MA_CSKCB",     Get("MA_CSKCB"))
            ));
        }
        return Task.FromResult(HsDoc(list));
    }

    // ═════════════════════════════════════════════════════════════════════════
    // MAU_01BH — Chi phí KCB chi tiết (Mẫu 01/BH)
    // Root: HSDANHMUC/DANHSACH_CHIPHIKCB/CHIPHIKCB
    // Mapping các cột từ Excel theo tên header — linh hoạt (generic)
    // ═════════════════════════════════════════════════════════════════════════
    private Task<XDocument> BuildMau01BhAsync(Stream s)
    {
        var (ws, hdrs) = OpenSheet(s);
        var list = new XElement("DANHSACH_CHIPHIKCB");
        foreach (var (row, _) in Rows(ws))
        {
            var item = new XElement("CHIPHIKCB");
            foreach (var (hdr, idx) in hdrs.Select((h, i) => (h, i)))
            {
                var val = row.Cell(idx + 1).GetString().Trim();
                item.Add(new XElement(hdr, val));
            }
            list.Add(item);
        }
        return Task.FromResult(HsDoc(list));
    }

    // ═════════════════════════════════════════════════════════════════════════
    // Helpers
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Tạo XDocument bao ngoài với HSDANHMUC + CHUKYDONVI rỗng.
    /// Gắn xmlns:xsd / xmlns:xsi trên root theo chuẩn BHXH.</summary>
    private static XDocument HsDoc(XElement listEl)
    {
        XNamespace xsd = "http://www.w3.org/2001/XMLSchema";
        XNamespace xsi = "http://www.w3.org/2001/XMLSchema-instance";
        return new XDocument(
            new XDeclaration("1.0", "utf-8", null),
            new XElement("HSDANHMUC",
                new XAttribute(XNamespace.Xmlns + "xsd", xsd.NamespaceName),
                new XAttribute(XNamespace.Xmlns + "xsi", xsi.NamespaceName),
                listEl,
                new XElement("CHUKYDONVI")
            )
        );
    }

    /// <summary>Tạo XElement — nếu value trống thì element tự đóng (như &lt;TAG /&gt;).</summary>
    private static XElement Xe(string name, string value)
        => string.IsNullOrWhiteSpace(value) ? new XElement(name) : new XElement(name, value);

    /// <summary>Mở sheet đầu tiên, trả về (worksheet, danh sách header ở dòng 1).</summary>
    private static (IXLWorksheet ws, List<string> headers) OpenSheet(Stream s)
    {
        var wb = new XLWorkbook(s);
        var ws = wb.Worksheets.First();
        var headers = ws.Row(1).Cells()
            .Select(c => c.GetString().Trim().ToUpper())
            .ToList();
        return (ws, headers);
    }

    /// <summary>Trả về danh sách (row, rowNumber) bắt đầu từ dòng 2, bỏ qua dòng trống.</summary>
    private static IEnumerable<(IXLRow Row, int RowNum)> Rows(IXLWorksheet ws)
    {
        int last = ws.LastRowUsed()?.RowNumber() ?? 1;
        for (int r = 2; r <= last; r++)
        {
            var row = ws.Row(r);
            // Bỏ qua dòng hoàn toàn trống
            if (row.Cells().All(c => string.IsNullOrWhiteSpace(c.GetString()))) continue;
            yield return (row, r);
        }
    }

    /// <summary>Lấy giá trị ô theo tên header (case-insensitive).</summary>
    private static string Cell(IXLRow row, List<string> headers, string colName)
    {
        var idx = headers.IndexOf(colName.ToUpper());
        if (idx < 0) return "";
        return row.Cell(idx + 1).GetString().Trim();
    }
}
