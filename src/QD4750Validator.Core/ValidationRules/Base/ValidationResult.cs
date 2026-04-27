namespace FHC.XMLCheckData.Core.ValidationRules.Base;

public class FieldError
{
    public string LoaiKiemTra    { get; set; } = "";
    public string MucDo          { get; set; } = "";
    public int    SoDong         { get; set; }
    public string TenField       { get; set; } = "";
    public string GiaTriHienTai  { get; set; } = "";
    public string MoTaLoi        { get; set; } = "";
    public string QuyTac         { get; set; } = "";
}

public class BangValidationResult
{
    public string TenBang        { get; set; } = "";
    public int    TongDong       { get; set; }
    public string TrangThai      { get; set; } = "";
    public List<FieldError> Errors { get; set; } = [];

    public int SoDongLoi      => Errors.Count(e => e.MucDo == Constants.MucDo.Loi);
    public int SoDongCanhBao  => Errors.Count(e => e.MucDo == Constants.MucDo.CanhBao);
    public int SoLoiCauTruc   => Errors.Count(e => e.LoaiKiemTra == Constants.LoaiKiemTra.CauTruc);
    public int SoLoiDuLieu    => Errors.Count(e => e.LoaiKiemTra == Constants.LoaiKiemTra.DinhDang);
    public int SoLoiLienBang  => Errors.Count(e => e.LoaiKiemTra == Constants.LoaiKiemTra.LienBang);
}

public class SessionValidationResult
{
    public Guid   PhienId        { get; set; } = Guid.NewGuid();
    public string NguonDuLieu   { get; set; } = "";
    public string TenFile        { get; set; } = "";
    public DateTime NgayTao      { get; set; } = DateTime.Now;
    public string NguoiTao       { get; set; } = "";
    public int    ThoiGianChay   { get; set; }
    public string TrangThai      { get; set; } = "";
    public List<BangValidationResult> KetQuaBangs { get; set; } = [];

    public int TongLoi       => KetQuaBangs.Sum(b => b.SoDongLoi);
    public int TongCanhBao   => KetQuaBangs.Sum(b => b.SoDongCanhBao);
    public int TongBangFail  => KetQuaBangs.Count(b => b.TrangThai == Constants.TrangThaiKiemTra.Fail);
    public int TongBangPass  => KetQuaBangs.Count(b => b.TrangThai == Constants.TrangThaiKiemTra.Pass);
}
