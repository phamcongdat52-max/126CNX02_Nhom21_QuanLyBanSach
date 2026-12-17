using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Globalization;
using Microsoft.EntityFrameworkCore;


namespace QuanLySachWeb.Models;

[Table ("NhanVien" , Schema = "dbo")]
public class NhanVien
{
    [Key, StringLength(20), Unicode(false)]
    public string MaNhanVien { get; set; } = "";
    [Required(ErrorMessage="Vui lòng nhập họ tên."), StringLength(100)]
    public string HoTen { get; set; } = "";
    [RegularExpression("^(Bán hàng|Thủ kho)$"), StringLength(20)]
    public string? VaiTro { get; set; }
    [StringLength  (255)]
    public string? DiaChi   { get; set; }
    [StringLength(20), Unicode(false)]
    public string? SoDienThoai { get; set; }

}
[Table ("KhachHang", Schema = "dbo")]
public class KhachHang
{
    [Key, StringLength(20), Unicode(false)]
    public string MaKhachHang { get; set; } = "";
    [StringLength(100)]
    public string HoTen { get; set; } = "";
    [StringLength(20), Unicode(false)]
    public string? SoDienThoai { get; set; }
    [StringLength(254)]
    public string? Email {  get; set; }
    [StringLength(255)]
    public string? DiaChi { get; set; }
}
[Table("TaiKhoan", Schema = "dbo")]
public class TaiKhoan
{
    [Key, StringLength(50)]
    public string TenTaiKhoan { get; set; } = "";
    [StringLength(255)]
    [System.Xml.Serialization.XmlIgnore]
    public string MatKhau { get; set; } = "";
    [StringLength(20)]
    public string QuyenHan { get; set; } = "NhanVien";
    [StringLength (20), Unicode(false)]
    public string? MaNhanVien {  get; set; }
    [StringLength(20), Unicode(false)]
    public string? MaKhachHang { get; set; }
}
[Table("Sach", Schema = "dbo")]
public class Sach
{
    [Key, StringLength(20), Unicode(false)]
    public string MaSach { get; set; } = "";

    [StringLength(255)]
    public string TenSach { get; set; } = "";

    [StringLength(150)]
    public string TacGia { get; set; } = "";

    [StringLength(100)]
    public string TheLoai { get; set; } = "";

    [StringLength(150)]
    public string? NhaXuatBan { get; set; }

    [Precision(18, 2)]
    public decimal GiaNhap { get; set; }

    [Precision(18, 2)]
    public decimal GiaBan { get; set; }

    public int SoLuongTon { get; set; }
}

[Table("PhieuNhapSach", Schema = "dbo")]
public class PhieuNhapSach
{
    [Key, StringLength(20), Unicode(false)]
    public string MaPhieuNhap { get; set; } = "";

    [StringLength(20), Unicode(false)]
    public string MaNhanVien { get; set; } = "";

    [StringLength(20), Unicode(false)]
    public string MaSach { get; set; } = "";

    public int SoLuongNhap { get; set; }

    [Precision(18, 2)]
    public decimal GiaNhap { get; set; }

    public DateOnly NgayNhap { get; set; }
}

[Table("HoaDonBanSach", Schema = "dbo")]
public class HoaDonBanSach
{
    [Key, StringLength(20), Unicode(false)]
    public string MaHoaDon { get; set; } = "";

    [StringLength(20), Unicode(false)]
    public string MaKhachHang { get; set; } = "";

    [StringLength(20), Unicode(false)]
    public string? MaNhanVien { get; set; }

    [Precision(0)]
    public DateTime NgayLap { get; set; }

    [StringLength(12), Unicode(false)]
    public string TrangThai { get; set; } = "Cho";
}

[Table("ChiTietHoaDon", Schema = "dbo")]
[PrimaryKey(nameof(MaHoaDon), nameof(MaSach))]
public class ChiTietHoaDon
{
    [StringLength(20), Unicode(false)]
    public string MaHoaDon { get; set; } = "";

    [StringLength(20), Unicode(false)]
    public string MaSach { get; set; } = "";

    public int SoLuongMua { get; set; }

    [Precision(18, 2)]
    public decimal DonGia { get; set; }

    [Precision(29, 2), DatabaseGenerated(DatabaseGeneratedOption.Computed)]
    public decimal ThanhTien { get; set; }
}

[Table("GioHang", Schema = "dbo")]
[PrimaryKey(nameof(MaKhachHang), nameof(MaSach))]
public class GioHang
{
    [StringLength(20), Unicode(false)]
    public string MaKhachHang { get; set; } = "";
    [StringLength(20), Unicode(false)]
    public string MaSach { get; set; } = "";
    public int SoLuong { get; set; }
}
