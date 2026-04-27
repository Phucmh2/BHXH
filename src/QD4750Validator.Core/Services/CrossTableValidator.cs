using FHC.XMLCheckData.Core.Constants;
using FHC.XMLCheckData.Core.Entities;
using FHC.XMLCheckData.Core.Interfaces;
using FHC.XMLCheckData.Core.ValidationRules.Base;

namespace FHC.XMLCheckData.Core.Services;

/// <summary>
/// Kiểm tra ràng buộc liên kết dữ liệu GIỮA các bảng thông qua MA_LK.
/// Nguyên tắc: các record có cùng MA_LK thuộc cùng 1 bệnh nhân trong 1 lần KCB.
/// </summary>
public class CrossTableValidator
{
    private enum CompareOp { Gte, Lte }

    private record CrossRule(
        string ChildTable,           // bảng cần kiểm tra (Bang2, Bang3...)
        string ParentTable,          // bảng tham chiếu (thường Bang1)
        string ChildField,           // field trong ChildTable
        CompareOp Op,                // ChildField phải >= hoặc <= ParentField
        string ParentField,          // field trong ParentTable
        string MoTa,                 // mô tả lỗi
        string SkipIfChildField = "", // nếu field này trong child row...
        string SkipIfChildValue = ""  // ...có giá trị này → bỏ qua rule (không áp dụng)
    );

    /// <summary>
    /// Toàn bộ quy tắc liên bảng theo QĐ4750/BYT.
    /// Dễ mở rộng — thêm rule mới chỉ cần thêm dòng vào danh sách này.
    /// </summary>
    private static readonly List<CrossRule> Rules =
    [
        // ── Bang2 (thuốc) vs Bang1 ───────────────────────────────────────────
        new(BangCode.Bang2, BangCode.Bang1, "NGAY_YL",    CompareOp.Gte, "NGAY_VAO",
            "NGAY_YL (ngày y lệnh thuốc) không được nhỏ hơn NGAY_VAO của Bảng 1"),
        new(BangCode.Bang2, BangCode.Bang1, "NGAY_TH_YL", CompareOp.Lte, "NGAY_RA",
            "NGAY_TH_YL (ngày thực hiện y lệnh) không được lớn hơn NGAY_RA của Bảng 1"),
        new(BangCode.Bang2, BangCode.Bang1, "NGAY_KQ",    CompareOp.Lte, "NGAY_RA",
            "NGAY_KQ (ngày kết quả) không được lớn hơn NGAY_RA của Bảng 1"),

        // ── Bang3 (DVKT/VTYT) vs Bang1 ──────────────────────────────────────
        new(BangCode.Bang3, BangCode.Bang1, "NGAY_YL",    CompareOp.Gte, "NGAY_VAO",
            "NGAY_YL (ngày y lệnh DVKT) không được nhỏ hơn NGAY_VAO của Bảng 1"),
        new(BangCode.Bang3, BangCode.Bang1, "NGAY_TH_YL", CompareOp.Lte, "NGAY_RA",
            "NGAY_TH_YL (ngày thực hiện DVKT) không được lớn hơn NGAY_RA của Bảng 1"),
        // MA_LOAI_KCB = 01 (ngoại trú) → không áp dụng ràng buộc NGAY_KQ ≤ NGAY_RA
        new(BangCode.Bang3, BangCode.Bang1, "NGAY_KQ",    CompareOp.Lte, "NGAY_RA",
            "NGAY_KQ (ngày kết quả DVKT) không được lớn hơn NGAY_RA của Bảng 1",
            SkipIfChildField: "MA_LOAI_KCB", SkipIfChildValue: "01"),

        // ── Bang4 (CLS) vs Bang1 ────────────────────────────────────────────
        new(BangCode.Bang4, BangCode.Bang1, "NGAY_YL",    CompareOp.Gte, "NGAY_VAO",
            "NGAY_YL (ngày y lệnh CLS) không được nhỏ hơn NGAY_VAO của Bảng 1"),
        new(BangCode.Bang4, BangCode.Bang1, "NGAY_KQ",    CompareOp.Lte, "NGAY_RA",
            "NGAY_KQ (ngày kết quả CLS) không được lớn hơn NGAY_RA của Bảng 1"),

        // ── Bang7 (giấy ra viện) vs Bang1 ───────────────────────────────────
        new(BangCode.Bang7, BangCode.Bang1, "NGAY_VAO",   CompareOp.Gte, "NGAY_VAO",
            "NGAY_VAO tại Bảng 7 không được nhỏ hơn NGAY_VAO tại Bảng 1"),
        new(BangCode.Bang7, BangCode.Bang1, "NGAY_RA",    CompareOp.Lte, "NGAY_RA",
            "NGAY_RA tại Bảng 7 không được lớn hơn NGAY_RA tại Bảng 1"),
    ];

