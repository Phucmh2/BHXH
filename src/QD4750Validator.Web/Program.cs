using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Serilog;
using Serilog.Events;
using FHC.XMLCheckData.Core.Constants;
using FHC.XMLCheckData.Core.Entities;
using FHC.XMLCheckData.Core.Interfaces;
using FHC.XMLCheckData.Core.ValidationRules;
using Microsoft.AspNetCore.Http.Features;
using FHC.XMLCheckData.Web.Config;
using FHC.XMLCheckData.Web.Data;
using FHC.XMLCheckData.Web.Hubs;
using FHC.XMLCheckData.Web.Security;
using FHC.XMLCheckData.Web.Services;

// ── Bootstrap logger (captures startup errors before full config is ready) ──
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // ── Serilog full logger ─────────────────────────────────────────────────
    builder.Host.UseSerilog((ctx, services, lc) =>
    {
        var isDev = ctx.HostingEnvironment.IsDevelopment();
        var logDir = Path.Combine(ctx.HostingEnvironment.ContentRootPath, "logs");

        lc
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .Enrich.WithProperty("Application", "FHC.XMLCheckData")
            .WriteTo.Console(
                restrictedToMinimumLevel: isDev ? LogEventLevel.Information : LogEventLevel.Warning,
                outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
            .WriteTo.File(
                path: Path.Combine(logDir, "app-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 30,
                fileSizeLimitBytes: 50_000_000,
                rollOnFileSizeLimit: true,
                shared: true,
                encoding: System.Text.Encoding.UTF8,
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] [{SourceContext}] {Message:lj}{NewLine}{Exception}");
    });

    // ─── DB ────────────────────────────────────────────────────────────────────
    // GetDecryptedConnectionString tự động giải mã nếu chuỗi có prefix "ENC:"
    // Dùng CoreX.SecurityENC (AES-256-CBC, key = SHA-256(AppId))
    builder.Services.AddDbContext<AppDbContext>(o =>
        o.UseSqlServer(builder.Configuration.GetDecryptedConnectionString("DefaultConnection")));

    // ─── Identity ──────────────────────────────────────────────────────────────
    builder.Services.AddIdentity<ApplicationUser, IdentityRole>(o =>
    {
        // Bỏ toàn bộ ràng buộc độ khoẻ mật khẩu — cho phép đặt bất kỳ
        // (kể cả "123"). UI sẽ cảnh báo khi mật khẩu yếu nhưng không chặn.
        o.Password.RequiredLength         = 1;
        o.Password.RequiredUniqueChars    = 1;
        o.Password.RequireNonAlphanumeric = false;
        o.Password.RequireUppercase       = false;
        o.Password.RequireLowercase       = false;
        o.Password.RequireDigit           = false;
        o.Lockout.MaxFailedAccessAttempts = 5;
        o.Lockout.DefaultLockoutTimeSpan  = TimeSpan.FromMinutes(30);
        // Không yêu cầu email duy nhất — đăng nhập chỉ dùng UserName
        o.User.RequireUniqueEmail         = false;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

    // Custom claim factory: thêm FullName + tự động đọc permission claims từ DB
    builder.Services.AddScoped<IUserClaimsPrincipalFactory<ApplicationUser>,
        AppUserClaimsPrincipalFactory>();

    builder.Services.ConfigureApplicationCookie(o =>
    {
        o.LoginPath        = "/Account/Login";
        o.AccessDeniedPath = "/Account/AccessDenied";
        o.ExpireTimeSpan    = TimeSpan.FromDays(30);  // persistent (rememberMe=true)
        o.SlidingExpiration = true;
    });

    // ─── Config datasource-config.json ─────────────────────────────────────────
    var dsConfigPath = builder.Configuration["DataSourceConfigPath"] ?? "datasource-config.json";
    var dsConfigFull = Path.IsPathRooted(dsConfigPath) ? dsConfigPath
        : Path.Combine(builder.Environment.ContentRootPath, dsConfigPath);
    builder.Configuration.AddJsonFile(dsConfigFull, optional: true, reloadOnChange: true);
    builder.Services.Configure<DataSourceConfig>(
        builder.Configuration.GetSection("DataSourceConfig"));
    builder.Services.AddSingleton(sp =>
        builder.Configuration.GetSection("DataSourceConfig").Get<DataSourceConfig>() ?? new DataSourceConfig());

    // ─── Validation Rule Providers (Strategy pattern) ──────────────────────────
    builder.Services.AddScoped<IValidationRuleProvider, Bang1Rules>();
    builder.Services.AddScoped<IValidationRuleProvider, Bang2Rules>();
    builder.Services.AddScoped<IValidationRuleProvider, Bang3Rules>();
    builder.Services.AddScoped<IValidationRuleProvider, Bang4Rules>();
    builder.Services.AddScoped<IValidationRuleProvider, Bang5Rules>();
    builder.Services.AddScoped<IValidationRuleProvider, Bang6Rules>();
    builder.Services.AddScoped<IValidationRuleProvider, Bang7Rules>();
    builder.Services.AddScoped<IValidationRuleProvider, Bang8Rules>();
    builder.Services.AddScoped<IValidationRuleProvider, Bang9Rules>();
    builder.Services.AddScoped<IValidationRuleProvider, Bang10Rules>();
    builder.Services.AddScoped<IValidationRuleProvider, Bang11Rules>();
    builder.Services.AddScoped<IValidationRuleProvider, Bang12Rules>();
    builder.Services.AddScoped<IValidationRuleProvider, Bang13Rules>();
    builder.Services.AddScoped<IValidationRuleProvider, Bang14Rules>();
    builder.Services.AddScoped<IValidationRuleProvider, Bang15Rules>();

    // ─── Services ──────────────────────────────────────────────────────────────
    builder.Services.AddScoped<RuleManagerService>();
    builder.Services.AddScoped<DanhMucService>();
    builder.Services.AddScoped<ThongTu12Service>();
    builder.Services.AddScoped<ValidationService>();
    builder.Services.AddScoped<MenuService>();
    builder.Services.AddScoped<ChuKySoService>();
    builder.Services.AddHttpClient();
    builder.Services.AddScoped<ChuKySoSigningService>();
    builder.Services.AddScoped<BieuMauBHService>();
    builder.Services.AddSingleton<Tt12ExportStorage>();
    builder.Services.AddScoped<Pdf02BHSignerService>();

    // Giám định BHXH (cổng TT12) — Singleton để cache token giữa request
    builder.Services.Configure<FHC.XMLCheckData.Web.Services.GiamDinh.BhxhApiSettings>(
        builder.Configuration.GetSection("BhxhApi"));
    builder.Services.AddSingleton<
        FHC.XMLCheckData.Web.Services.GiamDinh.IGiamDinhBhxhService,
        FHC.XMLCheckData.Web.Services.GiamDinh.GiamDinhBhxhService>();
    builder.Services.AddSignalR();
    builder.Services.AddControllersWithViews();
    builder.Services.AddMemoryCache();

    // ─── Upload / form limits ──────────────────────────────────────────────────
    // Cho phép upload nhiều file XML cùng lúc (hàng nghìn file)
    builder.Services.Configure<FormOptions>(o =>
    {
        // Giới hạn kích thước mỗi section trong multipart body (mỗi file)
        o.MultipartBodyLengthLimit = 1024L * 1024 * 1024; // 1GB/file
        // Giới hạn kích thước toàn bộ body khi buffer
        o.BufferBodyLengthLimit    = 1024L * 1024 * 1024; // 1GB
        // Giới hạn số lượng form values (text field) — tăng lên phòng trường hợp
        o.ValueCountLimit          = 20_000;
        o.KeyLengthLimit           = 4096;
        o.ValueLengthLimit         = int.MaxValue;
    });
    builder.WebHost.ConfigureKestrel(o =>
        o.Limits.MaxRequestBodySize = 1024L * 1024 * 1024); // 1GB

    var app = builder.Build();

    // ─── Middleware ─────────────────────────────────────────────────────────────
    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler("/Home/Error");
        app.UseHsts();
    }

    // Serilog request logging — placed before UseHttpsRedirection
    app.UseSerilogRequestLogging(opts =>
    {
        opts.MessageTemplate = "HTTP {RequestMethod} {RequestPath} → {StatusCode} ({Elapsed:0.000}ms)";
        opts.GetLevel = (httpCtx, elapsed, ex) =>
        {
            if (ex != null) return LogEventLevel.Error;
            var code = httpCtx.Response.StatusCode;
            if (code >= 500) return LogEventLevel.Error;
            if (code >= 400) return LogEventLevel.Warning;
            return LogEventLevel.Information;
        };
    });

    app.UseHttpsRedirection();
    app.UseStaticFiles();
    app.UseRouting();
    app.UseAuthentication();
    app.UseAuthorization();

    app.MapHub<ValidationHub>("/validationHub");
    app.MapControllerRoute("default", "{controller=Home}/{action=Welcome}/{id?}");

    // ─── Seed DB ────────────────────────────────────────────────────────────────
    await SeedAsync(app);

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Ứng dụng khởi động thất bại");
}
finally
{
    await Log.CloseAndFlushAsync();
}

// ============================================================================
static async Task SeedAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var db    = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var cfg   = app.Configuration;

    await db.Database.MigrateAsync();

    // ── Đảm bảo bảng MenuGroups / MenuItems tồn tại ────────────────────────
    await db.Database.ExecuteSqlRawAsync(@"
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'MenuGroups')
BEGIN
    CREATE TABLE [MenuGroups] (
        [Id]        INT           IDENTITY(1,1) NOT NULL,
        [Name]      NVARCHAR(200) NOT NULL,
        [SortOrder] INT           NOT NULL DEFAULT 0,
        [IsVisible] BIT           NOT NULL DEFAULT 1,
        CONSTRAINT [PK_MenuGroups] PRIMARY KEY ([Id])
    );
END

IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'MenuItems')
BEGIN
    CREATE TABLE [MenuItems] (
        [Id]                 INT           IDENTITY(1,1) NOT NULL,
        [GroupId]            INT           NOT NULL,
        [Name]               NVARCHAR(200) NOT NULL,
        [Icon]               NVARCHAR(100) NOT NULL DEFAULT 'fas fa-circle',
        [Controller]         NVARCHAR(100) NOT NULL,
        [Action]             NVARCHAR(100) NOT NULL DEFAULT 'Index',
        [SortOrder]          INT           NOT NULL DEFAULT 0,
        [IsVisible]          BIT           NOT NULL DEFAULT 1,
        [IsSubItem]          BIT           NOT NULL DEFAULT 1,
        [RequiredPermission] NVARCHAR(200) NULL,
        [RequiredRole]       NVARCHAR(100) NULL,
        CONSTRAINT [PK_MenuItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_MenuItems_MenuGroups] FOREIGN KEY ([GroupId])
            REFERENCES [MenuGroups] ([Id]) ON DELETE CASCADE
    );
END");

    // ── Đảm bảo bảng ChuKySoCauHinhs tồn tại ────────────────────────────────
    await db.Database.ExecuteSqlRawAsync(@"
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'ChuKySoCauHinhs')
BEGIN
    CREATE TABLE [ChuKySoCauHinhs] (
        [Id]          INT            IDENTITY(1,1) NOT NULL,
        [NhaCungCap]  VARCHAR(50)    NOT NULL,
        [TenKey]      VARCHAR(100)   NOT NULL,
        [GiaTri]      NVARCHAR(MAX)  NULL,
        [LaNhayCam]   BIT            NOT NULL DEFAULT 0,
        [UpdatedAt]   DATETIME2      NOT NULL DEFAULT GETUTCDATE(),
        [UpdatedBy]   NVARCHAR(200)  NOT NULL DEFAULT '',
        CONSTRAINT [PK_ChuKySoCauHinhs] PRIMARY KEY ([Id])
    );
    CREATE UNIQUE INDEX [IX_ChuKySoCauHinhs_NhaCungCap_TenKey]
        ON [ChuKySoCauHinhs] ([NhaCungCap], [TenKey]);
END");

    // ── Seed menu mặc định ───────────────────────────────────────────────────
    if (!db.MenuGroups.Any())
    {
        var menuGroups = new List<FHC.XMLCheckData.Core.Entities.MenuGroup>
        {
            new() {
                Name = "Tổng Quan", SortOrder = 10, IsVisible = true,
                Items =
                [
                    new() { Name="Dashboard",     Icon="fas fa-tachometer-alt", Controller="Home",      Action="Index",   SortOrder=10, IsVisible=true, IsSubItem=false, RequiredPermission="dashboard" }
                ]
            },
            new() {
                Name = "Kiểm Tra", SortOrder = 20, IsVisible = true,
                Items =
                [
                    new() { Name="Chạy Kiểm Tra", Icon="fas fa-play-circle",    Controller="Validator", Action="Index",   SortOrder=10, IsVisible=true, IsSubItem=false, RequiredPermission="kiem_tra" }
                ]
            },
            new() {
                Name = "Kết Quả", SortOrder = 30, IsVisible = true,
                Items =
                [
                    new() { Name="Lịch Sử",       Icon="fas fa-history",        Controller="LichSu",    Action="Index",   SortOrder=10, IsVisible=true, IsSubItem=false, RequiredPermission="lich_su" }
                ]
            },
            new() {
                Name = "Danh Mục", SortOrder = 40, IsVisible = true,
                Items =
                [
                    new() { Name="01 — Bộ phận CM",          Icon="fas fa-hospital-user",        Controller="DanhMuc", Action="Mau01", SortOrder=10, IsVisible=true, IsSubItem=true, RequiredPermission="danhmuc_01" },
                    new() { Name="02 — Nhân lực KCB",         Icon="fas fa-user-md",              Controller="DanhMuc", Action="Mau02", SortOrder=20, IsVisible=true, IsSubItem=true, RequiredPermission="danhmuc_02" },
                    new() { Name="03 — Thuốc / CPM",          Icon="fas fa-pills",                Controller="DanhMuc", Action="Mau03", SortOrder=30, IsVisible=true, IsSubItem=true, RequiredPermission="danhmuc_03" },
                    new() { Name="04 — Trang TB Y tế",        Icon="fas fa-stethoscope",          Controller="DanhMuc", Action="Mau04", SortOrder=40, IsVisible=true, IsSubItem=true, RequiredPermission="danhmuc_04" },
                    new() { Name="05 — Dịch vụ KCB",          Icon="fas fa-hand-holding-medical", Controller="DanhMuc", Action="Mau05", SortOrder=50, IsVisible=true, IsSubItem=true, RequiredPermission="danhmuc_05" },
                    new() { Name="06 — TB Y tế thực hiện DV", Icon="fas fa-x-ray",                Controller="DanhMuc", Action="Mau06", SortOrder=60, IsVisible=true, IsSubItem=true, RequiredPermission="danhmuc_06" },
                ]
            },
            new() {
                Name = "Thông Tư 12", SortOrder = 50, IsVisible = true,
                Items =
                [
                    new() { Name="Kết xuất XML",    Icon="fas fa-file-export",       Controller="ThongTu12", Action="KetXuatXml",     SortOrder=10, IsVisible=true, IsSubItem=true, RequiredPermission="tt12_ket_xuat" },
                    new() { Name="Biểu Mẫu 01/BH",  Icon="fas fa-file-invoice-dollar",Controller="ThongTu12", Action="BieuMau01BH",    SortOrder=15, IsVisible=true, IsSubItem=true, RequiredPermission="tt12_01bh" },
                    new() { Name="Biểu Mẫu 02/BH",  Icon="fas fa-file-medical-alt",  Controller="ThongTu12", Action="BieuMau02BH",    SortOrder=20, IsVisible=true, IsSubItem=true, RequiredPermission="tt12_02bh" },
                    new() { Name="Lịch Sử 02/BH",    Icon="fas fa-clock-rotate-left", Controller="ThongTu12", Action="LichSuPhien02BH",SortOrder=25, IsVisible=true, IsSubItem=true, RequiredPermission="tt12_02bh" },
                    new() { Name="Cấu Hình Field",   Icon="fas fa-sliders-h",         Controller="ThongTu12", Action="CauHinhField",   SortOrder=30, IsVisible=true, IsSubItem=true, RequiredPermission="tt12_cau_hinh" },
                ]
            },
            new() {
                Name = "Quản Trị", SortOrder = 60, IsVisible = true,
                Items =
                [
                    new() { Name="Cấu Hình SP",          Icon="fas fa-cogs",        Controller="CauHinh",      Action="StoredProc", SortOrder=10, IsVisible=true, IsSubItem=false, RequiredPermission="admin_sp" },
                    new() { Name="Cấu Hình Field",        Icon="fas fa-sliders-h",   Controller="CauHinh",      Action="Fields",     SortOrder=20, IsVisible=true, IsSubItem=false, RequiredPermission="admin_field" },
                    new() { Name="Quy Tắc Kiểm Tra",      Icon="fas fa-code-branch", Controller="QuanTriRules", Action="Index",      SortOrder=30, IsVisible=true, IsSubItem=false, RequiredPermission="admin_quy_tac" },
                    new() { Name="Quản Lý Người Dùng",    Icon="fas fa-users-cog",   Controller="User",         Action="Index",      SortOrder=40, IsVisible=true, IsSubItem=false, RequiredPermission="admin_user" },
                    new() { Name="Quản Lý Menu",           Icon="fas fa-bars",        Controller="MenuManager",  Action="Index",      SortOrder=50, IsVisible=true, IsSubItem=false, RequiredPermission="admin_menu" },
                    new() { Name="Thông Tin Đơn Vị",       Icon="fas fa-hospital",    Controller="DonVi",        Action="ThongTinDonVi", SortOrder=60, IsVisible=true, IsSubItem=false, RequiredPermission="admin_don_vi" },
                ]
            },
        };
        db.MenuGroups.AddRange(menuGroups);
        await db.SaveChangesAsync();
    }

    // ── Backfill RequiredPermission cho mọi menu item (DB đã seed từ trước) ──
    // Với admin items: thay RequiredRole="ADMIN" → RequiredPermission="admin_*"
    // (ADMIN role vẫn bypass mọi permission check qua layout logic).
    {
        // (Controller, Action, Permission, ClearRole?)
        var backfill = new (string Controller, string Action, string Permission, bool ClearRole)[]
        {
            // Tổng Quan / Kết Quả / Kiểm Tra
            ("Home",         "Index",      "dashboard",       false),
            ("Validator",    "Index",      "kiem_tra",        false),
            ("LichSu",       "Index",      "lich_su",         false),

            // Thông Tư 12 — tách 01BH/02BH
            ("ThongTu12",    "KetXuatXml",   "tt12_ket_xuat", false),
            ("ThongTu12",    "BieuMau01BH",  "tt12_01bh",     false),
            ("ThongTu12",    "BieuMau02BH",  "tt12_02bh",     false),
            ("ThongTu12",    "CauHinhField", "tt12_cau_hinh", false),

            // Quản Trị — chuyển từ Role → Permission
            ("CauHinh",      "StoredProc", "admin_sp",        true),
            ("CauHinh",      "Fields",     "admin_field",     true),
            ("QuanTriRules", "Index",      "admin_quy_tac",   true),
            ("User",         "Index",      "admin_user",      true),
            ("MenuManager",  "Index",      "admin_menu",      true),
            ("ChuKySo",      "CauHinh",    "admin_cks",       true),
            ("DonVi",        "ThongTinDonVi", "admin_don_vi",  true),
        };

        // Các giá trị legacy cần migrate sang permission mới
        var legacyPerms = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "tt12_bieu_mau",   // gộp 01BH/02BH cũ → split sang tt12_01bh / tt12_02bh
        };

        foreach (var (ctrl, act, perm, clearRole) in backfill)
        {
            var items = await db.MenuItems
                .Where(i => i.Controller == ctrl && i.Action == act).ToListAsync();
            foreach (var item in items)
            {
                // Cập nhật permission khi NULL HOẶC vẫn đang dùng legacy code
                if (string.IsNullOrEmpty(item.RequiredPermission)
                    || legacyPerms.Contains(item.RequiredPermission))
                {
                    item.RequiredPermission = perm;
                }

                // Bỏ ràng buộc role cho admin items → để giao bằng permission
                if (clearRole && item.RequiredRole == "ADMIN")
                    item.RequiredRole = null;
            }
        }
        await db.SaveChangesAsync();
    }

    // ── Đảm bảo menu item "Lịch Sử 02/BH" tồn tại trong nhóm Thông Tư 12 ──
    {
        var tt12Grp = await db.MenuGroups.Include(g => g.Items)
            .FirstOrDefaultAsync(g => g.Name == "Thông Tư 12");
        if (tt12Grp != null && !tt12Grp.Items.Any(i => i.Action == "LichSuPhien02BH"))
        {
            db.MenuItems.Add(new FHC.XMLCheckData.Core.Entities.MenuItem
            {
                GroupId            = tt12Grp.Id,
                Name               = "Lịch Sử 02/BH",
                Icon               = "fas fa-clock-rotate-left",
                Controller         = "ThongTu12",
                Action             = "LichSuPhien02BH",
                SortOrder          = 25,
                IsVisible          = true,
                IsSubItem          = true,
                RequiredPermission = "tt12_02bh",
            });
            await db.SaveChangesAsync();
        }
    }

    // ── Đảm bảo menu item "Thông Tin Đơn Vị" tồn tại trong nhóm Quản Trị ──
    {
        var grp = await db.MenuGroups.Include(g => g.Items)
            .FirstOrDefaultAsync(g => g.Name == "Quản Trị");
        if (grp != null && !grp.Items.Any(i => i.Controller == "DonVi" && i.Action == "ThongTinDonVi"))
        {
            var maxOrd = grp.Items.Any() ? grp.Items.Max(i => i.SortOrder) : 0;
            db.MenuItems.Add(new FHC.XMLCheckData.Core.Entities.MenuItem
            {
                GroupId            = grp.Id,
                Name               = "Thông Tin Đơn Vị",
                Icon               = "fas fa-hospital",
                Controller         = "DonVi",
                Action             = "ThongTinDonVi",
                SortOrder          = maxOrd + 10,
                IsVisible          = true,
                IsSubItem          = false,
                RequiredPermission = "admin_don_vi",
            });
            await db.SaveChangesAsync();
        }
    }

    // ── Đảm bảo menu item Chữ Ký Số tồn tại trong nhóm Quản Trị ────────────
    {
        var adminGrp = await db.MenuGroups
            .Include(g => g.Items)
            .FirstOrDefaultAsync(g => g.Name == "Quản Trị");
        if (adminGrp != null && !adminGrp.Items.Any(i => i.Controller == "ChuKySo" && i.Action == "CauHinh"))
        {
            var maxOrd = adminGrp.Items.Any() ? adminGrp.Items.Max(i => i.SortOrder) : 0;
            db.MenuItems.Add(new FHC.XMLCheckData.Core.Entities.MenuItem
            {
                GroupId            = adminGrp.Id,
                Name               = "Chữ Ký Số (Doanh Nghiệp)",
                Icon               = "fas fa-certificate",
                Controller         = "ChuKySo",
                Action             = "CauHinh",
                SortOrder          = maxOrd + 10,
                IsVisible          = true,
                IsSubItem          = false,
                RequiredPermission = "admin_cks",
            });
            await db.SaveChangesAsync();
        }
    }

    // ── Bỏ menu "CKS Cá Nhân" khỏi sidebar (đã chuyển vào dropdown user trong header) ──
    {
        var oldPersonalCks = await db.MenuItems
            .Where(i => i.Controller == "ChuKySo" && i.Action == "CauHinhCaNhan")
            .ToListAsync();
        if (oldPersonalCks.Count > 0)
        {
            db.MenuItems.RemoveRange(oldPersonalCks);
            await db.SaveChangesAsync();
        }
    }

    // ── Đảm bảo bảng ThongTu12CauHinhFields tồn tại ────────────────────────
    await db.Database.ExecuteSqlRawAsync(@"
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE name = 'ThongTu12CauHinhFields')
BEGIN
    CREATE TABLE [ThongTu12CauHinhFields] (
        [Id]            INT            IDENTITY(1,1) NOT NULL,
        [MauType]       NVARCHAR(20)   NOT NULL,
        [FieldName]     NVARCHAR(100)  NOT NULL,
        [IsRequired]    BIT            NULL,
        [DataType]      NVARCHAR(50)   NULL,
        [MaxLength]     INT            NULL,
        [DateFormat]    NVARCHAR(50)   NULL,
        [AllowedValues] NVARCHAR(500)  NULL,
        [RegexPattern]  NVARCHAR(500)  NULL,
        [GhiChu]        NVARCHAR(1000) NULL,
        [UpdatedAt]     DATETIME2      NOT NULL DEFAULT GETUTCDATE(),
        [UpdatedBy]     NVARCHAR(200)  NOT NULL DEFAULT '',
        CONSTRAINT [PK_ThongTu12CauHinhFields] PRIMARY KEY ([Id])
    );
    CREATE UNIQUE INDEX [IX_ThongTu12CauHinhFields_MauType_FieldName]
        ON [ThongTu12CauHinhFields] ([MauType], [FieldName]);
