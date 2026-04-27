using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace FHC.XMLCheckData.Web.Services;

/// <summary>
/// Render PDF báo cáo 02/BH theo đúng form mẫu với 3 vị trí chữ ký.
/// Chữ ký được "stamp" dưới dạng text (tên, sê-ri, thời gian) trên PDF.
/// </summary>
public static class BaoCao02BhPdfBuilder
{
    public sealed class SignatureInfo
    {
        public string SignerName { get; init; } = "";
        public string ChucDanh   { get; init; } = "";   // VD: "BS.CKII"
        public string Serial     { get; init; } = "";
        public string SignedAt   { get; init; } = "";

        /// <summary>"BS.CKII Nguyễn Thị Mơ" — ChucDanh đứng trước tên đầy đủ.</summary>
        public string DisplayName =>
            string.IsNullOrWhiteSpace(ChucDanh)
                ? SignerName
                : (ChucDanh.Trim() + " " + SignerName.Trim()).Trim();
    }

    public sealed class PdfInput
    {
        public int Quy { get; init; }
        public int Nam { get; init; }
        public List<BieuMauBHService.BaoCao02BhRow> Rows { get; init; } = new();

        // Thông tin đơn vị (header PDF)
        public string SoYTe       { get; init; } = "";
        public string TenBenhVien { get; init; } = "";
        public string MaBenhVien  { get; init; } = "";
        public string DiaChi      { get; init; } = "";

        /// <summary>Key = role (NGUOILAPBIEU / KETOANTRUONG / THUTRUONGDONVI)</summary>
        public Dictionary<string, SignatureInfo> Signatures { get; init; } = new();
    }

    /// <summary>Kiểu hàng được suy ra từ STT/CHI_TIEU để tô màu đúng style.</summary>
    private enum RowKind { Group, Detail, Total }

    private static RowKind DetectKind(BieuMauBHService.BaoCao02BhRow r)
    {
        var stt = (r.Stt ?? "").Trim();
        var chi = (r.ChiTieu ?? "").Trim().ToLowerInvariant();

        if (chi.StartsWith("tổng cộng") || chi.StartsWith("tong cong"))
            return RowKind.Total;

        // Ký tự chữ cái (A, B, C…) hoặc STT trống + CHI_TIEU in hoa → nhóm CSKCB
        if (stt.Length == 1 && char.IsLetter(stt[0]))
            return RowKind.Group;
        if (string.IsNullOrEmpty(stt) && !string.IsNullOrEmpty(r.ChiTieu)
            && r.ChiTieu == r.ChiTieu.ToUpper())
            return RowKind.Group;

        return RowKind.Detail;
    }