    /// <summary>
    /// Thực hiện kiểm tra cross-table.
    /// Trả về danh sách (BangCode, FieldError) để Orchestrator merge vào kết quả từng bảng.
    /// </summary>
    /// <param name="tables">Danh sách bảng dữ liệu đã chuẩn hoá.</param>
    /// <param name="dbRules">Các rule liên bảng bổ sung từ DB (null = chỉ dùng rule tĩnh trong code).</param>
    public List<(string BangCode, FieldError Error)> Validate(
        List<NormalizedTable> tables,
        List<QuyTacLienBang>? dbRules = null)
    {
        var errors = new List<(string, FieldError)>();

        // Build index: BangCode → (MA_LK → row đầu tiên của MA_LK đó)
        var tableIndex = BuildTableIndex(tables);

        // Kiểm tra sự tồn tại MA_LK: mọi MA_LK ở bảng con phải có trong Bảng 1
        errors.AddRange(CheckMaLkExistence(tables, tableIndex));

        // Kiểm tra ràng buộc ngày tháng (static + DB DATE_COMPARE)
        errors.AddRange(CheckDateRules(tables, tableIndex, dbRules));

        // Kiểm tra tồn tại giá trị liên bảng (chỉ từ DB VALUE_EXISTS)
        if (dbRules is { Count: > 0 })
            errors.AddRange(CheckValueExistsRules(tables, dbRules));

        return errors;
    }

    // ─── Kiểm tra MA_LK tồn tại trong Bảng 1 ────────────────────────────────

    private static List<(string, FieldError)> CheckMaLkExistence(
        List<NormalizedTable> tables,
        Dictionary<string, Dictionary<string, Dictionary<string, string>>> tableIndex)
    {
        var errors = new List<(string, FieldError)>();

        if (!tableIndex.TryGetValue(BangCode.Bang1, out var bang1Index)) return errors;

        // Các bảng con cần kiểm tra MA_LK phải có trong Bảng 1
        // Bảng 12 (Giám định y khoa) không có MA_LK nên không đưa vào đây
        var childBangs = new[] { BangCode.Bang2, BangCode.Bang3, BangCode.Bang4,
                                  BangCode.Bang5, BangCode.Bang6, BangCode.Bang7,
                                  BangCode.Bang8, BangCode.Bang9, BangCode.Bang10,
                                  BangCode.Bang11, BangCode.Bang13, BangCode.Bang14,
                                  BangCode.Bang15 };

        foreach (var childCode in childBangs)
        {
            var childTable = tables.FirstOrDefault(t => t.TenBang == childCode);
            if (childTable == null) continue;

            for (int i = 0; i < childTable.Rows.Count; i++)
            {
                var row = childTable.Rows[i];
                if (!row.TryGetValue("MA_LK", out var maLk) || string.IsNullOrWhiteSpace(maLk))
                    continue;

                if (!bang1Index.ContainsKey(maLk.Trim()))
                {
                    errors.Add((childCode, new FieldError
                    {
                        LoaiKiemTra   = LoaiKiemTra.LienBang,
                        MucDo         = MucDo.Loi,
                        SoDong        = i + 1,
                        TenField      = "MA_LK",
                        GiaTriHienTai = maLk,
                        MoTaLoi       = $"MA_LK='{maLk}' không tồn tại trong Bảng 1 — dữ liệu không khớp bệnh nhân",
                        QuyTac        = "CrossTable_MaLk_NotInBang1"
                    }));
                }
            }
        }

        return errors;
    }

    // ─── Kiểm tra ràng buộc ngày theo Rules ──────────────────────────────────

