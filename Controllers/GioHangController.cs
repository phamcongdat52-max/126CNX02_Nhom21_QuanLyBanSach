using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLySachWeb.Data;
using QuanLySachWeb.Models;

namespace QuanLySachWeb.Controllers;

public class GioHangController(QuanLySachContext db) : Controller
{
    private async Task<Dictionary<string, int>> DocGio()
    {
        var ma = User.FindFirst("MaKhachHang")?.Value;
        if (ma == null)
            return JsonSerializer.Deserialize<Dictionary<string, int>>(HttpContext.Session.GetString("Gio") ?? "{}")!;
        return await db.GioHang.Where(g => g.MaKhachHang == ma).OrderBy(g => g.MaSach)
            .ToDictionaryAsync(g => g.MaSach, g => g.SoLuong);
    }

    private async Task LuuGio(Dictionary<string, int> gio, string maSach)
    {
        var ma = User.FindFirst("MaKhachHang")?.Value;
        if (ma == null)
        {
            HttpContext.Session.SetString("Gio", JsonSerializer.Serialize(gio));
            return;
        }
        var dong = await db.GioHang.FindAsync(ma, maSach);
        int soLuong = gio.GetValueOrDefault(maSach);
        if (soLuong == 0)
        {
            if (dong != null) db.Remove(dong);
        }
        else if (dong == null)
            db.Add(new GioHang { MaKhachHang = ma, MaSach = maSach, SoLuong = soLuong });
        else dong.SoLuong = soLuong;
        await db.SaveChangesAsync();
    }

    public async Task<IActionResult> ChiTiet(string maSach)
    {
        var sach = await TaoXML.ChiTiet<Sach>(db, "MaSach", maSach);
        return sach == null ? NotFound() : View(sach);
    }

    [HttpPost]
    public async Task<IActionResult> CapNhat(string maSach, [Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired] int soLuong, bool them = false)
    {
        if (!ModelState.IsValid || soLuong < 0 || soLuong > 100) return BadRequest();
        var gio = await DocGio();
        if (soLuong == 0) gio.Remove(maSach);
        else
        {
            var sach = await TaoXML.ChiTiet<Sach>(db, "MaSach", maSach);
            if (sach == null) return NotFound();
            maSach = sach.MaSach;
            var count = soLuong + (them ? gio.GetValueOrDefault(sach.MaSach) : 0);
            if (count > Math.Min(100, sach.SoLuongTon))
                TempData["LoiGio"] = "Số lượng vượt tồn kho hoặc giới hạn 100 cuốn mỗi đầu sách.";
            else gio[sach.MaSach] = count;
        }
        HttpContext.Session.Remove("BaoGia");
        await LuuGio(gio, maSach);
        return RedirectToAction(nameof(Index));
    }

    private async Task<List<DongGio>> LaySach(Dictionary<string, int> gio)
    {
        var rows = new List<DongGio>();
        if (gio.Count == 0) return rows;
        var ds = await TaoXML.DanhSach<Sach>(db);
        foreach (var pair in gio)
        {
            var sach = ds.FirstOrDefault(s => s.MaSach == pair.Key);
            rows.Add(new DongGio(pair.Key, sach, pair.Value));
        }
        return rows;
    }

    [HttpGet]
    public async Task<IActionResult> Index() => View(await LaySach(await DocGio()));

    private string BaoGia(List<DongGio> rows) =>
        JsonSerializer.Serialize(rows.Select(x => new { x.MaSach, x.SoLuong, x.Sach?.GiaBan }));

    [HttpPost]
    public IActionResult MuaNgay(string muaNgay, int soLuong) =>
        RedirectToAction(nameof(ThanhToan), new { muaNgay, soLuong });

    private IActionResult Loi(string message, bool muaNgay = false)
    {
        TempData["LoiGio"] = message;
        return RedirectToAction("Index", muaNgay ? "Sach" : "GioHang");
    }

