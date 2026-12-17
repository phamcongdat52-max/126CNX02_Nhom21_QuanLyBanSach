using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLySachWeb.Data;
using QuanLySachWeb.Models;

namespace QuanLySachWeb.Controllers;

[Authorize(Roles = "ChuCuaHang,NhanVien")]
public class QuanTriSachController(QuanLySachContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var books = (await TaoXML.DanhSach<Sach>(db)).OrderBy(s => s.TenSach).ToList();
        ViewBag.Cho = (await TaoXML.DanhSach<HoaDonBanSach>(db)).Count(h => h.TrangThai == "Cho");
        return View(books);
    }
    [HttpGet]
    public async Task<IActionResult> Details(string? id)
    {
        var item = await TaoXML.ChiTiet<Sach>(db, "MaSach", id);
        return item is null ? NotFound() : View(item);
    }

    [HttpGet]
    public IActionResult Create() => View(new Sach());

    [HttpPost]
    public async Task<IActionResult> Create([Bind("MaSach,TenSach,TacGia,TheLoai,NhaXuatBan,GiaNhap,GiaBan")] Sach input)
    {
        if (new[] { input.GiaNhap, input.GiaBan }.Any(gia =>
                gia < 0 || gia > 9999999999999999.99m || decimal.Round(gia, 2) != gia))
            ModelState.AddModelError("", "Giá phải hợp lệ và có tối đa hai chữ số thập phân.");

        if (!ModelState.IsValid) return View(input);

        var doc = await TaoXML.DocTep<Sach>(db);
        if (TaoXML.TimMa(doc, "MaSach", input.MaSach) != null)
        {
            ModelState.AddModelError(nameof(input.MaSach), "Mã này đã tồn tại.");
            return View(input);
        }

        TaoXML.Them(db, doc, input);
        try
        {
            await db.SaveChangesAsync();
            if (!await TaoXML.DongBoSauKhiLuu(db))
                TempData["LoiDongBoXml"] = "Đã lưu dữ liệu SQL Server nhưng chưa cập nhật được XML. Hãy xuất lại XML.";
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("", "Không thể thêm bản ghi. Hãy kiểm tra mã và dữ liệu đã nhập.");
            return View(input);
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string? id)
    {
        var item = await TaoXML.ChiTiet<Sach>(db, "MaSach", id);
        return item is null ? NotFound() : View(item);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(string? id, [Bind("MaSach,TenSach,TacGia,TheLoai,NhaXuatBan,GiaNhap,GiaBan")] Sach input)
    {
        if (id != input.MaSach) return BadRequest();

        if (new[] { input.GiaNhap, input.GiaBan }.Any(gia =>
                gia < 0 || gia > 9999999999999999.99m || decimal.Round(gia, 2) != gia))
            ModelState.AddModelError("", "Giá phải hợp lệ và có tối đa hai chữ số thập phân.");

        if (!ModelState.IsValid) return View(input);

        var doc = await TaoXML.DocTep<Sach>(db);
        var dong = TaoXML.TimMa(doc, "MaSach", id);
        if (dong == null) return NotFound();
        input.MaSach = (string)dong.Element("MaSach")!;
        input.SoLuongTon = (int)dong.Element("SoLuongTon")!;
        TaoXML.Sua(db, doc, dong, input);
        try
        {
            await db.SaveChangesAsync();
            if (!await TaoXML.DongBoSauKhiLuu(db))
                TempData["LoiDongBoXml"] = "Đã lưu dữ liệu SQL Server nhưng chưa cập nhật được XML. Hãy xuất lại XML.";
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("", "Không thể lưu thay đổi. Hãy tải lại và thử lại.");
            return View(input);
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(string? id)
    {
        var item = await TaoXML.ChiTiet<Sach>(db, "MaSach", id);
        return item is null ? NotFound() : View(item);
    }

    [HttpPost, ActionName(nameof(Delete))]
    public async Task<IActionResult> ConfirmDelete(string? id)
    {
        var doc = await TaoXML.DocTep<Sach>(db);
        var dong = TaoXML.TimMa(doc, "MaSach", id);
        if (dong == null) return NotFound();
        var item = TaoXML.DocDong<Sach>(dong);
        TaoXML.Xoa<Sach>(db, doc, dong);
        try
        {
            await db.SaveChangesAsync();
            if (!await TaoXML.DongBoSauKhiLuu(db))
                TempData["LoiDongBoXml"] = "Đã lưu dữ liệu SQL Server nhưng chưa cập nhật được XML. Hãy xuất lại XML.";
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("", "Không thể xóa bản ghi. Bản ghi có thể đang được dữ liệu khác tham chiếu.");
            return View("Delete", item);
        }

        return RedirectToAction(nameof(Index));
    }
}

