using Microsoft.AspNetCore.Authentication.Cookies;
using Radzen;
using SchoolDashboard.Components;
using SchoolDashboard.Data;
using SchoolDashboard.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddRadzenComponents();

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddHttpContextAccessor();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.Cookie.Name = "CAND.QuanLyHocVien.Auth";
        o.Cookie.HttpOnly = true;
        o.LoginPath = "/dang-nhap";
        o.AccessDeniedPath = "/dang-nhap";
        o.ExpireTimeSpan = TimeSpan.FromHours(10);
        o.Events = new CookieAuthenticationEvents
        {
            OnRedirectToLogin = ctx =>
            {
                if (ctx.Request.Path.StartsWithSegments("/api"))
                {
                    ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                }
                ctx.Response.Redirect(ctx.RedirectUri);
                return Task.CompletedTask;
            },
            OnRedirectToAccessDenied = ctx =>
            {
                if (ctx.Request.Path.StartsWithSegments("/api"))
                {
                    ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return Task.CompletedTask;
                }
                ctx.Response.Redirect(ctx.RedirectUri);
                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddAuthorization();

// Đăng ký Services & Repositories (Backend)
builder.Services.AddSingleton<CauHinhService>();
builder.Services.AddSingleton<OtpService>();
builder.Services.AddScoped<KhoiTaoCSDL>();
builder.Services.AddScoped<KetNoiCSDL>();
builder.Services.AddScoped<TaiKhoanRepository>();
builder.Services.AddScoped<HoSoCaNhanRepository>();
builder.Services.AddScoped<AnhDaiDienService>();
builder.Services.AddScoped<HoSoDonViRepository>();
builder.Services.AddScoped<HocTapRenLuyenRepository>();
builder.Services.AddScoped<QuanSoDieuHanhRepository>();
builder.Services.AddScoped<PhienNguoiDungService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<KhoiTaoCSDL>().KhoiTao();
    scope.ServiceProvider.GetRequiredService<HoSoCaNhanRepository>().KhoiTao();
}

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapControllers();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
