using System.Xml.XPath;
using QuanLySachWeb.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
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
        {
            string tuKhoaTim = TimKiem.ChuanHoa(tuKhoa);
            var ketQua = new List<Sach>();
            foreach (var dong in doc.XPathSelectElements("/DuLieu/Sach[TenSach or TheLoai]"))
            {
                string ten = TimKiem.ChuanHoa(dong.Element("TenSach")?.Value);
                string loai = TimKiem.ChuanHoa(dong.Element("TheLoai")?.Value);
                string tacGia = TimKiem.ChuanHoa(dong.Element("TacGia")?.Value);
                string maSach = TimKiem.ChuanHoa(dong.Element("MaSach")?.Value);
                if (tacGia.Contains(tuKhoaTim) || maSach.Contains(tuKhoaTim) ||
                    ten.Contains(tuKhoaTim) || loai.Contains(tuKhoaTim))
                    ketQua.Add(TaoXML.DocDong<Sach>(dong));
            }
            sach = ketQua;
        }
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
}
