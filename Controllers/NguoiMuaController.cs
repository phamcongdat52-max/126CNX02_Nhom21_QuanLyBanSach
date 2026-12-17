using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLySachWeb.Data;
using QuanLySachWeb.Models;

namespace QuanLySachWeb.Controllers;

public class NguoiMuaController(QuanLySachContext db) : Controller
{


    [HttpGet]
    public IActionResult DangKy() => View(new DangKyKhach());

    [HttpPost]
    public async Task<IActionResult> DangKy(DangKyKhach form)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Sach");
        if (!ModelState.IsValid) return View(form);
        var ten = form.TenDangNhap.ToLowerInvariant();
        if (await db.TaiKhoans.AnyAsync(t => t.TenTaiKhoan == ten))
        {
            ModelState.AddModelError("", "Tên đăng nhập đã được sử dụng.");
            return View(form);
        }
        var tk = new TaiKhoan { TenTaiKhoan = ten, QuyenHan = "KhachHang" };
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync();
            tk.MaKhachHang = await BanHang.TaoMaKhachHang(db);
            var kh = new KhachHang { MaKhachHang = tk.MaKhachHang,
                HoTen = form.HoTen.Trim(), SoDienThoai = form.SoDienThoai };
            db.Add(TaoXML.DongMoi(kh));
            await db.SaveChangesAsync();
            tk = TaoXML.DongMoi(tk);
            tk.MatKhau = form.MatKhau;
            db.Add(tk);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("", "Chưa thể đăng ký. Hãy kiểm tra tên đăng nhập và thử lại.");
            return View(form);
        }
        if (!await TaoXML.DongBoSauKhiLuu(db))
            TempData["LoiDongBoXml"] = "Đã tạo tài khoản, dữ liệu XML đang chờ đồng bộ.";
        return await VaoCuaHang(tk);
    }

    [HttpGet]
    public IActionResult DangNhap() => View();

    [HttpPost]
    public async Task<IActionResult> DangNhap(string? tenDangNhap, string? matKhau)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Sach");
        var ten = tenDangNhap?.Trim().ToLowerInvariant();
        var tk = await db.TaiKhoans.SingleOrDefaultAsync(t => t.TenTaiKhoan == ten);
        if (tk == null || string.IsNullOrEmpty(matKhau) || matKhau.Length > 128 ||
            tk.QuyenHan != "KhachHang" || tk.MaKhachHang == null || tk.MatKhau != matKhau)
        {
            ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu chưa đúng.");
            return View();
        }
        return await VaoCuaHang(tk);
    }

    private async Task<IActionResult> VaoCuaHang(TaiKhoan tk)
    {
        if (tk.MaKhachHang == null) return Forbid();
        var tam = HttpContext.Session.GetString("Gio");
        if (tam != null)
        {
            var gio = JsonSerializer.Deserialize<Dictionary<string, int>>(tam)!;
            foreach (var item in gio)
            {
                var sach = await db.Sach.FindAsync(item.Key);
                if (sach == null || sach.SoLuongTon <= 0)
                {
                    TempData["LoiGio"] = "Một số sách đã hết hàng hoặc ngừng bán.";
                    continue;
                }
                var dong = await db.GioHang.FindAsync(tk.MaKhachHang, item.Key);
                if (dong == null)
                {
                    dong = new GioHang { MaKhachHang = tk.MaKhachHang, MaSach = item.Key };
                    db.Add(dong);
                }
                int tong = dong.SoLuong + item.Value;
                dong.SoLuong = Math.Min(tong, Math.Min(100, sach.SoLuongTon));
                if (tong != dong.SoLuong) TempData["LoiGio"] = "Số lượng đã được giới hạn theo tồn kho hoặc tối đa 100 cuốn.";
            }
            await db.SaveChangesAsync();
            HttpContext.Session.Remove("Gio");
        }
        var claims = new Claim[] {
            new Claim(ClaimTypes.Name, tk.TenTaiKhoan),
            new Claim(ClaimTypes.Role, "KhachHang"),
            new Claim("MaKhachHang", tk.MaKhachHang)
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(new ClaimsPrincipal(identity));
        var quayLai = HttpContext.Session.GetString("SauDangNhap");
        HttpContext.Session.Remove("SauDangNhap");
        if (Url.IsLocalUrl(quayLai)) return LocalRedirect(quayLai!);
        return RedirectToAction("Index", tam == null ? "Sach" : "GioHang");
    }

    [Authorize(Roles="KhachHang")]
    public async Task<IActionResult> DonHang()
    {
        var ma = User.FindFirstValue("MaKhachHang");
        var don = await db.HoaDonBanSach.Where(h => h.MaKhachHang == ma)
            .OrderByDescending(h => h.NgayLap).ToListAsync();
        var dong = from ct in db.ChiTietHoaDon
                   join h in db.HoaDonBanSach on ct.MaHoaDon equals h.MaHoaDon
                   where h.MaKhachHang == ma
                   select ct;
        ViewBag.ChiTiet = await dong.ToListAsync();
        ViewBag.Sach = (await TaoXML.DanhSach<Sach>(db)).ToDictionary(s => s.MaSach, s => s.TenSach);
        return View(don);
    }
}