    private static List<(string, FieldError)> CheckDateRules(
        List<NormalizedTable> tables,
        Dictionary<string, Dictionary<string, Dictionary<string, string>>> tableIndex,
        List<QuyTacLienBang>? dbRules)
    {
        var errors = new List<(string, FieldError)>();

        // Gộp rule tĩnh + rule DATE_COMPARE từ DB
        var allRules = new List<CrossRule>(Rules);
        if (dbRules != null)
        {
            foreach (var r in dbRules.Where(x => x.IsActive && x.LoaiKiemTra == LoaiQuyTacLienBang.SoSanhNgay))
            {
                var op = r.CompareOperator == ToanTuSoSanh.GTE ? CompareOp.Gte : CompareOp.Lte;
                allRules.Add(new CrossRule(r.BangCon, r.BangCha, r.FieldCon, op, r.FieldCha, r.MoTa,
                    r.BoQuaField ?? "", r.BoQuaGiaTri ?? ""));
            }
        }

        foreach (var rule in allRules)
        {
            var childTable = tables.FirstOrDefault(t => t.TenBang == rule.ChildTable);
            if (childTable == null) continue;

            if (!tableIndex.TryGetValue(rule.ParentTable, out var parentIndex)) continue;

            for (int i = 0; i < childTable.Rows.Count; i++)
            {
                var row = childTable.Rows[i];

                if (!row.TryGetValue("MA_LK", out var maLk) || string.IsNullOrWhiteSpace(maLk))
                    continue;

                // Lấy row cha từ index
                if (!parentIndex.TryGetValue(maLk.Trim(), out var parentRow)) continue;

                // Bỏ qua nếu thoả điều kiện skip
                // Ví dụ: MA_LOAI_KCB = "01" → không check NGAY_KQ ≤ NGAY_RA với Bang3
                if (!string.IsNullOrEmpty(rule.SkipIfChildField)
                    && row.TryGetValue(rule.SkipIfChildField, out var skipVal)
                    && string.Equals(skipVal?.Trim(), rule.SkipIfChildValue, StringComparison.OrdinalIgnoreCase))
                    continue;

                // Lấy giá trị field cần so sánh
                if (!row.TryGetValue(rule.ChildField, out var childVal)
                    || string.IsNullOrWhiteSpace(childVal)) continue;

                if (!parentRow.TryGetValue(rule.ParentField, out var parentVal)
                    || string.IsNullOrWhiteSpace(parentVal)) continue;

                // So sánh lexicographic (đúng cho format yyyymmddHHMM và yyyymmdd)
                bool violated = rule.Op == CompareOp.Gte
                    ? string.CompareOrdinal(childVal.Trim(), parentVal.Trim()) < 0
                    : string.CompareOrdinal(childVal.Trim(), parentVal.Trim()) > 0;

                if (!violated) continue;

                var opLabel = rule.Op == CompareOp.Gte ? "≥" : "≤";
                errors.Add((rule.ChildTable, new FieldError
                {
                    LoaiKiemTra   = LoaiKiemTra.LienBang,
                    MucDo         = MucDo.Loi,
                    SoDong        = i + 1,
                    TenField      = rule.ChildField,
                    GiaTriHienTai = childVal,
                    MoTaLoi       = $"{rule.MoTa} [MA_LK={maLk}, {rule.ChildField}={childVal} phải {opLabel} {rule.ParentField}={parentVal}]",
                    QuyTac        = $"CrossTable_{rule.ChildField}_{opLabel}_{rule.ParentField}"
                }));
            }
        }

        return errors;
    }

    // ─── Kiểm tra tồn tại giá trị giữa 2 bảng (VALUE_EXISTS) ─────────────────

