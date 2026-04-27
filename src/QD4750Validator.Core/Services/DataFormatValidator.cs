using System.Text.RegularExpressions;
using FHC.XMLCheckData.Core.Constants;
using FHC.XMLCheckData.Core.Helpers;
using FHC.XMLCheckData.Core.Interfaces;
using FHC.XMLCheckData.Core.ValidationRules.Base;

namespace FHC.XMLCheckData.Core.Services;

public class DataFormatValidator
{
    public List<FieldError> Validate(NormalizedTable table, List<FieldDefinition> definitions)
    {
        var errors = new List<FieldError>();
        var headerMap = BuildHeaderMap(table.Headers);

        for (int rowIdx = 0; rowIdx < table.Rows.Count; rowIdx++)
        {
            var row = table.Rows[rowIdx];
            int displayRow = rowIdx + 2; // row 1 = header

            foreach (var def in definitions)
            {
                string? value = GetValue(row, def.Name, headerMap);

                var mucDo = def.MucDoMacDinh; // LOI hoặc CANH_BAO theo cấu hình

                // Required
                if (def.IsRequired && string.IsNullOrWhiteSpace(value))
                {
                    errors.Add(MakeError(LoaiKiemTra.DinhDang, MucDo.Loi, displayRow,
                        def.Name, value, "Field bắt buộc không được để trống", LoaiRule.Required));
                    continue;
                }

                if (string.IsNullOrWhiteSpace(value)) continue;

                // MaxLength
                if (def.MaxLength.HasValue && value.Length > def.MaxLength.Value)
                    errors.Add(MakeError(LoaiKiemTra.DinhDang, mucDo, displayRow,
                        def.Name, value, $"Vượt quá độ dài tối đa {def.MaxLength} ký tự (hiện tại: {value.Length})", LoaiRule.MaxLength));

                // DataType
                if (def.DataType == "Number" && !IsNumeric(value))
                    errors.Add(MakeError(LoaiKiemTra.DinhDang, mucDo, displayRow,
                        def.Name, value, "Phải là kiểu số", LoaiRule.DataType));

                // DateTimeFormat yyyymmddHHMM
                if (def.Format == "yyyymmddHHMM" && !DateTimeHelper.IsValidDateTimeFormat(value))
                    errors.Add(MakeError(LoaiKiemTra.DinhDang, mucDo, displayRow,
                        def.Name, value, "Sai định dạng ngày giờ (yêu cầu yyyymmddHHMM, 12 ký tự số)", LoaiRule.DateTimeFormat));

                // DateFormat yyyymmdd
                if (def.Format == "yyyymmdd" && !DateTimeHelper.IsValidDateFormat(value))
                    errors.Add(MakeError(LoaiKiemTra.DinhDang, mucDo, displayRow,
                        def.Name, value, "Sai định dạng ngày (yêu cầu yyyymmdd, 8 ký tự số)", LoaiRule.DateFormat));

                // Custom date format (khác yyyymmdd / yyyymmddHHMM — chỉ check độ dài)
                if (!string.IsNullOrEmpty(def.Format)
                    && def.Format != "yyyymmddHHMM"
                    && def.Format != "yyyymmdd"
                    && value.Length != def.Format.Length)
                    errors.Add(MakeError(LoaiKiemTra.DinhDang, mucDo, displayRow,
                        def.Name, value, $"Sai định dạng (yêu cầu {def.Format}, {def.Format.Length} ký tự)", LoaiRule.DateFormat));

                // AllowedValues
                if (def.AllowedValues.Length > 0 && !def.AllowedValues.Contains(value))
                    errors.Add(MakeError(LoaiKiemTra.DinhDang, mucDo, displayRow,
                        def.Name, value, $"Giá trị không hợp lệ. Cho phép: {string.Join(", ", def.AllowedValues)}", LoaiRule.AllowedValues));

                // Rules phụ trợ
                foreach (var rule in def.Rules)
                    CheckRule(rule, row, headerMap, displayRow, value, errors);
            }
        }

        return errors;
    }

    private void CheckRule(FieldRule rule, Dictionary<string, string?> row,
        Dictionary<string, string> headerMap, int displayRow, string value, List<FieldError> errors)
    {
        switch (rule.RuleType)
        {
            case LoaiRule.CrossField:
            {
                var otherVal = GetValue(row, rule.CompareField, headerMap);
                if (string.IsNullOrWhiteSpace(otherVal)) break;
                int cmp = DateTimeHelper.Compare(value, otherVal);
                bool ok = rule.CompareOperator switch
                {
                    ">="  => cmp >= 0,
                    ">"   => cmp > 0,
                    "<="  => cmp <= 0,
                    "<"   => cmp < 0,
                    _     => true
                };
                if (!ok)
                    errors.Add(MakeError(LoaiKiemTra.DinhDang, rule.MucDo, displayRow,
                        rule.FieldName, value,
                        $"{rule.FieldName} phải {rule.CompareOperator} {rule.CompareField} (giá trị: {otherVal})",
                        LoaiRule.CrossField));
                break;
            }
            case LoaiRule.ConditionalRequired:
            {
                var condVal = GetValue(row, rule.ConditionField, headerMap);
                if (condVal == rule.ConditionValue && string.IsNullOrWhiteSpace(value))
                    errors.Add(MakeError(LoaiKiemTra.DinhDang, MucDo.Loi, displayRow,
                        rule.FieldName, value,
                        $"Bắt buộc khi {rule.ConditionField} = '{rule.ConditionValue}'",
                        LoaiRule.ConditionalRequired));
                break;
            }
            case LoaiRule.Regex:
            {
                if (!string.IsNullOrEmpty(rule.RegexPattern) && !Regex.IsMatch(value, rule.RegexPattern))
                    errors.Add(MakeError(LoaiKiemTra.DinhDang, rule.MucDo, displayRow,
                        rule.FieldName, value, rule.Description, LoaiRule.Regex));
                break;
            }
        }
    }

    private static Dictionary<string, string> BuildHeaderMap(List<string> headers)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var h in headers)
        {
            var key = h.Trim().ToUpperInvariant();
            if (!map.ContainsKey(key)) map[key] = h;
        }
        return map;
    }

    private static string? GetValue(Dictionary<string, string?> row, string fieldName, Dictionary<string, string> headerMap)
    {
        var upper = fieldName.ToUpperInvariant();
        if (headerMap.TryGetValue(upper, out var actualKey) && row.TryGetValue(actualKey, out var val))
            return val;
        if (row.TryGetValue(fieldName, out var val2)) return val2;
        return null;
    }

    private static bool IsNumeric(string v) => double.TryParse(v, out _);

    private static FieldError MakeError(string loai, string mucDo, int dong,
        string field, string? value, string moTa, string quyTac) => new()
    {
        LoaiKiemTra   = loai,
        MucDo         = mucDo,
        SoDong        = dong,
        TenField      = field,
        GiaTriHienTai = value ?? "",
        MoTaLoi       = moTa,
        QuyTac        = quyTac
    };
}
