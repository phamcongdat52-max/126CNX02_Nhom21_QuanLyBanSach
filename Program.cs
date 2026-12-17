using Microsoft.AspNetCore.Authentication.Cookies;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLySachWeb.Data;
using QuanLySachWeb.Models;

var builder = WebApplication.CreateBuilder(args);


builder.Services.AddControllersWithViews(options =>
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

var connection = builder.Configuration.GetConnectionString("QuanLySach")
    ?? throw new InvalidOperationException("Thiếu kết nối QuanLySach");

builder.Services.AddDbContext<QuanLySachContext>(options =>
    options.UseSqlServer(connection));

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Events.OnRedirectToLogin = context =>
        {
            if (context.Request.Path.StartsWithSegments("/NguoiMua"))
                context.Response.Redirect(context.Request.PathBase + "/NguoiMua/DangNhap");
            else context.Response.Redirect(context.RedirectUri);
            return Task.CompletedTask;
        };
        options.LoginPath = "/TaiKhoan/DangNhap";
        options.AccessDeniedPath = "/TaiKhoan/TuChoi";
    });

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options => options.IdleTimeout = TimeSpan.FromMinutes(30));

var app = builder.Build();
TaoXML.ThuMucGoc = app.Environment.ContentRootPath;

// Tạo hoặc cập nhật 7 tệp XML khi website khởi động.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<QuanLySachContext>();
    try
    {
        var sql = File.ReadAllText(Path.Combine(app.Environment.ContentRootPath, "Data", "CapNhatGioHang.sql"));
        await db.Database.ExecuteSqlRawAsync(sql);
    }
    catch (Exception ex) when (ex.GetBaseException() is Microsoft.Data.SqlClient.SqlException)
    {
        app.Logger.LogError(ex, "Kiểm tra kết nối SQL và quyền cập nhật TaiKhoan, GioHang.");
    }
    if (!await TaoXML.DongBoSauKhiLuu(db))
        app.Logger.LogWarning("Chưa xuất được XML khi khởi động. Có thể xuất lại trong trang dữ liệu XML.");
}

if (!app.Environment.IsDevelopment())
    app.UseExceptionHandler("/Home/Error");

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.Use(async (context, next) =>
{
    try { await next(); }
    catch (Exception error) when (error.GetBaseException() is Microsoft.Data.SqlClient.SqlException && !context.Response.HasStarted)
    {
        context.Response.StatusCode = 503;
        context.Response.ContentType = "text/plain; charset=utf-8";
        await context.Response.WriteAsync("Tạm thời không kết nối được cơ sở dữ liệu. Hãy kiểm tra đơn của bạn trước khi thử lại.");
    }
});
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute("default",
    "{controller=Sach}/{action=Index}/{id?}");

app.Run();
