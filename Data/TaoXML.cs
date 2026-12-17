using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;
using System.Xml.Serialization;
using System.Xml.XPath;
using Microsoft.EntityFrameworkCore;
using QuanLySachWeb.Models;

namespace QuanLySachWeb.Data;

// T là kiểu của một dòng, ví dụ Sach hoặc NhanVien.
public static class TaoXML
{
    public static string ThuMucGoc { get; set; } = Directory.GetCurrentDirectory();

    // Chỉ một yêu cầu được xuất XML tại một thời điểm.
    private static readonly SemaphoreSlim khoaXuatXml = new SemaphoreSlim(1, 1);

    public static readonly string[] CacBang =
    {
        "NhanVien", "KhachHang", "TaiKhoan", "Sach",
        "PhieuNhapSach", "HoaDonBanSach", "ChiTietHoaDon"
    };

    public static XElement TaoDong<T>(T item)
    {
        XDocument doc = new XDocument();

        using (XmlWriter writer = doc.CreateWriter())
        {
            XmlSerializer serializer = new XmlSerializer(typeof(T));
            serializer.Serialize(writer, item);
        }

        return doc.Root!;
    }

    public static T DocDong<T>(XElement dong)
    {
        using (XmlReader reader = dong.CreateReader())
        {
            XmlSerializer serializer = new XmlSerializer(typeof(T));
            T item = (T)serializer.Deserialize(reader)!;
            return item;
        }
    }

    public static void KiemTra<T>(XDocument doc)
    {
        KiemTra(doc, typeof(T).Name);
    }

    private static void KiemTra(XDocument doc, string bang)
    {
        var schemas = new XmlSchemaSet();
        schemas.Add(null, Path.Combine(ThuMucGoc, "Xml", "Bang", bang + ".xsd"));
        doc.Validate(schemas, null);
    }

    // Chỉ đọc SQL khi xuất dữ liệu hoặc khi tệp chưa dùng được.
    public static async Task<XDocument> TaoBang<T>(QuanLySachContext db) where T : class
    {
        var ds = await db.Set<T>().AsNoTracking().ToListAsync();
        XElement goc = new XElement("DuLieu");
        foreach (var item in ds)
        {
            XElement dong = TaoDong(item);
            goc.Add(dong);
        }

        XDocument doc = new XDocument(goc);
        KiemTra<T>(doc);
        return doc;
    }

    public static Task<XDocument> TaoBangTheoTen(QuanLySachContext db, string bang)
    {
        return bang switch
        {
            "NhanVien" => TaoBang<NhanVien>(db),
            "KhachHang" => TaoBang<KhachHang>(db),
            "TaiKhoan" => TaoBang<TaiKhoan>(db),
            "Sach" => TaoBang<Sach>(db),
            "PhieuNhapSach" => TaoBang<PhieuNhapSach>(db),
            "HoaDonBanSach" => TaoBang<HoaDonBanSach>(db),
            "ChiTietHoaDon" => TaoBang<ChiTietHoaDon>(db),
            _ => throw new ArgumentException("Tên bảng không hợp lệ.")
        };
    }

    // Không dùng bộ tệp cũ nếu lần đồng bộ gần nhất bị lỗi.
    private static bool daDongBo;

    public static async Task<XDocument> DocTep(QuanLySachContext db, string bang)
    {
        if (!CacBang.Contains(bang)) throw new ArgumentException("Sai tên bảng.");
        await khoaXuatXml.WaitAsync();
        try
        {
            if (daDongBo)
            {
                var file = Path.Combine(ThuMucGoc, "App_Data", "Xml", bang + ".xml");
                XDocument doc = XDocument.Load(file);
                KiemTra(doc, bang);
                return doc;
            }
        }
        catch (Exception ex) when (ex is IOException or System.Xml.XmlException
            or XmlSchemaException or UnauthorizedAccessException)
        {
            daDongBo = false;
            Console.Error.WriteLine("Lỗi đọc XML: " + ex.Message);
        }
        finally { khoaXuatXml.Release(); }

        // Thử tạo lại cả bộ. Nếu không ghi được, dùng dữ liệu mới từ SQL.
        try
        {
            var duLieu = await XuatTatCa(db);
            return duLieu[bang];
        }
        catch (Exception error) when (error.GetBaseException() is Microsoft.Data.SqlClient.SqlException && bang == "Sach" &&
            File.Exists(Path.Combine(ThuMucGoc, "App_Data", "Xml", "Sach.xml")))
        {
            // Chỉ xem danh mục dự phòng. Khi đặt hàng vẫn kiểm tra trực tiếp trong SQL.
            var sach = XDocument.Load(Path.Combine(ThuMucGoc, "App_Data", "Xml", "Sach.xml"));
            KiemTra<Sach>(sach);
            return sach;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or XmlSchemaException)
        {
            Console.Error.WriteLine("Chưa lưu được XML: " + ex.Message);
            return await TaoBangTheoTen(db, bang);
        }
    }

