namespace FHC.XMLCheckData.Web.Services.GiamDinh;

/// <summary>
/// Service gửi hồ sơ lên Cổng giám định BHXH theo TT12. Lifetime: Singleton —
/// cache token giữa các request.
/// </summary>
public interface IGiamDinhBhxhService
{
    /// <summary>Gửi 1 file XML đã ký số lên cổng. Auto-login nếu chưa/hết token.</summary>
    /// <param name="loai">Loại hồ sơ TT12 (xác định endpoint + loaiHs).</param>
    /// <param name="signedXmlBytes">Nội dung XML đã ký số (UTF-8 bytes).</param>
    /// <param name="kyQt">Kỳ quyết toán YYYYMM — bắt buộc cho 01BH/02BH.</param>
    Task<BhxhApiResult> GuiAsync(
        LoaiHoSoBhxh loai, byte[] signedXmlBytes,
        string? kyQt = null, CancellationToken ct = default);

    /// <summary>Test kết nối — chỉ login, không gửi file.</summary>
    Task<BhxhApiResult> KiemTraKetNoiAsync(CancellationToken ct = default);
}
