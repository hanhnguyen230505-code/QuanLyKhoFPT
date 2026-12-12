using QuanLyKhoFPT.Data;
using QuanLyKhoFPT.Models;

namespace QuanLyKhoFPT.Helpers
{
    public static class TaiKhoanKhoHelper
    {
        public static (decimal SoDuTruoc, decimal SoDuSau) GhiNhanBienDong(
            AppDbContext db,
            string loaiGiaoDich,
            int maPhieu,
            decimal soTienBienDong,
            string noiDung)
        {
            var thuKho = db.NguoiDungs.FirstOrDefault(u => u.VaiTro == "ThuKho");
            var soDuTruoc = thuKho?.SoDuTaiKhoan ?? 0m;
            var soDuSau = soDuTruoc + soTienBienDong;

            if (thuKho != null)
            {
                thuKho.SoDuTaiKhoan = soDuSau;
            }

            var prefix = loaiGiaoDich == "NhapKho" ? "PN" : "PX";
            var dau = soTienBienDong >= 0 ? "+" : "";
            db.ThongBaoKhos.Add(new ThongBaoKho
            {
                NgayTao = DateTime.Now,
                LoaiGiaoDich = loaiGiaoDich,
                MaPhieu = maPhieu,
                TieuDe = $"{(loaiGiaoDich == "NhapKho" ? "Nhập kho" : "Xuất kho")} #{prefix}{maPhieu} ({dau}{soTienBienDong:N0}đ)",
                NoiDung = noiDung,
                SoTienBienDong = soTienBienDong,
                SoDuSau = soDuSau,
                DaXuatExcel = false
            });

            return (soDuTruoc, soDuSau);
        }

        public static decimal GetSoDuThuKho(AppDbContext db)
            => db.NguoiDungs.Where(u => u.VaiTro == "ThuKho").Select(u => u.SoDuTaiKhoan).FirstOrDefault();
    }
}
