using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using QuanLySachWeb.Models;

namespace QuanLySachWeb.Data;

// Nạp từng loại dữ liệu XML. SQL Server lưu kết quả trong một giao dịch.
public static class NapXML
{
    public static async Task<int> Nap(QuanLySachContext db, string bang, XDocument doc,
        XDocument? chiTiet = null, string? matKhauMoi = null)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        int soDong;
        switch (bang)
        {
            case "Sach":
                soDong = await NapSach(db, doc);
                break;
            case "NhanVien":
                soDong = await NapNhanVien(db, doc);
                break;
            case "KhachHang":
                soDong = await NapKhachHang(db, doc);
                break;
            case "TaiKhoan":
                soDong = await NapTaiKhoan(db, doc, matKhauMoi);
                break;
            case "PhieuNhapSach":
                soDong = await NapPhieuNhap(db, doc);
                break;
            case "HoaDonBanSach":
                soDong = await NapHoaDon(db, doc, chiTiet);
                break;
            case "ChiTietHoaDon":
                soDong = await NapChiTiet(db, Doc<ChiTietHoaDon>(doc));
                break;
            default:
                throw new InvalidDataException("Loại dữ liệu không hợp lệ.");
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return soDong;
    }

    // Đọc từng dòng XML thành đối tượng C#.
    private static List<T> Doc<T>(XDocument doc)
    {
        List<T> ds = TaoXML.DocBang<T>(doc);
        if (ds.Count == 0)
            throw new InvalidDataException("Tệp không có dữ liệu để nạp.");
        return ds;
    }

    private static void KiemTra(bool hopLe, string loi)
    {
        if (!hopLe) throw new InvalidDataException(loi);
    }

    private static void KiemTraThuocTinh(object item)
    {
        var ketQua = new List<ValidationResult>();
        if (!Validator.TryValidateObject(item, new ValidationContext(item), ketQua, true))
            throw new InvalidDataException(ketQua[0].ErrorMessage ?? "Dữ liệu không hợp lệ.");
    }

    private static void KiemTraMa(string ma, int doDai, HashSet<string> daGap)
    {
        KiemTra(!string.IsNullOrWhiteSpace(ma) && ma.Length <= doDai && ma == ma.Trim(),
            "Mã hoặc tên tài khoản không hợp lệ: " + ma);
        KiemTra(daGap.Add(ma), "Tệp có mã bị trùng: " + ma);
    }

    private static bool GiaHopLe(decimal gia)
    {
        return gia >= 0 && gia <= 9999999999999999.99m && decimal.Round(gia, 2) == gia;
    }

    private static async Task<int> NapSach(QuanLySachContext db, XDocument doc)
    {
        // Hỗ trợ cả dạng <DuLieu> và dạng <DanhMucSach> cũ.
        List<Sach> ds = new List<Sach>();
        if (doc.Root?.Name == "DuLieu")
        {
            ds = Doc<Sach>(doc);
        }
        else
        {
            foreach (XElement dong in doc.Root!.Elements("Sach"))
            {
                Sach sach = new Sach
                {
                    MaSach = (string)dong.Attribute("MaSach")!,
                    TenSach = (string)dong.Element("TenSach")!,
                    TacGia = (string)dong.Element("TacGia")!,
                    TheLoai = (string)dong.Element("TheLoai")!,
                    NhaXuatBan = (string?)dong.Element("NhaXuatBan"),
                    GiaNhap = (decimal)dong.Element("GiaNhap")!,
                    GiaBan = (decimal)dong.Element("GiaBan")!
                };
                ds.Add(sach);
            }
        }

        KiemTra(ds.Count > 0, "Tệp không có sách để nạp.");
        var daGap = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (Sach sach in ds)
        {
            sach.MaSach = sach.MaSach.Trim();
            sach.TenSach = sach.TenSach.Trim();
            sach.TacGia = sach.TacGia.Trim();
            sach.TheLoai = sach.TheLoai.Trim();
            sach.NhaXuatBan = sach.NhaXuatBan?.Trim();
            KiemTraMa(sach.MaSach, 20, daGap);
            KiemTraThuocTinh(sach);
            KiemTra(sach.MaSach.All(c => char.IsAsciiLetterOrDigit(c) || c == '-') &&
                sach.TenSach.Length > 0 && sach.TacGia.Length > 0 && sach.TheLoai.Length > 0 &&
                GiaHopLe(sach.GiaNhap) && GiaHopLe(sach.GiaBan), "Thông tin sách không hợp lệ: " + sach.MaSach);

            Sach? cu = await db.Sach.FindAsync(sach.MaSach);
            if (cu == null)
            {
                sach.SoLuongTon = 0;
                db.Sach.Add(sach);
            }
            else
            {
                // Không lấy số tồn trong XML ghi đè lên tồn kho hiện tại.
                cu.TenSach = sach.TenSach;
                cu.TacGia = sach.TacGia;
                cu.TheLoai = sach.TheLoai;
                cu.NhaXuatBan = sach.NhaXuatBan;
                cu.GiaNhap = sach.GiaNhap;
                cu.GiaBan = sach.GiaBan;
            }
        }
        return ds.Count;
    }

