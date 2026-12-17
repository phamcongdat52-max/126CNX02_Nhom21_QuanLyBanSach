using System.ComponentModel.DataAnnotations;
namespace QuanLySachWeb.Models;

public class DangKyKhach
{
    [Required(ErrorMessage="Nhập họ tên."), StringLength(100)]
    public string HoTen { get; set; } = "";
    [Required, RegularExpression(@"0[0-9]{9}", ErrorMessage="Số điện thoại gồm 10 chữ số, bắt đầu bằng 0.")]
    public string SoDienThoai { get; set; } = "";
    [Required, RegularExpression(@"[a-zA-Z0-9._-]{3,40}", ErrorMessage="Tên đăng nhập gồm 3–40 ký tự không dấu, số, dấu chấm, gạch dưới hoặc gạch ngang.")]
    public string TenDangNhap { get; set; } = "";
    [Required, StringLength(128, MinimumLength=8, ErrorMessage="Mật khẩu cần từ 8 đến 128 ký tự.")]
    public string MatKhau { get; set; } = "";
    [Compare(nameof(MatKhau), ErrorMessage="Hai mật khẩu chưa khớp.")]
    public string XacNhan { get; set; } = "";
}
