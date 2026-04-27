using System.Data;
using System.Text;
using System.Xml.Linq;
using FHC.XMLCheckData.Core.Entities;
using FHC.XMLCheckData.Core.Security;
using FHC.XMLCheckData.Web.Config;
using FHC.XMLCheckData.Web.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace FHC.XMLCheckData.Web.Services;

/// <summary>
/// Service load dữ liệu và kết xuất XML cho Biểu Mẫu 01/BH và 02/BH.
/// Nguồn dữ liệu: Stored Procedure (cấu hình trong bảng BieuMauSpConfigs),
/// tham số SP: @TuNgay, @DenNgay (SqlDbType.Date).
/// </summary>
public class BieuMauBHService
{
    private readonly AppDbContext     _db;
    private readonly DataSourceConfig _dsCfg;
    private readonly IConfiguration   _appCfg;
    private readonly ILogger<BieuMauBHService> _log;

    public BieuMauBHService(
        AppDbContext db,
        DataSourceConfig dsCfg,
        IConfiguration appCfg,
        ILogger<BieuMauBHService> log)
    {
        _db     = db;
        _dsCfg  = dsCfg;
        _appCfg = appCfg;
        _log    = log;
    }

    private string AppId => _appCfg["AppSettings:AppId"] ?? "FHC.XMLCheckData";

    // ─────────────────────────────────────────────────────────────────────────
    // Định nghĩa field cho từng biểu mẫu (theo mẫu XML chuẩn)
    // ─────────────────────────────────────────────────────────────────────────
    /// <summary>Danh sách field & nhãn hiển thị cho Biểu Mẫu 01/BH.</summary>
    public static readonly (string Key, string Label)[] Fields01BH =
    [
        ("STT",              "STT"),
        ("HO_TEN",           "Họ và tên"),
        ("NGAY_SINH",        "Ngày sinh"),
        ("GIOI_TINH",        "Giới tính"),
        ("MA_THE_BHYT",      "Mã thẻ BHYT"),
        ("MA_BENH_CHINH",    "Mã bệnh chính"),
        ("NGAY_VAO",         "Ngày vào"),
        ("NGAY_VAO_NOI_TRU", "Ngày vào nội trú"),
        ("NGAY_RA",          "Ngày ra"),
        ("SO_NGAY_DTRI",     "Số ngày điều trị"),
        ("MA_LOAI_KCB",      "Mã loại KCB"),
        ("T_TONGCHI_BV",     "Tổng chi BV"),
        ("T_TONGCHI_BH",     "Tổng chi BH"),
        ("T_BHTT",           "BHYT thanh toán"),
        ("T_BNCCT",          "BN cùng chi trả"),
        ("T_BNTT",           "BN tự trả"),
        ("T_NGUONKHAC",      "Nguồn khác"),
        ("MA_CSKCB",         "Mã CSKCB"),
        ("NAM_QT",           "Năm QT"),
        ("THANG_QT",         "Tháng QT"),
    ];

    public static (string Key, string Label)[] GetFields(string mauType) => Fields01BH;

    // ─────────────────────────────────────────────────────────────────────────
    // Biểu Mẫu 02/BH — Báo cáo quyết toán (theo Quý + Năm)
    //
    // SP trả về danh sách phẳng, mỗi dòng là 1 chỉ tiêu (hàng trong báo cáo):
    //   STT           — số thứ tự / ký tự (A, B, 1, 2…)
    //   CHI_TIEU      — nội dung chỉ tiêu
    //   SO_LUOT       — cột (1)
    //   T_TONGCHI_BV  — Tổng chi khám bệnh, chữa bệnh (2)
    //   T_TONGCHI_BH  — Chi phí KCB BHYT             (3)
    //   T_BHTT        — Đề nghị quỹ BHYT thanh toán  (4)
    //   T_BNCCT       — Người bệnh cùng chi trả      (5)
    //   T_NGUONKHAC   — Chi phí được viện trợ, tài trợ (6)
    //   T_BNTT        — Chi phí người bệnh tự trả     (7)
    //
    // SP được kỳ vọng tự format hierarchy qua STT/CHI_TIEU
    // (ví dụ: STT="A" cho dòng tổng CSKCB, STT="1..4" cho dòng chi tiết,
    //  CHI_TIEU bắt đầu "Tổng cộng" cho dòng tổng toàn báo cáo).
    // ─────────────────────────────────────────────────────────────────────────

