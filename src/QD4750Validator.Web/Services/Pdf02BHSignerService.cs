using System.Security.Cryptography;
using iText.Bouncycastle.X509;
using iText.Commons.Bouncycastle.Cert;
using iText.IO.Font;
using iText.IO.Font.Constants;
using iText.Kernel.Font;
using iText.Kernel.Geom;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas;
using iText.Signatures;
using Org.BouncyCastle.X509;

namespace FHC.XMLCheckData.Web.Services;

/// <summary>
/// Ký PDF theo chuẩn PAdES (CAdES-BES) dùng iText 7 với chữ ký ngoài VNPT CSC.
/// Hỗ trợ 3 vị trí: NGUOILAPBIEU / KETOANTRUONG / THUTRUONGDONVI — ký incremental
/// (append mode) để không phá vỡ chữ ký đã có.
/// </summary>
public class Pdf02BHSignerService
{
    private readonly ChuKySoService        _cksSvc;
    private readonly ChuKySoSigningService _sigSvc;
    private readonly ILogger<Pdf02BHSignerService> _log;

    public Pdf02BHSignerService(
        ChuKySoService cksSvc,
        ChuKySoSigningService sigSvc,
        ILogger<Pdf02BHSignerService> log)
    {
        _cksSvc = cksSvc;
        _sigSvc = sigSvc;
        _log    = log;
    }

    public sealed class SignResult
    {
        public bool    Ok          { get; init; }
        public string? Error       { get; init; }
        public byte[]? SignedPdf   { get; init; }
        public string  SignerName  { get; init; } = "";
        public string  Serial      { get; init; } = "";
        public string  SignedAt    { get; init; } = "";
        public static SignResult Fail(string msg) => new() { Ok = false, Error = msg };
    }

    /// <summary>
    /// Toạ độ (rectangle) trên trang PDF nơi đặt signature widget cho mỗi vị trí.
    /// Page A4 Landscape = 842 × 595 pt. Coordinate gốc ở GÓC DƯỚI-TRÁI.
    /// 3 khối ký nằm ở vùng dưới của trang, mỗi khối ~265pt rộng.
    /// Đặt ở phần TRÊN của khung sig-box (QuestPDF đã chừa Height(50) cho image)
    /// để hai dòng text "Người ký:" + "Ngày ký:" hiển thị bên DƯỚI ảnh.
    /// </summary>
    /// <summary>
    /// Cache BYTES của font file (không phải PdfFont — vì PdfFont gắn với 1 PdfDocument
    /// duy nhất, share giữa các document sẽ lỗi "Pdf indirect object belongs to other PDF
    /// document"). Mỗi lần ký tạo PdfFont mới từ bytes này.
    /// </summary>
    private static byte[]? _cachedVnFontBytes;
    private static readonly object _fontLock = new();

    private static byte[]? LoadVietnameseFontBytes()
    {
        if (_cachedVnFontBytes != null) return _cachedVnFontBytes;
        lock (_fontLock)
        {
            if (_cachedVnFontBytes != null) return _cachedVnFontBytes;

            string[] candidates =
            {
                @"C:\Windows\Fonts\arial.ttf",
                @"C:\Windows\Fonts\tahoma.ttf",
                @"C:\Windows\Fonts\segoeui.ttf",
                "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",
                "/usr/share/fonts/truetype/liberation/LiberationSans-Regular.ttf",
                "/Library/Fonts/Arial.ttf",
            };
            foreach (var p in candidates)
            {
                try
                {
                    if (System.IO.File.Exists(p))
                    {
                        _cachedVnFontBytes = System.IO.File.ReadAllBytes(p);
                        return _cachedVnFontBytes;
                    }
                }
                catch { /* thử font khác */ }
            }
            return null;
        }
    }

    /// <summary>Tạo PdfFont mới cho mỗi PdfDocument — KHÔNG share giữa các document.</summary>
    private static PdfFont LoadVietnameseFont()
    {
        var bytes = LoadVietnameseFontBytes();
        if (bytes != null)
        {
            try
            {
                return PdfFontFactory.CreateFont(
                    bytes,
                    PdfEncodings.IDENTITY_H,
                    PdfFontFactory.EmbeddingStrategy.PREFER_EMBEDDED);
            }
            catch { /* fallback bên dưới */ }
        }
        // Fallback — Helvetica không hỗ trợ tiếng Việt đầy đủ nhưng tránh crash
        return PdfFontFactory.CreateFont(StandardFonts.HELVETICA);
    }

