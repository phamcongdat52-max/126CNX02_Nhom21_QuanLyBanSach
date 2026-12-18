using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLySachWeb.Data;
using QuanLySachWeb.Models;

namespace QuanLySachWeb.Controllers;

[Authorize(Roles = "ChuCuaHang,NhanVien")]
public class QuanLyController(QuanLySachContext db) : Controller
{
    public IActionResult Index()
    {
        return RedirectToAction("Index", "QuanTriSach");
    }
    public async Task<IActionResult> HoaDon(string? q, string? trangThai)
    {
        var orders = from h in (await TaoXML.DanhSach<HoaDonBanSach>(db))
                     join k in (await TaoXML.DanhSach<KhachHang>(db)) on h.MaKhachHang equals k.MaKhachHang
                     join c in (await TaoXML.DanhSach<ChiTietHoaDon>(db)) on h.MaHoaDon equals c.MaHoaDon
                     join s in (await TaoXML.DanhSach<Sach>(db)) on c.MaSach equals s.MaSach
                     orderby h.NgayLap descending, h.MaHoaDon, s.MaSach
                     select new DongBan { HoaDon = h, Khach = k, ChiTiet = c, TenSach = s.TenSach };
        var query = orders;
        if (!string.IsNullOrWhiteSpace(q))
        {
            string tuKhoa = TimKiem.ChuanHoa(q);
            // Tìm các mã hóa đơn phù hợp, giữ đủ chi tiết để tính đúng tổng tiền.
            var maPhuHop = orders.Where(x => TimKiem.ChuanHoa(x.HoaDon.MaHoaDon).Contains(tuKhoa)
                || TimKiem.ChuanHoa(x.Khach.HoTen).Contains(tuKhoa)
                || TimKiem.ChuanHoa(x.ChiTiet.MaSach).Contains(tuKhoa)
                || TimKiem.ChuanHoa(x.TenSach).Contains(tuKhoa))
                .Select(x => x.HoaDon.MaHoaDon).ToHashSet();
            query = query.Where(x => maPhuHop.Contains(x.HoaDon.MaHoaDon));
        }
        if (trangThai is "Cho" or "DaThanhToan")
            query = query.Where(x => x.HoaDon.TrangThai == trangThai);
        ViewBag.Q = q;
        ViewBag.TrangThai = trangThai;
        return View(query.ToList());
    }

    public async Task<IActionResult> PhieuNhap() =>
        View((await TaoXML.DanhSach<PhieuNhapSach>(db)).OrderByDescending(x => x.NgayNhap).ToList());

    [Authorize(Roles = "ChuCuaHang")]
    public async Task<IActionResult> TaiKhoan() =>
        View((await TaoXML.DanhSach<TaiKhoan>(db)).OrderBy(x => x.TenTaiKhoan).ToList());
}

public class DongBan
{
    public required HoaDonBanSach HoaDon { get; init; }
    public required KhachHang Khach { get; init; }
    public required ChiTietHoaDon ChiTiet { get; init; }
    public required string TenSach { get; init; }
}
