SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF COL_LENGTH('dbo.TaiKhoan','MaKhachHang') IS NULL
BEGIN
    ALTER TABLE dbo.TaiKhoan DROP CONSTRAINT UQ_TaiKhoan_MaNhanVien, CK_TaiKhoan_QuyenHan;
    ALTER TABLE dbo.TaiKhoan ADD MaKhachHang varchar(20) NULL REFERENCES dbo.KhachHang(MaKhachHang);
    EXEC(N'ALTER TABLE dbo.TaiKhoan ADD CONSTRAINT CK_TaiKhoan_QuyenHan CHECK (
        (QuyenHan = N''ChuCuaHang'' AND MaKhachHang IS NULL)
        OR (QuyenHan = N''NhanVien'' AND MaNhanVien IS NOT NULL AND MaKhachHang IS NULL)
        OR (QuyenHan = N''KhachHang'' AND MaKhachHang IS NOT NULL AND MaNhanVien IS NULL)
    );
CREATE UNIQUE INDEX UX_TaiKhoan_NV ON dbo.TaiKhoan(MaNhanVien) WHERE MaNhanVien IS NOT NULL;
CREATE UNIQUE INDEX UX_TaiKhoan_KH ON dbo.TaiKhoan(MaKhachHang) WHERE MaKhachHang IS NOT NULL;');
END;
IF OBJECT_ID(N'dbo.GioHang', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.GioHang (
    MaKhachHang varchar(20) NOT NULL REFERENCES dbo.KhachHang(MaKhachHang),
    MaSach varchar(20) NOT NULL REFERENCES dbo.Sach(MaSach),
    SoLuong int NOT NULL CHECK (SoLuong BETWEEN 1 AND 100),
    CONSTRAINT PK_GioHang PRIMARY KEY (MaKhachHang, MaSach)
);
END;
COMMIT TRANSACTION;
