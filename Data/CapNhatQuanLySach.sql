-- Run against an existing QuanLySach database after creating its base tables.
SET XACT_ABORT ON;

IF DB_NAME() <> N'QuanLySach'
    THROW 50001, N'Hãy chọn cơ sở dữ liệu QuanLySach trước khi chạy.', 1;

IF OBJECT_ID(N'dbo.Sach', N'U') IS NULL OR OBJECT_ID(N'dbo.HoaDonBanSach', N'U') IS NULL
    THROW 50002, N'Thiếu bảng gốc. Hãy chạy tệp QuanLySach_SQLServer.sql trước.', 1;

BEGIN TRANSACTION;

IF COL_LENGTH(N'dbo.TaiKhoan', N'MatKhau') IS NULL
   AND COL_LENGTH(N'dbo.TaiKhoan', N'MatKhauBam') IS NOT NULL
BEGIN
    EXEC sys.sp_rename N'dbo.TaiKhoan.MatKhauBam', N'MatKhau', N'COLUMN';
END;

IF COL_LENGTH(N'dbo.HoaDonBanSach', N'TrangThai') IS NULL
BEGIN
    IF EXISTS (SELECT 1 FROM dbo.HoaDonBanSach WITH (TABLOCKX, HOLDLOCK))
        THROW 50003, N'Cần đối chiếu trạng thái giao dịch của các hóa đơn hiện có trước khi nâng cấp.', 1;

    ALTER TABLE dbo.HoaDonBanSach ALTER COLUMN MaNhanVien varchar(20) NULL;

    ALTER TABLE dbo.HoaDonBanSach
    ADD TrangThai varchar(12) NOT NULL
        CONSTRAINT DF_HoaDon_TrangThai DEFAULT ('Cho'),
        CONSTRAINT CK_HoaDon_TrangThai CHECK (
            TrangThai = 'Cho'
            OR (TrangThai = 'DaThanhToan' AND MaNhanVien IS NOT NULL)
        );
END;

IF NOT EXISTS (SELECT 1 FROM dbo.Sach WITH (UPDLOCK, HOLDLOCK) WHERE MaSach = 'S001')
BEGIN
    INSERT dbo.Sach (MaSach, TenSach, TacGia, TheLoai, GiaNhap, GiaBan, SoLuongTon)
    VALUES ('S001', N'Lập trình C#', N'Nguyễn Văn An', N'Công nghệ thông tin', 80000, 120000, 10);
END;

COMMIT TRANSACTION;