    private static List<(string, FieldError)> CheckValueExistsRules(
        List<NormalizedTable> tables,
        List<QuyTacLienBang> dbRules)
    {
        var errors = new List<(string, FieldError)>();

        foreach (var rule in dbRules.Where(x => x.IsActive && x.LoaiKiemTra == LoaiQuyTacLienBang.TonTaiGiaTri))
        {
            var childTable  = tables.FirstOrDefault(t => t.TenBang == rule.BangCon);
            var parentTable = tables.FirstOrDefault(t => t.TenBang == rule.BangCha);
            if (childTable == null || parentTable == null) continue;

            // Xây dựng tập giá trị của field cha để tra cứu O(1)
            var parentValues = parentTable.Rows
                .Select(r => r.TryGetValue(rule.FieldCha, out var v) ? v?.Trim() : null)
                .Where(v => !string.IsNullOrEmpty(v))
                .ToHashSet(StringComparer.OrdinalIgnoreCase)!;

            for (int i = 0; i < childTable.Rows.Count; i++)
            {
                var row = childTable.Rows[i];
                if (!row.TryGetValue(rule.FieldCon, out var childVal) || string.IsNullOrWhiteSpace(childVal))
                    continue;

                // Bỏ qua nếu thoả điều kiện skip
                if (!string.IsNullOrEmpty(rule.BoQuaField)
                    && row.TryGetValue(rule.BoQuaField, out var skipVal)
                    && string.Equals(skipVal?.Trim(), rule.BoQuaGiaTri, StringComparison.OrdinalIgnoreCase))
                    continue;

                bool exists   = parentValues.Contains(childVal.Trim());
                bool violated = rule.CompareOperator == ToanTuSoSanh.EXISTS ? !exists : exists;
                if (!violated) continue;

                var msg = rule.CompareOperator == ToanTuSoSanh.EXISTS
                    ? $"{rule.MoTa} ['{childVal}' không tồn tại trong {rule.BangCha}.{rule.FieldCha}]"
                    : $"{rule.MoTa} ['{childVal}' đã tồn tại trong {rule.BangCha}.{rule.FieldCha}]";

                errors.Add((rule.BangCon, new FieldError
                {
                    LoaiKiemTra   = LoaiKiemTra.LienBang,
                    MucDo         = rule.MucDo,
                    SoDong        = i + 1,
                    TenField      = rule.FieldCon,
                    GiaTriHienTai = childVal,
                    MoTaLoi       = msg,
                    QuyTac        = $"CrossTable_{rule.FieldCon}_{rule.CompareOperator}_{rule.BangCha}_{rule.FieldCha}"
                }));
            }
        }

        return errors;
    }

    /// <summary>Trả về các rule tĩnh (built-in) để hiển thị trong UI quản trị (read-only).</summary>
    public static IReadOnlyList<(string BangCon, string BangCha, string FieldCon, string Toan_Tu, string FieldCha, string MoTa, string BoQuaField, string BoQuaGiaTri)> GetBuiltInRules()
    {
        // 1. Các rule so sánh ngày tháng (DATE_COMPARE)
        var dateRules = Rules.Select(r => (r.ChildTable, r.ParentTable, r.ChildField,
                                           r.Op == CompareOp.Gte ? ">=" : "<=",
                                           r.ParentField, r.MoTa,
                                           r.SkipIfChildField, r.SkipIfChildValue));

        // 2. Các rule kiểm tra MA_LK phải tồn tại trong Bảng 1 (VALUE_EXISTS — hard-coded)
        var childBangs = new[]
        {
            (BangCode.Bang2,  "XML 2 — Thuốc"),
            (BangCode.Bang3,  "XML 3 — DVKT/VTYT"),
            (BangCode.Bang4,  "XML 4 — CLS"),
            (BangCode.Bang5,  "XML 5 — Lâm sàng"),
            (BangCode.Bang6,  "XML 6 — HIV/AIDS"),
            (BangCode.Bang7,  "XML 7 — Giấy ra viện"),
            (BangCode.Bang8,  "XML 8 — HSBA"),
            (BangCode.Bang9,  "XML 9 — Chứng sinh"),
            (BangCode.Bang10, "XML 10 — Dưỡng thai"),
            (BangCode.Bang11, "XML 11 — BHXH"),
            (BangCode.Bang13, "XML 13 — Chuyển tuyến"),
            (BangCode.Bang14, "XML 14 — Giấy hẹn"),
            (BangCode.Bang15, "XML 15 — Điều trị lao"),
        };
        var maLkRules = childBangs.Select(b =>
            (b.Item1, BangCode.Bang1, "MA_LK", "EXISTS", "MA_LK",
             $"MA_LK của {b.Item2} phải tồn tại trong XML 1",
             "", ""));

        return dateRules.Concat(maLkRules).ToList();
    }

    // ─── Xây dựng index: BangCode → MA_LK → row ──────────────────────────────

    private static Dictionary<string, Dictionary<string, Dictionary<string, string>>> BuildTableIndex(
        List<NormalizedTable> tables)
    {
        var index = new Dictionary<string, Dictionary<string, Dictionary<string, string>>>(
            StringComparer.OrdinalIgnoreCase);

        foreach (var table in tables)
        {
            var byMaLk = new Dictionary<string, Dictionary<string, string>>(
                StringComparer.OrdinalIgnoreCase);

            foreach (var row in table.Rows)
            {
                if (!row.TryGetValue("MA_LK", out var maLk) || string.IsNullOrWhiteSpace(maLk))
                    continue;
                // Lấy row đầu tiên của mỗi MA_LK (dùng cho lookup parent)
                byMaLk.TryAdd(maLk.Trim(), row);
            }

            index[table.TenBang] = byMaLk;
        }

        return index;
    }
}
