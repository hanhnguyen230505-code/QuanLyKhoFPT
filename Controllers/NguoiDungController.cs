using Microsoft.AspNetCore.Mvc;
using QuanLyKhoFPT.Data;
using QuanLyKhoFPT.Helpers;
using QuanLyKhoFPT.Models;

namespace QuanLyKhoFPT.Controllers
{
    public class NguoiDungController : Controller
    {
        private readonly AppDbContext _db;

        public NguoiDungController(AppDbContext db) => _db = db;

        private bool IsLoggedIn() => HttpContext.Session.GetString("User") != null;
        private bool IsThuKho() => HttpContext.Session.GetString("Role") == "ThuKho";
        private string CurrentUsername() => HttpContext.Session.GetString("Username") ?? string.Empty;

        public IActionResult Index()
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            if (!IsThuKho())
            {
                TempData["Error"] = "Chức năng quản lý tài khoản chỉ dành cho Thủ kho!";
                return RedirectToAction("Index", "YeuCauXuat");
            }

            var users = _db.NguoiDungs
                .OrderBy(u => u.VaiTro == "ThuKho" ? 0 : 1)
                .ThenBy(u => u.TenDangNhap)
                .ToList();

            return View(users);
        }

        public IActionResult Create()
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            if (!IsThuKho())
            {
                TempData["Error"] = "Chức năng này chỉ dành cho Thủ kho!";
                return RedirectToAction("Index", "YeuCauXuat");
            }

            return View(new NguoiDung { VaiTro = "KTV", HoatDong = true });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(NguoiDung model)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            if (!IsThuKho()) return RedirectToAction("Index", "YeuCauXuat");

            model.TenDangNhap = model.TenDangNhap?.Trim() ?? string.Empty;
            if (_db.NguoiDungs.Any(u => u.TenDangNhap == model.TenDangNhap))
            {
                ModelState.AddModelError("TenDangNhap", "Tên đăng nhập này đã tồn tại!");
            }

            if (string.IsNullOrWhiteSpace(model.MatKhau) || model.MatKhau.Length < 6)
            {
                ModelState.AddModelError("MatKhau", "Mật khẩu phải có ít nhất 6 ký tự!");
            }

            if (ModelState.IsValid)
            {
                model.MatKhau = PasswordHelper.Hash(model, model.MatKhau);
                _db.NguoiDungs.Add(model);
                _db.SaveChanges();
                TempData["Success"] = $"Đã tạo tài khoản \"{model.TenDangNhap}\" ({model.HoTen})!";
                return RedirectToAction("Index");
            }

            return View(model);
        }

        public IActionResult Edit(int id)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            if (!IsThuKho()) return RedirectToAction("Index", "YeuCauXuat");

            var user = _db.NguoiDungs.Find(id);
            if (user == null)
            {
                TempData["Error"] = "Không tìm thấy tài khoản!";
                return RedirectToAction("Index");
            }

            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int maND, string hoTen, string vaiTro, bool hoatDong, string? matKhauMoi)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            if (!IsThuKho()) return RedirectToAction("Index", "YeuCauXuat");

            var existing = _db.NguoiDungs.Find(maND);
            if (existing == null)
            {
                TempData["Error"] = "Tài khoản không tồn tại!";
                return RedirectToAction("Index");
            }

            if (string.IsNullOrWhiteSpace(hoTen))
            {
                ViewBag.Error = "Vui lòng nhập họ tên!";
                return View(existing);
            }

            if (existing.TenDangNhap == CurrentUsername() && !hoatDong)
            {
                ViewBag.Error = "Không thể tự khóa tài khoản đang đăng nhập!";
                return View(existing);
            }

            existing.HoTen = hoTen.Trim();
            existing.VaiTro = vaiTro == "ThuKho" ? "ThuKho" : "KTV";
            existing.HoatDong = hoatDong;

            if (!string.IsNullOrWhiteSpace(matKhauMoi))
            {
                if (matKhauMoi.Length < 6)
                {
                    ViewBag.Error = "Mật khẩu mới phải có ít nhất 6 ký tự!";
                    return View(existing);
                }
                existing.MatKhau = PasswordHelper.Hash(existing, matKhauMoi);
            }

            _db.SaveChanges();
            TempData["Success"] = $"Đã cập nhật tài khoản \"{existing.TenDangNhap}\"!";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ToggleLock(int id)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            if (!IsThuKho()) return RedirectToAction("Index", "YeuCauXuat");

            var user = _db.NguoiDungs.Find(id);
            if (user == null)
            {
                TempData["Error"] = "Không tìm thấy tài khoản!";
                return RedirectToAction("Index");
            }

            if (user.TenDangNhap == CurrentUsername())
            {
                TempData["Error"] = "Không thể tự khóa tài khoản đang đăng nhập!";
                return RedirectToAction("Index");
            }

            user.HoatDong = !user.HoatDong;
            _db.SaveChanges();
            TempData["Success"] = user.HoatDong
                ? $"Đã mở khóa tài khoản \"{user.TenDangNhap}\"!"
                : $"Đã khóa tài khoản \"{user.TenDangNhap}\"!";
            return RedirectToAction("Index");
        }
    }
}
