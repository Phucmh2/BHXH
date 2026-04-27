using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace FHC.XMLCheckData.Web.Services.GiamDinh;

/// <summary>
/// Triển khai gọi Cổng giám định BHXH theo TT12 (port từ FPT.eXML.Bamboo).
///
/// Flow:
/// 1. <c>LoginAsync</c> → POST {BaseUrl}{LoginEndpoint} form-urlencoded
///    {username, password=MD5(plain)} → JSON {maKetQua, access_token, id_token, expires_in}.
/// 2. <c>GuiAsync</c> → POST {BaseUrl}{path-theo-loaiHs} form-urlencoded
///    {username, loaiHs, maTinh, maCskcb, fileHsBase64[, kyQT]}
///    với headers: accessToken, tokenId, passwordHash=MD5(plain).
/// 3. Phản hồi: JSON {maKetQua, maGiaoDich, thoiGianTiepNhan, thongDiep}.
///    maKetQua="200" → thành công.
/// </summary>
public sealed class GiamDinhBhxhService : IGiamDinhBhxhService
{
    private readonly IOptionsMonitor<BhxhApiSettings>     _opt;
    private readonly ILogger<GiamDinhBhxhService>         _log;
    private readonly SemaphoreSlim                        _loginLock = new(1, 1);

    private string?   _accessToken;
    private string?   _tokenId;
    private DateTime? _tokenExpiresUtc;

    public GiamDinhBhxhService(
        IOptionsMonitor<BhxhApiSettings> opt,
        ILogger<GiamDinhBhxhService> log)
    {
        _opt = opt;
        _log = log;
    }

    private BhxhApiSettings S => _opt.CurrentValue;

    private HttpClient CreateClient()
    {
        var s = S;
        var baseUrl = (s.BaseUrl ?? "").Trim().TrimEnd('/');
        if (string.IsNullOrEmpty(baseUrl)) baseUrl = "https://localhost";
        return new HttpClient
        {
            BaseAddress = new Uri(baseUrl),
            Timeout     = TimeSpan.FromMilliseconds(Math.Max(5_000, s.Timeout)),
        };
    }

