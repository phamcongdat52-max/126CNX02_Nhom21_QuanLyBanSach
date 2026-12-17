-- Chạy sau khi tạo bảng và chạy Data/CapNhatQuanLySach.sql.
SET XACT_ABORT ON;

IF DB_NAME() <> N'QuanLySach'
    THROW 50010, N'Hãy chọn cơ sở dữ liệu QuanLySach.', 1;

IF COL_LENGTH(N'dbo.HoaDonBanSach', N'TrangThai') IS NULL
    THROW 50011, N'Hãy chạy Data/CapNhatQuanLySach.sql trước.', 1;

-- Điền mật khẩu để tạo tài khoản, hoặc để NULL nếu đã có tài khoản.
DECLARE @MatKhauChuCuaHang nvarchar(255) = NULL;

BEGIN TRANSACTION;

INSERT dbo.NhanVien (MaNhanVien, HoTen, DiaChi, SoDienThoai)
SELECT mau.MaNhanVien, mau.HoTen, mau.DiaChi, mau.SoDienThoai
FROM (VALUES
    ('NV-DEMO01', N'Nguyễn Minh Anh', N'Hải Châu, Đà Nẵng', '0900000001'),
    ('NV-DEMO02', N'Trần Quốc Huy', N'Thanh Khê, Đà Nẵng', '0900000002')
) AS mau (MaNhanVien, HoTen, DiaChi, SoDienThoai)
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.NhanVien AS cu WITH (UPDLOCK, HOLDLOCK)
    WHERE cu.MaNhanVien = mau.MaNhanVien
);

INSERT dbo.KhachHang (MaKhachHang, HoTen, SoDienThoai, Email, DiaChi)
SELECT mau.MaKhachHang, mau.HoTen, mau.SoDienThoai, mau.Email, mau.DiaChi
FROM (VALUES
    ('KH-DEMO01', N'Lê An Nhiên', '0900000011', 'annhien@example.com', N'Sơn Trà, Đà Nẵng'),
    ('KH-DEMO02', N'Phạm Gia Bảo', '0900000012', 'giabao@example.com', N'Hải Châu, Đà Nẵng')
) AS mau (MaKhachHang, HoTen, SoDienThoai, Email, DiaChi)
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.KhachHang AS cu WITH (UPDLOCK, HOLDLOCK)
    WHERE cu.MaKhachHang = mau.MaKhachHang
);

INSERT dbo.Sach (MaSach, TenSach, TacGia, TheLoai, NhaXuatBan, GiaNhap, GiaBan, SoLuongTon)
SELECT mau.MaSach, mau.TenSach, mau.TacGia, mau.TheLoai, mau.NhaXuatBan, mau.GiaNhap, mau.GiaBan, mau.SoLuongTon
FROM (VALUES
    ('S-DEMO01', N'Dế Mèn phiêu lưu ký', N'Tô Hoài', N'Văn học', N'Kim Đồng', 35000, 55000, 18),
    ('S-DEMO02', N'Tôi thấy hoa vàng trên cỏ xanh', N'Nguyễn Nhật Ánh', N'Văn học', N'Trẻ', 85000, 125000, 3),
    ('S-DEMO03', N'Lập trình C# căn bản', N'Nhóm biên soạn mẫu', N'Công nghệ thông tin', N'Giáo dục Việt Nam', 75000, 115000, 10),
    ('S-DEMO04', N'Từ điển tiếng Việt', N'Nhóm biên soạn mẫu', N'Tra cứu', N'Đà Nẵng', 90000, 135000, 0)
) AS mau (MaSach, TenSach, TacGia, TheLoai, NhaXuatBan, GiaNhap, GiaBan, SoLuongTon)
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.Sach AS cu WITH (UPDLOCK, HOLDLOCK)
    WHERE cu.MaSach = mau.MaSach
);

INSERT dbo.PhieuNhapSach (MaPhieuNhap, MaNhanVien, MaSach, SoLuongNhap, GiaNhap, NgayNhap)
SELECT mau.MaPhieuNhap, mau.MaNhanVien, mau.MaSach, mau.SoLuongNhap, mau.GiaNhap, mau.NgayNhap
FROM (VALUES
    ('PN-DEMO01', 'NV-DEMO01', 'S-DEMO01', 20, 35000, CONVERT(date, SYSDATETIME())),
    ('PN-DEMO02', 'NV-DEMO02', 'S-DEMO02', 3, 85000, CONVERT(date, SYSDATETIME())),
    ('PN-DEMO03', 'NV-DEMO01', 'S-DEMO03', 10, 75000, CONVERT(date, SYSDATETIME()))
) AS mau (MaPhieuNhap, MaNhanVien, MaSach, SoLuongNhap, GiaNhap, NgayNhap)
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.PhieuNhapSach AS cu WITH (UPDLOCK, HOLDLOCK)
    WHERE cu.MaPhieuNhap = mau.MaPhieuNhap
);

INSERT dbo.HoaDonBanSach (MaHoaDon, MaKhachHang, MaNhanVien, NgayLap, TrangThai)
SELECT mau.MaHoaDon, mau.MaKhachHang, mau.MaNhanVien, mau.NgayLap, mau.TrangThai
FROM (VALUES
    ('HD-DEMO01', 'KH-DEMO01', 'NV-DEMO01', SYSDATETIME(), 'DaThanhToan'),
    ('HD-DEMO02', 'KH-DEMO02', NULL, SYSDATETIME(), 'Cho')
) AS mau (MaHoaDon, MaKhachHang, MaNhanVien, NgayLap, TrangThai)
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.HoaDonBanSach AS cu WITH (UPDLOCK, HOLDLOCK)
    WHERE cu.MaHoaDon = mau.MaHoaDon
);

INSERT dbo.ChiTietHoaDon (MaHoaDon, MaSach, SoLuongMua, DonGia)
SELECT mau.MaHoaDon, mau.MaSach, mau.SoLuongMua, mau.DonGia
FROM (VALUES
    ('HD-DEMO01', 'S-DEMO01', 2, 55000),
    ('HD-DEMO02', 'S-DEMO02', 1, 125000),
    ('HD-DEMO02', 'S-DEMO03', 1, 115000)
) AS mau (MaHoaDon, MaSach, SoLuongMua, DonGia)
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.ChiTietHoaDon AS cu WITH (UPDLOCK, HOLDLOCK)
    WHERE cu.MaHoaDon = mau.MaHoaDon AND cu.MaSach = mau.MaSach
);

IF NULLIF(@MatKhauChuCuaHang, N'') IS NOT NULL
   AND NOT EXISTS (
       SELECT 1 FROM dbo.TaiKhoan WITH (UPDLOCK, HOLDLOCK) WHERE TenTaiKhoan = N'chucuahang'
   )
BEGIN
    INSERT dbo.TaiKhoan (TenTaiKhoan, MatKhau, QuyenHan, MaNhanVien)
    VALUES (N'chucuahang', @MatKhauChuCuaHang, N'ChuCuaHang', NULL);
END;

COMMIT TRANSACTION;
