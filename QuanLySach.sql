CREATE DATABASE QuanLySach;
GO
USE QuanLySach;
GO

CREATE TABLE dbo.NhanVien (
    MaNhanVien varchar(20) NOT NULL CONSTRAINT PK_NhanVien PRIMARY KEY,
    HoTen nvarchar(100) NOT NULL,
    VaiTro nvarchar(20) NULL CONSTRAINT CK_NhanVien_VaiTro CHECK (VaiTro IN (N'Bán hàng', N'Thủ kho')),
    DiaChi nvarchar(255) NULL,
    SoDienThoai varchar(20) NULL
);

CREATE TABLE dbo.KhachHang (
    MaKhachHang varchar(20) NOT NULL CONSTRAINT PK_KhachHang PRIMARY KEY,
    HoTen nvarchar(100) NOT NULL,
    SoDienThoai varchar(20) NULL,
    Email nvarchar(254) NULL,
    DiaChi nvarchar(255) NULL
);

CREATE TABLE dbo.TaiKhoan (
    TenTaiKhoan nvarchar(50) NOT NULL CONSTRAINT PK_TaiKhoan PRIMARY KEY,
    MatKhau nvarchar(255) NOT NULL,
    QuyenHan nvarchar(20) NOT NULL,
    MaNhanVien varchar(20) NULL,
    MaKhachHang varchar(20) NULL REFERENCES dbo.KhachHang(MaKhachHang),
    CONSTRAINT FK_TaiKhoan_NhanVien FOREIGN KEY (MaNhanVien) REFERENCES dbo.NhanVien(MaNhanVien),
    CONSTRAINT CK_TaiKhoan_QuyenHan CHECK (
        (QuyenHan = N'ChuCuaHang' AND MaKhachHang IS NULL)
        OR (QuyenHan = N'NhanVien' AND MaNhanVien IS NOT NULL AND MaKhachHang IS NULL)
        OR (QuyenHan = N'KhachHang' AND MaKhachHang IS NOT NULL AND MaNhanVien IS NULL)
    )
);
CREATE UNIQUE INDEX UX_TaiKhoan_NV ON dbo.TaiKhoan(MaNhanVien) WHERE MaNhanVien IS NOT NULL;
CREATE UNIQUE INDEX UX_TaiKhoan_KH ON dbo.TaiKhoan(MaKhachHang) WHERE MaKhachHang IS NOT NULL;

CREATE TABLE dbo.Sach (
    MaSach varchar(20) NOT NULL CONSTRAINT PK_Sach PRIMARY KEY,
    TenSach nvarchar(255) NOT NULL,
    TacGia nvarchar(150) NOT NULL,
    TheLoai nvarchar(100) NOT NULL,
    NhaXuatBan nvarchar(150) NULL,
    GiaNhap decimal(18,2) NOT NULL,
    GiaBan decimal(18,2) NOT NULL,
    SoLuongTon int NOT NULL CONSTRAINT DF_Sach_SoLuongTon DEFAULT (0),
    CONSTRAINT CK_Sach_Gia CHECK (GiaNhap >= 0 AND GiaBan >= 0),
    CONSTRAINT CK_Sach_SoLuongTon CHECK (SoLuongTon >= 0)
);

CREATE TABLE dbo.GioHang (
    MaKhachHang varchar(20) NOT NULL REFERENCES dbo.KhachHang(MaKhachHang),
    MaSach varchar(20) NOT NULL REFERENCES dbo.Sach(MaSach),
    SoLuong int NOT NULL CHECK (SoLuong BETWEEN 1 AND 100),
    CONSTRAINT PK_GioHang PRIMARY KEY (MaKhachHang, MaSach)
);

CREATE TABLE dbo.PhieuNhapSach (
    MaPhieuNhap varchar(20) NOT NULL CONSTRAINT PK_PhieuNhapSach PRIMARY KEY,
    MaNhanVien varchar(20) NOT NULL,
    MaSach varchar(20) NOT NULL,
    SoLuongNhap int NOT NULL,
    GiaNhap decimal(18,2) NOT NULL,
    NgayNhap date NOT NULL,
    CONSTRAINT FK_PhieuNhapSach_NhanVien FOREIGN KEY (MaNhanVien) REFERENCES dbo.NhanVien(MaNhanVien),
    CONSTRAINT FK_PhieuNhapSach_Sach FOREIGN KEY (MaSach) REFERENCES dbo.Sach(MaSach),
    CONSTRAINT CK_PhieuNhapSach_SoLuong CHECK (SoLuongNhap > 0),
    CONSTRAINT CK_PhieuNhapSach_Gia CHECK (GiaNhap >= 0)
);

