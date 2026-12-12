using Microsoft.EntityFrameworkCore;
using QuanLyKhoFPT.Models;

namespace QuanLyKhoFPT.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<NguoiDung> NguoiDungs { get; set; }
        public DbSet<LoaiThietBi> LoaiThietBis { get; set; }
        public DbSet<ThietBi> ThietBis { get; set; }
        public DbSet<PhieuNhap> PhieuNhaps { get; set; }
        public DbSet<PhieuXuat> PhieuXuats { get; set; }
        public DbSet<PhieuXuatChiTiet> PhieuXuatChiTiets { get; set; }
        public DbSet<YeuCauXuat> YeuCauXuats { get; set; }
        public DbSet<YeuCauXuatChiTiet> YeuCauXuatChiTiets { get; set; }
        public DbSet<KhachHang> KhachHangs { get; set; }
        public DbSet<ThongBaoKho> ThongBaoKhos { get; set; }
    }
}
