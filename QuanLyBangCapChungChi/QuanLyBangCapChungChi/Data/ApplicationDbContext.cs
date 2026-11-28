using Microsoft.EntityFrameworkCore;
using QuanLyBangCapChungChi.Models;

namespace QuanLyBangCapChungChi.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<SinhVien> SinhViens { get; set; } = null!;
        public DbSet<LoaiChungChi> LoaiChungChis { get; set; } = null!;
        public DbSet<ChungChiNgoaiNgu> ChungChis { get; set; } = null!;
        public DbSet<DotNopChungChi> DotNops { get; set; } = null!;
        public DbSet<TaiKhoan> TaiKhoans { get; set; } = null!;
        public DbSet<YeuCauHoTro> YeuCauHoTros { get; set; } = null!;
        public DbSet<NhatKyHeThong> NhatKyHeThongs { get; set; } = null!;
        public DbSet<YeuCauCapBanCung> YeuCauCapBanCungs { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Index tra cứu nhanh và ràng buộc
            modelBuilder.Entity<ChungChiNgoaiNgu>()
                .HasIndex(c => c.SoHieuChungChi)
                .IsUnique();

            modelBuilder.Entity<SinhVien>()
                .HasIndex(s => s.SoCccd);

            modelBuilder.Entity<TaiKhoan>()
                .HasIndex(t => t.TenDangNhap)
                .IsUnique();
        }
    }
}
