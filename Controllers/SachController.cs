using System.Xml.Linq;
using System.Xml.XPath;
using QuanLySachWeb.Models;
using Microsoft.AspNetCore.Mvc;
using QuanLySachWeb.Data;

namespace QuanLySachWeb.Controllers;

public class SachController : Controller
{
    private readonly QuanLySachContext db;

    public SachController(QuanLySachContext context)
    {
        db = context;
    }

    public async Task<IActionResult> Index(string? tuKhoa, string? theLoai, string? sapXep, decimal? tuGia, decimal? denGia, bool conHang)
    {
        var doc = await TaoXML.DocTep<Sach>(db);
        var tatCa = TaoXML.DocBang<Sach>(doc);
        IEnumerable<Sach> sach = tatCa;
        tuKhoa = tuKhoa?.Trim();
        if (!string.IsNullOrEmpty(tuKhoa))
            sach = TimSach(doc, tuKhoa);
        if (!string.IsNullOrWhiteSpace(theLoai))
        {
            sach = sach.Where(s => s.TheLoai == theLoai);
        }

        if (!ModelState.IsValid || tuGia < 0 || denGia < 0 || tuGia > denGia)
        {
            ViewBag.LoiGia = "Khoảng giá không hợp lệ. Hãy nhập giá từ thấp đến cao.";
            sach = Array.Empty<Sach>();
        }
        if (tuGia.HasValue) sach = sach.Where(s => s.GiaBan >= tuGia.Value);
        if (denGia.HasValue) sach = sach.Where(s => s.GiaBan <= denGia.Value);
        if (conHang) sach = sach.Where(s => s.SoLuongTon > 0);
        ViewBag.TuGia = tuGia;
        ViewBag.DenGia = denGia;
        ViewBag.ConHang = conHang;
        ViewBag.TuKhoa = tuKhoa;
        ViewBag.DangChon = theLoai;
        ViewBag.SapXep = sapXep;
        ViewBag.TheLoai = tatCa.Select(s => s.TheLoai).Distinct().OrderBy(t => t).ToList();

        if (sapXep == "tang")
            sach = sach.OrderBy(s => s.GiaBan).ThenBy(s => s.TenSach);
        else if (sapXep == "giam")
            sach = sach.OrderByDescending(s => s.GiaBan).ThenBy(s => s.TenSach);
        else
            sach = sach.OrderBy(s => s.TenSach);

        return View(sach.ToList());
    }

    // Dùng chung XPath cho tìm kiếm thông thường và Live Search.
    private List<Sach> TimSach(XDocument doc, string tuKhoa)
    {
        string tuKhoaTim = TimKiem.ChuanHoa(tuKhoa);
        List<Sach> ketQua = new List<Sach>();
        if (tuKhoaTim == "") return ketQua;

        foreach (var dong in doc.XPathSelectElements("/DuLieu/Sach[TenSach or TheLoai]"))
        {
            string ten = TimKiem.ChuanHoa(dong.Element("TenSach")?.Value);
            string loai = TimKiem.ChuanHoa(dong.Element("TheLoai")?.Value);
            string tacGia = TimKiem.ChuanHoa(dong.Element("TacGia")?.Value);
            string maSach = TimKiem.ChuanHoa(dong.Element("MaSach")?.Value);

            if (ten.Contains(tuKhoaTim) || loai.Contains(tuKhoaTim) ||
                tacGia.Contains(tuKhoaTim) || maSach.Contains(tuKhoaTim))
            {
                ketQua.Add(TaoXML.DocDong<Sach>(dong));
            }
        }
        return ketQua;
    }

    // Trả về gợi ý khi người dùng nhập từ khóa, không cần tải lại trang.
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> LiveSearch(string? tuKhoa, string? theLoai, string? sapXep,
        decimal? tuGia, decimal? denGia, bool conHang)
    {
        if (string.IsNullOrWhiteSpace(tuKhoa) || tuKhoa.Length > 255)
            return Json(Array.Empty<object>());

        if (!ModelState.IsValid || tuGia < 0 || denGia < 0 || tuGia > denGia)
            return BadRequest();

        var doc = await TaoXML.DocTep<Sach>(db);
        IEnumerable<Sach> ketQua = TimSach(doc, tuKhoa);
        if (!string.IsNullOrWhiteSpace(theLoai))
            ketQua = ketQua.Where(s => s.TheLoai == theLoai);
        if (tuGia.HasValue) ketQua = ketQua.Where(s => s.GiaBan >= tuGia.Value);
        if (denGia.HasValue) ketQua = ketQua.Where(s => s.GiaBan <= denGia.Value);
        if (conHang) ketQua = ketQua.Where(s => s.SoLuongTon > 0);

        if (sapXep == "tang")
            ketQua = ketQua.OrderBy(s => s.GiaBan).ThenBy(s => s.TenSach);
        else if (sapXep == "giam")
            ketQua = ketQua.OrderByDescending(s => s.GiaBan).ThenBy(s => s.TenSach);
        else
            ketQua = ketQua.OrderBy(s => s.TenSach);

        var goiY = ketQua.Take(8).Select(s => new
        {
            s.MaSach,
            s.TenSach,
            s.TacGia,
            s.GiaBan,
            Url = Url.Action("ChiTiet", "GioHang", new { maSach = s.MaSach })
        }).ToList();

        return Json(goiY);
    }
}