    private static async Task<int> NapNhanVien(QuanLySachContext db, XDocument doc)
    {
        List<NhanVien> ds = Doc<NhanVien>(doc);
        var daGap = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (NhanVien nv in ds)
        {
            KiemTraMa(nv.MaNhanVien, 20, daGap);
            KiemTraThuocTinh(nv);
            KiemTra(!string.IsNullOrWhiteSpace(nv.HoTen), "Thiếu họ tên nhân viên: " + nv.MaNhanVien);
            NhanVien? cu = await db.NhanVien.FindAsync(nv.MaNhanVien);
            if (cu == null)
                db.NhanVien.Add(nv);
            else
            {
                cu.HoTen = nv.HoTen;
                cu.VaiTro = nv.VaiTro;
                cu.DiaChi = nv.DiaChi;
                cu.SoDienThoai = nv.SoDienThoai;
            }
        }
        return ds.Count;
    }

    private static async Task<int> NapKhachHang(QuanLySachContext db, XDocument doc)
    {
        List<KhachHang> ds = Doc<KhachHang>(doc);
        var daGap = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (KhachHang kh in ds)
        {
            KiemTraMa(kh.MaKhachHang, 20, daGap);
            KiemTraThuocTinh(kh);
            KiemTra(!string.IsNullOrWhiteSpace(kh.HoTen), "Thiếu họ tên khách hàng: " + kh.MaKhachHang);
            KhachHang? cu = await db.KhachHang.FindAsync(kh.MaKhachHang);
            if (cu == null)
                db.KhachHang.Add(kh);
            else
            {
                cu.HoTen = kh.HoTen;
                cu.SoDienThoai = kh.SoDienThoai;
                cu.Email = kh.Email;
                cu.DiaChi = kh.DiaChi;
            }
        }
        return ds.Count;
    }

    private static async Task<int> NapTaiKhoan(QuanLySachContext db, XDocument doc, string? matKhauMoi)
    {
        List<TaiKhoan> ds = Doc<TaiKhoan>(doc);
        var daGap = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var nhanVienDaCap = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var khachDaCap = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int them = 0;
        foreach (TaiKhoan tk in ds)
        {
            KiemTraMa(tk.TenTaiKhoan, 50, daGap);
            KiemTraThuocTinh(tk);
            TaiKhoan? cu = await db.TaiKhoans.FindAsync(tk.TenTaiKhoan);
            if (cu != null)
            {
                // Tệp xuất không chứa mật khẩu. Không thay đổi quyền hay liên kết tài khoản cũ.
                KiemTra(cu.QuyenHan == tk.QuyenHan && CungMa(cu.MaNhanVien, tk.MaNhanVien) &&
                    CungMa(cu.MaKhachHang, tk.MaKhachHang), "Tài khoản đã tồn tại nhưng khác quyền hoặc mã liên kết: " + tk.TenTaiKhoan);
                continue;
            }
            KiemTra(tk.QuyenHan != "ChuCuaHang", "Không tạo thêm tài khoản chủ cửa hàng qua XML.");
            KiemTra(!string.IsNullOrWhiteSpace(matKhauMoi) && matKhauMoi.Length >= 12 && matKhauMoi.Length <= 255,
                "Nhập mật khẩu ban đầu từ 12 đến 255 ký tự để tạo tài khoản mới.");
            if (tk.QuyenHan == "NhanVien")
            {
                KiemTra(!string.IsNullOrWhiteSpace(tk.MaNhanVien) && tk.MaKhachHang == null,
                    "Tài khoản nhân viên cần mã nhân viên và không có mã khách hàng.");
                KiemTra(await db.NhanVien.AnyAsync(n => n.MaNhanVien == tk.MaNhanVien),
                    "Không tìm thấy nhân viên: " + tk.MaNhanVien);
                KiemTra(nhanVienDaCap.Add(tk.MaNhanVien!) && !await db.TaiKhoans.AnyAsync(t => t.MaNhanVien == tk.MaNhanVien),
                    "Nhân viên đã được cấp tài khoản: " + tk.MaNhanVien);
            }
            else
            {
                KiemTra(tk.QuyenHan == "KhachHang" && !string.IsNullOrWhiteSpace(tk.MaKhachHang) && tk.MaNhanVien == null,
                    "Tài khoản khách hàng cần mã khách hàng và không có mã nhân viên.");
                KiemTra(await db.KhachHang.AnyAsync(k => k.MaKhachHang == tk.MaKhachHang),
                    "Không tìm thấy khách hàng: " + tk.MaKhachHang);
                KiemTra(khachDaCap.Add(tk.MaKhachHang!) && !await db.TaiKhoans.AnyAsync(t => t.MaKhachHang == tk.MaKhachHang),
                    "Khách hàng đã được cấp tài khoản: " + tk.MaKhachHang);
            }
            tk.MatKhau = matKhauMoi!;
            db.TaiKhoans.Add(tk);
            them++;
        }
        return them;
    }