END");

    // Roles
    foreach (var role in new[] { "ADMIN", "MANAGER", "VALIDATOR", "VIEWER" })
        if (!await roles.RoleExistsAsync(role))
            await roles.CreateAsync(new IdentityRole(role));

    // Tài khoản Admin mặc định — dùng UserName (không phải email)
    var adminUserName = cfg["AppSettings:AdminUserName"] ?? "Admin";
    var adminPwd      = cfg["AppSettings:DefaultAdminPassword"] ?? "Admin@123456";
    if (await users.FindByNameAsync(adminUserName) is null)
    {
        var admin = new ApplicationUser
        {
            UserName  = adminUserName,
            Email     = adminUserName + "@local",   // placeholder, không dùng để đăng nhập
            FullName  = "Administrator",
            IsActive  = true
        };
        var result = await users.CreateAsync(admin, adminPwd);
        if (result.Succeeded)
            await users.AddToRoleAsync(admin, "ADMIN");
    }

    // Seed quy tắc nội bảng (CrossField) theo QĐ 4750 / QĐ 3176
    if (!db.QuyTacTrongBangs.Any())
    {
        var now = DateTime.UtcNow;
        var quyTacs = new List<FHC.XMLCheckData.Core.Entities.QuyTacTrongBang>
        {
            // ── XML 1 (Tổng hợp KCB) ────────────────────────────────────────────
            new() { TenBang="BANG1", TenField="NGAY_RA",           CompareOperator=">=", CompareField="NGAY_VAO",
                    MoTa="Thời điểm ra viện phải >= thời điểm vào KCB",
                    MucDo=FHC.XMLCheckData.Core.Constants.MucDo.Loi, IsActive=true, NgayTao=now, NguoiTao="SYSTEM" },
            new() { TenBang="BANG1", TenField="NGAY_VAO_NOI_TRU",  CompareOperator=">=", CompareField="NGAY_VAO",
                    MoTa="Thời điểm vào nội trú phải >= thời điểm vào KCB (khi có giá trị)",
                    MucDo=FHC.XMLCheckData.Core.Constants.MucDo.Loi, IsActive=true, NgayTao=now, NguoiTao="SYSTEM" },
            new() { TenBang="BANG1", TenField="GT_THE_DEN",         CompareOperator=">=", CompareField="GT_THE_TU",
                    MoTa="Ngày hết giá trị thẻ BHYT phải >= ngày bắt đầu giá trị thẻ (khi có giá trị)",
                    MucDo=FHC.XMLCheckData.Core.Constants.MucDo.Loi, IsActive=true, NgayTao=now, NguoiTao="SYSTEM" },

            // ── XML 2 (Thuốc) ────────────────────────────────────────────────────
            new() { TenBang="BANG2", TenField="NGAY_TH_YL", CompareOperator=">=", CompareField="NGAY_YL",
                    MoTa="NGAY_TH_YL (ngày thực hiện y lệnh) phải >= NGAY_YL (ngày ra y lệnh)",
                    MucDo=FHC.XMLCheckData.Core.Constants.MucDo.Loi, IsActive=true, NgayTao=now, NguoiTao="SYSTEM" },

            // ── XML 3 (DVKT / VTYT) ──────────────────────────────────────────────
            new() { TenBang="BANG3", TenField="NGAY_TH_YL", CompareOperator=">=", CompareField="NGAY_YL",
                    MoTa="NGAY_TH_YL (ngày thực hiện y lệnh) phải >= NGAY_YL (ngày ra y lệnh)",
                    MucDo=FHC.XMLCheckData.Core.Constants.MucDo.Loi, IsActive=true, NgayTao=now, NguoiTao="SYSTEM" },
            new() { TenBang="BANG3", TenField="NGAY_KQ",    CompareOperator=">=", CompareField="NGAY_YL",
                    MoTa="NGAY_KQ (ngày trả kết quả) phải >= NGAY_YL (ngày ra y lệnh) — khi có giá trị",
                    MucDo=FHC.XMLCheckData.Core.Constants.MucDo.Loi, IsActive=true, NgayTao=now, NguoiTao="SYSTEM" },

            // ── XML 7 (Giấy ra viện) ─────────────────────────────────────────────
            new() { TenBang="BANG7", TenField="NGAY_RA",           CompareOperator=">=", CompareField="NGAY_VAO",
                    MoTa="Ngày ra viện phải >= ngày vào viện",
                    MucDo=FHC.XMLCheckData.Core.Constants.MucDo.Loi, IsActive=true, NgayTao=now, NguoiTao="SYSTEM" },
            new() { TenBang="BANG7", TenField="NGOAITRU_DENNGAY",  CompareOperator=">=", CompareField="NGOAITRU_TUNGAY",
                    MoTa="NGOAITRU_DENNGAY phải >= NGOAITRU_TUNGAY (khi có giá trị)",
                    MucDo=FHC.XMLCheckData.Core.Constants.MucDo.Loi, IsActive=true, NgayTao=now, NguoiTao="SYSTEM" },

            // ── XML 8 (Tóm tắt HSBA) ─────────────────────────────────────────────
            new() { TenBang="BANG8", TenField="NGAY_RA", CompareOperator=">=", CompareField="NGAY_VAO",
                    MoTa="Ngày ra viện phải >= ngày vào viện",
                    MucDo=FHC.XMLCheckData.Core.Constants.MucDo.Loi, IsActive=true, NgayTao=now, NguoiTao="SYSTEM" },

            // ── XML 10 (Nghỉ dưỡng thai) ─────────────────────────────────────────
            new() { TenBang="BANG10", TenField="DEN_NGAY", CompareOperator=">=", CompareField="TU_NGAY",
                    MoTa="Đến ngày phải >= từ ngày nghỉ dưỡng thai",
                    MucDo=FHC.XMLCheckData.Core.Constants.MucDo.Loi, IsActive=true, NgayTao=now, NguoiTao="SYSTEM" },

            // ── XML 11 (Nghỉ việc hưởng BHXH) ───────────────────────────────────
            new() { TenBang="BANG11", TenField="DEN_NGAY", CompareOperator=">=", CompareField="TU_NGAY",
                    MoTa="Đến ngày phải >= từ ngày nghỉ việc hưởng BHXH",
                    MucDo=FHC.XMLCheckData.Core.Constants.MucDo.Loi, IsActive=true, NgayTao=now, NguoiTao="SYSTEM" },

            // ── XML 13 (Giấy chuyển tuyến) ───────────────────────────────────────
            new() { TenBang="BANG13", TenField="NGAY_RA",          CompareOperator=">=", CompareField="NGAY_VAO",
                    MoTa="Ngày ra phải >= ngày vào (khi có giá trị)",
                    MucDo=FHC.XMLCheckData.Core.Constants.MucDo.Loi, IsActive=true, NgayTao=now, NguoiTao="SYSTEM" },
            new() { TenBang="BANG13", TenField="NGAY_VAO_NOI_TRU", CompareOperator=">=", CompareField="NGAY_VAO",
                    MoTa="Ngày vào nội trú phải >= ngày vào KCB (khi có giá trị)",
                    MucDo=FHC.XMLCheckData.Core.Constants.MucDo.Loi, IsActive=true, NgayTao=now, NguoiTao="SYSTEM" },

            // ── XML 14 (Giấy hẹn khám lại) ───────────────────────────────────────
            new() { TenBang="BANG14", TenField="NGAY_RA",          CompareOperator=">=", CompareField="NGAY_VAO",
                    MoTa="Ngày ra phải >= ngày vào (khi có giá trị)",
                    MucDo=FHC.XMLCheckData.Core.Constants.MucDo.Loi, IsActive=true, NgayTao=now, NguoiTao="SYSTEM" },
            new() { TenBang="BANG14", TenField="NGAY_VAO_NOI_TRU", CompareOperator=">=", CompareField="NGAY_VAO",
                    MoTa="Ngày vào nội trú phải >= ngày vào KCB (khi có giá trị)",
                    MucDo=FHC.XMLCheckData.Core.Constants.MucDo.Loi, IsActive=true, NgayTao=now, NguoiTao="SYSTEM" },
        };
        db.QuyTacTrongBangs.AddRange(quyTacs);
        await db.SaveChangesAsync();
    }

    // Seed cấu hình SP mặc định
    if (!db.CauHinhStoredProcs.Any())
    {
        var defaults = BangCode.TenBang.Keys.Select(code => new FHC.XMLCheckData.Core.Entities.CauHinhStoredProc
        {
            TenBang   = code,
            TenSP     = $"sp_export_{code.ToLower()}",
            MoTa      = BangCode.TenBang[code],
            UpdatedBy = "SYSTEM"
        });
        db.CauHinhStoredProcs.AddRange(defaults);
        await db.SaveChangesAsync();
    }

    // Seed cấu hình SP cho biểu mẫu 01BH/02BH
    if (!db.BieuMauSpConfigs.Any())
    {
        db.BieuMauSpConfigs.AddRange(
            new FHC.XMLCheckData.Core.Entities.BieuMauSpConfig
            {
                MauType   = "01BH",
                TenSP     = "sp_export_bieu_mau_01bh",
                MoTa      = "SP trả về chi tiết chi phí KCB theo mẫu 01/BH (tham số @TuNgay, @DenNgay)",
                UpdatedBy = "SYSTEM",
            },
            new FHC.XMLCheckData.Core.Entities.BieuMauSpConfig
            {
                MauType   = "02BH",
                TenSP     = "sp_export_bieu_mau_02bh",
                MoTa      = "SP trả về tổng hợp chi phí KCB theo mẫu 02/BH (tham số @TuNgay, @DenNgay)",
                UpdatedBy = "SYSTEM",
            });
        await db.SaveChangesAsync();
    }

    // Thêm menu "Biểu Mẫu 01/BH" nếu chưa có
    {
        var tt12 = db.MenuGroups.Include(g => g.Items).FirstOrDefault(g => g.Name == "Thông Tư 12");
        if (tt12 != null && !tt12.Items.Any(i => i.Action == "BieuMau01BH"))
        {
            tt12.Items.Add(new FHC.XMLCheckData.Core.Entities.MenuItem
            {
                Name               = "Biểu Mẫu 01/BH",
                Icon               = "fas fa-file-invoice-dollar",
                Controller         = "ThongTu12",
                Action             = "BieuMau01BH",
                SortOrder          = 15,   // nằm giữa "Kết xuất XML" và "Biểu Mẫu 02/BH"
                IsVisible          = true,
                IsSubItem          = true,
                RequiredPermission = "tt12_bieu_mau",
            });
            await db.SaveChangesAsync();
        }
    }
}