    static BaoCao02BhPdfBuilder()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public static byte[] Build(PdfInput data)
    {
        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(24);
                page.DefaultTextStyle(t => t.FontFamily("Arial").FontSize(9).FontColor(Colors.Black));

                page.Header().Element(h => BuildHeader(h, data));
                page.Content().Element(c => BuildBodyContent(c, data));
                // Footer = ngày tháng + 3 chữ ký + ghi chú — vị trí cố định từ đáy
                page.Footer().Element(f => BuildFooter(f, data));
            });
        });

        return doc.GeneratePdf();
    }

    // ── Header ────────────────────────────────────────────────────────────
    private static void BuildHeader(IContainer c, PdfInput d)
    {
        c.Column(col =>
        {
            col.Item().Row(r =>
            {
                // ── Cột trái: TÊN ĐƠN VỊ + MÃ ĐƠN VỊ (theo template Mẫu 02/BH) ──
                r.RelativeItem(2).Column(unit =>
                {
                    var tenBV = string.IsNullOrWhiteSpace(d.TenBenhVien) ? "..............." : d.TenBenhVien;
                    var maBV  = string.IsNullOrWhiteSpace(d.MaBenhVien)  ? "..............." : d.MaBenhVien;

                    unit.Item().Text(t =>
                    {
                        t.Span("TÊN ĐƠN VỊ: ").FontSize(9).SemiBold();
                        t.Span(tenBV).FontSize(9);
                    });
                    unit.Item().Text(t =>
                    {
                        t.Span("MÃ ĐƠN VỊ: ").FontSize(9).SemiBold();
                        t.Span(maBV).FontSize(9);
                    });
                });

                // ── Cột giữa: quốc hiệu ────────────────────────────────
                r.RelativeItem(3).AlignCenter().Column(cc =>
                {
                    cc.Item().AlignCenter().Text("CỘNG HOÀ XÃ HỘI CHỦ NGHĨA VIỆT NAM").Bold();
                    cc.Item().AlignCenter().Text("Độc lập - Tự do - Hạnh phúc").Italic();
                });

                // ── Cột phải: Mẫu số 02/BH ────────────────────────────
                r.ConstantItem(110).AlignRight().Text("Mẫu số 02/BH").Bold();
            });
            col.Item().PaddingTop(10).AlignCenter()
                .Text("BÁO CÁO QUYẾT TOÁN CHI PHÍ KHÁM BỆNH, CHỮA BỆNH BẢO HIỂM Y TẾ")
                .Bold().FontSize(12);
            col.Item().AlignCenter().Text(t =>
            {
                t.Span("Quý ");
                t.Span(d.Quy.ToString()).Bold();
                t.Span("    năm ");
                t.Span(d.Nam.ToString()).Bold();
            });
            col.Item().AlignRight().Text("Đơn vị: đồng").Italic();
        });
    }

    // ── Body content (chỉ bảng + dòng tổng tiền — phần này có thể tràn nhiều trang) ──
    private static void BuildBodyContent(IContainer c, PdfInput d)
    {
        c.PaddingTop(4).Column(col =>
        {
            col.Item().Element(t => BuildTable(t, d));
            col.Item().PaddingTop(6).Element(t => BuildTotalText(t, d));
        });
    }

    // ── Footer (cố định cuối trang cuối): ngày tháng + 3 chữ ký + ghi chú ──
    private static void BuildFooter(IContainer c, PdfInput d)
    {
        c.Column(col =>
        {
            col.Item().PaddingTop(6).AlignRight().Text(t =>
            {
                var today = DateTime.Now;
                t.Span("Ngày ");   t.Span(today.Day.ToString()).Bold();
                t.Span(" tháng "); t.Span(today.Month.ToString()).Bold();
                t.Span(" năm ");   t.Span(today.Year.ToString()).Bold();
            });
            col.Item().PaddingTop(6).Element(t => BuildSignatures(t, d));
            col.Item().PaddingTop(8).Text(
                    "Ghi chú: (*) ghi lần lượt cơ sở khám bệnh, chữa bệnh ký hợp đồng và các cơ sở " +
                    "khám bệnh, chữa bệnh trực thuộc trong hợp đồng")
                .Italic().FontSize(8);
        });
    }

    // ── Table ─────────────────────────────────────────────────────────────
    private static void BuildTable(IContainer c, PdfInput d)
    {
        c.Table(t =>
        {
            t.ColumnsDefinition(def =>
            {
                def.ConstantColumn(32);    // STT
                def.RelativeColumn(3.0f);  // Chỉ tiêu
                def.ConstantColumn(55);    // Số lượt
                def.RelativeColumn(1.4f);  // (2)
                def.RelativeColumn(1.4f);  // (3)
                def.RelativeColumn(1.4f);  // (4)
                def.RelativeColumn(1.2f);  // (5)
                def.RelativeColumn(1.2f);  // (6)
                def.RelativeColumn(1.2f);  // (7)
            });

            // Header row 1
            t.Header(h =>
            {
                HCell(h, "STT",      rowSpan: 2);
                HCell(h, "Chỉ tiêu", rowSpan: 2);
                HCell(h, "Số lượt",  rowSpan: 2);
                HCell(h, "Tổng chi khám bệnh,\nchữa bệnh",           rowSpan: 2);
                HCell(h, "Chi phí khám bệnh,\nchữa bệnh BHYT",       rowSpan: 2);
                HCell(h, "Trong đó",                                  colSpan: 2);
                HCell(h, "Chi phí được\nviện trợ, tài trợ",           rowSpan: 2);
                HCell(h, "Chi phí người\nbệnh tự trả",                rowSpan: 2);

                // Header row 2 (2 ô sau colSpan=2 "Trong đó")
                HCell(h, "Đề nghị quỹ BHYT\nthanh toán");
                HCell(h, "Người bệnh\ncùng chi trả");

                // Header row 3 (index letters/numbers)
                IdxCell(h, "(A)");
                IdxCell(h, "(B)");
                IdxCell(h, "(1)");
                IdxCell(h, "(2) = (3+6+7)");
                IdxCell(h, "(3) = (4+5)");
                IdxCell(h, "(4)");
                IdxCell(h, "(5)");
                IdxCell(h, "(6)");
                IdxCell(h, "(7)");
            });

            // Body — render từng dòng theo thứ tự SP trả về.
            // Cờ IsBold (BOLD=1) override → in đậm dù là dòng detail.
            foreach (var r in d.Rows)
            {
                var kind = DetectKind(r);
                // Group/Total đã bold sẵn; Detail có IsBold thì in đậm
                bool boldOverride = r.IsBold && kind == RowKind.Detail;

                switch (kind)
                {
                    case RowKind.Group:
                        GroupRow(t, r.Stt, r.ChiTieu,
                            r.SoLuot, r.TongBv, r.TongBh, r.BhTt, r.NbCct, r.NguonKhac, r.NbTt);
                        break;
                    case RowKind.Total:
                        TotalRow(t, r.ChiTieu,
                            r.SoLuot, r.TongBv, r.TongBh, r.BhTt, r.NbCct, r.NguonKhac, r.NbTt);
                        break;
                    default:
                        DetailRow(t, r.Stt, r.ChiTieu,
                            r.SoLuot, r.TongBv, r.TongBh, r.BhTt, r.NbCct, r.NguonKhac, r.NbTt,
                            bold: boldOverride);
                        break;
                }
            }
        });
    }

    // ── Cell helpers ──────────────────────────────────────────────────────
    private static void HCell(TableCellDescriptor h, string text,
        int rowSpan = 1, int colSpan = 1)
    {
        h.Cell().RowSpan((uint)rowSpan).ColumnSpan((uint)colSpan)
            .Border(0.5f).Background("#EEF2F7")
            .PaddingVertical(3).PaddingHorizontal(4)
            .AlignCenter().AlignMiddle()
            .Text(text).FontSize(8.5f).SemiBold();
    }

    private static void IdxCell(TableCellDescriptor h, string text)
    {
        h.Cell().Border(0.5f).Background("#F7F9FC")
            .PaddingVertical(2).PaddingHorizontal(3)
            .AlignCenter().AlignMiddle()
            .Text(text).FontSize(8f);
    }

    private static void GroupRow(TableDescriptor t, string stt, string label,
        long sl, decimal tbv, decimal tbh, decimal bhtt, decimal nbcct, decimal vt, decimal nbtt)
    {
        BodyCell(t, stt,   "#FEF9E7", true, center:true);
        BodyCell(t, label, "#FEF9E7", true);
        NumCell (t, sl,    "#FEF9E7", true);
        NumCell (t, tbv,   "#FEF9E7", true);
        NumCell (t, tbh,   "#FEF9E7", true);
        NumCell (t, bhtt,  "#FEF9E7", true);
        NumCell (t, nbcct, "#FEF9E7", true);
        NumCell (t, vt,    "#FEF9E7", true);
        NumCell (t, nbtt,  "#FEF9E7", true);
    }

    private static void DetailRow(TableDescriptor t, string stt, string label,
        long sl, decimal tbv, decimal tbh, decimal bhtt, decimal nbcct, decimal vt, decimal nbtt,
        bool bold = false)
    {
        BodyCell(t, stt,   Colors.White, bold, center:true);
        BodyCell(t, label, Colors.White, bold);
        NumCell (t, sl,   null, bold); NumCell(t, tbv, null, bold); NumCell(t, tbh, null, bold);
        NumCell (t, bhtt, null, bold); NumCell(t, nbcct, null, bold);
        NumCell (t, vt,   null, bold); NumCell(t, nbtt, null, bold);
    }

    private static void TotalRow(TableDescriptor t, string label,
        long sl, decimal tbv, decimal tbh, decimal bhtt, decimal nbcct, decimal vt, decimal nbtt)
    {
        t.Cell().ColumnSpan(2).Border(0.5f).Background("#E8F5E9")
            .PaddingVertical(4).PaddingHorizontal(4)
            .AlignCenter().AlignMiddle()
            .Text(label).Bold().FontSize(9f);

        NumCell(t, sl,    "#E8F5E9", true);
        NumCell(t, tbv,   "#E8F5E9", true);
        NumCell(t, tbh,   "#E8F5E9", true);
        NumCell(t, bhtt,  "#E8F5E9", true);
        NumCell(t, nbcct, "#E8F5E9", true);
        NumCell(t, vt,    "#E8F5E9", true);
        NumCell(t, nbtt,  "#E8F5E9", true);
    }

    private static void BodyCell(TableDescriptor t, string text,
        string bg, bool bold, bool center = false)
    {
        var cell = t.Cell().Border(0.5f).Background(bg)
            .PaddingVertical(3).PaddingHorizontal(4).AlignMiddle();
        var aligned = center ? cell.AlignCenter() : cell;
        var span    = aligned.Text(text).FontSize(8.5f);
        if (bold) span.Bold();
    }

    private static void NumCell(TableDescriptor t, long v,
        string? bg = null, bool bold = false)
        => NumCell(t, (decimal)v, bg, bold);

    private static void NumCell(TableDescriptor t, decimal v,
        string? bg = null, bool bold = false)
    {
        var txt = v == 0 ? "-"
            : v.ToString("N0", System.Globalization.CultureInfo.InvariantCulture).Replace(",", ".");
        var span = t.Cell().Border(0.5f).Background(bg ?? Colors.White)
            .PaddingVertical(3).PaddingHorizontal(4)
            .AlignRight().AlignMiddle()
            .Text(txt).FontSize(8.5f);
        if (bold) span.Bold();
    }

    // ── Total amount in words ────────────────────────────────────────────
    private static void BuildTotalText(IContainer c, PdfInput d)
    {
        // Ưu tiên dùng dòng Tổng cộng do SP trả; nếu không có thì cộng dòng detail.
        decimal total    = 0;
        decimal fallback = 0;
        bool    hasTotal = false;
        foreach (var r in d.Rows)
        {
            var kind = DetectKind(r);
            if (kind == RowKind.Total) { total = r.BhTt; hasTotal = true; }
            else if (kind == RowKind.Detail) fallback += r.BhTt;
        }
        if (!hasTotal) total = fallback;

        c.Text(t =>
        {
            t.Span("Chi phí khám bệnh, chữa bệnh bảo hiểm y tế đề nghị quỹ bảo hiểm y tế thanh toán: ")
                .FontSize(9);
            t.Span(total.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)
                        .Replace(",", ".") + " đồng").Bold();
            t.Span(" (viết bằng chữ: ");
            t.Span(SoThanhChu(total)).Italic();
            t.Span(").");
        });
    }

    // ── Signatures (3 positions) ─────────────────────────────────────────
    private static void BuildSignatures(IContainer c, PdfInput d)
    {
        c.Row(r =>
        {
            SignatureBlock(r, d, "NGUOILAPBIEU",   "NGƯỜI LẬP BIỂU",    "(Ký, họ tên)");
            SignatureBlock(r, d, "KETOANTRUONG",   "KẾ TOÁN TRƯỞNG",    "(Ký, họ tên)");
            SignatureBlock(r, d, "THUTRUONGDONVI", "THỦ TRƯỞNG ĐƠN VỊ", "(Ký, họ tên, đóng dấu)");
        });
    }

    private static void SignatureBlock(RowDescriptor r, PdfInput d,
        string role, string title, string subtitle)
    {
        r.RelativeItem().Column(col =>
        {
            col.Item().AlignCenter().Text(title).Bold().FontSize(10);
            col.Item().AlignCenter().Text(subtitle).Italic().FontSize(8);

            // Chỉ chừa khoảng trống. iText sẽ overlay ảnh + 2 dòng text "Người ký/Ngày ký"
            // lên vùng này khi ký (cùng 1 incremental update, hợp lệ PAdES).
            col.Item().PaddingTop(6).Height(150);
        });
    }

    // ── Số → chữ (Việt) ──────────────────────────────────────────────────
    private static string SoThanhChu(decimal num)
    {
        long n = (long)Math.Round(num);
        if (n == 0) return "không đồng";

        string[] c = { "không","một","hai","ba","bốn","năm","sáu","bảy","tám","chín" };
        string[] units = { "", " nghìn", " triệu", " tỷ" };

        string Duoi3(string s, bool full)
        {
            int t    = int.Parse(s);
            int tram = t / 100, chuc = (t % 100) / 10, dv = t % 10;
            string r = "";
            if (full || tram > 0) r += c[tram] + " trăm";
            if (chuc > 1)          r += " " + c[chuc] + " mươi";
            else if (chuc == 1)    r += " mười";
            else if ((full || tram > 0) && dv > 0) r += " lẻ";
            if (chuc > 1 && dv == 1)         r += " mốt";
            else if (chuc >= 1 && dv == 5)   r += " lăm";
            else if (dv > 0)                 r += " " + c[dv];
            return r.Trim();
        }

        string s = n.ToString();
        var parts = new List<string>();
        while (s.Length > 0)
        {
            parts.Insert(0, s.Length <= 3 ? s : s[^3..]);
            s = s.Length <= 3 ? "" : s[..^3];
        }
        string outStr = "";
        for (int i = 0; i < parts.Count; i++)
        {
            int n3 = int.Parse(parts[i]);
            if (n3 == 0) continue;
            outStr += " " + Duoi3(parts[i], i < parts.Count - 1) + units[parts.Count - 1 - i];
        }
        outStr = (outStr.Trim() + " đồng");
        return char.ToUpper(outStr[0]) + outStr[1..];
    }
}
