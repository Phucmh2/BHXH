using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Xml;

namespace FHC.XMLCheckData.Web.Services;

/// <summary>
/// Dịch vụ ký số XML doanh nghiệp — dispatch sang provider cụ thể.
/// </summary>
public class ChuKySoSigningService(
    IHttpClientFactory _,       // reserved cho các provider tương lai (SDS, Viettel, VIN…)
    ILogger<ChuKySoSigningService> log)
{
    private static readonly JsonSerializerOptions _json = new()
    {
        PropertyNameCaseInsensitive    = true,
        DefaultIgnoreCondition         = JsonIgnoreCondition.WhenWritingNull,
    };
    // ═══════════════════════════════════════════════════════════════════════
    // KÝ SỐ xml (dùng cho hóa đơn điện tử, văn bản điện tử có CHUKYDONVI)
    // Hiện chỉ hỗ trợ VNPT.
    // ═══════════════════════════════════════════════════════════════════════
    // ── Entry point ─────────────────────────────────────────────────────────
    public Task<ChuKySoResult> SignXmlAsync(
        byte[] xmlBytes,
        string nhaCungCap,
        Dictionary<string, string?> config,
        CancellationToken ct = default)
    {
        log.LogInformation("Bắt đầu ký số XML — NCC: {Provider}, kích thước: {Size} bytes",
            nhaCungCap, xmlBytes.Length);

        return nhaCungCap switch
        {
            "SDS"       => SignViaSdsAsync(xmlBytes, config, ct),
            "VNPT"      => SignViaVnptAsync(xmlBytes, config, ct),
            "Viettel"   => SignViaViettelAsync(xmlBytes, config, ct),
            "Token"     => SignViaTokenAsync(xmlBytes, config, ct),
            "FPT"       => SignViaFptAsync(xmlBytes, config, ct),
            "FPTCloud"  => SignViaFptCloudAsync(xmlBytes, config, ct),
            "VIN"       => SignViaVinAsync(xmlBytes, config, ct),
            "SoftDream" => SignViaSoftDreamAsync(xmlBytes, config, ct),
            _ => Task.FromResult(ChuKySoResult.Fail(xmlBytes,
                     $"Nhà cung cấp '{nhaCungCap}' không được hỗ trợ.")),
        };
    }

    // ═══════════════════════════════════════════════════════════════════════
    // Hash-signing (dùng cho PAdES PDF signing qua iText IExternalSignature)
    // Trả về chữ ký thô PKCS#1 RSA-SHA256 + cert X.509.
    // Hiện chỉ hỗ trợ VNPT.
    // ═══════════════════════════════════════════════════════════════════════
    public sealed class SignHashResult
    {
        public bool     Ok        { get; init; }
        public string?  Error     { get; init; }
        public byte[]?  Signature { get; init; }
        public byte[]?  CertBytes { get; init; }  // DER-encoded X.509 certificate
        public static SignHashResult OkRes(byte[] sig, byte[] cert) =>
            new() { Ok = true, Signature = sig, CertBytes = cert };
        public static SignHashResult Fail(string msg) =>
            new() { Ok = false, Error = msg };
    }

    public async Task<SignHashResult> SignHashAsync(
        byte[] hash, string nhaCungCap,
        Dictionary<string, string?> config, CancellationToken ct = default)
    {
        return nhaCungCap switch
        {
            "VNPT" => await SignHashViaVnptAsync(hash, config, ct),
            _ => SignHashResult.Fail(
                $"Ký hash qua '{nhaCungCap}' chưa hỗ trợ. Hiện chỉ có VNPT SmartCA."),
        };
    }

    private async Task<SignHashResult> SignHashViaVnptAsync(
        byte[] hash, Dictionary<string, string?> config, CancellationToken ct)
    {
        if (!ValidateRequired(config, out var missing,
                "MayChur", "ClientId", "ClientSecret", "TenDangNhap", "MatKhau", "SoSeri"))
            return SignHashResult.Fail($"VNPT SmartCA — Thiếu cấu hình: {missing}");

        var baseUrl   = config["MayChur"]!.TrimEnd('/');
        var clientId  = config["ClientId"]!;
        var clientSec = config["ClientSecret"]!;
        var username  = config["TenDangNhap"]!;
        var password  = config["MatKhau"]!;
        var serial    = config.GetValueOrDefault("SoSeri")        ?? "";
        var totpSec   = config.GetValueOrDefault("BiMatTaiKhoan") ?? "";
        var eSealUrl  = string.IsNullOrWhiteSpace(config.GetValueOrDefault("UrlESeal"))
                        ? baseUrl + "/esca"
                        : config["UrlESeal"]!.TrimEnd('/');

        try
        {
            using var handler = new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback = (_, _, _, _) => true,
            };
            using var client = new HttpClient(handler) { Timeout = TimeSpan.FromMinutes(2) };

            // 1. OAuth2 — thử nhiều path do VNPT SmartCA có nhiều phiên bản
            //    (cũ: /auth/token, mới: /auth/v1/token, một số môi trường: /v1/auth/token).
            //    Nếu config có UrlAuth → dùng URL tuyệt đối đó.
            var authForm = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["username"] = username, ["password"] = password,
                ["client_id"] = clientId, ["client_secret"] = clientSec,
                ["grant_type"] = "password",
            });

            var customAuthUrl = config.GetValueOrDefault("UrlAuth");
            var authCandidates = !string.IsNullOrWhiteSpace(customAuthUrl)
                ? new[] { customAuthUrl! }
                : new[]
                {
                    $"{baseUrl}/auth/v1/token",
                    $"{baseUrl}/auth/token",
                    $"{baseUrl}/v1/auth/token",
                    $"{baseUrl}/csc/v1/auth/token",
                };

            HttpResponseMessage? authResp = null;
            string?              authJson = null;
            string?              triedUrl = null;
            var                  triedLog = new List<string>();
            foreach (var url in authCandidates)
            {
                triedUrl = url;
                try
                {
                    authResp = await client.PostAsync(url, authForm, ct);
                    authJson = await authResp.Content.ReadAsStringAsync(ct);
                    triedLog.Add($"{url} → {(int)authResp.StatusCode}");
                    if (authResp.IsSuccessStatusCode) break;
                    // 404/405 → thử path kế tiếp; lỗi auth thật (401/400) → dừng
                    if ((int)authResp.StatusCode != 404 && (int)authResp.StatusCode != 405) break;
                }
                catch (Exception ex)
                {
                    triedLog.Add($"{url} → EX {ex.GetType().Name}: {ex.Message}");
                }
            }

            if (authResp == null || !authResp.IsSuccessStatusCode)
            {
                log.LogWarning("VNPT auth thử các URL: {Tried}", string.Join(" | ", triedLog));
                return SignHashResult.Fail(
                    $"VNPT: lấy token thất bại tại '{triedUrl}' " +
                    $"(HTTP {(int?)authResp?.StatusCode ?? 0}). " +
                    "Kiểm tra URL máy chủ — có thể cần khai báo trường 'UrlAuth' " +
                    "(VD: https://gwsca.vnpt.vn/sca/sp769/auth/v1/token).\n" +
                    $"Đã thử: {string.Join(" | ", triedLog)}\n" +
                    $"Server: {authJson}");
            }
            log.LogInformation("VNPT auth OK qua {Url}", triedUrl);

            var token = JsonSerializer.Deserialize<VnptTokenResp>(authJson!, _json)?.AccessToken;
            if (string.IsNullOrEmpty(token))
                return SignHashResult.Fail("VNPT: không có access_token.");
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            // 2. Credentials list
            var credJson = await VnptPostJsonAsync(client,
                $"{eSealUrl}/csc/credentials/list", "{}", ct);
            var credList = JsonSerializer.Deserialize<VnptCredListResp>(credJson, _json);
            var credIds  = credList?.Data?.Content ?? credList?.Content ?? [];
            if (credIds.Count == 0)
                return SignHashResult.Fail("VNPT: tài khoản không có credential.");

            // 3. Tìm cert theo serial
            string? credentialId = null;
            string? certBase64   = null;
            foreach (var cid in credIds)
            {
                var infoBody = JsonSerializer.Serialize(new
                {
                    credentialId = cid, certificates = "single",
                    certInfo = true, authInfo = true,
                }, _json);
                var infoJson = await VnptPostJsonAsync(client,
                    $"{eSealUrl}/csc/credentials/info", infoBody, ct);
                var info = JsonSerializer.Deserialize<VnptCertInfoResp>(infoJson, _json);
                var certs = info?.Data?.Cert?.Certificates;
                if (certs == null || certs.Count == 0) continue;

                if (!string.IsNullOrWhiteSpace(serial))
                {
                    var sn     = (info?.Data?.Cert?.SerialNumber ?? "").TrimStart('0', 'x', 'X').ToUpperInvariant();
                    var normSn = serial.TrimStart('0', 'x', 'X').ToUpperInvariant();
                    if (!sn.Contains(normSn) && !normSn.Contains(sn)) continue;
                }
                credentialId = cid;
                certBase64   = certs[0].Replace("\r\n", "").Replace("\n", "").Replace(" ", "");
                break;
            }
            if (credentialId == null || certBase64 == null)
                return SignHashResult.Fail(string.IsNullOrEmpty(serial)
                    ? "VNPT: không tìm thấy chứng thư."
                    : $"VNPT: không tìm thấy chứng thư với serial '{serial}'.");

            var certBytes = Convert.FromBase64String(certBase64);
            var hashBase64 = Convert.ToBase64String(hash);

            // 4. TOTP
            var otp = string.IsNullOrWhiteSpace(totpSec) ? "" : ComputeTotp(totpSec);

            // 5. Authorize
            string? sad = null, tranId = null;
            for (int attempt = 0; attempt < 2; attempt++)
            {
                var body = JsonSerializer.Serialize(new
                {
                    credentialId,
                    hashObjs = new[] { new { hash = hashBase64, type = "PDF", name = "" } },
                    otp,
                }, _json);
                var json = await VnptPostJsonAsync(client,
                    $"{eSealUrl}/csc/credentials/authorize", body, ct);
                var resp = JsonSerializer.Deserialize<VnptAuthorizeResp>(json, _json);
                if (resp?.Code == 0 && resp.Data?.Sad != null)
                {
                    sad    = resp.Data.Sad;
                    tranId = resp.Data.TranId;
                    break;
                }
                if (attempt == 0 && !string.IsNullOrWhiteSpace(totpSec))
                    otp = ComputeTotp(totpSec, stepOffset: 1);
                else
                    return SignHashResult.Fail(
                        $"VNPT authorize thất bại (code={resp?.Code}): {resp?.Message}. " +
                        "Kiểm tra TOTP và đồng hồ hệ thống.");
            }

            // 6. SignHash
            var signBody = JsonSerializer.Serialize(new { credentialId, tranId, sad }, _json);
            var signJson = await VnptPostJsonAsync(client,
                $"{eSealUrl}/csc/signature/signhash", signBody, ct);
            var signResp = JsonSerializer.Deserialize<VnptSignHashResp>(signJson, _json);
            if (signResp?.Code != 0)
                return SignHashResult.Fail(
                    $"VNPT signhash thất bại (code={signResp?.Code}): {signResp?.Message}");

            var sigB64 = signResp?.Data?.Docs?.FirstOrDefault()?.Sig;
            if (string.IsNullOrEmpty(sigB64))
                return SignHashResult.Fail("VNPT: không có signature trong response.");

            var sigBytes = Convert.FromBase64String(sigB64.Replace("\n", "").Replace("\r", "").Replace(" ", ""));
            log.LogInformation("VNPT: ký hash PDF thành công ({Bytes} bytes sig)", sigBytes.Length);
            return SignHashResult.OkRes(sigBytes, certBytes);
        }
        catch (Exception ex)
        {
            log.LogError(ex, "VNPT SignHash lỗi");
            return SignHashResult.Fail($"VNPT: {ex.Message}");
        }
    }

    // ═══════════════════════════════════════════════════════════════════════
    // VNPT SmartCA — CSC API
    // Flow: OAuth2 password grant → credentials/list → credentials/info (cert)
    //       → PrepareXmlDSig (CapturingRsa lấy SHA256(SignedInfo))
    //       → TOTP → credentials/authorize (hash+OTP) → signature/signhash
    //       → gắn chữ ký vào node CHUKYDONVI
    // ═══════════════════════════════════════════════════════════════════════
    private async Task<ChuKySoResult> SignViaVnptAsync(
        byte[] xmlBytes, Dictionary<string, string?> config, CancellationToken ct)
    {
        if (!ValidateRequired(config, out var missing,
                "MayChur", "ClientId", "ClientSecret", "TenDangNhap", "MatKhau", "SoSeri"))
            return ChuKySoResult.Fail(xmlBytes, $"VNPT SmartCA — Thiếu cấu hình: {missing}");

        var baseUrl   = config["MayChur"]!.TrimEnd('/');
        var clientId  = config["ClientId"]!;
        var clientSec = config["ClientSecret"]!;
        var username  = config["TenDangNhap"]!;
        var password  = config["MatKhau"]!;
        var serial    = config.GetValueOrDefault("SoSeri")         ?? "";
        var totpSec   = config.GetValueOrDefault("BiMatTaiKhoan")  ?? "";
        var eSealUrl  = string.IsNullOrWhiteSpace(config.GetValueOrDefault("UrlESeal"))
                        ? baseUrl + "/esca"
                        : config["UrlESeal"]!.TrimEnd('/');

        try
        {
            // 1. HttpClient — bỏ qua SSL self-signed (như reference project)daq1`2q23456789\
            using var handler = new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback = (_, _, _, _) => true,
            };
            using var client = new HttpClient(handler) { Timeout = TimeSpan.FromMinutes(2) };

            // 2. OAuth2 password grant → access_token
            //    Thử nhiều path do VNPT SmartCA có nhiều phiên bản; có thể override
            //    qua config "UrlAuth" (URL tuyệt đối).
            var authForm = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["username"]      = username,
                ["password"]      = password,
                ["client_id"]     = clientId,
                ["client_secret"] = clientSec,
                ["grant_type"]    = "password",
            });

            var customAuthUrl = config.GetValueOrDefault("UrlAuth");
            var authCandidates = !string.IsNullOrWhiteSpace(customAuthUrl)
                ? new[] { customAuthUrl! }
                : new[]
                {
                    $"{baseUrl}/auth/v1/token",
                    $"{baseUrl}/auth/token",
                    $"{baseUrl}/v1/auth/token",
                    $"{baseUrl}/csc/v1/auth/token",
                };

            HttpResponseMessage? authResp = null;
            string?              authJson = null;
            string?              triedUrl = null;
            var                  triedLog = new List<string>();
            foreach (var url in authCandidates)
            {
                triedUrl = url;
                try
                {
                    authResp = await client.PostAsync(url, authForm, ct);
                    authJson = await authResp.Content.ReadAsStringAsync(ct);
                    triedLog.Add($"{url} → {(int)authResp.StatusCode}");
                    if (authResp.IsSuccessStatusCode) break;
                    if ((int)authResp.StatusCode != 404 && (int)authResp.StatusCode != 405) break;
                }
                catch (Exception ex)
                {
                    triedLog.Add($"{url} → EX {ex.Message}");
                }
            }

            if (authResp == null || !authResp.IsSuccessStatusCode)
            {
                log.LogWarning("VNPT auth thử các URL: {Tried}", string.Join(" | ", triedLog));
                return ChuKySoResult.Fail(xmlBytes,
                    $"VNPT SmartCA: lấy token thất bại (HTTP {(int?)authResp?.StatusCode ?? 0}). " +
                    "Kiểm tra ClientId, ClientSecret, TenDangNhap, MatKhau, hoặc cấu hình " +
                    "'UrlAuth' nếu môi trường dùng path tùy chỉnh.\n" +
                    $"Đã thử: {string.Join(" | ", triedLog)}\nServer: {authJson}");
            }
            log.LogInformation("VNPT auth OK qua {Url}", triedUrl);

            var authData = JsonSerializer.Deserialize<VnptTokenResp>(authJson!, _json);
            var token    = authData?.AccessToken
                           ?? throw new InvalidOperationException("VNPT: không có access_token.");

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            // 3. Danh sách credential
            log.LogDebug("VNPT: credentials/list từ {Url}", eSealUrl);
            var credListJson = await VnptPostJsonAsync(client,
                $"{eSealUrl}/csc/credentials/list", "{}", ct);
            var credList = JsonSerializer.Deserialize<VnptCredListResp>(credListJson, _json);
            var credIds  = credList?.Data?.Content ?? credList?.Content ?? [];

            if (credIds.Count == 0)
                return ChuKySoResult.Fail(xmlBytes,
                    "VNPT SmartCA: tài khoản không có credential. " +
                    "Kiểm tra tài khoản và URL eSeal.");

            // 4. Tìm certificate theo số sê-ri (nếu cấu hình)
            string? credentialId = null;
            string? certBase64   = null;

            foreach (var cid in credIds)
            {
                var infoBody = JsonSerializer.Serialize(new
                {
                    credentialId = cid,
                    certificates = "single",
                    certInfo     = true,
                    authInfo     = true,
                }, _json);

                var infoJson = await VnptPostJsonAsync(client,
                    $"{eSealUrl}/csc/credentials/info", infoBody, ct);
                var info = JsonSerializer.Deserialize<VnptCertInfoResp>(infoJson, _json);

                var certs = info?.Data?.Cert?.Certificates;
                if (certs == null || certs.Count == 0) continue;

                // Lọc sê-ri nếu được cấu hình (bỏ tiền tố 0x, không phân biệt hoa thường)
                if (!string.IsNullOrWhiteSpace(serial))
                {
                    var sn        = (info?.Data?.Cert?.SerialNumber ?? "").TrimStart('0', 'x', 'X').ToUpperInvariant();
                    var normSn    = serial.TrimStart('0', 'x', 'X').ToUpperInvariant();
                    if (!sn.Contains(normSn) && !normSn.Contains(sn)) continue;
                }

                credentialId = cid;
                certBase64   = certs[0].Replace("\r\n", "").Replace("\n", "").Replace(" ", "");
                log.LogDebug("VNPT: dùng credential={Id}, certLen={Len}", cid, certBase64.Length);
                break;
            }

            if (credentialId == null || certBase64 == null)
                return ChuKySoResult.Fail(xmlBytes,
                    string.IsNullOrEmpty(serial)
                        ? "VNPT SmartCA: không tìm thấy chứng thư nào."
                        : $"VNPT SmartCA: không tìm thấy chứng thư với số sê-ri '{serial}'.");

            // 5. Chuẩn bị XML-DSig và bắt SHA256(SignedInfo)
            var xmlContent = Encoding.UTF8.GetString(xmlBytes);
            var (hashBase64, assembleSignedXml) =
                PrepareVnptXmlSignature(xmlContent, certBase64);

            // 6. TOTP (HMAC-SHA1, 30s, 6 ký số)
            var otp = string.IsNullOrWhiteSpace(totpSec) ? "" : ComputeTotp(totpSec);
            log.LogDebug("VNPT: OTP={Otp}", otp);

            // 7. Authorize (hash + OTP) → SAD + tranId
            log.LogDebug("VNPT: credentials/authorize");
            var authzBody = JsonSerializer.Serialize(new
            {
                credentialId,
                hashObjs = new[] { new { hash = hashBase64, type = "XML", name = "" } },
                otp,
            }, _json);

            var authzJson = await VnptPostJsonAsync(client,
                $"{eSealUrl}/csc/credentials/authorize", authzBody, ct);
            var authzResp = JsonSerializer.Deserialize<VnptAuthorizeResp>(authzJson, _json);

            // Nếu OTP sai → thử lại với time step +1 (đồng hồ lệch nhẹ)
            if (authzResp?.Code != 0 && !string.IsNullOrWhiteSpace(totpSec))
            {
                log.LogWarning("VNPT: authorize thất bại (code={Code}), thử OTP step+1", authzResp?.Code);
                var otpRetry  = ComputeTotp(totpSec, stepOffset: 1);
                var retryBody = JsonSerializer.Serialize(new
                {
                    credentialId,
                    hashObjs = new[] { new { hash = hashBase64, type = "XML", name = "" } },
                    otp = otpRetry,
                }, _json);
                authzJson = await VnptPostJsonAsync(client,
                    $"{eSealUrl}/csc/credentials/authorize", retryBody, ct);
                authzResp = JsonSerializer.Deserialize<VnptAuthorizeResp>(authzJson, _json);
            }

            if (authzResp?.Code != 0)
                return ChuKySoResult.Fail(xmlBytes,
                    $"VNPT SmartCA authorize thất bại (code={authzResp?.Code}): {authzResp?.Message}\n" +
                    "Kiểm tra Bí mật tài khoản (TOTP) và đồng hồ hệ thống.");

            var sad    = authzResp?.Data?.Sad    ?? throw new InvalidOperationException("VNPT: thiếu SAD.");
            var tranId = authzResp?.Data?.TranId ?? throw new InvalidOperationException("VNPT: thiếu tranId.");

            // 8. Sign hash → signature value
            log.LogDebug("VNPT: signature/signhash");
            var signBody = JsonSerializer.Serialize(new { credentialId, tranId, sad }, _json);
            var signJson = await VnptPostJsonAsync(client,
                $"{eSealUrl}/csc/signature/signhash", signBody, ct);
            var signResp = JsonSerializer.Deserialize<VnptSignHashResp>(signJson, _json);

            if (signResp?.Code != 0)
                return ChuKySoResult.Fail(xmlBytes,
                    $"VNPT SmartCA signhash thất bại (code={signResp?.Code}): {signResp?.Message}");

            var sigValue = signResp?.Data?.Docs?.FirstOrDefault()?.Sig
                           ?? throw new InvalidOperationException("VNPT: không có signature trong response.");

            // 9. Gắn chữ ký vào XML
            var signedXmlStr = assembleSignedXml(sigValue);
            log.LogInformation("VNPT SmartCA: ký số XML thành công.");
            return ChuKySoResult.Ok(Encoding.UTF8.GetBytes(signedXmlStr));
        }
        catch (Exception ex)
        {
            log.LogError(ex, "VNPT SmartCA signing thất bại");
            return ChuKySoResult.Fail(xmlBytes, $"VNPT SmartCA — Lỗi ký số: {ex.Message}");
        }
    }

    // ── XML-DSig: cấu trúc khớp chuẩn BHXH (xem MAU_01.signed.xml) ───────────
    /// <summary>
    /// Tạo cấu trúc chữ ký BHXH:
    /// <code>
    /// &lt;CHUKYDONVI&gt;
    ///   &lt;Signature Id="CHUKYDONVI-Id-{guid}" xmlns="…dsig#"&gt;
    ///     &lt;SignedInfo&gt;
    ///       &lt;CanonicalizationMethod Algorithm="…xml-c14n-20010315"/&gt;
    ///       &lt;SignatureMethod Algorithm="…rsa-sha256"/&gt;
    ///       &lt;Reference URI="#Object-CHUKYDONVI-Id-{guid}"&gt;…&lt;/Reference&gt;
    ///       &lt;Reference URI="#Id-{guid}"&gt;…&lt;/Reference&gt;
    ///     &lt;/SignedInfo&gt;
    ///     &lt;SignatureValue&gt;…&lt;/SignatureValue&gt;
    ///     &lt;KeyInfo&gt;&lt;X509Data&gt;&lt;X509SubjectName/&gt;&lt;X509Certificate/&gt;&lt;/X509Data&gt;&lt;/KeyInfo&gt;
    ///     &lt;Object Id="Object-CHUKYDONVI-Id-{guid}"&gt;
    ///       &lt;SignatureProperties xmlns=""&gt;
    ///         &lt;SignatureProperty Target="#CHUKYDONVI-Id-{guid}" Id="…"&gt;
    ///           &lt;SigningTime&gt;2026-04-26T17:54:00&lt;/SigningTime&gt;
    ///         &lt;/SignatureProperty&gt;
    ///       &lt;/SignatureProperties&gt;
    ///     &lt;/Object&gt;
    ///   &lt;/Signature&gt;
    /// &lt;/CHUKYDONVI&gt;
    /// </code>
    /// — Gán Id="Id-{guid}" vào DANHSACH_* (anh em với CHUKYDONVI).
    /// — Reference đầu trỏ tới Object (chứa SigningTime), Reference thứ 2 trỏ tới
    ///   DANHSACH_* qua thuộc tính Id. Cả 2 dùng SHA-256 không transform.
    /// — Canonicalization của SignedInfo dùng C14N (không phải Exclusive).
    /// </summary>
    private static (string hashBase64, Func<string, string> assembleSignedXml)
        PrepareVnptXmlSignature(string xmlContent, string certBase64)
    {
        const string DSIG_NS    = "http://www.w3.org/2000/09/xmldsig#";
        const string SIGM_ALG   = "http://www.w3.org/2001/04/xmldsig-more#rsa-sha256";
        const string DIGEST_ALG = "http://www.w3.org/2001/04/xmlenc#sha256";

        var xmlDoc = new XmlDocument { PreserveWhitespace = true };
        xmlDoc.LoadXml(xmlContent);

        var certBytes = Convert.FromBase64String(certBase64);
        using var cert = new X509Certificate2(certBytes);
        var subjectName    = cert.Subject;
        var certBase64Trim = certBase64.Replace("\r", "").Replace("\n", "").Replace(" ", "");

        // 1. Sinh các Id theo chuẩn mẫu BHXH
        var idGuid = Guid.NewGuid().ToString();
        var rootId = $"Id-{idGuid}";
        var sigId  = $"CHUKYDONVI-{rootId}";
        var objId  = $"Object-{sigId}";
        var spId   = $"SignatureProperty-{sigId}";
        var signingTime = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss");

        // 2. Gán Id="Id-{guid}" cho phần tử dữ liệu (anh em CHUKYDONVI)
        XmlElement? dataEl = null;
        foreach (XmlNode node in xmlDoc.DocumentElement!.ChildNodes)
        {
            if (node is XmlElement el && el.LocalName != "CHUKYDONVI")
            { dataEl = el; break; }
        }
        if (dataEl == null)
            throw new InvalidOperationException(
                "Không tìm thấy phần tử dữ liệu để ký (cần là node anh em với <CHUKYDONVI>).");
        dataEl.SetAttribute("Id", rootId);

        // 3. Cấu hình SignedXml — c14n (không Exclusive), SHA-256, 2 References
        using var capRsa = new CapturingRsa();
        var pubKey = cert.GetRSAPublicKey()!.ExportParameters(false);
        capRsa.ImportPublicKey(pubKey);

        var signedXml = new SignedXml(xmlDoc) { SigningKey = capRsa };
        signedXml.Signature.Id = sigId;
        signedXml.SignedInfo!.SignatureMethod        = SIGM_ALG;
        signedXml.SignedInfo.CanonicalizationMethod  = SignedXml.XmlDsigC14NTransformUrl;

        // 3a. Reference #1 — Object Id="Object-CHUKYDONVI-Id-{guid}"
        //     (chứa SignatureProperties với SigningTime)
        var spsXml =
            $"<SignatureProperties xmlns=\"\">" +
              $"<SignatureProperty Target=\"#{sigId}\" Id=\"{spId}\">" +
                $"<SigningTime>{signingTime}</SigningTime>" +
              $"</SignatureProperty>" +
            $"</SignatureProperties>";
        var spsDoc = new XmlDocument { PreserveWhitespace = true };
        spsDoc.LoadXml(spsXml);
        var dataObject = new DataObject(objId, "", "", spsDoc.DocumentElement!);
        signedXml.AddObject(dataObject);

        var objRef = new Reference("#" + objId) { DigestMethod = DIGEST_ALG };
        // KHÔNG add transform → output Reference không có <Transforms>
        signedXml.AddReference(objRef);

        // 3b. Reference #2 — DANHSACH_* qua Id="Id-{guid}"
        var dataRef = new Reference("#" + rootId) { DigestMethod = DIGEST_ALG };
        signedXml.AddReference(dataRef);

        // 3c. KeyInfo — X509SubjectName + X509Certificate
        var keyInfo  = new KeyInfo();
        var x509Data = new KeyInfoX509Data();
        x509Data.AddSubjectName(subjectName);
        x509Data.AddCertificate(cert);
        keyInfo.AddClause(x509Data);
        signedXml.KeyInfo = keyInfo;

        // 4. ComputeSignature → CapturingRsa bắt SHA256(SignedInfo)
        signedXml.ComputeSignature();
        var capturedHash = capRsa.CapturedHash
            ?? throw new InvalidOperationException("CapturingRsa: không bắt được hash.");
        var hashBase64 = Convert.ToBase64String(capturedHash);

        var sigElement = signedXml.GetXml();   // <Signature> với SignatureValue dummy

        return (hashBase64, realSigBase64 =>
        {
            var clean = realSigBase64.Trim()
                .Replace("\r", "").Replace("\n", "").Replace(" ", "");

            // 5. Thay SignatureValue dummy → giá trị thật từ VNPT
            var svNodes = sigElement.GetElementsByTagName("SignatureValue", DSIG_NS);
            if (svNodes.Count == 0)
                svNodes = sigElement.GetElementsByTagName("SignatureValue");
            svNodes[0]!.InnerText = clean;

            // 6. Gắn vào <CHUKYDONVI>
            var imported = xmlDoc.ImportNode(sigElement, deep: true);
            var chuKy    = xmlDoc.GetElementsByTagName("CHUKYDONVI")[0];
            if (chuKy != null) chuKy.AppendChild(imported);
            else               xmlDoc.DocumentElement!.AppendChild(imported);

            // 7. Output XML 1 dòng (không indent / không xuống hàng)
            //    QUAN TRỌNG: Phải dùng Utf8StringWriter — StringWriter mặc định trả
            //    Encoding=UTF-16 cho XmlWriter, làm declaration ghi encoding="utf-16"
            //    trong khi caller convert sang UTF-8 bytes → cổng giám định parse fail.
            using var sw = new Utf8StringWriter();
            using (var xw = XmlWriter.Create(sw, new XmlWriterSettings
            {
                Indent             = false,
                NewLineHandling    = NewLineHandling.None,
                NewLineChars       = "",
                OmitXmlDeclaration = false,
                Encoding           = new UTF8Encoding(false),
            }))
            {
                xmlDoc.Save(xw);
            }
            return sw.ToString();
        });
    }

    /// <summary>StringWriter báo encoding=UTF-8 cho XmlWriter (mặc định nó báo UTF-16
    /// vì .NET string là UTF-16) → XML declaration sẽ ghi encoding="utf-8" đúng.</summary>
    private sealed class Utf8StringWriter : StringWriter
    {
        public override Encoding Encoding => Encoding.UTF8;
    }

    // ── TOTP (HMAC-SHA1, step 30s, 6 digits) ─────────────────────────────────
    private static string ComputeTotp(string secretBase64, int stepOffset = 0)
    {
        var key    = Convert.FromBase64String(secretBase64);
        var T      = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30L + stepOffset;
        var tBytes = BitConverter.GetBytes(T);
        if (BitConverter.IsLittleEndian) Array.Reverse(tBytes);

        using var hmac = new HMACSHA1(key);
        var hash = hmac.ComputeHash(tBytes);
        var off  = hash[^1] & 0x0F;
        var code = ((hash[off] & 0x7F) << 24)
                 | (hash[off + 1] << 16)
                 | (hash[off + 2] <<  8)
                 |  hash[off + 3];
        return (code % 1_000_000).ToString("D6");
    }

    // ── HTTP POST helper ─────────────────────────────────────────────────────
    private static async Task<string> VnptPostJsonAsync(
        HttpClient client, string url, string jsonBody, CancellationToken ct)
    {
        using var content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
        var resp = await client.PostAsync(url, content, ct);
        return await resp.Content.ReadAsStringAsync(ct);
    }

    // ── CapturingRsa: RSA giả để bắt SHA256(SignedInfo) từ SignedXml ─────────
    private sealed class CapturingRsa : RSA
    {
        private RSAParameters _params;
        public byte[]? CapturedHash { get; private set; }

        public CapturingRsa()
        {
            using var tmp = RSA.Create(2048);
            _params      = tmp.ExportParameters(false);
            KeySizeValue = 2048;
        }

        public void ImportPublicKey(RSAParameters p) { _params = p; }

        public override RSAParameters ExportParameters(bool _) => _params;

        public override void ImportParameters(RSAParameters parameters) =>
            _params = parameters;

        /// SignedXml gọi SignHash → ta bắt hash SHA256(SignedInfo) rồi trả dummy signature
        public override byte[] SignHash(
            byte[] hash, HashAlgorithmName hashAlgorithm, RSASignaturePadding padding)
        {
            CapturedHash = (byte[])hash.Clone();
            return new byte[KeySize / 8]; // dummy — sẽ bị thay bởi sigValue từ VNPT
        }

        public override bool VerifyHash(
            byte[] hash, byte[] signature,
            HashAlgorithmName hashAlgorithm, RSASignaturePadding padding) => false;

        protected override byte[] HashData(
            byte[] data, int offset, int count, HashAlgorithmName hashAlgorithm)
            => SHA256.HashData(data.AsSpan(offset, count));

        protected override byte[] HashData(Stream data, HashAlgorithmName hashAlgorithm)
        {
            using var sha = SHA256.Create();
            return sha.ComputeHash(data);
        }

        public override byte[] Encrypt(byte[] data, RSAEncryptionPadding padding)
            => throw new NotSupportedException();
        public override byte[] Decrypt(byte[] data, RSAEncryptionPadding padding)
            => throw new NotSupportedException();
    }

    // ── VNPT API DTOs ─────────────────────────────────────────────────────────
    private sealed record VnptTokenResp(
        [property: JsonPropertyName("access_token")] string? AccessToken,
        [property: JsonPropertyName("expires_in")]   int?    ExpiresIn);

    private sealed record VnptCredContent(
        [property: JsonPropertyName("content")] List<string>? Content);

    private sealed record VnptCredListResp(
        [property: JsonPropertyName("code")]    int?              Code,
        [property: JsonPropertyName("message")] string?           Message,
        [property: JsonPropertyName("data")]    VnptCredContent?  Data,
        // fallback nếu server trả thẳng content
        [property: JsonPropertyName("content")] List<string>?     Content);

    private sealed record VnptCertDetail(
        [property: JsonPropertyName("serialNumber")]  string?       SerialNumber,
        [property: JsonPropertyName("certificates")]  List<string>? Certificates);

    private sealed record VnptCertInfoData(
        [property: JsonPropertyName("cert")] VnptCertDetail? Cert);

    private sealed record VnptCertInfoResp(
        [property: JsonPropertyName("code")]    int?               Code,
        [property: JsonPropertyName("message")] string?            Message,
        [property: JsonPropertyName("data")]    VnptCertInfoData?  Data);

    private sealed record VnptAuthorizeData(
        [property: JsonPropertyName("sad")]    string? Sad,
        [property: JsonPropertyName("tranId")] string? TranId);

    private sealed record VnptAuthorizeResp(
        [property: JsonPropertyName("code")]    int?                Code,
        [property: JsonPropertyName("message")] string?             Message,
        [property: JsonPropertyName("data")]    VnptAuthorizeData?  Data);

    private sealed record VnptSignDoc(
        [property: JsonPropertyName("sig")]        string? Sig,
        [property: JsonPropertyName("dataSigned")] string? DataSigned);

    private sealed record VnptSignData(
        [property: JsonPropertyName("docs")] List<VnptSignDoc>? Docs);

    private sealed record VnptSignHashResp(
        [property: JsonPropertyName("code")]    int?           Code,
        [property: JsonPropertyName("message")] string?        Message,
        [property: JsonPropertyName("data")]    VnptSignData?  Data);

    // ── SDS — EasyCA ─────────────────────────────────────────────────────────
    // TODO: POST {MayChur}/sign/xml  { serial, pin, xmlContent(base64), tagName:"CHUKYDONVI" }
    private async Task<ChuKySoResult> SignViaSdsAsync(
        byte[] xmlBytes, Dictionary<string, string?> config, CancellationToken ct)
    {
        if (!ValidateRequired(config, out var missing,
                "MayChur", "SoSeri", "MatKhau", "MaPin"))
            return ChuKySoResult.Fail(xmlBytes, $"SDS — Thiếu cấu hình: {missing}");

        log.LogWarning("SDS signing stub — SDK chưa tích hợp");
        return await Task.FromResult(ChuKySoResult.Fail(xmlBytes,
            "Ký số SDS (EasyCA): SDK chưa được tích hợp. " +
            "Cần bổ sung gói NuGet SDSSign.Core và triển khai SignViaSdsAsync()."));
    }

    // ── Viettel-CA ────────────────────────────────────────────────────────────
    // TODO: POST {MayChur}/api/sign/xml-tag { profileId, serial, xmlContent(base64), tagName }
    private async Task<ChuKySoResult> SignViaViettelAsync(
        byte[] xmlBytes, Dictionary<string, string?> config, CancellationToken ct)
    {
        if (!ValidateRequired(config, out var missing,
                "MayChur", "ProfileId", "ClientId", "ClientSecret", "SoSeri"))
            return ChuKySoResult.Fail(xmlBytes, $"Viettel-CA — Thiếu cấu hình: {missing}");

        log.LogWarning("Viettel-CA signing stub — SDK chưa tích hợp");
        return await Task.FromResult(ChuKySoResult.Fail(xmlBytes,
            "Ký số Viettel-CA: chưa được tích hợp. " +
            "Triển khai POST /api/sign/xml-tag trong SignViaViettelAsync()."));
    }

    // ── USB Token ─────────────────────────────────────────────────────────────
    private Task<ChuKySoResult> SignViaTokenAsync(
        byte[] xmlBytes, Dictionary<string, string?> config, CancellationToken ct)
        => Task.FromResult(ChuKySoResult.Fail(xmlBytes,
            "USB Token không hỗ trợ ký server-side. " +
            "Cần tích hợp agent/extension phía client để giao tiếp với token."));

    // ── FPT — eSignCloud ─────────────────────────────────────────────────────
    // TODO: getCertificateDetailForSignCloud → hash XML-DSig → prepareHashSigningForSignCloud
    private async Task<ChuKySoResult> SignViaFptAsync(
        byte[] xmlBytes, Dictionary<string, string?> config, CancellationToken ct)
    {
        if (!ValidateRequired(config, out var missing,
                "MayChur", "AgreementUuid", "MaPin", "RelyingParty", "DuongDanKho"))
            return ChuKySoResult.Fail(xmlBytes, $"FPT eSignCloud — Thiếu cấu hình: {missing}");

        log.LogWarning("FPT eSignCloud signing stub — SDK chưa tích hợp");
        return await Task.FromResult(ChuKySoResult.Fail(xmlBytes,
            "Ký số FPT eSignCloud: chưa được tích hợp. " +
            "Cần triển khai getCertificateDetailForSignCloud + prepareHashSigningForSignCloud."));
    }

    // ── FPT — Cloud Sign ─────────────────────────────────────────────────────
    private async Task<ChuKySoResult> SignViaFptCloudAsync(
        byte[] xmlBytes, Dictionary<string, string?> config, CancellationToken ct)
    {
        if (!ValidateRequired(config, out var missing,
                "MayChur", "AgreementUuid", "MaXacThuc", "RelyingParty", "DuongDanKho"))
            return ChuKySoResult.Fail(xmlBytes, $"FPT Cloud Sign — Thiếu cấu hình: {missing}");

        log.LogWarning("FPT Cloud Sign signing stub — SDK chưa tích hợp");
        return await Task.FromResult(ChuKySoResult.Fail(xmlBytes,
            "Ký số FPT Cloud Sign: chưa được tích hợp. " +
            "Cần triển khai prepareFileForSignCloud trong SignViaFptCloudAsync()."));
    }

    // ── Visnam HSM ────────────────────────────────────────────────────────────
    // TODO: Bnnsoft.Sdk — VinHsmServiceClient.SignXmlBhxh
    private async Task<ChuKySoResult> SignViaVinAsync(
        byte[] xmlBytes, Dictionary<string, string?> config, CancellationToken ct)
    {
        if (!ValidateRequired(config, out var missing, "MayChur", "ApiKey", "SecretKey"))
            return ChuKySoResult.Fail(xmlBytes, $"Visnam HSM — Thiếu cấu hình: {missing}");

        log.LogWarning("Visnam HSM signing stub — Bnnsoft.Sdk chưa tích hợp");
        return await Task.FromResult(ChuKySoResult.Fail(xmlBytes,
            "Ký số Visnam HSM: chưa được tích hợp. " +
            "Cần thêm Bnnsoft.Sdk và triển khai VinHsmServiceClient."));
    }

    // ── SoftDream CA ─────────────────────────────────────────────────────────
    // TODO: POST {MayChur}/api/sign/xml
    //       { username, password, serial, pin, xmlContent(base64), tagName:"CHUKYDONVI" }
    private async Task<ChuKySoResult> SignViaSoftDreamAsync(
        byte[] xmlBytes, Dictionary<string, string?> config, CancellationToken ct)
    {
        if (!ValidateRequired(config, out var missing,
                "MayChur", "TenDangNhap", "MatKhau", "SoSeri", "MaPin"))
            return ChuKySoResult.Fail(xmlBytes, $"SoftDream CA — Thiếu cấu hình: {missing}");

        log.LogWarning("SoftDream CA signing stub — SDK chưa tích hợp");
        return await Task.FromResult(ChuKySoResult.Fail(xmlBytes,
            "Ký số SoftDream CA: SDK chưa được tích hợp. " +
            "Cần triển khai POST /api/sign/xml với username/password/serial/pin trong SignViaSoftDreamAsync()."));
    }

    // ── Shared helper ─────────────────────────────────────────────────────────
    private static bool ValidateRequired(
        Dictionary<string, string?> config,
        out string missing,
        params string[] keys)
    {
        var absent = keys.Where(k =>
            !config.TryGetValue(k, out var v) || string.IsNullOrWhiteSpace(v)).ToList();
        missing = string.Join(", ", absent);
        return absent.Count == 0;
    }
}

// ── Result DTO ────────────────────────────────────────────────────────────────
public sealed class ChuKySoResult
{
    public bool    Success { get; private init; }
    public byte[]  Bytes   { get; private init; } = [];
    public string  Message { get; private init; } = "";

    public static ChuKySoResult Ok(byte[] bytes, string msg = "Ký số thành công.")
        => new() { Success = true,  Bytes = bytes, Message = msg };

    public static ChuKySoResult Fail(byte[] originalBytes, string msg)
        => new() { Success = false, Bytes = originalBytes, Message = msg };
}
