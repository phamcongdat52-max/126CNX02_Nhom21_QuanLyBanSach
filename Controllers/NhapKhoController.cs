using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLySachWeb.Data;
using QuanLySachWeb.Models;

namespace QuanLySachWeb.Controllers;

[Authorize(Roles = "ChuCuaHang,NhanVien")]
public class NhapKhoController(QuanLySachContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        return await HienThiForm(new NhapKhoForm());
    }

    private async Task<IActionResult> HienThiForm(NhapKhoForm form)
    {
        form.DanhSachSach = await TaoXML.DanhSach<Sach>(db);
        if (User.IsInRole("ChuCuaHang") && string.IsNullOrWhiteSpace(User.FindFirst("MaNhanVien")?.Value))
            form.DanhSachNhanVien = await TaoXML.DanhSach<NhanVien>(db);
        return View("Index", form);
    }

    private async Task<string> TaoMaPhieuNhap()
    {
        // Giữ khóa đến khi lưu xong để hai lần nhập không lấy cùng mã.
        var danhSachMa = await db.PhieuNhapSach
            .FromSqlRaw("SELECT * FROM dbo.PhieuNhapSach WITH (UPDLOCK, HOLDLOCK)")
            .Select(p => p.MaPhieuNhap)
            .ToListAsync();

        const string tienTo = "PN - ";
        int soLonNhat = 0;
        foreach (string ma in danhSachMa)
        {
            if (!ma.StartsWith(tienTo, StringComparison.OrdinalIgnoreCase))
                continue;

            string phanSo = ma.Substring(tienTo.Length);
            if (int.TryParse(phanSo, out int so) && so > soLonNhat)
                soLonNhat = so;
        }

        return tienTo + (soLonNhat + 1).ToString("D2");
    }

    [HttpPost]
    public async Task<IActionResult> Index([Bind("MaSach,SoLuong,GiaNhap,MaNhanVien")] NhapKhoForm form)
    {
        if (!ModelState.IsValid) return await HienThiForm(form);
        var maNV = User.FindFirst("MaNhanVien")?.Value;
        // Nhân viên luôn lập phiếu bằng mã trong tài khoản của mình.
        if (string.IsNullOrWhiteSpace(maNV) && User.IsInRole("ChuCuaHang"))
            maNV = form.MaNhanVien;

        if (string.IsNullOrWhiteSpace(maNV) || !await db.NhanVien.AnyAsync(n => n.MaNhanVien == maNV))
        {
            ModelState.AddModelError("", "Cần có nhân viên phụ trách hợp lệ để lập phiếu.");
            return await HienThiForm(form);
        }

        var sach = await TaoXML.ChiTiet<Sach>(db, "MaSach", form.MaSach);
        if (sach == null)
        {
            ModelState.AddModelError("", "Không tìm thấy sách trong danh mục XML.");
            return await HienThiForm(form);
        }

        // Cộng trên số tồn hiện tại trong SQL để hai lần nhập không ghi đè nhau.
        await using var tx = await db.Database.BeginTransactionAsync();
        string maPhieuNhap = await TaoMaPhieuNhap();
        var changed = await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE dbo.Sach
            SET SoLuongTon = SoLuongTon + {form.SoLuong}, GiaNhap = {form.GiaNhap}
            WHERE MaSach = {sach.MaSach}
            """);
        if (changed != 1)
        {
            ModelState.AddModelError("", "Mã sách chưa tồn tại.");
            await tx.RollbackAsync();
            return await HienThiForm(form);
        }

        PhieuNhapSach phieuNhap = new PhieuNhapSach
        {
            MaPhieuNhap = maPhieuNhap,
            MaNhanVien = maNV,
            MaSach = sach.MaSach,
            SoLuongNhap = form.SoLuong,
            GiaNhap = form.GiaNhap,
            NgayNhap = DateOnly.FromDateTime(DateTime.Now)
        };
        phieuNhap = TaoXML.DongMoi(phieuNhap);
        db.Add(phieuNhap);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        if (!await TaoXML.DongBoSauKhiLuu(db))
            TempData["LoiDongBoXml"] = "Đã lưu dữ liệu SQL Server nhưng chưa cập nhật được XML. Hãy xuất lại XML.";
        TempData["ThongBao"] = $"Đã lập phiếu {maPhieuNhap} và cộng tồn kho.";
        return RedirectToAction("PhieuNhap", "QuanLy");
    }
    private bool CoQuyen(PhieuNhapSach phieu)
    {
        return User.IsInRole("ChuCuaHang") ||
            User.FindFirst("MaNhanVien")?.Value == phieu.MaNhanVien;
    }

    [HttpGet]
    public async Task<IActionResult> DieuChinh(string id, bool xoa = false)
    {
        var phieu = await TaoXML.ChiTiet<PhieuNhapSach>(db, "MaPhieuNhap", id);
        if (phieu == null) return NotFound();
        if (!CoQuyen(phieu)) return Forbid();

        ViewBag.Xoa = xoa;
        return View(phieu);
    }

    [HttpPost]
    public async Task<IActionResult> DieuChinh(string id, bool xoa, int? soLuong, string? gia,
        int soLuongCu, string giaCu)
    {
        // Khóa phiếu đến khi giao dịch kết thúc để không điều chỉnh tồn hai lần.
        await using var tx = await db.Database.BeginTransactionAsync();
        var phieu = await db.PhieuNhapSach
            .FromSqlInterpolated($"SELECT * FROM dbo.PhieuNhapSach WITH (UPDLOCK) WHERE MaPhieuNhap = {id}")
            .SingleOrDefaultAsync();
        if (phieu == null) return NotFound();
        if (!CoQuyen(phieu)) return Forbid();

        ViewBag.Xoa = xoa;
        var culture = System.Globalization.CultureInfo.InvariantCulture;
        if (phieu.SoLuongNhap != soLuongCu || phieu.GiaNhap.ToString("0.00", culture) != giaCu)
        {
            TempData["LoiPhieu"] = "Phiếu đã thay đổi. Hãy mở lại phiếu để kiểm tra.";
            return RedirectToAction("PhieuNhap", "QuanLy");
        }

        decimal giaMoi = 0;
        if (!xoa)
        {
            if (soLuong == null || soLuong < 1 || soLuong > 100000)
                ModelState.AddModelError("", "Số lượng nhập phải từ 1 đến 100.000 cuốn.");
            if (!decimal.TryParse(gia, System.Globalization.NumberStyles.AllowDecimalPoint, culture, out giaMoi)
                || giaMoi > 9999999999999999.99m || decimal.Round(giaMoi, 2) != giaMoi)
                ModelState.AddModelError("", "Giá nhập phải không âm và có tối đa hai chữ số thập phân.");
        }
        if (!ModelState.IsValid) return View(phieu);

        // Khi xóa, hoàn lại toàn bộ số lượng đã cộng theo phiếu.
        int soLuongMoi = xoa ? 0 : soLuong.GetValueOrDefault();
        int chenhLech = soLuongMoi - phieu.SoLuongNhap;
        int changed = await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE dbo.Sach SET SoLuongTon = SoLuongTon + {chenhLech}
            WHERE MaSach = {phieu.MaSach}
              AND CAST(SoLuongTon AS bigint) + {chenhLech} BETWEEN 0 AND 2147483647
            """);
        if (changed != 1)
        {
            ModelState.AddModelError("", "Không thể điều chỉnh phiếu. Hãy kiểm tra tồn kho vì một phần sách có thể đã bán.");
            return View(phieu);
        }

        if (xoa)
        {
            db.PhieuNhapSach.Remove(phieu);
        }
        else
        {
            phieu.SoLuongNhap = soLuongMoi;
            phieu.GiaNhap = giaMoi;
            TaoXML.DongMoi(phieu);
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        if (!await TaoXML.DongBoSauKhiLuu(db))
            TempData["LoiDongBoXml"] = "Đã lưu SQL nhưng chưa đồng bộ được XML. Hãy xuất lại XML.";
        TempData["ThongBao"] = xoa ? "Đã xóa phiếu và điều chỉnh tồn kho." : "Đã cập nhật phiếu và tồn kho.";
        return RedirectToAction("PhieuNhap", "QuanLy");
    }

}

public class NhapKhoForm
{
    public string? MaNhanVien { get; set; }
    public List<Sach> DanhSachSach { get; set; } = new();
    public List<NhanVien>? DanhSachNhanVien { get; set; }
    [Required, StringLength(20)]
    public string MaSach { get; set; } = "";
    [Range(1, 100000)]
    public int SoLuong { get; set; } = 1;
    [Range(typeof(decimal), "0", "9999999999999999.99", ParseLimitsInInvariantCulture = true, ErrorMessage = "Giá nhập phải từ 0 đến 9.999.999.999.999.999,99 đồng.")]
    public decimal GiaNhap { get; set; }
}

