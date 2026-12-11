using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyKhoFPT.Data;
using QuanLyKhoFPT.Models;

namespace QuanLyKhoFPT.Controllers
{
    public class LoaiThietBiController : Controller
    {
        private readonly AppDbContext _db;

        public LoaiThietBiController(AppDbContext db) => _db = db;

        private bool IsLoggedIn() => HttpContext.Session.GetString("User") != null;
        private bool IsThuKho() => HttpContext.Session.GetString("Role") == "ThuKho";

        public IActionResult Index()
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var loais = _db.LoaiThietBis.OrderBy(l => l.MaLoai).ToList();
            var thietBis = _db.ThietBis.AsNoTracking().ToList();

            ViewBag.ThietBiCountByLoai = thietBis
                .GroupBy(t => t.MaLoai)
                .ToDictionary(g => g.Key, g => g.Count());

            ViewBag.TonKhoByLoai = thietBis
                .GroupBy(t => t.MaLoai)
                .ToDictionary(g => g.Key, g => g.Sum(t => t.SoLuongTon));

            return View(loais);
        }

        public IActionResult Create()
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            if (!IsThuKho()) { TempData["Error"] = "Chức năng này chỉ dành cho Thủ kho!"; return RedirectToAction("Index"); }
            return View(new LoaiThietBi());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(LoaiThietBi loai)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            if (!IsThuKho()) { TempData["Error"] = "Chức năng này chỉ dành cho Thủ kho!"; return RedirectToAction("Index"); }

            if (ModelState.IsValid)
            {
                _db.LoaiThietBis.Add(loai);
                _db.SaveChanges();
                TempData["Success"] = $"Đã thêm loại thiết bị \"{loai.TenLoai}\"!";
                return RedirectToAction("Index");
            }
            return View(loai);
        }

        public IActionResult Edit(int id)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            if (!IsThuKho()) { TempData["Error"] = "Chức năng này chỉ dành cho Thủ kho!"; return RedirectToAction("Index"); }

            var loai = _db.LoaiThietBis.Find(id);
            if (loai == null)
            {
                TempData["Error"] = "Không tìm thấy loại thiết bị!";
                return RedirectToAction("Index");
            }
            return View(loai);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(LoaiThietBi loai)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            if (!IsThuKho()) { TempData["Error"] = "Chức năng này chỉ dành cho Thủ kho!"; return RedirectToAction("Index"); }

            if (ModelState.IsValid)
            {
                var existing = _db.LoaiThietBis.Find(loai.MaLoai);
                if (existing == null)
                {
                    TempData["Error"] = "Loại thiết bị không tồn tại!";
                    return RedirectToAction("Index");
                }

                existing.TenLoai = loai.TenLoai;
                existing.MoTa = loai.MoTa;
                _db.SaveChanges();
                TempData["Success"] = $"Đã cập nhật loại thiết bị \"{loai.TenLoai}\"!";
                return RedirectToAction("Index");
            }
            return View(loai);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            if (!IsThuKho()) { TempData["Error"] = "Chức năng này chỉ dành cho Thủ kho!"; return RedirectToAction("Index"); }

            var loai = _db.LoaiThietBis.Find(id);
            if (loai == null)
            {
                TempData["Error"] = "Không tìm thấy loại thiết bị!";
                return RedirectToAction("Index");
            }

            if (_db.ThietBis.Any(t => t.MaLoai == id))
            {
                TempData["Error"] = $"Không thể xóa \"{loai.TenLoai}\" vì vẫn còn thiết bị thuộc loại này!";
                return RedirectToAction("Index");
            }

            _db.LoaiThietBis.Remove(loai);
            _db.SaveChanges();
            TempData["Success"] = $"Đã xóa loại thiết bị \"{loai.TenLoai}\"!";
            return RedirectToAction("Index");
        }
    }
}