    private static Rectangle GetSignatureRect(string role)
    {
        // PDF coords gốc ở góc dưới-trái. Page A4 Landscape = 842 × 595, margin 24.
        // Footer của QuestPDF chứa: ngày tháng + hàng 3 chữ ký (title+subtitle+image+2 dòng text)
        // + ghi chú. Image area cao 90pt nằm gần đỉnh footer; text "Người ký:"/"Ngày ký:"
        // nằm ngay bên DƯỚI image area (do QuestPDF render).
        // Vị trí image trong PDF (đo từ đáy): y ≈ 86, h = 90 (top ≈ 176).
        // Phải khớp với khối Height(90) trong SignatureBlock.
        // Image rect 2/3 size cũ: 120×60 (trước đây 180×90). y giữ nguyên đáy
        // (86) để 2 dòng text "Người ký/Ngày ký" bên dưới không bị đẩy xuống.
        // x điều chỉnh để vẫn căn giữa cột (mỗi cột rộng ~265pt).
        const float y = 86, h = 60, w = 120;
        return role switch
        {
            "NGUOILAPBIEU"   => new Rectangle( 96, y, w, h),  // center cột 1 (~156)
            "KETOANTRUONG"   => new Rectangle(361, y, w, h),  // center cột 2 (~421)
            "THUTRUONGDONVI" => new Rectangle(626, y, w, h),  // center cột 3 (~686)
            _                => new Rectangle(0, 0, 0, 0),
        };
    }

    /// <summary>
    /// Ký 1 vị trí (role) lên PDF, sử dụng CKS cá nhân của <paramref name="signerUserId"/>.
    /// PDF input có thể là bản unsigned (lần ký đầu) hoặc đã có chữ ký trước (incremental).
    /// Output là PDF mới có thêm chữ ký.
    /// Nếu user có cấu hình ảnh chữ ký → ảnh được stamp tại vị trí ký.
    /// </summary>
    /// <param name="displayName">Định dạng "ChucDanh + FullName" (vd "BS.CKII Nguyễn Thị Mơ")
    /// — hiển thị trong layer text của signature widget khi xem trên Adobe Reader.</param>
    public async Task<SignResult> SignPdfAsync(
        byte[] pdfBytes, string role, string roleLabel, int quy, int nam,
        string signerUserId, string displayName,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(signerUserId))
            return SignResult.Fail("Thiếu userId của người ký.");

        // 1. Lấy CKS active của user
        var activeNcc = await _cksSvc.GetActiveProviderAsync(signerUserId);
        if (string.IsNullOrWhiteSpace(activeNcc))
            return SignResult.Fail(
                "Người ký chưa thiết lập chữ ký số cá nhân. " +
                "Yêu cầu user đăng nhập vào Quản Trị → Chữ Ký Số → Cấu hình của tôi để cấu hình.");

        if (activeNcc != "VNPT")
            return SignResult.Fail($"CKS cá nhân ({activeNcc}) chưa hỗ trợ ký PDF. " +
                                   "Hiện tại chỉ VNPT SmartCA có thể ký PDF (PAdES).");

        var config = await _cksSvc.GetDecryptedAsync(activeNcc, signerUserId);

        // 2. Lấy ảnh chữ ký của user (nếu có)
        var sigImage = await _cksSvc.GetSignatureImageAsync(signerUserId);

        // 3. Tạo external signature wrapper (gọi VNPT CSC khi iText cần)
        var externalSig = new VnptExternalSignature(_sigSvc, activeNcc, config, _log);

        var certInit = await externalSig.InitAsync(ct);
        if (!certInit.ok)
            return SignResult.Fail(certInit.error!);

