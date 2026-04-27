using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using FHC.XMLCheckData.Core.Entities;

namespace FHC.XMLCheckData.Web.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<PhienKiemTra>     PhienKiemTras     { get; set; }
    public DbSet<KetQuaBang>       KetQuaBangs       { get; set; }
    public DbSet<ChiTietLoi>       ChiTietLois       { get; set; }
    public DbSet<CauHinhStoredProc> CauHinhStoredProcs { get; set; }
    public DbSet<CauHinhField>           CauHinhFields           { get; set; }
    public DbSet<ThongTu12CauHinhField>  ThongTu12CauHinhFields  { get; set; }
    public DbSet<MenuGroup>              MenuGroups               { get; set; }
    public DbSet<MenuItem>               MenuItems                { get; set; }
    public DbSet<QuyTacTrongBang>       QuyTacTrongBangs       { get; set; }
    public DbSet<QuyTacLienBang>        QuyTacLienBangs        { get; set; }
    public DbSet<ChuKySoCauHinh>        ChuKySoCauHinhs        { get; set; }
    public DbSet<BieuMauSpConfig>       BieuMauSpConfigs       { get; set; }
    public DbSet<TT12PhienKetXuat>      TT12PhienKetXuats      { get; set; }
    public DbSet<DonViThongTin>         DonViThongTins         { get; set; }

    // Danh mục MAU_01 – MAU_06
    public DbSet<DmBoPhanChuyenMon>     DmBoPhanChuyenMons     { get; set; }
    public DbSet<DmNhanLucKCB>          DmNhanLucKCBs          { get; set; }
    public DbSet<DmThuocChePhamMau>     DmThuocChePhamMaus     { get; set; }
    public DbSet<DmTrangThietBiYT>      DmTrangThietBiYTs      { get; set; }
    public DbSet<DmDichVuKCB>           DmDichVuKCBs           { get; set; }
    public DbSet<DmDichVuKCBThuocPX>    DmDichVuKCBThuocPXs    { get; set; }
    public DbSet<DmThietBiYTThucHienDV> DmThietBiYTThucHienDVs { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<PhienKiemTra>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasMany(x => x.KetQuaBangs).WithOne(k => k.Phien).HasForeignKey(k => k.PhienId);
        });

        builder.Entity<KetQuaBang>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasMany(x => x.ChiTietLois).WithOne(c => c.KetQuaBang).HasForeignKey(c => c.KetQuaBangId);
        });

        builder.Entity<ChiTietLoi>(e => e.HasKey(x => x.Id));

        builder.Entity<CauHinhStoredProc>(e => e.HasKey(x => x.TenBang));

        builder.Entity<CauHinhField>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.TenBang, x.TenField }).IsUnique();
        });

        builder.Entity<ThongTu12CauHinhField>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.MauType, x.FieldName }).IsUnique();
        });

        builder.Entity<MenuGroup>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasMany(x => x.Items).WithOne(i => i.Group).HasForeignKey(i => i.GroupId).OnDelete(DeleteBehavior.Cascade);
        });
        builder.Entity<MenuItem>(e => e.HasKey(x => x.Id));

        builder.Entity<QuyTacTrongBang>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.TenBang, x.TenField, x.CompareField });
        });

        builder.Entity<QuyTacLienBang>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.BangCon, x.FieldCon, x.BangCha, x.FieldCha });
        });

        builder.Entity<ChuKySoCauHinh>(e =>
        {
            e.HasKey(x => x.Id);
            // Unique theo (OwnerUserId, NhaCungCap, TenKey) — null OwnerUserId = config tổ chức
            e.HasIndex(x => new { x.OwnerUserId, x.NhaCungCap, x.TenKey }).IsUnique();
        });

        builder.Entity<BieuMauSpConfig>(e => e.HasKey(x => x.MauType));

        builder.Entity<DonViThongTin>(e => e.HasKey(x => x.Id));

        builder.Entity<TT12PhienKetXuat>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.MauType, x.NgayTao });
        });

        // ── Danh mục ────────────────────────────────────────────────────────
        builder.Entity<DmBoPhanChuyenMon>(e =>  { e.HasKey(x => x.Id); e.HasIndex(x => new { x.MA_CSKCB, x.MA_KHOA }); });
        builder.Entity<DmNhanLucKCB>(e =>        { e.HasKey(x => x.Id); e.HasIndex(x => new { x.MA_CSKCB, x.MA_KHOA }); });
        builder.Entity<DmThuocChePhamMau>(e =>   { e.HasKey(x => x.Id); e.HasIndex(x => new { x.MA_CSKCB, x.MA_THUOC }); });
        builder.Entity<DmTrangThietBiYT>(e =>    { e.HasKey(x => x.Id); e.HasIndex(x => new { x.MA_CSKCB, x.MA_VAT_TU }); });
        builder.Entity<DmDichVuKCB>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.MA_CSKCB, x.MA_DICH_VU });
            e.HasMany(x => x.ThuocPXItems).WithOne(t => t.DichVu).HasForeignKey(t => t.DichVuId).OnDelete(DeleteBehavior.Cascade);
        });
        builder.Entity<DmDichVuKCBThuocPX>(e => { e.HasKey(x => x.Id); });
        builder.Entity<DmThietBiYTThucHienDV>(e => { e.HasKey(x => x.Id); e.HasIndex(x => new { x.MA_CSKCB, x.MA_MAY }); });
    }
}
