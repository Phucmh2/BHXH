using FHC.XMLCheckData.Core.Constants;

namespace FHC.XMLCheckData.Core.ValidationRules.Base;

public class FieldRule
{
    public string FieldName       { get; init; } = "";
    public string RuleType        { get; init; } = "";
    public bool   IsRequired      { get; init; }
    public int?   MaxLength       { get; init; }
    public string DataType        { get; init; } = "String"; // "String" | "Number"
    public string DateFormat      { get; init; } = "";       // "yyyymmdd" | "yyyymmddHHMM"
    public string[] AllowedValues { get; init; } = [];
    public string RegexPattern    { get; init; } = "";
    public string Description     { get; init; } = "";
    public string MucDo           { get; init; } = Constants.MucDo.Loi;

    // ConditionalRequired: chỉ bắt buộc khi field khác có giá trị
    public string ConditionField  { get; init; } = "";
    public string ConditionValue  { get; init; } = "";

    // CrossField: so sánh với field khác
    public string CompareField    { get; init; } = "";
    public string CompareOperator { get; init; } = ""; // ">=", ">", "<="
}

public class FieldDefinition
{
    public string   Name          { get; init; } = "";
    public string   DataType      { get; init; } = "String";
    public int?     MaxLength     { get; init; }
    public bool     IsRequired    { get; init; }
    public string   Format        { get; init; } = "";
    public string   Description   { get; init; } = "";
    public string[] AllowedValues { get; init; } = [];
    public List<FieldRule> Rules  { get; init; } = [];
    /// <summary>Mức độ lỗi mặc định áp dụng cho field này (LOI hoặc CANH_BAO)</summary>
    public string   MucDoMacDinh  { get; init; } = Constants.MucDo.Loi;
}

/// <summary>Override cấu hình một field cụ thể — null = dùng giá trị mặc định</summary>
public class FieldOverride
{
    public string    TenField      { get; set; } = "";
    public bool?     IsRequired    { get; set; }
    public string?   DataType      { get; set; }
    public int?      MaxLength     { get; set; }
    public string?   DateFormat    { get; set; }
    public string[]? AllowedValues { get; set; }
    public string?   RegexPattern  { get; set; }
    public string?   MucDo         { get; set; }  // LOI | CANH_BAO
}