    public sealed class BaoCao02BhRow
    {
        public string  Stt       { get; set; } = "";
        public string  ChiTieu   { get; set; } = "";
        public long    SoLuot    { get; set; }
        public decimal TongBv    { get; set; }   // T_TONGCHI_BV
        public decimal TongBh    { get; set; }   // T_TONGCHI_BH
        public decimal BhTt      { get; set; }   // T_BHTT
        public decimal NbCct     { get; set; }   // T_BNCCT
        public decimal NguonKhac { get; set; }   // T_NGUONKHAC (viện trợ / tài trợ)
        public decimal NbTt      { get; set; }   // T_BNTT
        public bool    IsBold    { get; set; }   // BOLD = 1 → in đậm dòng
    }

    public sealed class BaoCao02BhResult
    {
        public bool    Ok     { get; set; }
        public string? Error  { get; set; }
        public string  SpName { get; set; } = "";
        public int     Quy    { get; set; }
        public int     Nam    { get; set; }
        public List<BaoCao02BhRow> Rows { get; set; } = new();
    }

    public async Task<BaoCao02BhResult> LoadBaoCao02BHAsync(
        int quy, int nam, CancellationToken ct = default)
    {
        var spCfg = await GetSpConfigAsync("02BH");
        if (spCfg == null || string.IsNullOrWhiteSpace(spCfg.TenSP))
            return new BaoCao02BhResult
            {
                Ok    = false,
                Error = "Chưa cấu hình Stored Procedure cho biểu mẫu 02/BH.",
            };

        var connStr = _dsCfg.StoredProcedure.ConnectionString;
        if (string.IsNullOrWhiteSpace(connStr))
            return new BaoCao02BhResult
            {
                Ok = false,
                Error = "Chưa cấu hình Connection String nguồn dữ liệu.",
                SpName = spCfg.TenSP,
            };
        connStr = EncryptionHelper.Decrypt(connStr, AppId);

        var rows = new List<BaoCao02BhRow>();

        try
        {
            await using var conn = new SqlConnection(connStr);
            await conn.OpenAsync(ct);
            await using var cmd = new SqlCommand(spCfg.TenSP, conn)
            {
                CommandType    = CommandType.StoredProcedure,
                CommandTimeout = _dsCfg.StoredProcedure.CommandTimeoutSeconds
            };
            cmd.Parameters.Add("@Quy", SqlDbType.Int).Value = quy;
            cmd.Parameters.Add("@Nam", SqlDbType.Int).Value = nam;

            await using var reader = await cmd.ExecuteReaderAsync(ct);

            // Lookup column indexes (case-insensitive)
            int Idx(string name)
            {
                for (int i = 0; i < reader.FieldCount; i++)
                    if (string.Equals(reader.GetName(i), name, StringComparison.OrdinalIgnoreCase))
                        return i;
                return -1;
            }

            int iStt    = Idx("STT");
            int iChi    = Idx("CHI_TIEU");
            int iSl     = Idx("SO_LUOT");
            int iTbv    = Idx("T_TONGCHI_BV");
            int iTbh    = Idx("T_TONGCHI_BH");
            int iBhtt   = Idx("T_BHTT");
            int iBncct  = Idx("T_BNCCT");
            int iNk     = Idx("T_NGUONKHAC");
            int iBntt   = Idx("T_BNTT");
            int iBold   = Idx("BOLD");

            long    L(int i) => i < 0 || reader.IsDBNull(i) ? 0
                : Convert.ToInt64(reader.GetValue(i));
            decimal D(int i) => i < 0 || reader.IsDBNull(i) ? 0m
                : Convert.ToDecimal(reader.GetValue(i));
            string  S(int i) => i < 0 || reader.IsDBNull(i) ? ""
                : reader.GetValue(i)?.ToString()?.Trim() ?? "";
            bool    B(int i)
            {
                if (i < 0 || reader.IsDBNull(i)) return false;
                var v = reader.GetValue(i);
                return v switch
                {
                    bool b   => b,
                    int n    => n != 0,
                    long ln  => ln != 0,
                    short sh => sh != 0,
                    byte bt  => bt != 0,
                    decimal dc => dc != 0m,
                    string st => st.Trim() == "1" || st.Equals("true", StringComparison.OrdinalIgnoreCase),
                    _ => false,
                };
            }

            while (await reader.ReadAsync(ct))
            {
                rows.Add(new BaoCao02BhRow
                {
                    Stt       = S(iStt),
                    ChiTieu   = S(iChi),
                    SoLuot    = L(iSl),
                    TongBv    = D(iTbv),
                    TongBh    = D(iTbh),
                    BhTt      = D(iBhtt),
                    NbCct     = D(iBncct),
                    NguonKhac = D(iNk),
                    NbTt      = D(iBntt),
                    IsBold    = B(iBold),
                });
            }

            return new BaoCao02BhResult
            {
                Ok = true,
                SpName = spCfg.TenSP,
                Quy = quy, Nam = nam,
                Rows = rows,
            };
        }
        catch (SqlException sqlEx) when (sqlEx.Number == 2812)
        {
            return new BaoCao02BhResult
            {
                Ok = false,
                Error = $"Không tìm thấy Stored Procedure '{spCfg.TenSP}'.",
                SpName = spCfg.TenSP,
            };
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Lỗi load báo cáo 02BH");
            return new BaoCao02BhResult
            {
                Ok = false, Error = $"Lỗi thực thi SP: {ex.Message}", SpName = spCfg.TenSP,
            };
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // SP Config
    // ─────────────────────────────────────────────────────────────────────────

    public async Task<BieuMauSpConfig?> GetSpConfigAsync(string mauType)
    {
        mauType = mauType.ToUpperInvariant();
        return await _db.BieuMauSpConfigs.FirstOrDefaultAsync(x => x.MauType == mauType);
    }

    public async Task SaveSpConfigAsync(string mauType, string tenSP, string? moTa, string updatedBy)
    {
        mauType = mauType.ToUpperInvariant();
        var cfg = await _db.BieuMauSpConfigs.FirstOrDefaultAsync(x => x.MauType == mauType);
        if (cfg == null)
        {
            cfg = new BieuMauSpConfig { MauType = mauType };
            _db.BieuMauSpConfigs.Add(cfg);
        }
        cfg.TenSP     = tenSP.Trim();
        cfg.MoTa      = string.IsNullOrWhiteSpace(moTa) ? null : moTa.Trim();
        cfg.UpdatedAt = DateTime.UtcNow;
        cfg.UpdatedBy = updatedBy;
        await _db.SaveChangesAsync();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Gọi SP và lấy danh sách dòng
    // ─────────────────────────────────────────────────────────────────────────

    public record LoadResult(
        bool                                    Ok,
        string?                                 Error,
        string                                  SpName,
        List<string>                            Headers,
        List<Dictionary<string, string>>        Rows);

    public async Task<LoadResult> LoadDataAsync(
        string mauType,
        DateTime? tuNgay,
        DateTime? denNgay,
        CancellationToken ct = default)
    {
        var spCfg = await GetSpConfigAsync(mauType);
        if (spCfg == null || string.IsNullOrWhiteSpace(spCfg.TenSP))
            return new LoadResult(false,
                $"Chưa cấu hình Stored Procedure cho biểu mẫu {mauType.ToUpperInvariant()}. " +
                "Vui lòng mở ô \"Cấu hình SP\" và nhập tên SP.",
                "", [], []);

        var connStr = _dsCfg.StoredProcedure.ConnectionString;
        if (string.IsNullOrWhiteSpace(connStr))
            return new LoadResult(false,
                "Chưa cấu hình Connection String nguồn dữ liệu. " +
                "Vui lòng vào Quản Trị → Cấu Hình SP.",
                spCfg.TenSP, [], []);

        // Giải mã nếu đang lưu dạng ENC:
        connStr = EncryptionHelper.Decrypt(connStr, AppId);

        var headers = new List<string>();
        var rows    = new List<Dictionary<string, string>>();

        try
        {
            await using var conn = new SqlConnection(connStr);
            await conn.OpenAsync(ct);

            await using var cmd = new SqlCommand(spCfg.TenSP, conn)
            {
                CommandType    = CommandType.StoredProcedure,
                CommandTimeout = _dsCfg.StoredProcedure.CommandTimeoutSeconds
            };

            var pTu  = cmd.Parameters.Add("@TuNgay",  SqlDbType.Date);
            pTu.Value = (object?)tuNgay  ?? DBNull.Value;

            var pDen = cmd.Parameters.Add("@DenNgay", SqlDbType.Date);
            pDen.Value = (object?)denNgay ?? DBNull.Value;

            await using var reader = await cmd.ExecuteReaderAsync(ct);

            for (int i = 0; i < reader.FieldCount; i++)
                headers.Add(reader.GetName(i));

            while (await reader.ReadAsync(ct))
            {
                var row = new Dictionary<string, string>(headers.Count,
                    StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < headers.Count; i++)
                {
                    if (reader.IsDBNull(i)) { row[headers[i]] = ""; continue; }
                    var val = reader.GetValue(i);
                    row[headers[i]] = val switch
                    {
                        DateTime dt => dt.ToString("yyyyMMddHHmm"),
                        _           => val?.ToString() ?? ""
                    };
                }
                rows.Add(row);
            }

            _log.LogInformation("SP {Sp} ({Mau}) trả về {Rows} dòng — từ {Tu} đến {Den}",
                spCfg.TenSP, mauType, rows.Count, tuNgay, denNgay);

            return new LoadResult(true, null, spCfg.TenSP, headers, rows);
        }
        catch (SqlException sqlEx) when (sqlEx.Number == 2812)
        {
            return new LoadResult(false,
                $"Không tìm thấy Stored Procedure '{spCfg.TenSP}'. Kiểm tra tên SP và database.",
                spCfg.TenSP, [], []);
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Lỗi load dữ liệu biểu mẫu {Mau}", mauType);
            return new LoadResult(false, $"Lỗi thực thi SP: {ex.Message}",
                spCfg.TenSP, [], []);
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Build XML theo mẫu
    //   01BH → <HSTH01BH><DS_CHITIET><CHITIET_HS01BH>...</CHITIET_HS01BH></DS_CHITIET><CHUKYDONVI/></HSTH01BH>
    //   02BH → tạm dùng cấu trúc tương tự (có thể điều chỉnh khi có template chính thức)
    // ─────────────────────────────────────────────────────────────────────────

    public (byte[] Bytes, string FileName) BuildXml(
        string mauType,
        List<Dictionary<string, string>> rows,
        bool kySo)
    {
        mauType = mauType.ToUpperInvariant();
        var fields = GetFields(mauType);

        string rootTag, listTag, itemTag;
        if (mauType == "02BH")
        {
            rootTag = "HSTH02BH";
            listTag = "DS_CHITIET";
            itemTag = "CHITIET_HS02BH";
        }
        else
        {
            rootTag = "HSTH01BH";
            listTag = "DS_CHITIET";
            itemTag = "CHITIET_HS01BH";
        }

        var listEl = new XElement(listTag);
        int stt = 1;
        foreach (var row in rows)
        {
            var itemEl = new XElement(itemTag);
            foreach (var (key, _) in fields)
            {
                string val;
                if (key == "STT" && (!row.TryGetValue("STT", out var s) || string.IsNullOrWhiteSpace(s)))
                    val = stt.ToString();
                else
                    val = row.TryGetValue(key, out var v) ? (v ?? "") : "";
                itemEl.Add(string.IsNullOrWhiteSpace(val)
                    ? new XElement(key)
                    : new XElement(key, val));
            }
            listEl.Add(itemEl);
            stt++;
        }

        var doc = new XDocument(
            new XDeclaration("1.0", "utf-8", null),
            new XElement(rootTag,
                listEl,
                new XElement("CHUKYDONVI")));

        var settings = new System.Xml.XmlWriterSettings
        {
            Indent      = true,
            IndentChars = "  ",
            Encoding    = new UTF8Encoding(false),
        };
        using var ms = new MemoryStream();
        using (var w = System.Xml.XmlWriter.Create(ms, settings))
            doc.Save(w);

        var suffix   = kySo ? "_KySo" : "";
        var fileName = $"MAU_{mauType}{suffix}_{DateTime.Now:yyyyMMddHHmm}.xml";
        return (ms.ToArray(), fileName);
    }
}
