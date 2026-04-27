using System.Xml.Linq;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using FHC.XMLCheckData.Core.Entities;
using FHC.XMLCheckData.Web.Data;

namespace FHC.XMLCheckData.Web.Services;

/// <summary>Service xử lý nghiệp vụ quản lý danh mục MAU_01–MAU_06.</summary>
public class DanhMucService
{
    private readonly AppDbContext _db;

    public DanhMucService(AppDbContext db) { _db = db; }

    // ═══════════════════════════════════════════════════════════════════════
    // MAU_01 — Bộ phận chuyên môn
    // ═══════════════════════════════════════════════════════════════════════

    public Task<List<DmBoPhanChuyenMon>> GetMau01Async()
        => _db.DmBoPhanChuyenMons.OrderBy(x => x.STT).ToListAsync();

    public async Task<DmBoPhanChuyenMon?> GetMau01ByIdAsync(int id)
        => await _db.DmBoPhanChuyenMons.FindAsync(id);

    public async Task<int> CreateMau01Async(DmBoPhanChuyenMon item, string user)
    {
        item.NgayTao = DateTime.UtcNow; item.NguoiTao = user;
        _db.DmBoPhanChuyenMons.Add(item);
        await _db.SaveChangesAsync();
        return item.Id;
    }

    public async Task UpdateMau01Async(DmBoPhanChuyenMon item, string user)
    {
        item.NgaySua = DateTime.UtcNow; item.NguoiSua = user;
        _db.DmBoPhanChuyenMons.Update(item);
        await _db.SaveChangesAsync();
    }

    public async Task DeleteMau01Async(int id)
    {
        var e = await _db.DmBoPhanChuyenMons.FindAsync(id);
        if (e != null) { _db.DmBoPhanChuyenMons.Remove(e); await _db.SaveChangesAsync(); }
    }

    public async Task<(int added, int skipped)> ImportMau01FromXmlAsync(Stream xmlStream, string user)
    {
        var doc = XDocument.Load(xmlStream);
        var items = doc.Descendants("DMBOPHANCHUYENMON").Select(x => new DmBoPhanChuyenMon
        {
            STT         = int.TryParse(x.Element("STT")?.Value, out var s) ? s : 0,
            MA_KHOA     = x.Element("MA_KHOA")?.Value ?? "",
            TEN_KHOA    = x.Element("TEN_KHOA")?.Value ?? "",
            BAN_KHAM    = x.Element("BAN_KHAM")?.Value.NullIfEmpty(),
            GIUONG_PD   = x.Element("GIUONG_PD")?.Value.NullIfEmpty(),
            GIUONG_TK   = x.Element("GIUONG_TK")?.Value.NullIfEmpty(),
            GIUONG_HSTC = x.Element("GIUONG_HSTC")?.Value.NullIfEmpty(),
            GIUONG_HSCC = x.Element("GIUONG_HSCC")?.Value.NullIfEmpty(),
            TU_NGAY     = x.Element("TU_NGAY")?.Value ?? "",
            DEN_NGAY    = x.Element("DEN_NGAY")?.Value.NullIfEmpty(),
            MA_CSKCB    = x.Element("MA_CSKCB")?.Value ?? "",
            NguoiTao    = user, NgayTao = DateTime.UtcNow
        }).ToList();
        _db.DmBoPhanChuyenMons.AddRange(items);
        await _db.SaveChangesAsync();
        return (items.Count, 0);
    }

    public async Task<(int added, int skipped)> ImportMau01FromExcelAsync(Stream excelStream, string user)
    {
        using var wb = new XLWorkbook(excelStream);
        var ws = wb.Worksheets.First();
        var headers = ws.Row(1).Cells().Select(c => c.GetString().Trim().ToUpper()).ToList();
        int added = 0;
        for (int r = 2; r <= (ws.LastRowUsed()?.RowNumber() ?? 1); r++)
        {
            var row = ws.Row(r);
            string Get(string col) => GetCell(row, headers, col);
            var item = new DmBoPhanChuyenMon
            {
                STT = int.TryParse(Get("STT"), out var s) ? s : 0,
                MA_KHOA = Get("MA_KHOA"), TEN_KHOA = Get("TEN_KHOA"),
                BAN_KHAM = Get("BAN_KHAM").NullIfEmpty(), GIUONG_PD = Get("GIUONG_PD").NullIfEmpty(),
                GIUONG_TK = Get("GIUONG_TK").NullIfEmpty(), GIUONG_HSTC = Get("GIUONG_HSTC").NullIfEmpty(),
                GIUONG_HSCC = Get("GIUONG_HSCC").NullIfEmpty(), TU_NGAY = Get("TU_NGAY"),
                DEN_NGAY = Get("DEN_NGAY").NullIfEmpty(), MA_CSKCB = Get("MA_CSKCB"),
                NguoiTao = user, NgayTao = DateTime.UtcNow
            };
            if (string.IsNullOrEmpty(item.MA_KHOA)) continue;
            _db.DmBoPhanChuyenMons.Add(item); added++;
        }
        await _db.SaveChangesAsync();
        return (added, 0);
    }