    [HttpGet]
    public async Task<IActionResult> ThanhToan(string[] chon, string? muaNgay, int soLuong = 1)
    {
        bool trucTiep = !string.IsNullOrWhiteSpace(muaNgay);
        if (!ModelState.IsValid || soLuong < 1 || soLuong > 100)
            return Loi("Số lượng phải từ 1 đến 100.", trucTiep);
        if (!trucTiep && chon.Length == 0) return Loi("Hãy chọn ít nhất một cuốn sách.");
        if (!User.IsInRole("KhachHang"))
        {
            if (User.Identity?.IsAuthenticated == true) return Forbid();
            var url = Url.Action("ThanhToan", "GioHang", new { muaNgay, soLuong })!;
            foreach (var ma in chon.Distinct())
                url = Microsoft.AspNetCore.WebUtilities.QueryHelpers.AddQueryString(url, "chon", ma);
            HttpContext.Session.SetString("SauDangNhap", url);
            return RedirectToAction("DangNhap", "NguoiMua");
        }

        var gio = trucTiep ? new Dictionary<string, int> { [muaNgay!] = soLuong } : await DocGio();
        var mua = trucTiep ? gio : gio.Where(x => chon.Contains(x.Key)).ToDictionary(x => x.Key, x => x.Value);
        if (!trucTiep && mua.Count != chon.Distinct().Count())
            return Loi("Giỏ hàng đã thay đổi. Hãy chọn lại sách.");
        var rows = await LaySach(mua);
        if (rows.Count == 0 || rows.Any(x => x.Sach == null || x.SoLuong > x.Sach.SoLuongTon))
            return Loi("Sách không còn đủ số lượng. Vui lòng kiểm tra lại.", trucTiep);

        var maKhach = User.FindFirst("MaKhachHang")!.Value;
        ViewBag.Khach = await db.KhachHang.FindAsync(maKhach);
        ViewBag.TrucTiep = trucTiep;
        var phieu = new PhieuMua(Guid.NewGuid().ToString("N"), maKhach, trucTiep, mua, BaoGia(rows));
        HttpContext.Session.SetString("BaoGia", JsonSerializer.Serialize(phieu));
        ViewBag.MaPhieu = phieu.Id;
        return View(rows);
    }

