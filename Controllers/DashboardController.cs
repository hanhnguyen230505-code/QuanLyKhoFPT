using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyKhoFPT.Data;

namespace QuanLyKhoFPT.Controllers
{
    public class DashboardController : Controller
    {
        private readonly AppDbContext _db;

        public DashboardController(AppDbContext db) => _db = db;

        private bool IsLoggedIn() => HttpContext.Session.GetString("User") != null;
        private bool IsThuKho() => HttpContext.Session.GetString("Role") == "ThuKho";

        public IActionResult Index()
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            if (!IsThuKho()) return RedirectToAction("Index", "YeuCauXuat");

            var thietBis = _db.ThietBis.Include(t => t.LoaiThietBi).AsNoTracking().ToList();
            var phieuNhaps = _db.PhieuNhaps.AsNoTracking().ToList();
            var phieuXuats = _db.PhieuXuats.Include(p => p.ChiTiets).AsNoTracking().ToList();

            ViewBag.TongThietBi = thietBis.Count;
            ViewBag.TongTonKho = thietBis.Sum(t => t.SoLuongTon);
            ViewBag.SapHetCount = thietBis.Count(t => t.SoLuongTon <= 10);
            ViewBag.ChoDuyetCount = _db.YeuCauXuats.Count(y => y.TrangThai == "ChoDuyet");
            ViewBag.TongPhieuNhap = phieuNhaps.Count;
            ViewBag.TongPhieuXuat = phieuXuats.Count;
            ViewBag.TongKhachHang = _db.KhachHangs.Count();
            ViewBag.TongKTV = _db.NguoiDungs.Count(u => u.VaiTro == "KTV" && u.HoatDong);
            ViewBag.SoDuTaiKhoan = Helpers.TaiKhoanKhoHelper.GetSoDuThuKho(_db);
            ViewBag.ChuaXuatExcelCount = _db.ThongBaoKhos.Count(t => !t.DaXuatExcel);
            ViewBag.TongChiNhap = phieuNhaps.Sum(p => p.TongTien > 0 ? p.TongTien : p.SoLuong * (thietBis.FirstOrDefault(t => t.MaTB == p.MaTB)?.DonGia ?? 0));
            ViewBag.TongThuXuat = phieuXuats.Sum(p => p.TongTien > 0 ? p.TongTien : p.ChiTiets.Sum(c => c.ThanhTien));

            // Biểu đồ Nhập / Xuất 7 ngày gần nhất
            var days = Enumerable.Range(-6, 7).Select(offset => DateTime.Today.AddDays(offset)).ToList();
            ViewBag.ChartLabels = days.Select(d => d.ToString("dd/MM")).ToList();
            ViewBag.NhapSeries = days.Select(d =>
                phieuNhaps.Where(p => p.NgayNhap.Date == d).Sum(p => p.SoLuong)).ToList();
            ViewBag.XuatSeries = days.Select(d =>
                phieuXuats.Where(p => p.NgayXuat.Date == d)
                    .Sum(p => p.ChiTiets.Any() ? p.ChiTiets.Sum(c => c.SoLuong) : p.SoLuong)).ToList();

            // Biểu đồ Tồn kho theo Loại thiết bị
            var loaiStats = thietBis
                .GroupBy(t => t.LoaiThietBi?.TenLoai ?? "Khác")
                .Select(g => new { TenLoai = g.Key, TongTon = g.Sum(x => x.SoLuongTon) })
                .OrderByDescending(x => x.TongTon)
                .ToList();
            ViewBag.LoaiLabels = loaiStats.Select(x => x.TenLoai).ToList();
            ViewBag.LoaiData = loaiStats.Select(x => x.TongTon).ToList();

            // Thống kê KTV nhận thiết bị
            ViewBag.TopKtvs = phieuXuats
                .GroupBy(p => p.NguoiNhanKTV)
                .Select(g => new
                {
                    TenKTV = g.Key,
                    SoPhieu = g.Count(),
                    TongSL = g.Sum(p => p.ChiTiets.Any() ? p.ChiTiets.Sum(c => c.SoLuong) : p.SoLuong)
                })
                .OrderByDescending(x => x.TongSL)
                .Take(5)
                .ToList();

            // Thiết bị sắp hết hàng
            ViewBag.SapHetItems = thietBis
                .Where(t => t.SoLuongTon <= 15)
                .OrderBy(t => t.SoLuongTon)
                .Take(6)
                .ToList();

            return View();
        }
    }
}
