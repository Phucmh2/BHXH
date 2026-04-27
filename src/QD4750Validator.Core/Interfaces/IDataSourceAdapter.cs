namespace FHC.XMLCheckData.Core.Interfaces;

/// <summary>Bảng dữ liệu chuẩn hoá từ bất kỳ nguồn nào</summary>
public class NormalizedTable
{
    public string TenBang  { get; set; } = "";
    public List<string>              Headers { get; set; } = [];
    public List<Dictionary<string, string>> Rows { get; set; } = [];
}

public interface IDataSourceAdapter
{
    /// <summary>Đọc và chuẩn hoá dữ liệu thành danh sách NormalizedTable</summary>
    Task<List<NormalizedTable>> ReadAsync(DataSourceRequest request, CancellationToken ct = default);
}

public class DataSourceRequest
{
    public string   SourceType { get; set; } = ""; // EXCEL | XML | STORED_PROC
    public string?  FilePath   { get; set; }        // cho Excel/XML từ server path
    public Stream?  FileStream { get; set; }        // cho upload stream
    public string?  FileName   { get; set; }
    public string?  TuNgay     { get; set; }        // cho SP: từ ngày
    public string?  DenNgay    { get; set; }        // cho SP: đến ngày
    public string?  MaBV       { get; set; }        // cho SP: mã bệnh viện
}