    public static Task<XDocument> DocTep<T>(QuanLySachContext db) where T : class
    {
        return DocTep(db, typeof(T).Name);
    }

    // Đọc lại SQL Server và xuất đủ 7 file XML, kể cả các bảng rỗng.
    public static async Task<Dictionary<string, XDocument>> XuatTatCa(QuanLySachContext db)
    {
        await khoaXuatXml.WaitAsync();
        try
        {
            daDongBo = false;
            var duLieu = new Dictionary<string, XDocument>();
            foreach (var bang in CacBang)
                duLieu.Add(bang, await TaoBangTheoTen(db, bang));

            foreach (var bang in CacBang)
                GhiTep(bang, duLieu[bang]);

            daDongBo = true;
            return duLieu;
        }
        finally
        {
            khoaXuatXml.Release();
        }
    }

    // Gọi sau khi lưu SQL thành công để các file nhận dữ liệu mới nhất.
    public static async Task<bool> DongBoSauKhiLuu(QuanLySachContext db)
    {
        try
        {
            await XuatTatCa(db);
            return true;
        }
        catch (Exception ex)
        {
            // SQL đã lưu thành công. Báo riêng lỗi xuất XML để tránh lưu lại dữ liệu.
            Console.Error.WriteLine("Không đồng bộ được XML: " + ex.GetBaseException().Message);
            return false;
        }
    }

    private static void GhiTep(string bang, XDocument doc)
    {
        var thuMuc = Path.Combine(ThuMucGoc, "App_Data", "Xml");
        Directory.CreateDirectory(thuMuc);
        var file = Path.Combine(thuMuc, bang + ".xml");
        var tam = file + Guid.NewGuid() + ".tmp";
        try
        {
            doc.Save(tam);
            File.Move(tam, file, true);
        }
        finally { File.Delete(tam); }
    }

    public static async Task<List<T>> DanhSach<T>(QuanLySachContext db) where T : class
    {
        var doc = await DocTep<T>(db);
        return DocBang<T>(doc);
    }

    public static List<T> DocBang<T>(XDocument doc)
    {
        var ds = new List<T>();
        foreach (var dong in doc.XPathSelectElements("/DuLieu/" + typeof(T).Name))
        {
            T item = DocDong<T>(dong);
            ds.Add(item);
        }
        return ds;
    }

    public static XElement? TimMa(XDocument doc, string cot, string? ma)
    {
        // Không ghép giá trị người dùng vào biểu thức XPath.
        foreach (var dong in doc.XPathSelectElements("/DuLieu/*"))
            if (string.Equals((string?)dong.Element(cot), ma, StringComparison.OrdinalIgnoreCase))
                return dong;
        return null;
    }

    public static async Task<T?> ChiTiet<T>(QuanLySachContext db, string cot, string? ma) where T : class
    {
        var doc = await DocTep<T>(db);
        var dong = TimMa(doc, cot, ma);
        if (dong == null) return null;
        return DocDong<T>(dong);
    }

    public static void Them<T>(QuanLySachContext db, XDocument doc, T item) where T : class
    {
        XElement dong = TaoDong(item);
        doc.Root!.Add(dong);
        KiemTra<T>(doc);
        T banGhi = DocDong<T>(dong);
        db.Add(banGhi);
    }

    public static void Sua<T>(QuanLySachContext db, XDocument doc, XElement cu, T item) where T : class
    {
        XElement moi = TaoDong(item);
        cu.ReplaceWith(moi);
        KiemTra<T>(doc);
        T capNhat = DocDong<T>(moi);
        db.Update(capNhat);
        // Tồn kho chỉ thay đổi khi nhập hàng hoặc thanh toán.
        if (capNhat is Sach sach)
            db.Entry(sach).Property(s => s.SoLuongTon).IsModified = false;
    }

    public static void Xoa<T>(QuanLySachContext db, XDocument doc, XElement dong) where T : class
    {
        dong.Remove();
        KiemTra<T>(doc);
        T banGhi = DocDong<T>(dong);
        db.Remove(banGhi);
    }

    // Kiểm tra một dòng mới trong giao dịch đặt hàng hoặc nhập kho.
    public static T DongMoi<T>(T item)
    {
        XElement dong = TaoDong(item);
        XElement goc = new XElement("DuLieu");
        goc.Add(dong);

        XDocument doc = new XDocument(goc);
        KiemTra<T>(doc);
        return DocDong<T>(dong);
    }
}

