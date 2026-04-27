IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
GO

CREATE TABLE [AspNetRoles] (
    [Id] nvarchar(450) NOT NULL,
    [Name] nvarchar(256) NULL,
    [NormalizedName] nvarchar(256) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [AspNetUsers] (
    [Id] nvarchar(450) NOT NULL,
    [FullName] nvarchar(max) NOT NULL,
    [IsActive] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [LastLoginAt] datetime2 NULL,
    [UserName] nvarchar(256) NULL,
    [NormalizedUserName] nvarchar(256) NULL,
    [Email] nvarchar(256) NULL,
    [NormalizedEmail] nvarchar(256) NULL,
    [EmailConfirmed] bit NOT NULL,
    [PasswordHash] nvarchar(max) NULL,
    [SecurityStamp] nvarchar(max) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    [PhoneNumber] nvarchar(max) NULL,
    [PhoneNumberConfirmed] bit NOT NULL,
    [TwoFactorEnabled] bit NOT NULL,
    [LockoutEnd] datetimeoffset NULL,
    [LockoutEnabled] bit NOT NULL,
    [AccessFailedCount] int NOT NULL,
    CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [CauHinhStoredProcs] (
    [TenBang] nvarchar(450) NOT NULL,
    [TenSP] nvarchar(max) NOT NULL,
    [MoTa] nvarchar(max) NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_CauHinhStoredProcs] PRIMARY KEY ([TenBang])
);
GO

CREATE TABLE [PhienKiemTras] (
    [Id] uniqueidentifier NOT NULL,
    [TenPhien] nvarchar(max) NOT NULL,
    [NguonDuLieu] nvarchar(max) NOT NULL,
    [TenFile] nvarchar(max) NULL,
    [TuNgay] nvarchar(max) NULL,
    [DenNgay] nvarchar(max) NULL,
    [MaBV] nvarchar(max) NULL,
    [TrangThai] nvarchar(max) NOT NULL,
    [NgayTao] datetime2 NOT NULL,
    [NguoiTao] nvarchar(max) NOT NULL,
    [ThoiGianChay] int NOT NULL,
    CONSTRAINT [PK_PhienKiemTras] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [AspNetRoleClaims] (
    [Id] int NOT NULL IDENTITY,
    [RoleId] nvarchar(450) NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [AspNetUserClaims] (
    [Id] int NOT NULL IDENTITY,
    [UserId] nvarchar(450) NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [AspNetUserLogins] (
    [LoginProvider] nvarchar(450) NOT NULL,
    [ProviderKey] nvarchar(450) NOT NULL,
    [ProviderDisplayName] nvarchar(max) NULL,
    [UserId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
    CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [AspNetUserRoles] (
    [UserId] nvarchar(450) NOT NULL,
    [RoleId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
    CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [AspNetUserTokens] (
    [UserId] nvarchar(450) NOT NULL,
    [LoginProvider] nvarchar(450) NOT NULL,
    [Name] nvarchar(450) NOT NULL,
    [Value] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
    CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [KetQuaBangs] (
    [Id] uniqueidentifier NOT NULL,
    [PhienId] uniqueidentifier NOT NULL,
    [TenBang] nvarchar(max) NOT NULL,
    [TongDong] int NOT NULL,
    [SoDongLoi] int NOT NULL,
    [SoDongCanhBao] int NOT NULL,
    [SoLoiCauTruc] int NOT NULL,
    [SoLoiDuLieu] int NOT NULL,
    [TrangThai] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_KetQuaBangs] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_KetQuaBangs_PhienKiemTras_PhienId] FOREIGN KEY ([PhienId]) REFERENCES [PhienKiemTras] ([Id]) ON DELETE CASCADE
);
GO

CREATE TABLE [ChiTietLois] (
    [Id] uniqueidentifier NOT NULL,
    [KetQuaBangId] uniqueidentifier NOT NULL,
    [LoaiKiemTra] nvarchar(max) NOT NULL,
    [MucDo] nvarchar(max) NOT NULL,
    [SoDong] int NOT NULL,
    [TenField] nvarchar(max) NOT NULL,
    [GiaTriHienTai] nvarchar(max) NOT NULL,
    [MoTaLoi] nvarchar(max) NOT NULL,
    [QuyTac] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_ChiTietLois] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ChiTietLois_KetQuaBangs_KetQuaBangId] FOREIGN KEY ([KetQuaBangId]) REFERENCES [KetQuaBangs] ([Id]) ON DELETE CASCADE
);
GO

CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
GO

CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL;
GO

CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
GO

CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
GO

CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
GO

CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
GO

CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL;
GO

CREATE INDEX [IX_ChiTietLois_KetQuaBangId] ON [ChiTietLois] ([KetQuaBangId]);
GO

CREATE INDEX [IX_KetQuaBangs_PhienId] ON [KetQuaBangs] ([PhienId]);
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20260421163125_InitialCreate', N'8.0.0');
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

ALTER TABLE [KetQuaBangs] ADD [SoLoiLienBang] int NOT NULL DEFAULT 0;
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20260421230734_AddSoLoiLienBang', N'8.0.0');
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

CREATE TABLE [CauHinhFields] (
    [Id] int NOT NULL IDENTITY,
    [TenBang] nvarchar(450) NOT NULL,
    [TenField] nvarchar(450) NOT NULL,
    [IsRequired] bit NULL,
    [DataType] nvarchar(max) NULL,
    [MaxLength] int NULL,
    [DateFormat] nvarchar(max) NULL,
    [AllowedValues] nvarchar(max) NULL,
    [RegexPattern] nvarchar(max) NULL,
    [MucDo] nvarchar(max) NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_CauHinhFields] PRIMARY KEY ([Id])
);
GO

CREATE UNIQUE INDEX [IX_CauHinhFields_TenBang_TenField] ON [CauHinhFields] ([TenBang], [TenField]);
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20260422030807_AddCauHinhField2', N'8.0.0');
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

CREATE TABLE [QuyTacLienBangs] (
    [Id] int NOT NULL IDENTITY,
    [BangCon] nvarchar(450) NOT NULL,
    [FieldCon] nvarchar(450) NOT NULL,
    [BangCha] nvarchar(450) NOT NULL,
    [FieldCha] nvarchar(450) NOT NULL,
    [LoaiKiemTra] nvarchar(max) NOT NULL,
    [CompareOperator] nvarchar(max) NOT NULL,
    [MoTa] nvarchar(max) NOT NULL,
    [MucDo] nvarchar(max) NOT NULL,
    [BoQuaField] nvarchar(max) NULL,
    [BoQuaGiaTri] nvarchar(max) NULL,
    [IsActive] bit NOT NULL,
    [NgayTao] datetime2 NOT NULL,
    [NguoiTao] nvarchar(max) NOT NULL,
    [NgaySua] datetime2 NULL,
    [NguoiSua] nvarchar(max) NULL,
    CONSTRAINT [PK_QuyTacLienBangs] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [QuyTacTrongBangs] (
    [Id] int NOT NULL IDENTITY,
    [TenBang] nvarchar(450) NOT NULL,
    [TenField] nvarchar(450) NOT NULL,
    [CompareOperator] nvarchar(max) NOT NULL,
    [CompareField] nvarchar(450) NOT NULL,
    [MoTa] nvarchar(max) NOT NULL,
    [MucDo] nvarchar(max) NOT NULL,
    [IsActive] bit NOT NULL,
    [NgayTao] datetime2 NOT NULL,
    [NguoiTao] nvarchar(max) NOT NULL,
    [NgaySua] datetime2 NULL,
    [NguoiSua] nvarchar(max) NULL,
    CONSTRAINT [PK_QuyTacTrongBangs] PRIMARY KEY ([Id])
);
GO

CREATE INDEX [IX_QuyTacLienBangs_BangCon_FieldCon_BangCha_FieldCha] ON [QuyTacLienBangs] ([BangCon], [FieldCon], [BangCha], [FieldCha]);
GO

CREATE INDEX [IX_QuyTacTrongBangs_TenBang_TenField_CompareField] ON [QuyTacTrongBangs] ([TenBang], [TenField], [CompareField]);
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20260423022413_AddQuyTacRules', N'8.0.0');
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

CREATE TABLE [DmBoPhanChuyenMons] (
    [Id] int NOT NULL IDENTITY,
    [STT] int NOT NULL,
    [MA_KHOA] nvarchar(450) NOT NULL,
    [TEN_KHOA] nvarchar(max) NOT NULL,
    [BAN_KHAM] nvarchar(max) NULL,
    [GIUONG_PD] nvarchar(max) NULL,
    [GIUONG_TK] nvarchar(max) NULL,
    [GIUONG_HSTC] nvarchar(max) NULL,
    [GIUONG_HSCC] nvarchar(max) NULL,
    [TU_NGAY] nvarchar(max) NOT NULL,
    [DEN_NGAY] nvarchar(max) NULL,
    [MA_CSKCB] nvarchar(450) NOT NULL,
    [NgayTao] datetime2 NOT NULL,
    [NguoiTao] nvarchar(max) NOT NULL,
    [NgaySua] datetime2 NULL,
    [NguoiSua] nvarchar(max) NULL,
    CONSTRAINT [PK_DmBoPhanChuyenMons] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [DmDichVuKCBs] (
    [Id] int NOT NULL IDENTITY,
    [STT] int NOT NULL,
    [MA_DICH_VU] nvarchar(450) NOT NULL,
    [TEN_DICH_VU] nvarchar(max) NOT NULL,
    [TEN_DVKT_GIA] nvarchar(max) NULL,
    [DON_GIA] nvarchar(max) NULL,
    [QUY_TRINH] nvarchar(max) NULL,
    [SO_LUONG_CGKT] nvarchar(max) NULL,
    [CSKCB_CGKT] nvarchar(max) NULL,
    [CSKCB_CLS] nvarchar(max) NULL,
    [QD_DVKT] nvarchar(max) NULL,
    [QD_PD_GIA] nvarchar(max) NULL,
    [GHI_CHU] nvarchar(max) NULL,
    [TU_NGAY] nvarchar(max) NOT NULL,
    [DEN_NGAY] nvarchar(max) NULL,
    [MA_CSKCB] nvarchar(450) NOT NULL,
    [GIA_THANH_TOAN] nvarchar(max) NULL,
    [NgayTao] datetime2 NOT NULL,
    [NguoiTao] nvarchar(max) NOT NULL,
    [NgaySua] datetime2 NULL,
    [NguoiSua] nvarchar(max) NULL,
    CONSTRAINT [PK_DmDichVuKCBs] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [DmNhanLucKCBs] (
    [Id] int NOT NULL IDENTITY,
    [STT] int NOT NULL,
    [MA_KHOA] nvarchar(450) NOT NULL,
    [TEN_KHOA] nvarchar(max) NOT NULL,
    [HO_TEN] nvarchar(max) NOT NULL,
    [GIOI_TINH] nvarchar(max) NULL,
    [SO_DINH_DANH] nvarchar(max) NULL,
    [CHUCDANH_NN] nvarchar(max) NULL,
    [VI_TRI] nvarchar(max) NULL,
    [MACCHN] nvarchar(max) NULL,
    [NGAYCAP_CCHN] nvarchar(max) NULL,
    [NOICAP_CCHN] nvarchar(max) NULL,
    [PHAMVI_CM] nvarchar(max) NULL,
    [PHAMVI_CMBS] nvarchar(max) NULL,
    [DVKT_KHAC] nvarchar(max) NULL,
    [VB_PHANCONG] nvarchar(max) NULL,
    [THOIGIAN_DK] nvarchar(max) NULL,
    [THOIGIAN_NGAY] nvarchar(max) NULL,
    [THOIGIAN_TUAN] nvarchar(max) NULL,
    [CSKCB_KHAC] nvarchar(max) NULL,
    [CSKCB_CGKT] nvarchar(max) NULL,
    [QD_CGKT] nvarchar(max) NULL,
    [TU_NGAY] nvarchar(max) NOT NULL,
    [DEN_NGAY] nvarchar(max) NULL,
    [MA_CSKCB] nvarchar(450) NOT NULL,
    [NgayTao] datetime2 NOT NULL,
    [NguoiTao] nvarchar(max) NOT NULL,
    [NgaySua] datetime2 NULL,
    [NguoiSua] nvarchar(max) NULL,
    CONSTRAINT [PK_DmNhanLucKCBs] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [DmThietBiYTThucHienDVs] (
    [Id] int NOT NULL IDENTITY,
    [STT] int NOT NULL,
    [TEN_TB] nvarchar(max) NOT NULL,
    [KY_HIEU] nvarchar(max) NULL,
    [CONGTY_SX] nvarchar(max) NULL,
    [NUOC_SX] nvarchar(max) NULL,
    [NAM_SX] nvarchar(max) NULL,
    [NAM_SD] nvarchar(max) NULL,
    [MA_MAY] nvarchar(450) NULL,
    [SO_LUU_HANH] nvarchar(max) NULL,
    [HD_TU] nvarchar(max) NULL,
    [HD_DEN] nvarchar(max) NULL,
    [TU_NGAY] nvarchar(max) NOT NULL,
    [DEN_NGAY] nvarchar(max) NULL,
    [MA_CSKCB] nvarchar(450) NOT NULL,
    [NgayTao] datetime2 NOT NULL,
    [NguoiTao] nvarchar(max) NOT NULL,
    [NgaySua] datetime2 NULL,
    [NguoiSua] nvarchar(max) NULL,
    CONSTRAINT [PK_DmThietBiYTThucHienDVs] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [DmThuocChePhamMaus] (
    [Id] int NOT NULL IDENTITY,
    [STT] int NOT NULL,
    [MA_THUOC] nvarchar(450) NOT NULL,
    [TEN_HOAT_CHAT] nvarchar(max) NOT NULL,
    [TEN_THUOC] nvarchar(max) NOT NULL,
    [DON_VI_TINH] nvarchar(max) NULL,
    [HAM_LUONG] nvarchar(max) NULL,
    [DUONG_DUNG] nvarchar(max) NULL,
    [MA_DUONG_DUNG] nvarchar(max) NULL,
    [DANG_BAO_CHE] nvarchar(max) NULL,
    [SO_DANG_KY] nvarchar(max) NULL,
    [SO_LUONG] nvarchar(max) NULL,
    [DON_GIA] nvarchar(max) NULL,
    [DON_GIA_BH] nvarchar(max) NULL,
    [QUY_CACH] nvarchar(max) NULL,
    [NHA_SX] nvarchar(max) NULL,
    [NUOC_SX] nvarchar(max) NULL,
    [NHA_THAU] nvarchar(max) NULL,
    [TT_THAU] nvarchar(max) NULL,
    [TU_NGAY_HD] nvarchar(max) NULL,
    [DEN_NGAY_HD] nvarchar(max) NULL,
    [MA_CSKCB] nvarchar(450) NOT NULL,
    [LOAI_THUOC] nvarchar(max) NULL,
    [LOAI_THAU] nvarchar(max) NULL,
    [HT_THAU] nvarchar(max) NULL,
    [MA_DVKT] nvarchar(max) NULL,
    [TCCL] nvarchar(max) NULL,
    [BO_PHAN_VT] nvarchar(max) NULL,
    [TEN_KHOA_HOC] nvarchar(max) NULL,
    [NGUON_GOC] nvarchar(max) NULL,
    [PP_CHEBIEN] nvarchar(max) NULL,
    [MA_DL_NHAP] nvarchar(max) NULL,
    [MA_DL_CB] nvarchar(max) NULL,
    [TLHH_CB] nvarchar(max) NULL,
    [TLHH_BQ] nvarchar(max) NULL,
    [MA_CSKCB_THUOC] nvarchar(max) NULL,
    [TU_NGAY] nvarchar(max) NOT NULL,
    [DEN_NGAY] nvarchar(max) NULL,
    [NgayTao] datetime2 NOT NULL,
    [NguoiTao] nvarchar(max) NOT NULL,
    [NgaySua] datetime2 NULL,
    [NguoiSua] nvarchar(max) NULL,
    CONSTRAINT [PK_DmThuocChePhamMaus] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [DmTrangThietBiYTs] (
    [Id] int NOT NULL IDENTITY,
    [STT] int NOT NULL,
    [MA_VAT_TU] nvarchar(450) NOT NULL,
    [NHOM_VAT_TU] nvarchar(max) NULL,
    [TEN_VAT_TU] nvarchar(max) NOT NULL,
    [MA_HIEU] nvarchar(max) NULL,
    [SO_LUU_HANH] nvarchar(max) NULL,
    [TINHNANG_KT] nvarchar(max) NULL,
    [QUY_CACH] nvarchar(max) NULL,
    [HANG_SX] nvarchar(max) NULL,
    [NUOC_SX] nvarchar(max) NULL,
    [DON_VI_TINH] nvarchar(max) NULL,
    [DON_GIA] nvarchar(max) NULL,
    [DON_GIA_BH] nvarchar(max) NULL,
    [TYLE_TT_BH] nvarchar(max) NULL,
    [SO_LUONG] nvarchar(max) NULL,
    [DINH_MUC] nvarchar(max) NULL,
    [NHA_THAU] nvarchar(max) NULL,
    [TT_THAU] nvarchar(max) NULL,
    [TU_NGAY_HD] nvarchar(max) NULL,
    [DEN_NGAY_HD] nvarchar(max) NULL,
    [MA_CSKCB] nvarchar(450) NOT NULL,
    [LOAI_THAU] nvarchar(max) NULL,
    [HT_THAU] nvarchar(max) NULL,
    [MA_CSKCB_TBYT] nvarchar(max) NULL,
    [TU_NGAY] nvarchar(max) NOT NULL,
    [DEN_NGAY] nvarchar(max) NULL,
    [NgayTao] datetime2 NOT NULL,
    [NguoiTao] nvarchar(max) NOT NULL,
    [NgaySua] datetime2 NULL,
    [NguoiSua] nvarchar(max) NULL,
    CONSTRAINT [PK_DmTrangThietBiYTs] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [DmDichVuKCBThuocPXs] (
    [Id] int NOT NULL IDENTITY,
    [DichVuId] int NOT NULL,
    [STT] int NOT NULL,
    [MA_THUOC] nvarchar(max) NOT NULL,
    [TEN_THUOC] nvarchar(max) NULL,
    [SO_DANG_KY] nvarchar(max) NULL,
    [DON_VI_TINH] nvarchar(max) NULL,
    [TT_THAU] nvarchar(max) NULL,
    [DON_GIA_THUOC] nvarchar(max) NULL,
    [DM_NSX_CDD] nvarchar(max) NULL,
    [DM_THUCTE_CDD] nvarchar(max) NULL,
    [LIEU_BQ_PX] nvarchar(max) NULL,
    [TL_THUCTE_BQ_PX] nvarchar(max) NULL,
    [THANH_TIEN_THUOC] nvarchar(max) NULL,
    CONSTRAINT [PK_DmDichVuKCBThuocPXs] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_DmDichVuKCBThuocPXs_DmDichVuKCBs_DichVuId] FOREIGN KEY ([DichVuId]) REFERENCES [DmDichVuKCBs] ([Id]) ON DELETE CASCADE
);
GO

CREATE INDEX [IX_DmBoPhanChuyenMons_MA_CSKCB_MA_KHOA] ON [DmBoPhanChuyenMons] ([MA_CSKCB], [MA_KHOA]);
GO

CREATE INDEX [IX_DmDichVuKCBs_MA_CSKCB_MA_DICH_VU] ON [DmDichVuKCBs] ([MA_CSKCB], [MA_DICH_VU]);
GO

CREATE INDEX [IX_DmDichVuKCBThuocPXs_DichVuId] ON [DmDichVuKCBThuocPXs] ([DichVuId]);
GO

CREATE INDEX [IX_DmNhanLucKCBs_MA_CSKCB_MA_KHOA] ON [DmNhanLucKCBs] ([MA_CSKCB], [MA_KHOA]);
GO

CREATE INDEX [IX_DmThietBiYTThucHienDVs_MA_CSKCB_MA_MAY] ON [DmThietBiYTThucHienDVs] ([MA_CSKCB], [MA_MAY]);
GO

CREATE INDEX [IX_DmThuocChePhamMaus_MA_CSKCB_MA_THUOC] ON [DmThuocChePhamMaus] ([MA_CSKCB], [MA_THUOC]);
GO

CREATE INDEX [IX_DmTrangThietBiYTs_MA_CSKCB_MA_VAT_TU] ON [DmTrangThietBiYTs] ([MA_CSKCB], [MA_VAT_TU]);
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20260423045416_AddDanhMucTables', N'8.0.0');
GO

COMMIT;
GO

