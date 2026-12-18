using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;
using System.Xml.Xsl;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLySachWeb.Data;
using QuanLySachWeb.Models;

namespace QuanLySachWeb.Controllers;

[Authorize(Roles = "ChuCuaHang")]
public class XmlSachController(
    QuanLySachContext db, IWebHostEnvironment env) : Controller
{
    [HttpGet]
    public IActionResult Index(string bang = "Sach")
    {
        if (!TaoXML.CacBang.Contains(bang)) return NotFound();
        ViewBag.Bang = bang;
        return View();
    }

    [HttpGet]
    public Task<IActionResult> Xuat()
    {
        return XuatBang("Sach");
    }

    [HttpGet]
    public async Task<IActionResult> XuatBang(string bang)
    {
        if (!TaoXML.CacBang.Contains(bang))
            return NotFound();

        try
        {
            var duLieu = await TaoXML.XuatTatCa(db);
            using var output = new MemoryStream();
            duLieu[bang].Save(output);
            return File(output.ToArray(), "application/xml", bang + ".xml");
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Lỗi xuất XML: " + ex.Message);
            ModelState.AddModelError("", "Chưa xuất được XML. Kiểm tra kết nối SQL Server và quyền ghi file.");
            return View("Index");
        }
    }

    [HttpGet]
    public async Task<IActionResult> XuatTatCa()
    {
        try
        {
            var duLieu = await TaoXML.XuatTatCa(db);
            using var output = new MemoryStream();
            // Gói 7 file XML vào một tệp ZIP để tải xuống cùng lúc.
            using (var zip = new ZipArchive(output, ZipArchiveMode.Create, true))
            {
                foreach (var bang in TaoXML.CacBang)
                {
                    var file = zip.CreateEntry(bang + ".xml");
                    using var stream = file.Open();
                    duLieu[bang].Save(stream);
                }
            }
            return File(output.ToArray(), "application/zip", "QuanLySach_XML.zip");
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Lỗi xuất XML: " + ex.Message);
            ModelState.AddModelError("", "Chưa xuất được XML. Kiểm tra kết nối SQL Server và quyền ghi file.");
            return View("Index");
        }
    }

    [HttpGet]
    public async Task<IActionResult> HienThi()
    {
        var xml = await TaoDanhMuc();
        XslCompiledTransform xslt = new XslCompiledTransform();
        xslt.Load(DuongDan("Sach.xslt"));
        var arguments = new XsltArgumentList();
        arguments.AddParam("basePath", "", Request.PathBase.Value ?? "");
        using var input = xml.CreateReader();
        using var output = new MemoryStream();
        using (XmlWriter writer = XmlWriter.Create(output, xslt.OutputSettings))
        {
            xslt.Transform(input, arguments, writer);
        }
        return File(output.ToArray(), "text/html; charset=utf-8");
    }

    [HttpPost, RequestSizeLimit(2_200_000)]
    public async Task<IActionResult> Nhap(IFormFile? tep, string bang = "Sach",
        IFormFile? tepChiTiet = null, string? matKhauMoi = null)
    {
        if (!TaoXML.CacBang.Contains(bang))
            return NotFound();

        ViewBag.Bang = bang;
        int soDong;
        try
        {
            XDocument xml = DocFileNhap(tep, bang);
            XDocument? chiTiet = null;
            if (bang == "HoaDonBanSach" && tepChiTiet != null && tepChiTiet.Length > 0)
                chiTiet = DocFileNhap(tepChiTiet, "ChiTietHoaDon");
            soDong = await NapXML.Nap(db, bang, xml, chiTiet, matKhauMoi);
        }
        catch (InvalidDataException ex)
        {
            ModelState.AddModelError("", ex.Message);
            return View("Index");
        }
        catch (XmlException)
        {
            ModelState.AddModelError("", "Tệp XML sai cú pháp.");
            return View("Index");
        }
        catch (XmlSchemaException ex)
        {
            ModelState.AddModelError("", "Tệp không đạt XSD: " + ex.Message);
            return View("Index");
        }
        catch (Exception ex) when (ex is InvalidOperationException or FormatException or OverflowException)
        {
            ModelState.AddModelError("", "Không đọc được dữ liệu hoặc giá trị vượt giới hạn cho phép.");
            return View("Index");
        }
        catch (Exception ex) when (ex is DbUpdateException or Microsoft.Data.SqlClient.SqlException)
        {
            ModelState.AddModelError("", "Không thể nạp dữ liệu. Kiểm tra mã trùng, quan hệ và kết nối SQL Server. Chưa lưu thay đổi.");
            return View("Index");
        }

        if (!await TaoXML.DongBoSauKhiLuu(db))
            TempData["LoiDongBoXml"] = "Đã lưu SQL Server nhưng chưa cập nhật được XML. Hãy xuất lại XML.";
        TempData["ThongBao"] = soDong == 0
            ? "Tệp hợp lệ. Các bản ghi đã tồn tại, không phát sinh thay đổi."
            : $"Đã nạp XML thành công ({bang}): {soDong} thao tác thêm hoặc cập nhật.";
        return RedirectToAction(nameof(Index), new { bang });
    }

    // Đọc và kiểm tra tệp bằng XSD tương ứng trước khi cập nhật dữ liệu.
    private XDocument DocFileNhap(IFormFile? tep, string bang)
    {
        if (tep == null || tep.Length == 0 || tep.Length > 1_000_000)
            throw new InvalidDataException("Chọn tệp XML từ 1 byte đến 1 MB.");

        XmlReaderSettings settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersInDocument = 1_000_000
        };
        using Stream stream = tep.OpenReadStream();
        using XmlReader reader = XmlReader.Create(stream, settings);
        XDocument doc = XDocument.Load(reader);

        // Riêng sách vẫn chấp nhận định dạng DanhMucSach đã dùng trước đây.
        string xsd = bang == "Sach" && doc.Root?.Name == "DanhMucSach"
            ? "Sach.xsd" : "Bang/" + bang + ".xsd";
        XmlSchemaSet schemas = new XmlSchemaSet { XmlResolver = null };
        schemas.Add(null, DuongDan(xsd));
        doc.Validate(schemas, null);
        return doc;
    }
    [HttpGet]
    public async Task<IActionResult> XemBang(string bang)
    {
        if (!TaoXML.CacBang.Contains(bang))
            return NotFound();
        var doc = await TaoXML.DocTep(db, bang);
        XslCompiledTransform xslt = new XslCompiledTransform();
        xslt.Load(DuongDan("Bang/" + bang + ".xslt"));
        using var input = doc.CreateReader();
        using var output = new MemoryStream();
        xslt.Transform(input, null, output);
        return File(output.ToArray(), "text/html; charset=utf-8");
    }

    private string DuongDan(string file) =>
        Path.Combine(env.ContentRootPath, "Xml", file);

    private async Task<XDocument> TaoDanhMuc()
    {
        List<Sach> danhSach = await TaoXML.DanhSach<Sach>(db);
        danhSach = danhSach.OrderBy(s => s.MaSach).ToList();

        XElement goc = new XElement("DanhMucSach");
        foreach (Sach sach in danhSach)
        {
            XElement dong = new XElement("Sach");
            dong.Add(new XAttribute("MaSach", sach.MaSach));
            dong.Add(new XElement("TenSach", sach.TenSach));
            dong.Add(new XElement("TacGia", sach.TacGia));
            dong.Add(new XElement("TheLoai", sach.TheLoai));
            dong.Add(new XElement("NhaXuatBan", sach.NhaXuatBan ?? ""));
            dong.Add(new XElement("GiaNhap", sach.GiaNhap));
            dong.Add(new XElement("GiaBan", sach.GiaBan));

            goc.Add(dong);
        }

        XDeclaration khaiBao = new XDeclaration("1.0", "utf-8", null);
        XDocument doc = new XDocument(khaiBao, goc);
        return doc;
    }
}
