namespace FHC.XMLCheckData.Core.Helpers;

public static class DateTimeHelper
{
    /// <summary>Validate yyyymmddHHMM (12 ký tự)</summary>
    public static bool IsValidDateTimeFormat(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        if (value.Length != 12 || !value.All(char.IsDigit)) return false;
        return TryParseDateTimePart(value);
    }

    /// <summary>Validate yyyymmdd (8 ký tự)</summary>
    public static bool IsValidDateFormat(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        if (value.Length != 8 || !value.All(char.IsDigit)) return false;
        return TryParseDatePart(value);
    }

    private static bool TryParseDateTimePart(string v)
    {
        try
        {
            int year  = int.Parse(v[..4]);
            int month = int.Parse(v[4..6]);
            int day   = int.Parse(v[6..8]);
            int hour  = int.Parse(v[8..10]);
            int min   = int.Parse(v[10..12]);
            if (year < 1900 || year > 2100) return false;
            if (month < 0 || month > 12)    return false;
            if (day < 0 || day > 31)        return false;
            if (hour > 23 || min > 59)      return false;
            return true;
        }
        catch { return false; }
    }

    private static bool TryParseDatePart(string v)
    {
        try
        {
            int year  = int.Parse(v[..4]);
            int month = int.Parse(v[4..6]);
            int day   = int.Parse(v[6..8]);
            if (year < 1900 || year > 2100) return false;
            if (month < 1 || month > 12)    return false;
            if (day < 1 || day > 31)        return false;
            return true;
        }
        catch { return false; }
    }

    /// <summary>So sánh 2 giá trị datetime dạng yyyymmddHHMM hoặc yyyymmdd</summary>
    public static int Compare(string? a, string? b)
    {
        if (a == null && b == null) return 0;
        if (a == null) return -1;
        if (b == null) return 1;
        // Chuỗi số → so sánh lexicographic là đúng với format này
        return string.Compare(a.PadRight(12, '0'), b.PadRight(12, '0'), StringComparison.Ordinal);
    }
}