    [HttpPost]
    public async Task<IActionResult> DatHang([Bind("HoTen,SoDienThoai")] ThongTinMua input,
        string[] chon, string? maPhieu)
    {
        if (User.Identity?.IsAuthenticated != true) return RedirectToAction("DangNhap", "NguoiMua");
        var maKhach = User.FindFirst("MaKhachHang")?.Value;
        var trucTiep = false;
        List<DongGio> rows;
        if (User.IsInRole("KhachHang"))
        {
            var json = HttpContext.Session.GetString("BaoGia");
            var phieu = json == null ? null : JsonSerializer.Deserialize<PhieuMua>(json);
            if (phieu == null || phieu.Id != maPhieu || phieu.Khach != maKhach)
                return Loi("Phiếu thanh toán đã hết hạn hoặc được thay thế. Vui lòng chọn lại.");
            trucTiep = phieu.TrucTiep;
            rows = await LaySach(phieu.Sach);
            if (phieu.Gia != BaoGia(rows))
                return Loi("Giá sách đã thay đổi. Vui lòng kiểm tra lại.", trucTiep);
            ModelState.Clear();
        }
        else if (User.IsInRole("NhanVien") || User.IsInRole("ChuCuaHang"))
        {
            var gio = await DocGio();
            rows = (await LaySach(gio)).Where(x => chon.Contains(x.MaSach)).ToList();
            if (rows.Count == 0 || rows.Count != chon.Distinct().Count())
                return Loi("Vui lòng chọn lại sách trong giỏ.");
            if (!ModelState.IsValid) return View("Index", await LaySach(gio));
        }
        else return Forbid();
        if (rows.Count == 0 || rows.Any(x => x.Sach == null || x.Sach.SoLuongTon < x.SoLuong))
            return Loi("Kiểm tra lại sách và số lượng.", trucTiep);

        // Kiểm tra giá và tồn trong SQL trước khi chốt đơn từ giỏ XML.
        foreach (var row in rows)
        {
            var sach = await db.Sach.FindAsync(row.MaSach);
            if (sach == null || sach.GiaBan != row.Sach!.GiaBan || sach.SoLuongTon < row.SoLuong)
            {
                await TaoXML.DongBoSauKhiLuu(db);
                return Loi("Giá hoặc tồn kho đã thay đổi. Vui lòng kiểm tra lại.", trucTiep);
            }
        }

        await using var tx = await db.Database.BeginTransactionAsync();
        if (maKhach != null && !trucTiep)
        {
            // Khóa giỏ và kiểm tra lại trước khi trừ kho để tránh chốt một giỏ hai lần.
            var gio = await db.GioHang.FromSqlInterpolated(
                $"SELECT * FROM dbo.GioHang WITH (UPDLOCK, HOLDLOCK) WHERE MaKhachHang = {maKhach}").ToListAsync();
            if (rows.Any(r => !gio.Any(g => g.MaSach == r.MaSach && g.SoLuong == r.SoLuong)))
            {
                TempData["LoiGio"] = "Giỏ đã được cập nhật. Vui lòng kiểm tra lại.";
                return RedirectToAction(nameof(Index));
            }
            db.GioHang.RemoveRange(gio.Where(g => rows.Any(r => r.MaSach == g.MaSach)));
        }
        string maHD = await BanHang.TaoMa(db);
        if (maKhach == null)
        {
            var kh = new KhachHang
            {
                MaKhachHang = await BanHang.TaoMaKhachHang(db),
                HoTen = input.HoTen, SoDienThoai = input.SoDienThoai
            };
            maKhach = kh.MaKhachHang;
            db.Add(TaoXML.DongMoi(kh));
            await db.SaveChangesAsync();
        }
        foreach (var row in rows.OrderBy(r => r.MaSach))
        {
            if (!await BanHang.TruKho(db, row.MaSach, row.SoLuong, row.Sach!.GiaBan))
            {
                return Loi($"Sách {row.MaSach} đã đổi giá hoặc không đủ tồn. Chưa tạo đơn.", trucTiep);
            }
        }
        var hd = new HoaDonBanSach
        {
            MaHoaDon = maHD,
            MaKhachHang = maKhach, NgayLap = DateTime.Now, TrangThai = "Cho"
        };

        var banGhiHD = TaoXML.DongMoi(hd);
        db.Add(banGhiHD);
        await db.SaveChangesAsync();
        foreach (var row in rows)
        {
            ChiTietHoaDon chiTiet = new ChiTietHoaDon
            {
                MaHoaDon = hd.MaHoaDon, MaSach = row.MaSach,
                SoLuongMua = row.SoLuong, DonGia = row.Sach!.GiaBan
            };
            chiTiet = TaoXML.DongMoi(chiTiet);
            db.Add(chiTiet);
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        if (!await TaoXML.DongBoSauKhiLuu(db))
            TempData["LoiDongBoXml"] = "Đã lưu dữ liệu SQL Server nhưng chưa cập nhật được XML. Hãy xuất lại XML.";
        if (!User.IsInRole("KhachHang"))
        {
            var conLai = await DocGio();
            foreach (var row in rows) conLai.Remove(row.MaSach);
            HttpContext.Session.SetString("Gio", JsonSerializer.Serialize(conLai));
        }
        HttpContext.Session.Remove("BaoGia");
        if (User.IsInRole("KhachHang"))
        {
            TempData["DonMoi"] = hd.MaHoaDon;
            return RedirectToAction("DonHang", "NguoiMua");
        }
        if (User.IsInRole("NhanVien"))
            return RedirectToAction("HoaDon", "QuanLy", new { q = hd.MaHoaDon });
        TempData["ThongBao"] = $"Đã nhận đơn hàng {hd.MaHoaDon}.";
        return RedirectToAction("XacNhan", "BanSach");
    }
}

public record DongGio(string MaSach, Sach? Sach, int SoLuong);

public class ThongTinMua
{
    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.StringLength(100)]
    public string HoTen { get; set; } = "";

    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.Phone,
     System.ComponentModel.DataAnnotations.StringLength(20)]
    public string SoDienThoai { get; set; } = "";
}


public record PhieuMua(string Id, string Khach, bool TrucTiep, Dictionary<string, int> Sach, string Gia);
