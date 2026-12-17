using Microsoft.EntityFrameworkCore;
using QuanLySachWeb.Models;

namespace QuanLySachWeb.Data
{
    public class QuanLySachContext : DbContext
    {
        public QuanLySachContext(DbContextOptions<QuanLySachContext> options) : base(options) { }
        public DbSet<GioHang> GioHang => Set<GioHang>();
        public DbSet<NhanVien> NhanVien => Set<NhanVien>();
        public DbSet<KhachHang> KhachHang => Set<KhachHang>();
        public DbSet<TaiKhoan> TaiKhoans => Set<TaiKhoan>();
        public DbSet<Sach> Sach => Set<Sach>();
        public DbSet<PhieuNhapSach> PhieuNhapSach => Set<PhieuNhapSach>();
        public DbSet<HoaDonBanSach> HoaDonBanSach => Set<HoaDonBanSach>();
        public DbSet<ChiTietHoaDon> ChiTietHoaDon => Set<ChiTietHoaDon>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<TaiKhoan>().HasIndex(t => t.MaNhanVien).IsUnique().HasFilter("[MaNhanVien] IS NOT NULL");
            modelBuilder.Entity<TaiKhoan>().HasIndex(t => t.MaKhachHang).IsUnique().HasFilter("[MaKhachHang] IS NOT NULL");
            modelBuilder.Entity<TaiKhoan>().HasOne<KhachHang>().WithMany().HasForeignKey(t => t.MaKhachHang);
            modelBuilder.Entity<GioHang>().HasOne<KhachHang>().WithMany().HasForeignKey(g => g.MaKhachHang).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<GioHang>().HasOne<Sach>().WithMany().HasForeignKey(g => g.MaSach).OnDelete(DeleteBehavior.NoAction);
            modelBuilder.Entity<ChiTietHoaDon>().Property(c => c.ThanhTien)
                .HasComputedColumnSql("CONVERT(decimal(29,2), SoLuongMua * DonGia)", stored: true);

            modelBuilder.Entity<TaiKhoan>().HasOne<NhanVien>().WithMany()
                .HasForeignKey(x => x.MaNhanVien).OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<PhieuNhapSach>().HasOne<NhanVien>().WithMany()
                .HasForeignKey(x => x.MaNhanVien).OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<PhieuNhapSach>().HasOne<Sach>().WithMany()
                .HasForeignKey(x => x.MaSach).OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<HoaDonBanSach>().HasOne<KhachHang>().WithMany()
                .HasForeignKey(x => x.MaKhachHang).OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<HoaDonBanSach>().HasOne<NhanVien>().WithMany()
                .HasForeignKey(x => x.MaNhanVien).OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<ChiTietHoaDon>().HasOne<Sach>().WithMany()
                .HasForeignKey(x => x.MaSach).OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<ChiTietHoaDon>().HasOne<HoaDonBanSach>().WithMany()
                .HasForeignKey(x => x.MaHoaDon).OnDelete(DeleteBehavior.NoAction);
        }
    }
}
