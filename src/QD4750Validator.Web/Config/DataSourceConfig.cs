namespace FHC.XMLCheckData.Web.Config;

public class DataSourceConfig
{
    public StoredProcedureConfig StoredProcedure { get; set; } = new();
}

public class StoredProcedureConfig
{
    public string ConnectionString      { get; set; } = "";
    public int    CommandTimeoutSeconds { get; set; } = 120;

    /// <summary>Tên Stored Procedure duy nhất — trả về nhiều result sets, mỗi result set = 1 bảng.</summary>
    public string       StoredProcName   { get; set; } = "";

    /// <summary>
    /// Thứ tự ánh xạ result set → bang code.
    /// ResultSetMapping[0] = bang code của result set đầu tiên SP trả về, v.v.
    /// </summary>
    public List<string> ResultSetMapping { get; set; } = [];
}