        // 4. Sign PDF (incremental)
        try
        {
            using var inStream  = new MemoryStream(pdfBytes);
            using var outStream = new MemoryStream();
            using var reader    = new PdfReader(inStream);

            var signer = new PdfSigner(reader, outStream,
                new StampingProperties().UseAppendMode());

            signer.SetFieldName("sig_" + role);

            var appearance = signer.GetSignatureAppearance();
            appearance.SetReason($"Ký số {roleLabel}")
                      .SetLocation($"Báo cáo 02/BH — Quý {quy} năm {nam}")
                      .SetReuseAppearance(false);

            if (sigImage != null && sigImage.Length > 0)
            {
                // ── Visible signature với ảnh chữ ký ─────────────────────────
                try
                {
                    var imgData = iText.IO.Image.ImageDataFactory.Create(sigImage);
                    appearance.SetSignatureGraphic(imgData);
                    appearance.SetRenderingMode(
                        iText.Signatures.PdfSignatureAppearance.RenderingMode.GRAPHIC);
                    appearance.SetPageRect(GetSignatureRect(role));
                }
                catch (Exception imgEx)
                {
                    _log.LogWarning(imgEx, "Không đọc được ảnh chữ ký — ký invisible");
                    appearance.SetPageRect(new Rectangle(0, 0, 0, 0));
                }
            }
            else
            {
                // Chưa có ảnh → ký invisible (chữ ký vẫn hợp lệ về crypto)
                appearance.SetPageRect(new Rectangle(0, 0, 0, 0));
            }

            // Layer text (hiển thị khi hover/click vào signature trên Adobe Reader)
            var nameForDisplay = string.IsNullOrWhiteSpace(displayName)
                                 ? externalSig.SignerName
                                 : displayName;
            var signedAtStr = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");
            appearance.SetLayer2Text(
                $"Người ký: {nameForDisplay}\n" +
                $"Ngày ký: {signedAtStr}");

            // ── Vẽ 2 dòng text "Người ký:" + "Ngày ký:" lên page (overlay)
            //    cùng incremental update với chữ ký → hợp lệ PAdES, không vi phạm
            //    chữ ký trước đó (modification được include trong byte range mới). ──
            try
            {
                var rect = GetSignatureRect(role);
                if (rect.GetWidth() > 0 && rect.GetHeight() > 0)
                {
                    var pdfDoc = signer.GetDocument();
                    var page   = pdfDoc.GetPage(1);
                    var canvas = new PdfCanvas(page);
                    var font   = LoadVietnameseFont();

                    var line1  = $"Người ký: {nameForDisplay}";
                    var line2  = $"Ngày ký: {signedAtStr}";
                    const float fs1 = 9f, fs2 = 8.5f;
                    var w1 = font.GetWidth(line1, fs1);
                    var w2 = font.GetWidth(line2, fs2);
                    var cx = rect.GetX() + rect.GetWidth() / 2f;
                    // Hai dòng nằm NGAY DƯỚI image rect (rect.Y = đáy image)
                    var y1 = rect.GetY() - 12f;
                    var y2 = rect.GetY() - 24f;

                    canvas.SaveState()
                          .BeginText()
                          .SetFontAndSize(font, fs1)
                          .MoveText(cx - w1 / 2f, y1)
                          .ShowText(line1)
                          .EndText()
                          .RestoreState();

                    canvas.SaveState()
                          .BeginText()
                          .SetFontAndSize(font, fs2)
                          .MoveText(cx - w2 / 2f, y2)
                          .ShowText(line2)
                          .EndText()
                          .RestoreState();
                }
            }
            catch (Exception drawEx)
            {
                _log.LogWarning(drawEx,
                    "Không vẽ được text 'Người ký/Ngày ký' lên PDF (signature vẫn hợp lệ)");
            }

            signer.SignDetached(
                externalSig,
                new IX509Certificate[] { externalSig.X509Certificate! },
                null, null, null, 0,
                PdfSigner.CryptoStandard.CADES);

            return new SignResult
            {
                Ok         = true,
                SignedPdf  = outStream.ToArray(),
                SignerName = externalSig.SignerName,
                Serial     = externalSig.Serial,
                SignedAt   = signedAtStr,
            };
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "iText sign PDF lỗi");
            return SignResult.Fail($"Lỗi ký PDF: {ex.Message}");
        }
    }

    // ─────────────────────────────────────────────────────────────────────
    // iText IExternalSignature — wrap VNPT CSC
    // ─────────────────────────────────────────────────────────────────────
    private sealed class VnptExternalSignature : IExternalSignature
    {
        private readonly ChuKySoSigningService _sigSvc;
        private readonly string                _ncc;
        private readonly Dictionary<string, string?> _config;
        private readonly ILogger                _log;

        public string SignerName      { get; private set; } = "";
        public string Serial          { get; private set; } = "";
        public IX509Certificate? X509Certificate { get; private set; }

        public VnptExternalSignature(
            ChuKySoSigningService sigSvc, string ncc,
            Dictionary<string, string?> config, ILogger log)
        {
            _sigSvc = sigSvc;
            _ncc    = ncc;
            _config = config;
            _log    = log;
        }

        /// <summary>Ký thử 1 hash rỗng chỉ để lấy cert → trích SignerName/Serial/X509.</summary>
        public async Task<(bool ok, string? error)> InitAsync(CancellationToken ct)
        {
            // Ký thử 1 hash giả để lấy cert (CSC cần OTP cho mỗi lần authorize,
            // nên thay vì gọi thử, ta gọi trực tiếp khi ký thực và lưu cert sau).
            // → Giải pháp: ký thực luôn. Nhưng iText yêu cầu cert TRƯỚC khi sign.
            //   Ta sẽ ký 1 hash mẫu, nhưng chỉ dùng cert từ response, bỏ signature
            //   (không dùng). Trade-off: tốn 1 OTP cho init.
            //
            // Cách tốt hơn: tách riêng endpoint credentials/info. Ở đây để đơn giản,
            // ta ký luôn và cache cert; khi iText gọi Sign(bytes), ta ký thực.

            // Ký hash dummy để lấy cert (VNPT trả cert trong credentials/info, không
            // cần ký). Tuy nhiên SignHashAsync gộp cả cert+signature trong 1 lượt.
            // → Cache lại 1 lần: gọi luôn 1 lần authorize+signhash với hash rỗng,
            //   nhưng thay vì chi phí OTP kép, ta gọi luôn lần đầu và lưu signature
            //   + cert. Ở Sign(bytes) kế tiếp, nếu hash khớp thì dùng sig cache.
            //
            // Tạm thời: gọi SignHashAsync với 1 hash SHA256 bất kỳ để lấy cert;
            //           signature sẽ bị vứt (không phù hợp hash thực của iText).
            //           Hạn chế của flow này: tốn 2 lần OTP. Người dùng cần biết.
            //
            // Để tiết kiệm OTP: chỉ gọi 1 lần khi iText gọi Sign(bytes), nhưng
            // iText cần cert TRƯỚC → nên ta phải gọi init.
            //
            // LƯU Ý: Tại lần production thực, nên refactor ChuKySoSigningService
            //        thêm method riêng GetCertAsync() chỉ fetch cert không ký.

            var dummyHash = SHA256.HashData(System.Text.Encoding.UTF8.GetBytes("cert-init"));
            var res = await _sigSvc.SignHashAsync(dummyHash, _ncc, _config, ct);
            if (!res.Ok || res.CertBytes == null)
                return (false, res.Error ?? "Không lấy được chứng thư từ VNPT.");

            using var dotnetCert = new System.Security.Cryptography.X509Certificates.X509Certificate2(res.CertBytes);
            SignerName = dotnetCert.GetNameInfo(
                System.Security.Cryptography.X509Certificates.X509NameType.SimpleName, false);
            Serial     = dotnetCert.SerialNumber ?? "";

            // Convert sang iText X509Certificate (BouncyCastle)
            var bcParser = new X509CertificateParser();
            var bcCert   = bcParser.ReadCertificate(res.CertBytes);
            X509Certificate = new X509CertificateBC(bcCert);

            return (true, null);
        }

        // iText 8 API
        public string GetDigestAlgorithmName()    => "SHA256";
        public string GetSignatureAlgorithmName() => "RSA";
        public ISignatureMechanismParams? GetSignatureMechanismParameters() => null;

        public byte[] Sign(byte[] message)
        {
            // iText gọi với message = DER-encoded SignedAttributes.
            // Ta hash SHA256, gọi VNPT, trả raw PKCS#1 signature.
            var hash = SHA256.HashData(message);
            var task = _sigSvc.SignHashAsync(hash, _ncc, _config);
            task.Wait();
            var res = task.Result;
            if (!res.Ok || res.Signature == null)
                throw new InvalidOperationException(
                    "VNPT ký hash PDF thất bại: " + (res.Error ?? "unknown"));
            return res.Signature;
        }
    }
}
