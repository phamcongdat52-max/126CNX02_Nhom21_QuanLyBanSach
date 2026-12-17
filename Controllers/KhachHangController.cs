using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLySachWeb.Data;
using QuanLySachWeb.Models;

namespace QuanLySachWeb.Controllers;

[Authorize(Roles = "ChuCuaHang,NhanVien")]
public class KhachHangController(QuanLySachContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index() =>
        View((await TaoXML.DanhSach<KhachHang>(db)).OrderBy(x => x.MaKhachHang).ToList());

    [HttpGet]
    public async Task<IActionResult> Details(string? id)
    {
        var item = await TaoXML.ChiTiet<KhachHang>(db, "MaKhachHang", id);
        return item is null ? NotFound() : View(item);
    }

    [HttpGet]
    public IActionResult Create() => View(new KhachHang());

    [HttpPost]
    public async Task<IActionResult> Create([Bind("MaKhachHang,HoTen,SoDienThoai,Email,DiaChi")] KhachHang input)
    {
        if (!ModelState.IsValid) return View(input);

        var doc = await TaoXML.DocTep<KhachHang>(db);
        if (TaoXML.TimMa(doc, "MaKhachHang", input.MaKhachHang) != null)
        {
            ModelState.AddModelError(nameof(input.MaKhachHang), "Mã này đã tồn tại.");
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
        var item = await TaoXML.ChiTiet<KhachHang>(db, "MaKhachHang", id);
        return item is null ? NotFound() : View(item);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(string? id, [Bind("MaKhachHang,HoTen,SoDienThoai,Email,DiaChi")] KhachHang input)
    {
        if (id != input.MaKhachHang) return BadRequest();

        if (!ModelState.IsValid) return View(input);

        var doc = await TaoXML.DocTep<KhachHang>(db);
        var dong = TaoXML.TimMa(doc, "MaKhachHang", id);
        if (dong == null) return NotFound();
        input.MaKhachHang = (string)dong.Element("MaKhachHang")!;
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
        var item = await TaoXML.ChiTiet<KhachHang>(db, "MaKhachHang", id);
        return item is null ? NotFound() : View(item);
    }

    [HttpPost, ActionName(nameof(Delete))]
    public async Task<IActionResult> ConfirmDelete(string? id)
    {
        var doc = await TaoXML.DocTep<KhachHang>(db);
        var dong = TaoXML.TimMa(doc, "MaKhachHang", id);
        if (dong == null) return NotFound();
        var item = TaoXML.DocDong<KhachHang>(dong);
        TaoXML.Xoa<KhachHang>(db, doc, dong);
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

