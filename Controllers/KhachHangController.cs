using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QuanLyKhoFPT.Data;
using QuanLyKhoFPT.Helpers;
using QuanLyKhoFPT.Models;

namespace QuanLyKhoFPT.Controllers
{
    public class KhachHangController : Controller
    {
        private readonly AppDbContext _db;

        public KhachHangController(AppDbContext db) => _db = db;

        private bool IsLoggedIn() => HttpContext.Session.GetString("User") != null;
        private bool IsThuKho() => HttpContext.Session.GetString("Role") == "ThuKho";
        private string CurrentUsername() => HttpContext.Session.GetString("Username") ?? string.Empty;

        public IActionResult Index(string? ktvFilter, string? keyword)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var ktvs = _db.NguoiDungs
                .Where(u => u.VaiTro == "KTV")
                .OrderBy(u => u.TenDangNhap)
                .ToList();

            var activeFilter = string.IsNullOrEmpty(ktvFilter)
                ? (IsThuKho() ? "all" : CurrentUsername())
                : ktvFilter;

            var query = _db.KhachHangs
                .Include(k => k.ThietBiGoiY)
                .AsQueryable();

            if (activeFilter != "all")
            {
                query = query.Where(k => k.TaiKhoanKTVPhuTrach == activeFilter);
            }

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var kw = keyword.Trim().ToLower();
                query = query.Where(k =>
                    k.HoTen.ToLower().Contains(kw) ||
                    k.MaHopDong.ToLower().Contains(kw) ||
                    k.SoDienThoai.ToLower().Contains(kw) ||
                    k.DiaChi.ToLower().Contains(kw) ||
                    k.GoiCuoc.ToLower().Contains(kw));
            }

            ViewBag.KtvUsers = ktvs;
            ViewBag.KtvNameMap = ktvs.ToDictionary(u => u.TenDangNhap, u => u.HoTen);
            ViewBag.KtvFilter = activeFilter;
            ViewBag.Keyword = keyword;
            ViewBag.TotalAll = _db.KhachHangs.Count();
            ViewBag.CountByKtv = _db.KhachHangs
                .Where(k => k.TaiKhoanKTVPhuTrach != null)
                .GroupBy(k => k.TaiKhoanKTVPhuTrach!)
                .ToDictionary(g => g.Key, g => g.Count());

            return View(query.OrderBy(k => k.MaKH).ToList());
        }

        public IActionResult Create()
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var defaultKtv = IsThuKho() ? null : CurrentUsername();
            var nextCode = OrderCodeHelper.GetNextOrderCode(_db);
            ViewBag.LastApprovedCode = OrderCodeHelper.GetLastApprovedOrderCode(_db);
            PopulateDropdowns(defaultKtv);
            return View(new KhachHang
            {
                MaHopDong = nextCode,
                TaiKhoanKTVPhuTrach = defaultKtv
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(KhachHang kh)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            if (!IsThuKho() && string.IsNullOrWhiteSpace(kh.TaiKhoanKTVPhuTrach))
            {
                kh.TaiKhoanKTVPhuTrach = CurrentUsername();
            }

            if (ModelState.IsValid)
            {
                _db.KhachHangs.Add(kh);
                _db.SaveChanges();
                TempData["Success"] = $"Đã thêm khách hàng \"{kh.HoTen}\" ({kh.MaHopDong})!";
                return RedirectToAction("Index");
            }

            PopulateDropdowns(kh.TaiKhoanKTVPhuTrach, kh.MaTBGoiY);
            return View(kh);
        }

        public IActionResult Edit(int id)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var kh = _db.KhachHangs.Find(id);
            if (kh == null)
            {
                TempData["Error"] = "Không tìm thấy khách hàng!";
                return RedirectToAction("Index");
            }

            PopulateDropdowns(kh.TaiKhoanKTVPhuTrach, kh.MaTBGoiY);
            return View(kh);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(KhachHang kh)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            if (ModelState.IsValid)
            {
                var existing = _db.KhachHangs.Find(kh.MaKH);
                if (existing == null)
                {
                    TempData["Error"] = "Khách hàng không tồn tại!";
                    return RedirectToAction("Index");
                }

                existing.MaHopDong = kh.MaHopDong;
                existing.HoTen = kh.HoTen;
                existing.SoDienThoai = kh.SoDienThoai;
                existing.DiaChi = kh.DiaChi;
                existing.GoiCuoc = kh.GoiCuoc;
                existing.TaiKhoanKTVPhuTrach = kh.TaiKhoanKTVPhuTrach;
                existing.MaTBGoiY = kh.MaTBGoiY;
                _db.SaveChanges();

                TempData["Success"] = $"Đã cập nhật thông tin khách hàng \"{kh.HoTen}\"!";
                return RedirectToAction("Index");
            }

            PopulateDropdowns(kh.TaiKhoanKTVPhuTrach, kh.MaTBGoiY);
            return View(kh);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var kh = _db.KhachHangs.Find(id);
            if (kh == null)
            {
                TempData["Error"] = "Không tìm thấy khách hàng cần xóa!";
                return RedirectToAction("Index");
            }

            if (!IsThuKho() && kh.TaiKhoanKTVPhuTrach != CurrentUsername())
            {
                TempData["Error"] = "Bạn chỉ có thể xóa khách hàng do mình phụ trách!";
                return RedirectToAction("Index");
            }

            _db.KhachHangs.Remove(kh);
            _db.SaveChanges();
            TempData["Success"] = $"Đã xóa khách hàng \"{kh.HoTen}\"!";
            return RedirectToAction("Index");
        }

        private void PopulateDropdowns(string? selectedKtv = null, int? selectedMaTB = null)
        {
            var ktvs = _db.NguoiDungs.Where(u => u.VaiTro == "KTV").OrderBy(u => u.TenDangNhap).ToList();
            ViewBag.KtvList = new SelectList(ktvs, "TenDangNhap", "HoTen", selectedKtv);
            ViewBag.ThietBiList = new SelectList(_db.ThietBis.OrderBy(t => t.TenTB), "MaTB", "TenTB", selectedMaTB);
        }
    }
}