CREATE TABLE dbo.HoaDonBanSach (
    MaHoaDon varchar(20) NOT NULL CONSTRAINT PK_HoaDonBanSach PRIMARY KEY,
    MaKhachHang varchar(20) NOT NULL,
    MaNhanVien varchar(20) NULL,
    TrangThai varchar(12) NOT NULL DEFAULT ('Cho'),
    NgayLap datetime2(0) NOT NULL CONSTRAINT DF_HoaDonBanSach_NgayLap DEFAULT (SYSDATETIME()),
    CONSTRAINT CK_HoaDon_TrangThai CHECK (
        TrangThai = 'Cho' OR (TrangThai = 'DaThanhToan' AND MaNhanVien IS NOT NULL)
    ),
    CONSTRAINT FK_HoaDonBanSach_KhachHang FOREIGN KEY (MaKhachHang) REFERENCES dbo.KhachHang(MaKhachHang),
    CONSTRAINT FK_HoaDonBanSach_NhanVien FOREIGN KEY (MaNhanVien) REFERENCES dbo.NhanVien(MaNhanVien)
);

CREATE TABLE dbo.ChiTietHoaDon (
    MaHoaDon varchar(20) NOT NULL,
    MaSach varchar(20) NOT NULL,
    SoLuongMua int NOT NULL,
    DonGia decimal(18,2) NOT NULL,
    ThanhTien AS (CONVERT(decimal(29,2), SoLuongMua * DonGia)) PERSISTED,
    CONSTRAINT PK_ChiTietHoaDon PRIMARY KEY (MaHoaDon, MaSach),
    CONSTRAINT FK_ChiTietHoaDon_HoaDon FOREIGN KEY (MaHoaDon) REFERENCES dbo.HoaDonBanSach(MaHoaDon),
    CONSTRAINT FK_ChiTietHoaDon_Sach FOREIGN KEY (MaSach) REFERENCES dbo.Sach(MaSach),
    CONSTRAINT CK_ChiTietHoaDon_SoLuong CHECK (SoLuongMua > 0),
    CONSTRAINT CK_ChiTietHoaDon_DonGia CHECK (DonGia >= 0)
);

INSERT INTO dbo.NhanVien (MaNhanVien, HoTen, VaiTro, DiaChi, SoDienThoai)
VALUES
    ('NV001', N'Nhân viên 1', N'Bán hàng', N'abc', '0111111111'),
    ('NV002', N'Nhân Viên 2', N'Thủ kho', N'Hội An', '0222222222');

INSERT INTO dbo.KhachHang (MaKhachHang, HoTen, SoDienThoai, Email, DiaChi)
VALUES
    ('KH001', N'Phạm Công Đạt', '0123456789', N'dat@gmail.com', N'Đà nẵng'),
    ('KH002', N'Phạm Văn A', '0987654321', NULL, NULL);

-- Tài khoản mẫu chỉ dùng trong môi trường thực hành.
INSERT INTO dbo.TaiKhoan (TenTaiKhoan, MatKhau, QuyenHan, MaNhanVien, MaKhachHang)
VALUES
    (N'chucuahang', N'12345678', N'ChuCuaHang', NULL, NULL),
    (N'nhanvien1', N'12345678', N'NhanVien', 'NV001', NULL),
    (N'nhanvien2', N'12345678', N'NhanVien', 'NV002', NULL),
    (N'khach1', N'12345678', N'KhachHang', NULL, 'KH001'),
    (N'khach2', N'12345678', N'KhachHang', NULL, 'KH002');

-- Tồn kho đã trừ một cuốn S-A03 theo hóa đơn HD - 01.
INSERT INTO dbo.Sach (MaSach, TenSach, TacGia, TheLoai, NhaXuatBan, GiaNhap, GiaBan, SoLuongTon)
VALUES
    ('S-A01', N'Lập Trình C', N'OK', N'Sách giáo khoa', N'Kim Đồng', 25000.00, 45000.00, 100),
    ('S-A02', N'Cơ sở dữ liệu', N'OK', N'Sách giáo khoa', N'Kim Đồng', 25000.00, 30000.00, 0),
    ('S-A03', N'Mắt Biếc', N'Nguyên Nhật Ánh', N'Tiểu Thuyết', N'Kim Đồng', 100000.00, 120000.00, 99);

INSERT INTO dbo.PhieuNhapSach (MaPhieuNhap, MaNhanVien, MaSach, SoLuongNhap, GiaNhap, NgayNhap)
VALUES
    ('PN - 01', 'NV002', 'S-A01', 100, 25000.00, '2026-12-16'),
    ('PN - 02', 'NV001', 'S-A03', 100, 100000.00, '2026-12-16');

INSERT INTO dbo.HoaDonBanSach (MaHoaDon, MaKhachHang, MaNhanVien, TrangThai, NgayLap)
VALUES
    ('HD - 01', 'KH002', NULL, 'Cho', '2026-12-16T22:44:07');

INSERT INTO dbo.ChiTietHoaDon (MaHoaDon, MaSach, SoLuongMua, DonGia)
VALUES
    ('HD - 01', 'S-A03', 1, 120000.00);

-- Thêm vào giỏ chưa làm giảm tồn kho.
INSERT INTO dbo.GioHang (MaKhachHang, MaSach, SoLuong)
VALUES
    ('KH001', 'S-A01', 2),
    ('KH001', 'S-A03', 1),
    ('KH002', 'S-A01', 1);
GO
