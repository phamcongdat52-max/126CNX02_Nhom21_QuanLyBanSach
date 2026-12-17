using System.Xml.Linq;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLySachWeb.Data;
using QuanLySachWeb.Models;

namespace QuanLySachWeb.Controllers;

public class BanSachController(QuanLySachContext db) : Controller
{
    [Authorize(Roles = "NhanVien,ChuCuaHang"), HttpGet]
    public async Task<IActionResult> DatMua(string? maSach)
    {
        if (string.IsNullOrWhiteSpace(maSach) || await TaoXML.ChiTiet<Sach>(db, "MaSach", maSach) is null)
            return NotFound();
        return View(new DatMuaForm { MaSach = maSach });
    }

    [Authorize(Roles = "NhanVien,ChuCuaHang"), HttpPost]
    public async Task<IActionResult> DatMua(DatMuaForm form)
    {
        if (!ModelState.IsValid) return View(form);

        var sach = await db.Set<Sach>().AsNoTracking()
            .SingleOrDefaultAsync(s => s.MaSach == form.MaSach);
        if (sach is null || sach.SoLuongTon < form.SoLuong)
        {
            ModelState.AddModelError("", "Sách không có hoặc tồn kho không đủ.");
            return View(form);
        }

        await using var tx = await db.Database.BeginTransactionAsync();
        string maHD = await BanHang.TaoMa(db);
        string maKH = await BanHang.TaoMaKhachHang(db);
        if (!await BanHang.TruKho(db, sach.MaSach, form.SoLuong, sach.GiaBan))
        {
            ModelState.AddModelError("", "Giá hoặc số lượng tồn đã thay đổi.");
            return View(form);
        }

        KhachHang khachHang = new KhachHang
        {
            MaKhachHang = maKH, HoTen = form.HoTen,
            SoDienThoai = form.SoDienThoai
        };
        khachHang = TaoXML.DongMoi(khachHang);
        db.Add(khachHang);
        await db.SaveChangesAsync();

        HoaDonBanSach hoaDon = new HoaDonBanSach
        {
            MaHoaDon = maHD, MaKhachHang = maKH,
            NgayLap = DateTime.Now, TrangThai = "Cho"
        };
        hoaDon = TaoXML.DongMoi(hoaDon);
        db.Add(hoaDon);
        await db.SaveChangesAsync();

        ChiTietHoaDon chiTiet = new ChiTietHoaDon
        {
            MaHoaDon = maHD, MaSach = sach.MaSach,
            SoLuongMua = form.SoLuong, DonGia = sach.GiaBan
        };
        chiTiet = TaoXML.DongMoi(chiTiet);
        db.Add(chiTiet);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        if (!await TaoXML.DongBoSauKhiLuu(db))
            TempData["LoiDongBoXml"] = "Đã lưu dữ liệu SQL Server nhưng chưa cập nhật được XML. Hãy xuất lại XML.";

        TempData["ThongBao"] = $"Đã tiếp nhận đặt mua. Mã đơn: {maHD}.";
        return RedirectToAction(nameof(XacNhan));
    }

    [HttpGet]
    public IActionResult XacNhan() => View();

[Authorize(Roles = "NhanVien"), HttpGet]
    public IActionResult ThanhToan() => View();

    [Authorize(Roles = "NhanVien"), HttpPost]
    public async Task<IActionResult> ThanhToan(string maHoaDon)
    {
        var maNV = User.FindFirst("MaNhanVien")?.Value;
        if (string.IsNullOrWhiteSpace(maNV)) return Forbid();
        if (string.IsNullOrWhiteSpace(maHoaDon))
            return BadRequest("Cần nhập mã hóa đơn.");

        maHoaDon = maHoaDon.Trim();
        var updated = await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE dbo.HoaDonBanSach
            SET TrangThai = 'DaThanhToan', MaNhanVien = {maNV}
            WHERE MaHoaDon = {maHoaDon} AND TrangThai = 'Cho'
              AND EXISTS (SELECT 1 FROM dbo.ChiTietHoaDon WHERE MaHoaDon = {maHoaDon})
            """);
        if (updated != 1)
        {
            ModelState.AddModelError("", "Mã đơn không có hoặc đã được thanh toán.");
            return View();
        }

        if (!await TaoXML.DongBoSauKhiLuu(db))
            TempData["LoiDongBoXml"] = "Đã lưu dữ liệu SQL Server nhưng chưa cập nhật được XML. Hãy xuất lại XML.";
        TempData["ThongBao"] = $"Đã thanh toán đơn {maHoaDon}.";
        return RedirectToAction(nameof(ThanhToan));
    }

    [Authorize(Roles = "ChuCuaHang"), HttpGet]
    public async Task<IActionResult> BaoCao(DateTime? tuNgay, DateTime? denNgay)
    {
        if (tuNgay > denNgay || denNgay?.Date == DateTime.MaxValue.Date || !ModelState.IsValid)
        {
            ModelState.AddModelError("", "Vui lòng kiểm tra lại khoảng ngày.");
            return View(new BaoCaoBanSach());
        }

        var hoaDon = (await TaoXML.DanhSach<HoaDonBanSach>(db)).Where(h => h.TrangThai == "DaThanhToan");
        if (tuNgay.HasValue)
            hoaDon = hoaDon.Where(h => h.NgayLap >= tuNgay.Value.Date);
        if (denNgay.HasValue)
        {
            var ngaySau = denNgay.Value.Date.AddDays(1);
            hoaDon = hoaDon.Where(h => h.NgayLap < ngaySau);
        }

        var dongBan = (from hd in hoaDon
                             join ct in (await TaoXML.DanhSach<ChiTietHoaDon>(db)) on hd.MaHoaDon equals ct.MaHoaDon
                             select new { ct.MaSach, ct.SoLuongMua, ct.ThanhTien }).ToList();

        var xml = new XElement("BanSach");
        foreach (var dong in dongBan)
        {
            XElement dongXml = new XElement("Dong");
            dongXml.Add(new XElement("MaSach", dong.MaSach));
            dongXml.Add(new XElement("SoLuong", dong.SoLuongMua));
            dongXml.Add(new XElement("ThanhTien", dong.ThanhTien));
            xml.Add(dongXml);
        }

        var baoCao = new BaoCaoBanSach();
        baoCao.DoanhThu = xml.Elements("Dong").Sum(d => (decimal)d.Element("ThanhTien")!);
        baoCao.SoLuongBan = xml.Elements("Dong").Sum(d => (long)d.Element("SoLuong")!);
        baoCao.Sach = (await TaoXML.DanhSach<Sach>(db)).OrderBy(s => s.SoLuongTon).ToList();
        foreach (var dong in dongBan)
        {
            var ma = dong.MaSach;
            baoCao.DaBan[ma] = baoCao.DaBan.GetValueOrDefault(ma) + dong.SoLuongMua;
        }
        return View(baoCao);
    }
}

public class BaoCaoBanSach
{
    public decimal DoanhThu { get; set; }
    public long SoLuongBan { get; set; }
    public List<Sach> Sach { get; set; } = new List<Sach>();
    public Dictionary<string, long> DaBan { get; set; } = new Dictionary<string, long>();
}

public class DatMuaForm
{
    [Required, StringLength(20)]
    public string MaSach { get; set; } = "";
    [Required, StringLength(100)]
    public string HoTen { get; set; } = "";
    [Required, Phone, StringLength(20)]
    public string SoDienThoai { get; set; } = "";
    [Range(1, 100)]
    public int SoLuong { get; set; } = 1;
}