    private static bool CungMa(string? a, string? b)
    {
        return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<int> NapPhieuNhap(QuanLySachContext db, XDocument doc)
    {
        List<PhieuNhapSach> ds = Doc<PhieuNhapSach>(doc);
        var daGap = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int them = 0;
        foreach (PhieuNhapSach phieu in ds)
        {
            KiemTraMa(phieu.MaPhieuNhap, 20, daGap);
            KiemTraThuocTinh(phieu);
            KiemTra(phieu.SoLuongNhap > 0 && GiaHopLe(phieu.GiaNhap), "Số lượng hoặc giá nhập không hợp lệ.");
            PhieuNhapSach? cu = await db.PhieuNhapSach.FindAsync(phieu.MaPhieuNhap);
            if (cu != null)
            {
                KiemTra(CungMa(cu.MaSach, phieu.MaSach) && CungMa(cu.MaNhanVien, phieu.MaNhanVien) &&
                    cu.SoLuongNhap == phieu.SoLuongNhap && cu.GiaNhap == phieu.GiaNhap && cu.NgayNhap == phieu.NgayNhap,
                    "Phiếu đã tồn tại nhưng khác nội dung: " + phieu.MaPhieuNhap + ". Hãy dùng chức năng Sửa phiếu.");
                continue;
            }
            KiemTra(await db.NhanVien.AnyAsync(n => n.MaNhanVien == phieu.MaNhanVien),
                "Không tìm thấy nhân viên: " + phieu.MaNhanVien);
            // Chỉ phiếu mới được cộng kho. Kiểm tra giới hạn số nguyên.
            int soDong = await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE dbo.Sach SET SoLuongTon = SoLuongTon + {phieu.SoLuongNhap}, GiaNhap = {phieu.GiaNhap}
                WHERE MaSach = {phieu.MaSach}
                  AND CAST(SoLuongTon AS bigint) + {phieu.SoLuongNhap} <= 2147483647
                """);
            KiemTra(soDong == 1, "Mã sách không tồn tại hoặc tồn kho vượt giới hạn: " + phieu.MaSach);
            db.PhieuNhapSach.Add(phieu);
            them++;
        }
        return them;
    }

    private static async Task<int> NapHoaDon(QuanLySachContext db, XDocument doc, XDocument? chiTiet)
    {
        List<HoaDonBanSach> ds = Doc<HoaDonBanSach>(doc);
        List<ChiTietHoaDon> dsChiTiet = chiTiet == null ? new List<ChiTietHoaDon>() : Doc<ChiTietHoaDon>(chiTiet);
        var daGap = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var canThanhToan = new List<(HoaDonBanSach HoaDon, string? MaNhanVien)>();
        int them = 0;

        foreach (HoaDonBanSach hd in ds)
        {
            KiemTraMa(hd.MaHoaDon, 20, daGap);
            KiemTraThuocTinh(hd);
            KiemTra(await db.KhachHang.AnyAsync(k => k.MaKhachHang == hd.MaKhachHang),
                "Không tìm thấy khách hàng: " + hd.MaKhachHang);
            if (hd.TrangThai == "DaThanhToan" || hd.MaNhanVien != null)
                KiemTra(await db.NhanVien.AnyAsync(n => n.MaNhanVien == hd.MaNhanVien),
                    "Hóa đơn cần mã nhân viên hợp lệ: " + hd.MaHoaDon);

            HoaDonBanSach? cu = await db.HoaDonBanSach.FindAsync(hd.MaHoaDon);
            if (cu != null)
            {
                KiemTra(CungMa(cu.MaKhachHang, hd.MaKhachHang) && cu.NgayLap == hd.NgayLap,
                    "Hóa đơn đã tồn tại nhưng khác khách hàng hoặc ngày lập: " + hd.MaHoaDon);
                if (cu.TrangThai == "DaThanhToan")
                {
                    KiemTra(hd.TrangThai == cu.TrangThai && CungMa(cu.MaNhanVien, hd.MaNhanVien),
                        "Không thay đổi hóa đơn đã thanh toán: " + hd.MaHoaDon);
                }
                else if (hd.TrangThai == "DaThanhToan")
                    canThanhToan.Add((cu, hd.MaNhanVien));
                else
                    KiemTra(CungMa(cu.MaNhanVien, hd.MaNhanVien),
                        "Không thay đổi nhân viên của hóa đơn đã có: " + hd.MaHoaDon);
                continue;
            }

            // Hóa đơn mới luôn đi kèm chi tiết, tránh tạo hóa đơn rỗng.
            KiemTra(dsChiTiet.Any(c => CungMa(c.MaHoaDon, hd.MaHoaDon)),
                "Hóa đơn mới " + hd.MaHoaDon + " cần tệp ChiTietHoaDon.xml đi kèm.");
            // Thêm ở trạng thái chờ để xử lý chi tiết và trừ kho trước khi xác nhận.
            if (hd.TrangThai == "DaThanhToan")
            {
                canThanhToan.Add((hd, hd.MaNhanVien));
                hd.TrangThai = "Cho";
                hd.MaNhanVien = null;
            }
            db.HoaDonBanSach.Add(hd);
            them++;
        }
        foreach (ChiTietHoaDon ct in dsChiTiet)
            KiemTra(daGap.Contains(ct.MaHoaDon), "Chi tiết không thuộc hóa đơn trong tệp: " + ct.MaHoaDon);

        await db.SaveChangesAsync();
        if (dsChiTiet.Count > 0)
            them += await NapChiTiet(db, dsChiTiet);
        await db.SaveChangesAsync();

        foreach (var dong in canThanhToan)
        {
            KiemTra(await db.ChiTietHoaDon.AnyAsync(c => c.MaHoaDon == dong.HoaDon.MaHoaDon),
                "Không thể thanh toán hóa đơn chưa có chi tiết.");
            dong.HoaDon.TrangThai = "DaThanhToan";
            dong.HoaDon.MaNhanVien = dong.MaNhanVien;
            them++;
        }
        return them;
    }

    private static async Task<int> NapChiTiet(QuanLySachContext db, List<ChiTietHoaDon> ds)
    {
        var daGap = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int them = 0;
        foreach (ChiTietHoaDon ct in ds)
        {
            KiemTraThuocTinh(ct);
            KiemTra(!string.IsNullOrWhiteSpace(ct.MaHoaDon) && !string.IsNullOrWhiteSpace(ct.MaSach),
                "Chi tiết hóa đơn thiếu mã.");
            KiemTra(daGap.Add(ct.MaHoaDon + "|" + ct.MaSach), "Trùng chi tiết hóa đơn: " + ct.MaHoaDon + " - " + ct.MaSach);
            KiemTra(ct.SoLuongMua > 0 && GiaHopLe(ct.DonGia), "Số lượng hoặc đơn giá không hợp lệ.");
            KiemTra(ct.ThanhTien == ct.SoLuongMua * ct.DonGia, "Thành tiền XML không đúng số lượng nhân đơn giá.");

            ChiTietHoaDon? cu = await db.ChiTietHoaDon.FindAsync(ct.MaHoaDon, ct.MaSach);
            if (cu != null)
            {
                KiemTra(cu.SoLuongMua == ct.SoLuongMua && cu.DonGia == ct.DonGia,
                    "Chi tiết đã tồn tại nhưng khác nội dung: " + ct.MaHoaDon + " - " + ct.MaSach);
                continue;
            }

            HoaDonBanSach? hd = await db.HoaDonBanSach.FindAsync(ct.MaHoaDon);
            KiemTra(hd != null && hd.TrangThai == "Cho",
                "Hóa đơn chưa tồn tại hoặc đã thanh toán: " + ct.MaHoaDon);

            // Đơn giá là giá đã ghi trên hóa đơn; không lấy giá hiện tại để ghi đè.
            int soDong = await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE dbo.Sach SET SoLuongTon = SoLuongTon - {ct.SoLuongMua}
                WHERE MaSach = {ct.MaSach} AND SoLuongTon >= {ct.SoLuongMua}
                """);
            KiemTra(soDong == 1, "Không tìm thấy sách hoặc tồn kho không đủ: " + ct.MaSach);
            db.ChiTietHoaDon.Add(ct);
            them++;
        }
        return them;
    }
}
