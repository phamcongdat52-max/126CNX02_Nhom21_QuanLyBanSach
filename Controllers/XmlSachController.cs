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
    public IActionResult Index() => View();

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

    [HttpPost, RequestSizeLimit(1_100_000)]
    public async Task<IActionResult> Nhap(IFormFile? tep)
    {
        if (tep is null || tep.Length == 0 || tep.Length > 1_000_000)
        {
            ModelState.AddModelError("", "Chọn tệp XML từ 1 byte đến 1 MB.");
            return View("Index");
        }

        XDocument xml;
        try
        {
            var schemas = new XmlSchemaSet { XmlResolver = null };
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersInDocument = 1_000_000
            };

            using var stream = tep.OpenReadStream();
            using var reader = XmlReader.Create(stream, settings);
            xml = XDocument.Load(reader);
            // Chấp nhận cả file Sach.xml đầy đủ và danh mục XML cũ.
            schemas.Add(null, DuongDan(xml.Root?.Name == "DuLieu" ? "Bang/Sach.xsd" : "Sach.xsd"));
            xml.Validate(schemas, (_, error) =>
            {
                if (error.Severity == XmlSeverityType.Error)
                    throw new XmlSchemaValidationException(error.Message);
            });
        }
        catch (XmlException)
        {
            ModelState.AddModelError("", "Tệp XML sai cú pháp.");
            return View("Index");
        }
        catch (XmlSchemaException ex)
        {
            ModelState.AddModelError("", $"Tệp không đạt XSD: {ex.Message}");
            return View("Index");
        }

        var rows = xml.Root!.Elements("Sach").Select(node => new Sach
        {
            MaSach = ((string?)node.Attribute("MaSach") ?? (string?)node.Element("MaSach") ?? "").Trim(),
            TenSach = ((string)node.Element("TenSach")!).Trim(),
            TacGia = ((string)node.Element("TacGia")!).Trim(),
            TheLoai = ((string)node.Element("TheLoai")!).Trim(),
            NhaXuatBan = ((string?)node.Element("NhaXuatBan"))?.Trim(),
            GiaNhap = (decimal)node.Element("GiaNhap")!,
            GiaBan = (decimal)node.Element("GiaBan")!
        }).ToList();

        foreach (var row in rows)
        {
            if (row.MaSach.Length is < 1 or > 20 ||
                row.MaSach.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-') ||
                row.TenSach.Length is < 1 or > 255 ||
                row.TacGia.Length is < 1 or > 150 ||
                row.TheLoai.Length is < 1 or > 100 ||
                row.NhaXuatBan?.Length > 150)
            {
                ModelState.AddModelError("", "Có sách sai mã hoặc độ dài dữ liệu.");
                return View("Index");
            }
        }

        if (rows.Select(x => x.MaSach)
                .Distinct(StringComparer.OrdinalIgnoreCase).Count() != rows.Count)
        {
            ModelState.AddModelError("", "Mã sách bị trùng sau khi chuẩn hóa.");
            return View("Index");
        }

        await using var tx = await db.Database.BeginTransactionAsync();
        foreach (var row in rows)
        {
            var current = await db.Set<Sach>().FindAsync(row.MaSach);
            if (current is null)
            {
                 row.SoLuongTon = 0;
                 db.Add(row);
            }
            else
            {
                 current.TenSach = row.TenSach;
                 current.TacGia = row.TacGia;
                 current.TheLoai = row.TheLoai;
                 current.NhaXuatBan = row.NhaXuatBan;
                 current.GiaNhap = row.GiaNhap;
                 current.GiaBan = row.GiaBan;
            }
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        if (!await TaoXML.DongBoSauKhiLuu(db))
            TempData["LoiDongBoXml"] = "Đã lưu dữ liệu SQL Server nhưng chưa cập nhật được XML. Hãy xuất lại XML.";
        TempData["ThongBao"] = $"Đã đồng bộ {rows.Count} đầu sách.";
        return RedirectToAction(nameof(Index));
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