    public XLWorkbook ExportMau01ToExcel(List<DmBoPhanChuyenMon> data)
    {
        var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("MAU_01_BoPhanChuyenMon");
        string[] headers = ["STT","MA_KHOA","TEN_KHOA","BAN_KHAM","GIUONG_PD","GIUONG_TK","GIUONG_HSTC","GIUONG_HSCC","TU_NGAY","DEN_NGAY","MA_CSKCB"];
        WriteExcelHeaders(ws, headers);
        for (int i = 0; i < data.Count; i++)
        {
            var d = data[i]; int r = i + 2;
            ws.Cell(r,1).Value = d.STT;             ws.Cell(r,2).Value = d.MA_KHOA;
            ws.Cell(r,3).Value = d.TEN_KHOA;        ws.Cell(r,4).Value = d.BAN_KHAM ?? "";
            ws.Cell(r,5).Value = d.GIUONG_PD ?? ""; ws.Cell(r,6).Value = d.GIUONG_TK ?? "";
            ws.Cell(r,7).Value = d.GIUONG_HSTC ?? "";ws.Cell(r,8).Value = d.GIUONG_HSCC ?? "";
            ws.Cell(r,9).Value = d.TU_NGAY;          ws.Cell(r,10).Value = d.DEN_NGAY ?? "";
            ws.Cell(r,11).Value = d.MA_CSKCB;
        }
        ws.Columns().AdjustToContents();
        return wb;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // MAU_02 — Nhân lực KCB
    // ═══════════════════════════════════════════════════════════════════════

    public Task<List<DmNhanLucKCB>> GetMau02Async()
        => _db.DmNhanLucKCBs.OrderBy(x => x.STT).ToListAsync();

    public async Task<DmNhanLucKCB?> GetMau02ByIdAsync(int id) => await _db.DmNhanLucKCBs.FindAsync(id);

    public async Task<int> CreateMau02Async(DmNhanLucKCB item, string user)
    { item.NgayTao = DateTime.UtcNow; item.NguoiTao = user; _db.DmNhanLucKCBs.Add(item); await _db.SaveChangesAsync(); return item.Id; }

    public async Task UpdateMau02Async(DmNhanLucKCB item, string user)
    { item.NgaySua = DateTime.UtcNow; item.NguoiSua = user; _db.DmNhanLucKCBs.Update(item); await _db.SaveChangesAsync(); }

    public async Task DeleteMau02Async(int id)
    { var e = await _db.DmNhanLucKCBs.FindAsync(id); if (e != null) { _db.DmNhanLucKCBs.Remove(e); await _db.SaveChangesAsync(); } }

    public async Task<(int added, int skipped)> ImportMau02FromXmlAsync(Stream xmlStream, string user)
    {
        var doc = XDocument.Load(xmlStream);
        var items = doc.Descendants("DMNHANLUCKBCB").Select(x => new DmNhanLucKCB
        {
            STT = int.TryParse(x.Element("STT")?.Value, out var s) ? s : 0,
            MA_KHOA = x.Element("MA_KHOA")?.Value ?? "", TEN_KHOA = x.Element("TEN_KHOA")?.Value ?? "",
            HO_TEN = x.Element("HO_TEN")?.Value ?? "", GIOI_TINH = x.Element("GIOI_TINH")?.Value.NullIfEmpty(),
            SO_DINH_DANH = x.Element("SO_DINH_DANH")?.Value.NullIfEmpty(), CHUCDANH_NN = x.Element("CHUCDANH_NN")?.Value.NullIfEmpty(),
            VI_TRI = x.Element("VI_TRI")?.Value.NullIfEmpty(), MACCHN = x.Element("MACCHN")?.Value.NullIfEmpty(),
            NGAYCAP_CCHN = x.Element("NGAYCAP_CCHN")?.Value.NullIfEmpty(), NOICAP_CCHN = x.Element("NOICAP_CCHN")?.Value.NullIfEmpty(),
            PHAMVI_CM = x.Element("PHAMVI_CM")?.Value.NullIfEmpty(), PHAMVI_CMBS = x.Element("PHAMVI_CMBS")?.Value.NullIfEmpty(),
            DVKT_KHAC = x.Element("DVKT_KHAC")?.Value.NullIfEmpty(), VB_PHANCONG = x.Element("VB_PHANCONG")?.Value.NullIfEmpty(),
            THOIGIAN_DK = x.Element("THOIGIAN_DK")?.Value.NullIfEmpty(), THOIGIAN_NGAY = x.Element("THOIGIAN_NGAY")?.Value.NullIfEmpty(),
            THOIGIAN_TUAN = x.Element("THOIGIAN_TUAN")?.Value.NullIfEmpty(), CSKCB_KHAC = x.Element("CSKCB_KHAC")?.Value.NullIfEmpty(),
            CSKCB_CGKT = x.Element("CSKCB_CGKT")?.Value.NullIfEmpty(), QD_CGKT = x.Element("QD_CGKT")?.Value.NullIfEmpty(),
            TU_NGAY = x.Element("TU_NGAY")?.Value ?? "", DEN_NGAY = x.Element("DEN_NGAY")?.Value.NullIfEmpty(),
            MA_CSKCB = x.Element("MA_CSKCB")?.Value ?? "", NguoiTao = user, NgayTao = DateTime.UtcNow
        }).ToList();
        _db.DmNhanLucKCBs.AddRange(items);
        await _db.SaveChangesAsync();
        return (items.Count, 0);
    }

    public async Task<(int added, int skipped)> ImportMau02FromExcelAsync(Stream excelStream, string user)
    {
        using var wb = new XLWorkbook(excelStream);
        var ws = wb.Worksheets.First();
        var headers = ws.Row(1).Cells().Select(c => c.GetString().Trim().ToUpper()).ToList();
        int added = 0;
        for (int r = 2; r <= (ws.LastRowUsed()?.RowNumber() ?? 1); r++)
        {
            var row = ws.Row(r);
            string Get(string col) => GetCell(row, headers, col);
            var item = new DmNhanLucKCB
            {
                STT = int.TryParse(Get("STT"), out var s) ? s : 0,
                MA_KHOA = Get("MA_KHOA"), TEN_KHOA = Get("TEN_KHOA"), HO_TEN = Get("HO_TEN"),
                GIOI_TINH = Get("GIOI_TINH").NullIfEmpty(), SO_DINH_DANH = Get("SO_DINH_DANH").NullIfEmpty(),
                CHUCDANH_NN = Get("CHUCDANH_NN").NullIfEmpty(), VI_TRI = Get("VI_TRI").NullIfEmpty(),
                MACCHN = Get("MACCHN").NullIfEmpty(), NGAYCAP_CCHN = Get("NGAYCAP_CCHN").NullIfEmpty(),
                NOICAP_CCHN = Get("NOICAP_CCHN").NullIfEmpty(), PHAMVI_CM = Get("PHAMVI_CM").NullIfEmpty(),
                PHAMVI_CMBS = Get("PHAMVI_CMBS").NullIfEmpty(), DVKT_KHAC = Get("DVKT_KHAC").NullIfEmpty(),
                VB_PHANCONG = Get("VB_PHANCONG").NullIfEmpty(), THOIGIAN_DK = Get("THOIGIAN_DK").NullIfEmpty(),
                THOIGIAN_NGAY = Get("THOIGIAN_NGAY").NullIfEmpty(), THOIGIAN_TUAN = Get("THOIGIAN_TUAN").NullIfEmpty(),
                CSKCB_KHAC = Get("CSKCB_KHAC").NullIfEmpty(), CSKCB_CGKT = Get("CSKCB_CGKT").NullIfEmpty(),
                QD_CGKT = Get("QD_CGKT").NullIfEmpty(), TU_NGAY = Get("TU_NGAY"),
                DEN_NGAY = Get("DEN_NGAY").NullIfEmpty(), MA_CSKCB = Get("MA_CSKCB"),
                NguoiTao = user, NgayTao = DateTime.UtcNow
            };
            if (string.IsNullOrEmpty(item.HO_TEN)) continue;
            _db.DmNhanLucKCBs.Add(item); added++;
        }
        await _db.SaveChangesAsync();
        return (added, 0);
    }

    public XLWorkbook ExportMau02ToExcel(List<DmNhanLucKCB> data)
    {
        var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("MAU_02_NhanLucKCB");
        string[] hs = ["STT","MA_KHOA","TEN_KHOA","HO_TEN","GIOI_TINH","SO_DINH_DANH","CHUCDANH_NN","VI_TRI","MACCHN","NGAYCAP_CCHN","NOICAP_CCHN","PHAMVI_CM","PHAMVI_CMBS","DVKT_KHAC","VB_PHANCONG","THOIGIAN_DK","THOIGIAN_NGAY","THOIGIAN_TUAN","CSKCB_KHAC","CSKCB_CGKT","QD_CGKT","TU_NGAY","DEN_NGAY","MA_CSKCB"];
        WriteExcelHeaders(ws, hs);
        for (int i = 0; i < data.Count; i++)
        {
            var d = data[i]; int r = i + 2;
            object[] vals = [d.STT,d.MA_KHOA,d.TEN_KHOA,d.HO_TEN,d.GIOI_TINH??"",d.SO_DINH_DANH??"",d.CHUCDANH_NN??"",d.VI_TRI??"",d.MACCHN??"",d.NGAYCAP_CCHN??"",d.NOICAP_CCHN??"",d.PHAMVI_CM??"",d.PHAMVI_CMBS??"",d.DVKT_KHAC??"",d.VB_PHANCONG??"",d.THOIGIAN_DK??"",d.THOIGIAN_NGAY??"",d.THOIGIAN_TUAN??"",d.CSKCB_KHAC??"",d.CSKCB_CGKT??"",d.QD_CGKT??"",d.TU_NGAY,d.DEN_NGAY??"",d.MA_CSKCB];
            for (int c = 0; c < vals.Length; c++) ws.Cell(r, c + 1).Value = XLCellValue.FromObject(vals[c]);
        }
        ws.Columns().AdjustToContents();
        return wb;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // MAU_03 — Thuốc / Chế phẩm máu
    // ═══════════════════════════════════════════════════════════════════════

    public Task<List<DmThuocChePhamMau>> GetMau03Async()
        => _db.DmThuocChePhamMaus.OrderBy(x => x.STT).ToListAsync();

    public async Task<DmThuocChePhamMau?> GetMau03ByIdAsync(int id) => await _db.DmThuocChePhamMaus.FindAsync(id);

    public async Task<int> CreateMau03Async(DmThuocChePhamMau item, string user)
    { item.NgayTao = DateTime.UtcNow; item.NguoiTao = user; _db.DmThuocChePhamMaus.Add(item); await _db.SaveChangesAsync(); return item.Id; }

    public async Task UpdateMau03Async(DmThuocChePhamMau item, string user)
    { item.NgaySua = DateTime.UtcNow; item.NguoiSua = user; _db.DmThuocChePhamMaus.Update(item); await _db.SaveChangesAsync(); }

    public async Task DeleteMau03Async(int id)
    { var e = await _db.DmThuocChePhamMaus.FindAsync(id); if (e != null) { _db.DmThuocChePhamMaus.Remove(e); await _db.SaveChangesAsync(); } }

    public async Task<(int added, int skipped)> ImportMau03FromXmlAsync(Stream xmlStream, string user)
    {
        var doc = XDocument.Load(xmlStream);
        var items = doc.Descendants("DMTHUOCMAUCHEPHAMMAU").Select(x => new DmThuocChePhamMau
        {
            STT = int.TryParse(x.Element("STT")?.Value, out var s) ? s : 0,
            MA_THUOC = x.Element("MA_THUOC")?.Value ?? "", TEN_HOAT_CHAT = x.Element("TEN_HOAT_CHAT")?.Value ?? "",
            TEN_THUOC = x.Element("TEN_THUOC")?.Value ?? "", DON_VI_TINH = x.Element("DON_VI_TINH")?.Value.NullIfEmpty(),
            HAM_LUONG = x.Element("HAM_LUONG")?.Value.NullIfEmpty(), DUONG_DUNG = x.Element("DUONG_DUNG")?.Value.NullIfEmpty(),
            MA_DUONG_DUNG = x.Element("MA_DUONG_DUNG")?.Value.NullIfEmpty(), DANG_BAO_CHE = x.Element("DANG_BAO_CHE")?.Value.NullIfEmpty(),
            SO_DANG_KY = x.Element("SO_DANG_KY")?.Value.NullIfEmpty(), SO_LUONG = x.Element("SO_LUONG")?.Value.NullIfEmpty(),
            DON_GIA = x.Element("DON_GIA")?.Value.NullIfEmpty(), DON_GIA_BH = x.Element("DON_GIA_BH")?.Value.NullIfEmpty(),
            QUY_CACH = x.Element("QUY_CACH")?.Value.NullIfEmpty(), NHA_SX = x.Element("NHA_SX")?.Value.NullIfEmpty(),
            NUOC_SX = x.Element("NUOC_SX")?.Value.NullIfEmpty(), NHA_THAU = x.Element("NHA_THAU")?.Value.NullIfEmpty(),
            TT_THAU = x.Element("TT_THAU")?.Value.NullIfEmpty(), TU_NGAY_HD = x.Element("TU_NGAY_HD")?.Value.NullIfEmpty(),
            DEN_NGAY_HD = x.Element("DEN_NGAY_HD")?.Value.NullIfEmpty(), MA_CSKCB = x.Element("MA_CSKCB")?.Value ?? "",
            LOAI_THUOC = x.Element("LOAI_THUOC")?.Value.NullIfEmpty(), LOAI_THAU = x.Element("LOAI_THAU")?.Value.NullIfEmpty(),
            HT_THAU = x.Element("HT_THAU")?.Value.NullIfEmpty(), MA_DVKT = x.Element("MA_DVKT")?.Value.NullIfEmpty(),
            TCCL = x.Element("TCCL")?.Value.NullIfEmpty(), BO_PHAN_VT = x.Element("BO_PHAN_VT")?.Value.NullIfEmpty(),
            TEN_KHOA_HOC = x.Element("TEN_KHOA_HOC")?.Value.NullIfEmpty(), NGUON_GOC = x.Element("NGUON_GOC")?.Value.NullIfEmpty(),
            PP_CHEBIEN = x.Element("PP_CHEBIEN")?.Value.NullIfEmpty(), MA_DL_NHAP = x.Element("MA_DL_NHAP")?.Value.NullIfEmpty(),
            MA_DL_CB = x.Element("MA_DL_CB")?.Value.NullIfEmpty(), TLHH_CB = x.Element("TLHH_CB")?.Value.NullIfEmpty(),
            TLHH_BQ = x.Element("TLHH_BQ")?.Value.NullIfEmpty(), MA_CSKCB_THUOC = x.Element("MA_CSKCB_THUOC")?.Value.NullIfEmpty(),
            TU_NGAY = x.Element("TU_NGAY")?.Value ?? "", DEN_NGAY = x.Element("DEN_NGAY")?.Value.NullIfEmpty(),
            NguoiTao = user, NgayTao = DateTime.UtcNow
        }).ToList();
        _db.DmThuocChePhamMaus.AddRange(items);
        await _db.SaveChangesAsync();
        return (items.Count, 0);
    }

    public async Task<(int added, int skipped)> ImportMau03FromExcelAsync(Stream excelStream, string user)
    {
        using var wb = new XLWorkbook(excelStream);
        var ws = wb.Worksheets.First();
        var headers = ws.Row(1).Cells().Select(c => c.GetString().Trim().ToUpper()).ToList();
        int added = 0;
        for (int r = 2; r <= (ws.LastRowUsed()?.RowNumber() ?? 1); r++)
        {
            var row = ws.Row(r);
            string Get(string col) => GetCell(row, headers, col);
            var item = new DmThuocChePhamMau
            {
                STT = int.TryParse(Get("STT"), out var s) ? s : 0,
                MA_THUOC = Get("MA_THUOC"), TEN_HOAT_CHAT = Get("TEN_HOAT_CHAT"), TEN_THUOC = Get("TEN_THUOC"),
                DON_VI_TINH = Get("DON_VI_TINH").NullIfEmpty(), HAM_LUONG = Get("HAM_LUONG").NullIfEmpty(),
                DUONG_DUNG = Get("DUONG_DUNG").NullIfEmpty(), MA_DUONG_DUNG = Get("MA_DUONG_DUNG").NullIfEmpty(),
                DANG_BAO_CHE = Get("DANG_BAO_CHE").NullIfEmpty(), SO_DANG_KY = Get("SO_DANG_KY").NullIfEmpty(),
                SO_LUONG = Get("SO_LUONG").NullIfEmpty(), DON_GIA = Get("DON_GIA").NullIfEmpty(),
                DON_GIA_BH = Get("DON_GIA_BH").NullIfEmpty(), QUY_CACH = Get("QUY_CACH").NullIfEmpty(),
                NHA_SX = Get("NHA_SX").NullIfEmpty(), NUOC_SX = Get("NUOC_SX").NullIfEmpty(),
                NHA_THAU = Get("NHA_THAU").NullIfEmpty(), TT_THAU = Get("TT_THAU").NullIfEmpty(),
                TU_NGAY_HD = Get("TU_NGAY_HD").NullIfEmpty(), DEN_NGAY_HD = Get("DEN_NGAY_HD").NullIfEmpty(),
                MA_CSKCB = Get("MA_CSKCB"), LOAI_THUOC = Get("LOAI_THUOC").NullIfEmpty(),
                LOAI_THAU = Get("LOAI_THAU").NullIfEmpty(), HT_THAU = Get("HT_THAU").NullIfEmpty(),
                MA_DVKT = Get("MA_DVKT").NullIfEmpty(), TCCL = Get("TCCL").NullIfEmpty(),
                BO_PHAN_VT = Get("BO_PHAN_VT").NullIfEmpty(), TEN_KHOA_HOC = Get("TEN_KHOA_HOC").NullIfEmpty(),
                NGUON_GOC = Get("NGUON_GOC").NullIfEmpty(), PP_CHEBIEN = Get("PP_CHEBIEN").NullIfEmpty(),
                MA_DL_NHAP = Get("MA_DL_NHAP").NullIfEmpty(), MA_DL_CB = Get("MA_DL_CB").NullIfEmpty(),
                TLHH_CB = Get("TLHH_CB").NullIfEmpty(), TLHH_BQ = Get("TLHH_BQ").NullIfEmpty(),
                MA_CSKCB_THUOC = Get("MA_CSKCB_THUOC").NullIfEmpty(),
                TU_NGAY = Get("TU_NGAY"), DEN_NGAY = Get("DEN_NGAY").NullIfEmpty(),
                NguoiTao = user, NgayTao = DateTime.UtcNow
            };
            if (string.IsNullOrEmpty(item.MA_THUOC)) continue;
            _db.DmThuocChePhamMaus.Add(item); added++;
        }
        await _db.SaveChangesAsync();
        return (added, 0);
    }

    public XLWorkbook ExportMau03ToExcel(List<DmThuocChePhamMau> data)
    {
        var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("MAU_03_Thuoc");
        string[] hs = ["STT","MA_THUOC","TEN_HOAT_CHAT","TEN_THUOC","DON_VI_TINH","HAM_LUONG","DUONG_DUNG","MA_DUONG_DUNG","DANG_BAO_CHE","SO_DANG_KY","SO_LUONG","DON_GIA","DON_GIA_BH","QUY_CACH","NHA_SX","NUOC_SX","NHA_THAU","TT_THAU","TU_NGAY_HD","DEN_NGAY_HD","MA_CSKCB","LOAI_THUOC","LOAI_THAU","HT_THAU","MA_DVKT","TCCL","BO_PHAN_VT","TEN_KHOA_HOC","NGUON_GOC","PP_CHEBIEN","MA_DL_NHAP","MA_DL_CB","TLHH_CB","TLHH_BQ","MA_CSKCB_THUOC","TU_NGAY","DEN_NGAY"];
        WriteExcelHeaders(ws, hs);
        for (int i = 0; i < data.Count; i++)
        {
            var d = data[i]; int r = i + 2;
            object[] vals = [d.STT,d.MA_THUOC,d.TEN_HOAT_CHAT,d.TEN_THUOC,d.DON_VI_TINH??"",d.HAM_LUONG??"",d.DUONG_DUNG??"",d.MA_DUONG_DUNG??"",d.DANG_BAO_CHE??"",d.SO_DANG_KY??"",d.SO_LUONG??"",d.DON_GIA??"",d.DON_GIA_BH??"",d.QUY_CACH??"",d.NHA_SX??"",d.NUOC_SX??"",d.NHA_THAU??"",d.TT_THAU??"",d.TU_NGAY_HD??"",d.DEN_NGAY_HD??"",d.MA_CSKCB,d.LOAI_THUOC??"",d.LOAI_THAU??"",d.HT_THAU??"",d.MA_DVKT??"",d.TCCL??"",d.BO_PHAN_VT??"",d.TEN_KHOA_HOC??"",d.NGUON_GOC??"",d.PP_CHEBIEN??"",d.MA_DL_NHAP??"",d.MA_DL_CB??"",d.TLHH_CB??"",d.TLHH_BQ??"",d.MA_CSKCB_THUOC??"",d.TU_NGAY,d.DEN_NGAY??""];
            for (int c = 0; c < vals.Length; c++) ws.Cell(r, c + 1).Value = XLCellValue.FromObject(vals[c]);
        }
        ws.Columns().AdjustToContents();
        return wb;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // MAU_04 — Trang thiết bị y tế
    // ═══════════════════════════════════════════════════════════════════════

    public Task<List<DmTrangThietBiYT>> GetMau04Async()
        => _db.DmTrangThietBiYTs.OrderBy(x => x.STT).ToListAsync();

    public async Task<DmTrangThietBiYT?> GetMau04ByIdAsync(int id) => await _db.DmTrangThietBiYTs.FindAsync(id);

    public async Task<int> CreateMau04Async(DmTrangThietBiYT item, string user)
    { item.NgayTao = DateTime.UtcNow; item.NguoiTao = user; _db.DmTrangThietBiYTs.Add(item); await _db.SaveChangesAsync(); return item.Id; }

    public async Task UpdateMau04Async(DmTrangThietBiYT item, string user)
    { item.NgaySua = DateTime.UtcNow; item.NguoiSua = user; _db.DmTrangThietBiYTs.Update(item); await _db.SaveChangesAsync(); }

    public async Task DeleteMau04Async(int id)
    { var e = await _db.DmTrangThietBiYTs.FindAsync(id); if (e != null) { _db.DmTrangThietBiYTs.Remove(e); await _db.SaveChangesAsync(); } }

    public async Task<(int added, int skipped)> ImportMau04FromXmlAsync(Stream xmlStream, string user)
    {
        var doc = XDocument.Load(xmlStream);
        var items = doc.Descendants("DM_TBYT").Select(x => new DmTrangThietBiYT
        {
            STT = int.TryParse(x.Element("STT")?.Value, out var s) ? s : 0,
            MA_VAT_TU = x.Element("MA_VAT_TU")?.Value ?? "", NHOM_VAT_TU = x.Element("NHOM_VAT_TU")?.Value.NullIfEmpty(),
            TEN_VAT_TU = x.Element("TEN_VAT_TU")?.Value ?? "", MA_HIEU = x.Element("MA_HIEU")?.Value.NullIfEmpty(),
            SO_LUU_HANH = x.Element("SO_LUU_HANH")?.Value.NullIfEmpty(), TINHNANG_KT = x.Element("TINHNANG_KT")?.Value.NullIfEmpty(),
            QUY_CACH = x.Element("QUY_CACH")?.Value.NullIfEmpty(), HANG_SX = x.Element("HANG_SX")?.Value.NullIfEmpty(),
            NUOC_SX = x.Element("NUOC_SX")?.Value.NullIfEmpty(), DON_VI_TINH = x.Element("DON_VI_TINH")?.Value.NullIfEmpty(),
            DON_GIA = x.Element("DON_GIA")?.Value.NullIfEmpty(), DON_GIA_BH = x.Element("DON_GIA_BH")?.Value.NullIfEmpty(),
            TYLE_TT_BH = x.Element("TYLE_TT_BH")?.Value.NullIfEmpty(), SO_LUONG = x.Element("SO_LUONG")?.Value.NullIfEmpty(),
            DINH_MUC = x.Element("DINH_MUC")?.Value.NullIfEmpty(), NHA_THAU = x.Element("NHA_THAU")?.Value.NullIfEmpty(),
            TT_THAU = x.Element("TT_THAU")?.Value.NullIfEmpty(), TU_NGAY_HD = x.Element("TU_NGAY_HD")?.Value.NullIfEmpty(),
            DEN_NGAY_HD = x.Element("DEN_NGAY_HD")?.Value.NullIfEmpty(), MA_CSKCB = x.Element("MA_CSKCB")?.Value ?? "",
            LOAI_THAU = x.Element("LOAI_THAU")?.Value.NullIfEmpty(), HT_THAU = x.Element("HT_THAU")?.Value.NullIfEmpty(),
            MA_CSKCB_TBYT = x.Element("MA_CSKCB_TBYT")?.Value.NullIfEmpty(),
            TU_NGAY = x.Element("TU_NGAY")?.Value ?? "", DEN_NGAY = x.Element("DEN_NGAY")?.Value.NullIfEmpty(),
            NguoiTao = user, NgayTao = DateTime.UtcNow
        }).ToList();
        _db.DmTrangThietBiYTs.AddRange(items);
        await _db.SaveChangesAsync();
        return (items.Count, 0);
    }

    public async Task<(int added, int skipped)> ImportMau04FromExcelAsync(Stream excelStream, string user)
    {
        using var wb = new XLWorkbook(excelStream);
        var ws = wb.Worksheets.First();
        var headers = ws.Row(1).Cells().Select(c => c.GetString().Trim().ToUpper()).ToList();
        int added = 0;
        for (int r = 2; r <= (ws.LastRowUsed()?.RowNumber() ?? 1); r++)
        {
            var row = ws.Row(r);
            string Get(string col) => GetCell(row, headers, col);
            var item = new DmTrangThietBiYT
            {
                STT = int.TryParse(Get("STT"), out var s) ? s : 0,
                MA_VAT_TU = Get("MA_VAT_TU"), NHOM_VAT_TU = Get("NHOM_VAT_TU").NullIfEmpty(),
                TEN_VAT_TU = Get("TEN_VAT_TU"), MA_HIEU = Get("MA_HIEU").NullIfEmpty(),
                SO_LUU_HANH = Get("SO_LUU_HANH").NullIfEmpty(), TINHNANG_KT = Get("TINHNANG_KT").NullIfEmpty(),
                QUY_CACH = Get("QUY_CACH").NullIfEmpty(), HANG_SX = Get("HANG_SX").NullIfEmpty(),
                NUOC_SX = Get("NUOC_SX").NullIfEmpty(), DON_VI_TINH = Get("DON_VI_TINH").NullIfEmpty(),
                DON_GIA = Get("DON_GIA").NullIfEmpty(), DON_GIA_BH = Get("DON_GIA_BH").NullIfEmpty(),
                TYLE_TT_BH = Get("TYLE_TT_BH").NullIfEmpty(), SO_LUONG = Get("SO_LUONG").NullIfEmpty(),
                DINH_MUC = Get("DINH_MUC").NullIfEmpty(), NHA_THAU = Get("NHA_THAU").NullIfEmpty(),
                TT_THAU = Get("TT_THAU").NullIfEmpty(), TU_NGAY_HD = Get("TU_NGAY_HD").NullIfEmpty(),
                DEN_NGAY_HD = Get("DEN_NGAY_HD").NullIfEmpty(), MA_CSKCB = Get("MA_CSKCB"),
                LOAI_THAU = Get("LOAI_THAU").NullIfEmpty(), HT_THAU = Get("HT_THAU").NullIfEmpty(),
                MA_CSKCB_TBYT = Get("MA_CSKCB_TBYT").NullIfEmpty(),
                TU_NGAY = Get("TU_NGAY"), DEN_NGAY = Get("DEN_NGAY").NullIfEmpty(),
                NguoiTao = user, NgayTao = DateTime.UtcNow
            };
            if (string.IsNullOrEmpty(item.MA_VAT_TU)) continue;
            _db.DmTrangThietBiYTs.Add(item); added++;
        }
        await _db.SaveChangesAsync();
        return (added, 0);
    }

    public XLWorkbook ExportMau04ToExcel(List<DmTrangThietBiYT> data)
    {
        var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("MAU_04_TBYT");
        string[] hs = ["STT","MA_VAT_TU","NHOM_VAT_TU","TEN_VAT_TU","MA_HIEU","SO_LUU_HANH","TINHNANG_KT","QUY_CACH","HANG_SX","NUOC_SX","DON_VI_TINH","DON_GIA","DON_GIA_BH","TYLE_TT_BH","SO_LUONG","DINH_MUC","NHA_THAU","TT_THAU","TU_NGAY_HD","DEN_NGAY_HD","MA_CSKCB","LOAI_THAU","HT_THAU","MA_CSKCB_TBYT","TU_NGAY","DEN_NGAY"];
        WriteExcelHeaders(ws, hs);
        for (int i = 0; i < data.Count; i++)
        {
            var d = data[i]; int r = i + 2;
            object[] vals = [d.STT,d.MA_VAT_TU,d.NHOM_VAT_TU??"",d.TEN_VAT_TU,d.MA_HIEU??"",d.SO_LUU_HANH??"",d.TINHNANG_KT??"",d.QUY_CACH??"",d.HANG_SX??"",d.NUOC_SX??"",d.DON_VI_TINH??"",d.DON_GIA??"",d.DON_GIA_BH??"",d.TYLE_TT_BH??"",d.SO_LUONG??"",d.DINH_MUC??"",d.NHA_THAU??"",d.TT_THAU??"",d.TU_NGAY_HD??"",d.DEN_NGAY_HD??"",d.MA_CSKCB,d.LOAI_THAU??"",d.HT_THAU??"",d.MA_CSKCB_TBYT??"",d.TU_NGAY,d.DEN_NGAY??""];
            for (int c = 0; c < vals.Length; c++) ws.Cell(r, c + 1).Value = XLCellValue.FromObject(vals[c]);
        }
        ws.Columns().AdjustToContents();
        return wb;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // MAU_05 — Dịch vụ KCB
    // ═══════════════════════════════════════════════════════════════════════

    public Task<List<DmDichVuKCB>> GetMau05Async()
        => _db.DmDichVuKCBs.Include(x => x.ThuocPXItems).OrderBy(x => x.STT).ToListAsync();

    public async Task<DmDichVuKCB?> GetMau05ByIdAsync(int id)
        => await _db.DmDichVuKCBs.Include(x => x.ThuocPXItems).FirstOrDefaultAsync(x => x.Id == id);

    public async Task<int> CreateMau05Async(DmDichVuKCB item, string user)
    { item.NgayTao = DateTime.UtcNow; item.NguoiTao = user; _db.DmDichVuKCBs.Add(item); await _db.SaveChangesAsync(); return item.Id; }

    public async Task UpdateMau05Async(DmDichVuKCB item, string user)
    { item.NgaySua = DateTime.UtcNow; item.NguoiSua = user; _db.DmDichVuKCBs.Update(item); await _db.SaveChangesAsync(); }

    public async Task DeleteMau05Async(int id)
    { var e = await _db.DmDichVuKCBs.FindAsync(id); if (e != null) { _db.DmDichVuKCBs.Remove(e); await _db.SaveChangesAsync(); } }

    public async Task<(int added, int skipped)> ImportMau05FromXmlAsync(Stream xmlStream, string user)
    {
        var doc = XDocument.Load(xmlStream);
        var items = doc.Descendants("DMDICHVUKBCB").Select(x => new DmDichVuKCB
        {
            STT = int.TryParse(x.Element("STT")?.Value, out var s) ? s : 0,
            MA_DICH_VU = x.Element("MA_DICH_VU")?.Value ?? "", TEN_DICH_VU = x.Element("TEN_DICH_VU")?.Value ?? "",
            TEN_DVKT_GIA = x.Element("TEN_DVKT_GIA")?.Value.NullIfEmpty(), DON_GIA = x.Element("DON_GIA")?.Value.NullIfEmpty(),
            QUY_TRINH = x.Element("QUY_TRINH")?.Value.NullIfEmpty(), SO_LUONG_CGKT = x.Element("SO_LUONG_CGKT")?.Value.NullIfEmpty(),
            CSKCB_CGKT = x.Element("CSKCB_CGKT")?.Value.NullIfEmpty(), CSKCB_CLS = x.Element("CSKCB_CLS")?.Value.NullIfEmpty(),
            QD_DVKT = x.Element("QD_DVKT")?.Value.NullIfEmpty(), QD_PD_GIA = x.Element("QD_PD_GIA")?.Value.NullIfEmpty(),
            GHI_CHU = x.Element("GHI_CHU")?.Value.NullIfEmpty(), TU_NGAY = x.Element("TU_NGAY")?.Value ?? "",
            DEN_NGAY = x.Element("DEN_NGAY")?.Value.NullIfEmpty(), MA_CSKCB = x.Element("MA_CSKCB")?.Value ?? "",
            GIA_THANH_TOAN = x.Element("GIA_THANH_TOAN")?.Value.NullIfEmpty(), NguoiTao = user, NgayTao = DateTime.UtcNow,
            ThuocPXItems = x.Element("DS_THUOCPX")?.Descendants("TT_THUOCPX").Select(t => new DmDichVuKCBThuocPX
            {
                STT = int.TryParse(t.Element("STT")?.Value, out var ts) ? ts : 0,
                MA_THUOC = t.Element("MA_THUOC")?.Value ?? "", TEN_THUOC = t.Element("TEN_THUOC")?.Value.NullIfEmpty(),
                SO_DANG_KY = t.Element("SO_DANG_KY")?.Value.NullIfEmpty(), DON_VI_TINH = t.Element("DON_VI_TINH")?.Value.NullIfEmpty(),
                TT_THAU = t.Element("TT_THAU")?.Value.NullIfEmpty(), DON_GIA_THUOC = t.Element("DON_GIA_THUOC")?.Value.NullIfEmpty(),
                DM_NSX_CDD = t.Element("DM_NSX_CDD")?.Value.NullIfEmpty(), DM_THUCTE_CDD = t.Element("DM_THUCTE_CDD")?.Value.NullIfEmpty(),
                LIEU_BQ_PX = t.Element("LIEU_BQ_PX")?.Value.NullIfEmpty(), TL_THUCTE_BQ_PX = t.Element("TL_THUCTE_BQ_PX")?.Value.NullIfEmpty(),
                THANH_TIEN_THUOC = t.Element("THANH_TIEN_THUOC")?.Value.NullIfEmpty()
            }).ToList() ?? []
        }).ToList();
        _db.DmDichVuKCBs.AddRange(items);
        await _db.SaveChangesAsync();
        return (items.Count, 0);
    }

    public async Task<(int added, int skipped)> ImportMau05FromExcelAsync(Stream excelStream, string user)
    {
        using var wb = new XLWorkbook(excelStream);
        var ws = wb.Worksheets.First();
        var headers = ws.Row(1).Cells().Select(c => c.GetString().Trim().ToUpper()).ToList();
        int added = 0;
        for (int r = 2; r <= (ws.LastRowUsed()?.RowNumber() ?? 1); r++)
        {
            var row = ws.Row(r);
            string Get(string col) => GetCell(row, headers, col);
            var item = new DmDichVuKCB
            {
                STT = int.TryParse(Get("STT"), out var s) ? s : 0,
                MA_DICH_VU = Get("MA_DICH_VU"), TEN_DICH_VU = Get("TEN_DICH_VU"),
                TEN_DVKT_GIA = Get("TEN_DVKT_GIA").NullIfEmpty(), DON_GIA = Get("DON_GIA").NullIfEmpty(),
                QUY_TRINH = Get("QUY_TRINH").NullIfEmpty(), SO_LUONG_CGKT = Get("SO_LUONG_CGKT").NullIfEmpty(),
                CSKCB_CGKT = Get("CSKCB_CGKT").NullIfEmpty(), CSKCB_CLS = Get("CSKCB_CLS").NullIfEmpty(),
                QD_DVKT = Get("QD_DVKT").NullIfEmpty(), QD_PD_GIA = Get("QD_PD_GIA").NullIfEmpty(),
                GHI_CHU = Get("GHI_CHU").NullIfEmpty(), TU_NGAY = Get("TU_NGAY"),
                DEN_NGAY = Get("DEN_NGAY").NullIfEmpty(), MA_CSKCB = Get("MA_CSKCB"),
                GIA_THANH_TOAN = Get("GIA_THANH_TOAN").NullIfEmpty(),
                NguoiTao = user, NgayTao = DateTime.UtcNow
            };
            if (string.IsNullOrEmpty(item.MA_DICH_VU)) continue;
            _db.DmDichVuKCBs.Add(item); added++;
        }
        await _db.SaveChangesAsync();
        return (added, 0);
    }

    public XLWorkbook ExportMau05ToExcel(List<DmDichVuKCB> data)
    {
        var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("MAU_05_DichVuKCB");
        string[] hs = ["STT","MA_DICH_VU","TEN_DICH_VU","TEN_DVKT_GIA","DON_GIA","QUY_TRINH","SO_LUONG_CGKT","CSKCB_CGKT","CSKCB_CLS","QD_DVKT","QD_PD_GIA","GHI_CHU","TU_NGAY","DEN_NGAY","MA_CSKCB","GIA_THANH_TOAN"];
        WriteExcelHeaders(ws, hs);
        for (int i = 0; i < data.Count; i++)
        {
            var d = data[i]; int r = i + 2;
            object[] vals = [d.STT,d.MA_DICH_VU,d.TEN_DICH_VU,d.TEN_DVKT_GIA??"",d.DON_GIA??"",d.QUY_TRINH??"",d.SO_LUONG_CGKT??"",d.CSKCB_CGKT??"",d.CSKCB_CLS??"",d.QD_DVKT??"",d.QD_PD_GIA??"",d.GHI_CHU??"",d.TU_NGAY,d.DEN_NGAY??"",d.MA_CSKCB,d.GIA_THANH_TOAN??""];
            for (int c = 0; c < vals.Length; c++) ws.Cell(r, c + 1).Value = XLCellValue.FromObject(vals[c]);
        }
        ws.Columns().AdjustToContents();
        return wb;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // MAU_06 — Thiết bị y tế thực hiện DV
    // ═══════════════════════════════════════════════════════════════════════

    public Task<List<DmThietBiYTThucHienDV>> GetMau06Async()
        => _db.DmThietBiYTThucHienDVs.OrderBy(x => x.STT).ToListAsync();

    public async Task<DmThietBiYTThucHienDV?> GetMau06ByIdAsync(int id) => await _db.DmThietBiYTThucHienDVs.FindAsync(id);

    public async Task<int> CreateMau06Async(DmThietBiYTThucHienDV item, string user)
    { item.NgayTao = DateTime.UtcNow; item.NguoiTao = user; _db.DmThietBiYTThucHienDVs.Add(item); await _db.SaveChangesAsync(); return item.Id; }

    public async Task UpdateMau06Async(DmThietBiYTThucHienDV item, string user)
    { item.NgaySua = DateTime.UtcNow; item.NguoiSua = user; _db.DmThietBiYTThucHienDVs.Update(item); await _db.SaveChangesAsync(); }

    public async Task DeleteMau06Async(int id)
    { var e = await _db.DmThietBiYTThucHienDVs.FindAsync(id); if (e != null) { _db.DmThietBiYTThucHienDVs.Remove(e); await _db.SaveChangesAsync(); } }

    public async Task<(int added, int skipped)> ImportMau06FromXmlAsync(Stream xmlStream, string user)
    {
        var doc = XDocument.Load(xmlStream);
        var items = doc.Descendants("DM_TBYTTHDV").Select(x => new DmThietBiYTThucHienDV
        {
            STT = int.TryParse(x.Element("STT")?.Value, out var s) ? s : 0,
            TEN_TB = x.Element("TEN_TB")?.Value ?? "", KY_HIEU = x.Element("KY_HIEU")?.Value.NullIfEmpty(),
            CONGTY_SX = x.Element("CONGTY_SX")?.Value.NullIfEmpty(), NUOC_SX = x.Element("NUOC_SX")?.Value.NullIfEmpty(),
            NAM_SX = x.Element("NAM_SX")?.Value.NullIfEmpty(), NAM_SD = x.Element("NAM_SD")?.Value.NullIfEmpty(),
            MA_MAY = x.Element("MA_MAY")?.Value.NullIfEmpty(), SO_LUU_HANH = x.Element("SO_LUU_HANH")?.Value.NullIfEmpty(),
            HD_TU = x.Element("HD_TU")?.Value.NullIfEmpty(), HD_DEN = x.Element("HD_DEN")?.Value.NullIfEmpty(),
            TU_NGAY = x.Element("TU_NGAY")?.Value ?? "", DEN_NGAY = x.Element("DEN_NGAY")?.Value.NullIfEmpty(),
            MA_CSKCB = x.Element("MA_CSKCB")?.Value ?? "", NguoiTao = user, NgayTao = DateTime.UtcNow
        }).ToList();
        _db.DmThietBiYTThucHienDVs.AddRange(items);
        await _db.SaveChangesAsync();
        return (items.Count, 0);
    }

    public async Task<(int added, int skipped)> ImportMau06FromExcelAsync(Stream excelStream, string user)
    {
        using var wb = new XLWorkbook(excelStream);
        var ws = wb.Worksheets.First();
        var headers = ws.Row(1).Cells().Select(c => c.GetString().Trim().ToUpper()).ToList();
        int added = 0;
        for (int r = 2; r <= (ws.LastRowUsed()?.RowNumber() ?? 1); r++)
        {
            var row = ws.Row(r);
            string Get(string col) => GetCell(row, headers, col);
            var item = new DmThietBiYTThucHienDV
            {
                STT = int.TryParse(Get("STT"), out var s) ? s : 0,
                TEN_TB = Get("TEN_TB"), KY_HIEU = Get("KY_HIEU").NullIfEmpty(),
                CONGTY_SX = Get("CONGTY_SX").NullIfEmpty(), NUOC_SX = Get("NUOC_SX").NullIfEmpty(),
                NAM_SX = Get("NAM_SX").NullIfEmpty(), NAM_SD = Get("NAM_SD").NullIfEmpty(),
                MA_MAY = Get("MA_MAY").NullIfEmpty(), SO_LUU_HANH = Get("SO_LUU_HANH").NullIfEmpty(),
                HD_TU = Get("HD_TU").NullIfEmpty(), HD_DEN = Get("HD_DEN").NullIfEmpty(),
                TU_NGAY = Get("TU_NGAY"), DEN_NGAY = Get("DEN_NGAY").NullIfEmpty(),
                MA_CSKCB = Get("MA_CSKCB"), NguoiTao = user, NgayTao = DateTime.UtcNow
            };
            if (string.IsNullOrEmpty(item.TEN_TB)) continue;
            _db.DmThietBiYTThucHienDVs.Add(item); added++;
        }
        await _db.SaveChangesAsync();
        return (added, 0);
    }

    public XLWorkbook ExportMau06ToExcel(List<DmThietBiYTThucHienDV> data)
    {
        var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("MAU_06_ThietBiYT_ThucHienDV");
        string[] hs = ["STT","TEN_TB","KY_HIEU","CONGTY_SX","NUOC_SX","NAM_SX","NAM_SD","MA_MAY","SO_LUU_HANH","HD_TU","HD_DEN","TU_NGAY","DEN_NGAY","MA_CSKCB"];
        WriteExcelHeaders(ws, hs);
        for (int i = 0; i < data.Count; i++)
        {
            var d = data[i]; int r = i + 2;
            object[] vals = [d.STT,d.TEN_TB,d.KY_HIEU??"",d.CONGTY_SX??"",d.NUOC_SX??"",d.NAM_SX??"",d.NAM_SD??"",d.MA_MAY??"",d.SO_LUU_HANH??"",d.HD_TU??"",d.HD_DEN??"",d.TU_NGAY,d.DEN_NGAY??"",d.MA_CSKCB];
            for (int c = 0; c < vals.Length; c++) ws.Cell(r, c + 1).Value = XLCellValue.FromObject(vals[c]);
        }
        ws.Columns().AdjustToContents();
        return wb;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // Helpers
    // ═══════════════════════════════════════════════════════════════════════

    private static string GetCell(IXLRow row, List<string> headers, string colName)
    {
        int idx = headers.IndexOf(colName.ToUpper());
        if (idx < 0) return "";
        return row.Cell(idx + 1).GetString().Trim();
    }

    private static void WriteExcelHeaders(IXLWorksheet ws, string[] headers)
    {
        for (int i = 0; i < headers.Length; i++)
        {
            var cell = ws.Cell(1, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromArgb(0x15, 0x65, 0xC0);
            cell.Style.Font.FontColor = XLColor.White;
        }
    }
}

internal static class StringExtensions
{
    public static string? NullIfEmpty(this string? s) => string.IsNullOrWhiteSpace(s) ? null : s;
}
