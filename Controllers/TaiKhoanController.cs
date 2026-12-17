using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLySachWeb.Data;
using QuanLySachWeb.Models;

namespace QuanLySachWeb.Controllers;

public class TaiKhoanController(QuanLySachContext db) : Controller
{
    [HttpGet]
    public IActionResult DangNhap() => View();

    [HttpPost]
    public async Task<IActionResult> DangNhap(string tenTaiKhoan, string matKhau)
    {
        if (string.IsNullOrWhiteSpace(tenTaiKhoan) ||
            string.IsNullOrWhiteSpace(matKhau))
        {
            ModelState.AddModelError("", "Nhập tên tài khoản và mật khẩu.");
            return View();
        }

        var tk = await db.Set<TaiKhoan>().FindAsync(tenTaiKhoan.Trim());
        if (tk is null || tk.QuyenHan == "KhachHang" || !string.Equals(tk.MatKhau, matKhau, StringComparison.Ordinal))
        {
            ModelState.AddModelError("", "Thông tin đăng nhập không hợp lệ.");
            return View();
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, tk.TenTaiKhoan),
            new(ClaimTypes.Role, tk.QuyenHan)
        };
        if (tk.MaNhanVien is not null)
            claims.Add(new Claim("MaNhanVien", tk.MaNhanVien));

        var identity = new ClaimsIdentity(claims,
            CookieAuthenticationDefaults.AuthenticationScheme);
        HttpContext.Session.Clear();
        await HttpContext.SignInAsync(new ClaimsPrincipal(identity));
        return RedirectToAction("Index", "QuanLy");
    }

    [Authorize, HttpPost]
    public async Task<IActionResult> DangXuat()
    {
        HttpContext.Session.Clear();
        await HttpContext.SignOutAsync();
        return RedirectToAction("Index", "Sach");
    }

    [HttpGet]
    public IActionResult TuChoi()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    [Authorize(Roles = "ChuCuaHang"), HttpGet]
    public async Task<IActionResult> Cap()
    {
        return await HienThiCap(new CapTaiKhoan());
    }

    private async Task<IActionResult> HienThiCap(CapTaiKhoan input)
    {
        var nhanVien = await TaoXML.DanhSach<NhanVien>(db);
        var taiKhoan = await TaoXML.DanhSach<TaiKhoan>(db);
        ViewBag.NhanVien = nhanVien.Where(n => !taiKhoan.Any(t => t.MaNhanVien == n.MaNhanVien)).ToList();
        return View("Cap", input);
    }

    [Authorize(Roles = "ChuCuaHang"), HttpPost]
    public async Task<IActionResult> Cap(CapTaiKhoan input)
    {
        if (!ModelState.IsValid) return await HienThiCap(input);

        if (await db.Set<NhanVien>().FindAsync(input.MaNhanVien) is null ||
            await db.Set<TaiKhoan>().AnyAsync(t =>
                t.TenTaiKhoan == input.TenTaiKhoan ||
                t.MaNhanVien == input.MaNhanVien))
        {
            ModelState.AddModelError("", "Kiểm tra mã nhân viên hoặc tài khoản đã cấp.");
            return await HienThiCap(input);
        }

        var tk = new TaiKhoan
        {
            TenTaiKhoan = input.TenTaiKhoan,
            MaNhanVien = input.MaNhanVien,
            QuyenHan = "NhanVien"
        };
        tk = TaoXML.DongMoi(tk);
        tk.MatKhau = input.MatKhau;
        db.Add(tk);
        await db.SaveChangesAsync();
        if (!await TaoXML.DongBoSauKhiLuu(db))
            TempData["LoiDongBoXml"] = "Đã lưu dữ liệu SQL Server nhưng chưa cập nhật được XML. Hãy xuất lại XML.";
        return RedirectToAction("TaiKhoan", "QuanLy");
    }
}

public class CapTaiKhoan
{
    [Required, StringLength(50)]
    public string TenTaiKhoan { get; set; } = "";
    [Required, StringLength(20)]
    public string MaNhanVien { get; set; } = "";
    [Required, StringLength(255, MinimumLength = 12)]
    public string MatKhau { get; set; } = "";
}

