-- Cơ sở dữ liệu mới dành cho bài thực hành quản lý sách.
IF DB_ID(N'QuanLySach') IS NULL
    EXEC(N'CREATE DATABASE QuanLySach');
GO
USE QuanLySach;
GO
IF DB_NAME() <> N'QuanLySach'
    THROW 50001, N'Hãy kiểm tra quyền tạo cơ sở dữ liệu.', 1;

SET XACT_ABORT ON;
BEGIN TRANSACTION;

CREATE TABLE dbo.NhanVien (
    MaNhanVien varchar(20) NOT NULL CONSTRAINT PK_NhanVien PRIMARY KEY,
    HoTen nvarchar(100) NOT NULL,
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
    CONSTRAINT FK_TaiKhoan_NhanVien FOREIGN KEY (MaNhanVien)
        REFERENCES dbo.NhanVien(MaNhanVien),
    CONSTRAINT CK_TaiKhoan_QuyenHan CHECK (
        QuyenHan = N'ChuCuaHang'
        OR (QuyenHan = N'NhanVien' AND MaNhanVien IS NOT NULL)
    )
);

CREATE UNIQUE INDEX UX_TaiKhoan_NhanVien ON dbo.TaiKhoan(MaNhanVien)
WHERE MaNhanVien IS NOT NULL;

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

-- Tài khoản thử dùng trong bài thực hành trên máy cá nhân.
INSERT dbo.TaiKhoan (TenTaiKhoan, MatKhau, QuyenHan, MaNhanVien)
VALUES (N'chucuahang', N'123', N'ChuCuaHang', NULL);

COMMIT TRANSACTION;