    // ─────────────────────────────────────────────────────────────────────
    // Login
    // ─────────────────────────────────────────────────────────────────────
    private async Task<bool> EnsureLoginAsync(CancellationToken ct)
    {
        if (!string.IsNullOrEmpty(_accessToken)
            && (_tokenExpiresUtc is null || _tokenExpiresUtc > DateTime.UtcNow.AddMinutes(1)))
            return true;

        await _loginLock.WaitAsync(ct);
        try
        {
            // Re-check trong critical section
            if (!string.IsNullOrEmpty(_accessToken)
                && (_tokenExpiresUtc is null || _tokenExpiresUtc > DateTime.UtcNow.AddMinutes(1)))
                return true;

            var s = S;
            if (string.IsNullOrWhiteSpace(s.Username))
            {
                _log.LogWarning("BHXH login: Username chưa cấu hình (appsettings BhxhApi:Username).");
                return false;
            }

            var form = new Dictionary<string, string>
            {
                ["username"] = s.Username,
                ["password"] = ToMd5HexLower(s.Password ?? ""),
            };

            using var content = new FormUrlEncodedContent(form);
            content.Headers.ContentType = new MediaTypeHeaderValue("application/x-www-form-urlencoded")
            {
                CharSet = Encoding.UTF8.WebName,
            };

            using var http = CreateClient();
            using var resp = await http.PostAsync(s.LoginEndpoint, content, ct);
            var body = await resp.Content.ReadAsStringAsync(ct);

            if (!TryParseLogin(body, out var maKq, out var access, out var idToken, out var expiresUtc))
            {
                _log.LogWarning("BHXH login: không parse được JSON. HTTP {S}, body={B}", resp.StatusCode, body);
                ResetToken();
                return false;
            }

            if (string.IsNullOrWhiteSpace(idToken) && !string.IsNullOrWhiteSpace(access))
                idToken = access;   // 1 số tài liệu BHXH chỉ trả 1 token

            if (maKq != "200" || string.IsNullOrWhiteSpace(access) || string.IsNullOrWhiteSpace(idToken))
            {
                _log.LogWarning("BHXH login fail: maKetQua={M}, HTTP {S}, body={B}",
                    maKq, resp.StatusCode, body);
                ResetToken();
                return false;
            }

            _accessToken      = access;
            _tokenId          = idToken;
            _tokenExpiresUtc  = expiresUtc;
            _log.LogInformation("BHXH login OK{Exp}",
                expiresUtc.HasValue ? $" (expires UTC {expiresUtc:O})" : "");
            return true;
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "BHXH login exception");
            ResetToken();
            return false;
        }
        finally
        {
            _loginLock.Release();
        }
    }

    private void ResetToken()
    {
        _accessToken = null;
        _tokenId = null;
        _tokenExpiresUtc = null;
    }

    public async Task<BhxhApiResult> KiemTraKetNoiAsync(CancellationToken ct = default)
    {
        if (!S.Enabled)
            return BhxhApiResult.Fail("BhxhApi:Enabled=false — chưa bật giám định.");
        ResetToken();   // ép login mới
        var ok = await EnsureLoginAsync(ct);
        return ok
            ? BhxhApiResult.Ok("Kết nối BHXH thành công.")
            : BhxhApiResult.Fail("Đăng nhập BHXH thất bại — kiểm tra Username/Password/BaseUrl.");
    }

    // ─────────────────────────────────────────────────────────────────────
    // Gửi hồ sơ
    // ─────────────────────────────────────────────────────────────────────
    public async Task<BhxhApiResult> GuiAsync(
        LoaiHoSoBhxh loai, byte[] signedXmlBytes,
        string? kyQt = null, CancellationToken ct = default)
    {
        if (!S.Enabled)
            return BhxhApiResult.Fail("Cổng giám định BHXH chưa được bật (BhxhApi:Enabled=false).");

        if (signedXmlBytes is null || signedXmlBytes.Length == 0)
            return BhxhApiResult.Fail("File XML rỗng — không có dữ liệu để gửi.");

        // 1. Bảo đảm có token
        if (!await EnsureLoginAsync(ct))
            return BhxhApiResult.Fail("Không đăng nhập được Cổng BHXH.");

        // 2. Build URL + body
        var s = S;
        var loaiHs   = ((int)loai).ToString();
        var url      = ResolveUrl(loai, s);
        var fileB64  = Convert.ToBase64String(signedXmlBytes);

        var form = new Dictionary<string, string>
        {
            ["username"]     = s.Username ?? "",
            ["loaiHs"]       = loaiHs,
            ["maTinh"]       = s.MaTinh ?? "",
            ["maCskcb"]      = s.MaCSKCB ?? "",
            ["fileHsBase64"] = fileB64,
        };
        if (loai is LoaiHoSoBhxh.Mau01BH_C79 or LoaiHoSoBhxh.Mau02BH_QuyetToan)
        {
            // kỳ quyết toán YYYYMM — bắt buộc với 01BH/02BH
            form["kyQT"] = string.IsNullOrWhiteSpace(kyQt)
                ? DateTime.Now.ToString("yyyyMM")
                : kyQt!;
        }

        try
        {
            using var http = CreateClient();
            using var req  = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new FormUrlEncodedContent(form),
            };
            req.Headers.TryAddWithoutValidation("accessToken",  _accessToken);
            req.Headers.TryAddWithoutValidation("tokenId",      _tokenId);
            req.Headers.TryAddWithoutValidation("passwordHash", ToMd5HexLower(s.Password ?? ""));

            _log.LogInformation("Gửi BHXH {Loai} (loaiHs={H}) → {Url}, size={Size}B",
                loai, loaiHs, url, signedXmlBytes.Length);

            using var resp = await http.SendAsync(req, ct);
            var body = await resp.Content.ReadAsStringAsync(ct);
            var http_ = (int)resp.StatusCode;

            // Auto-retry 1 lần khi 401/403 (token hết hạn)
            if ((resp.StatusCode == System.Net.HttpStatusCode.Unauthorized
              || resp.StatusCode == System.Net.HttpStatusCode.Forbidden)
                && _accessToken != null)
            {
                _log.LogInformation("BHXH 401/403 → login lại và retry 1 lần");
                ResetToken();
                if (await EnsureLoginAsync(ct))
                    return await GuiAsync(loai, signedXmlBytes, kyQt, ct);
            }

            // Parse phản hồi
            if (TryParseGateway(body, out var maKq, out var maGd, out var tgtn, out var tdiep))
            {
                if (maKq == "200")
                {
                    var msg = string.IsNullOrWhiteSpace(tdiep) ? "Gửi thành công." : tdiep!;
                    if (!string.IsNullOrWhiteSpace(maGd))  msg += $" Mã GD: {maGd}.";
                    if (!string.IsNullOrWhiteSpace(tgtn))  msg += $" TG tiếp nhận: {tgtn}.";
                    return new BhxhApiResult
                    {
                        Success          = true,
                        MaKetQua         = maKq,
                        MaGiaoDich       = maGd,
                        ThoiGianTiepNhan = tgtn,
                        ThongDiep        = tdiep,
                        Message          = msg.Trim(),
                        RawResponse      = body,
                        HttpStatus       = http_,
                    };
                }
                var fmsg = string.IsNullOrWhiteSpace(tdiep)
                    ? (string.IsNullOrWhiteSpace(body) ? "Giao dịch không thành công." : body)
                    : tdiep!;
                if (!string.IsNullOrEmpty(maKq) && maKq != "200") fmsg = $"[{maKq}] {fmsg}";
                return new BhxhApiResult
                {
                    Success          = false,
                    MaKetQua         = maKq,
                    MaGiaoDich       = maGd,
                    ThoiGianTiepNhan = tgtn,
                    ThongDiep        = tdiep,
                    Message          = fmsg,
                    RawResponse      = body,
                    HttpStatus       = http_,
                };
            }

            // Không parse được JSON
            if (resp.IsSuccessStatusCode)
                return BhxhApiResult.Ok($"HTTP {http_} OK (response không có JSON chuẩn).", null, body);

            return BhxhApiResult.Fail($"HTTP {http_} — {body}", http_, body);
        }
        catch (TaskCanceledException)
        {
            return BhxhApiResult.Fail("Hết thời gian chờ (timeout).");
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "BHXH Gửi {Loai} exception", loai);
            return BhxhApiResult.Fail($"Lỗi gọi cổng BHXH: {ex.Message}");
        }
    }

    // ─────────────────────────────────────────────────────────────────────
    // URL resolver
    // ─────────────────────────────────────────────────────────────────────
    private static string ResolveUrl(LoaiHoSoBhxh loai, BhxhApiSettings s)
    {
        if (loai == LoaiHoSoBhxh.Mau01BH_C79)
        {
            var b = NormalizePath(s.HoSoTongHop7980BasePath, "/api/HoSoTongHop7980");
            return $"{b}/GuiHoSoTongHop01BH";
        }
        if (loai == LoaiHoSoBhxh.Mau02BH_QuyetToan)
        {
            var b = NormalizePath(s.HoSoTongHop7980BasePath, "/api/HoSoTongHop7980");
            var ep = string.IsNullOrWhiteSpace(s.Mau02BHEndpoint)
                ? "GuiBaoCaoQuyetToan02BH" : s.Mau02BHEndpoint.Trim().Trim('/');
            return $"{b}/{ep}";
        }
        var dmBase = NormalizePath(s.DanhMucGwBasePath, "/api/DanhMucGW");
        return loai switch
        {
            LoaiHoSoBhxh.DM01_BoPhanChuyenMon => $"{dmBase}/GuiDanhMuc01_BPCMKBCB",
            LoaiHoSoBhxh.DM02_NhanLucKCB      => $"{dmBase}/GuiDanhMuc02_NLKCB",
            LoaiHoSoBhxh.DM03_DanhMucThuoc    => $"{dmBase}/GuiDanhMuc03_DMTHUOC",
            LoaiHoSoBhxh.DM04_VatTuYTe        => $"{dmBase}/GuiDanhMuc04_DMVTYT",
            LoaiHoSoBhxh.DM05_DichVuKCB       => $"{dmBase}/GuiDanhMuc05_DVKT",
            LoaiHoSoBhxh.DM06_ThietBiYTe      => $"{dmBase}/GuiDanhMuc06_DMTBYT",
            _                                 => $"{dmBase}/GuiDanhMuc01_BPCMKBCB",
        };
    }

    private static string NormalizePath(string? p, string fallback)
    {
        var b = (p ?? "").Trim();
        if (b.Length == 0) b = fallback;
        if (!b.StartsWith('/')) b = "/" + b;
        return b.TrimEnd('/');
    }

    // ─────────────────────────────────────────────────────────────────────
    // Parsers
    // ─────────────────────────────────────────────────────────────────────
    private static bool TryParseLogin(string json,
        out string? maKetQua, out string? access, out string? idToken, out DateTime? expiresUtc)
    {
        maKetQua = access = idToken = null; expiresUtc = null;
        if (string.IsNullOrWhiteSpace(json)) return false;

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            maKetQua = ReadString(root, "maKetQua") ?? ReadString(root, "ma_ket_qua");
            access   = ReadString(root, "access_token");
            idToken  = ReadString(root, "id_token");

            // Some variants nest in APIKey/apiKey
            if (string.IsNullOrEmpty(access) || string.IsNullOrEmpty(idToken))
            {
                var nested = TryGetObject(root, "APIKey") ?? TryGetObject(root, "apiKey");
                if (nested.HasValue)
                {
                    access  ??= ReadFirstString(nested.Value, "access_token", "accessToken", "access token");
                    idToken ??= ReadFirstString(nested.Value, "id_token", "idToken", "id token");
                }
            }

            // expires_in: ISO string, unix-seconds, hoặc TTL (giây)
            var expEl = TryGetProp(root, "expires_in") ?? TryGetProp(root, "expiresIn");
            if (expEl.HasValue) expiresUtc = ParseExpires(expEl.Value);

            return true;
        }
        catch { return false; }
    }

    private static bool TryParseGateway(string json,
        out string? maKetQua, out string? maGd, out string? tgtn, out string? thongDiep)
    {
        maKetQua = maGd = tgtn = thongDiep = null;
        if (string.IsNullOrWhiteSpace(json)) return false;
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            maKetQua  = ReadFirstString(root, "maKetQua",         "MaKetQua");
            maGd      = ReadFirstString(root, "maGiaoDich",       "MaGiaoDich");
            tgtn      = ReadFirstString(root, "thoiGianTiepNhan", "ThoiGianTiepNhan");
            thongDiep = ReadFirstString(root, "thongDiep",        "ThongDiep");
            return true;
        }
        catch { return false; }
    }

    private static string? ReadString(JsonElement el, string name)
    {
        if (el.ValueKind != JsonValueKind.Object) return null;
        if (!el.TryGetProperty(name, out var p)) return null;
        return p.ValueKind switch
        {
            JsonValueKind.String                  => p.GetString()?.Trim(),
            JsonValueKind.Number                  => p.GetRawText(),
            JsonValueKind.True or JsonValueKind.False => p.GetRawText(),
            _ => null,
        };
    }

    private static string? ReadFirstString(JsonElement el, params string[] names)
    {
        foreach (var n in names)
        {
            var v = ReadString(el, n);
            if (!string.IsNullOrEmpty(v)) return v;
        }
        return null;
    }

    private static JsonElement? TryGetProp(JsonElement el, string name) =>
        el.ValueKind == JsonValueKind.Object && el.TryGetProperty(name, out var p) ? p : null;

    private static JsonElement? TryGetObject(JsonElement el, string name)
    {
        var p = TryGetProp(el, name);
        return p?.ValueKind == JsonValueKind.Object ? p : null;
    }

    private static DateTime? ParseExpires(JsonElement el)
    {
        if (el.ValueKind == JsonValueKind.Number && el.TryGetInt64(out var n))
        {
            if (n <= 0) return null;
            if (n is > 1_000_000_000L and < 10_000_000_000L)
                return DateTimeOffset.FromUnixTimeSeconds(n).UtcDateTime;
            if (n < 86_400_000L) return DateTime.UtcNow.AddSeconds(n);
            return null;
        }
        if (el.ValueKind == JsonValueKind.String)
        {
            var s = el.GetString();
            if (DateTime.TryParse(s, System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.RoundtripKind, out var dt))
                return dt.Kind == DateTimeKind.Unspecified
                    ? DateTime.SpecifyKind(dt, DateTimeKind.Utc)
                    : dt.ToUniversalTime();
        }
        return null;
    }

    private static string ToMd5HexLower(string input)
    {
        var hash = MD5.HashData(Encoding.UTF8.GetBytes(input));
        var sb = new StringBuilder(hash.Length * 2);
        foreach (var b in hash) sb.AppendFormat("{0:x2}", b);
        return sb.ToString();
    }
}
