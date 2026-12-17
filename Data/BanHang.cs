using Microsoft.EntityFrameworkCore;
namespace QuanLySachWeb.Data;

public static class BanHang
{
    // Giữ khóa đến khi lưu xong hóa đơn để tránh trùng mã.
    public static async Task<string> TaoMa(QuanLySachContext db)
    {
        var cacMa = await db.HoaDonBanSach
            .FromSqlRaw("SELECT * FROM dbo.HoaDonBanSach WITH (UPDLOCK, HOLDLOCK)")
            .Select(h => h.MaHoaDon).ToListAsync();
        long lonNhat = 0;
        foreach (string ma in cacMa)
        {
            if (ma.StartsWith("HD - ", StringComparison.OrdinalIgnoreCase)
                && long.TryParse(ma.Substring(5), out long so) && so > lonNhat)
                lonNhat = so;
        }
        return "HD - " + (lonNhat + 1).ToString("D2");
    }

    public static async Task<string> TaoMaKhachHang(QuanLySachContext db)
    {
        var cacMa = await db.KhachHang
            .FromSqlRaw("SELECT * FROM dbo.KhachHang WITH (UPDLOCK, HOLDLOCK)")
            .Select(h => h.MaKhachHang).ToListAsync();
        long lonNhat = 0;
        foreach (string ma in cacMa)
        {
            if (ma.StartsWith("KH", StringComparison.OrdinalIgnoreCase)
                && long.TryParse(ma.Substring(2), out long so) && so > lonNhat)
                lonNhat = so;
        }
        return "KH" + (lonNhat + 1).ToString("D3");
    }

    public static async Task<bool> TruKho(QuanLySachContext db, string ma, int soLuong, decimal gia)
    {
        if (soLuong <= 0) return false;
        int soDong = await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE dbo.Sach SET SoLuongTon = SoLuongTon - {soLuong}
            WHERE MaSach = {ma} AND SoLuongTon >= {soLuong} AND GiaBan = {gia}
            """);
        return soDong == 1;
    }
}
