using Microsoft.AspNetCore.Mvc;
using QuanLyKhoFPT.Data;
using QuanLyKhoFPT.Helpers;

namespace QuanLyKhoFPT.Controllers
{
    public class AccountController : Controller
    {
        private readonly AppDbContext _db;

        public AccountController(AppDbContext db) => _db = db;

        public IActionResult Index() => RedirectToAction("Login");

        public IActionResult Login()
        {
            var role = HttpContext.Session.GetString("Role");
            if (HttpContext.Session.GetString("User") != null)
            {
                return role == "KTV"
                    ? RedirectToAction("Index", "YeuCauXuat")
                    : RedirectToAction("Index", "Dashboard");
            }
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Login(string tenDangNhap, string matKhau)
        {
            var username = tenDangNhap?.Trim() ?? string.Empty;
            var user = _db.NguoiDungs.FirstOrDefault(u => u.TenDangNhap == username);

            if (user == null || !PasswordHelper.Verify(user, matKhau ?? string.Empty))
            {
                ViewBag.Error = "Sai tài khoản hoặc mật khẩu!";
                return View();
            }

            if (!user.HoatDong)
            {
                ViewBag.Error = "Tài khoản này đang bị khóa. Vui lòng liên hệ Thủ kho!";
                return View();
            }

            HttpContext.Session.SetString("User", user.HoTen);
            HttpContext.Session.SetString("Role", user.VaiTro);
            HttpContext.Session.SetString("Username", user.TenDangNhap);

            return user.VaiTro == "KTV"
                ? RedirectToAction("Index", "YeuCauXuat")
                : RedirectToAction("Index", "Dashboard");
        }

        public IActionResult ChangePassword()
        {
            if (HttpContext.Session.GetString("User") == null)
                return RedirectToAction("Login");

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ChangePassword(string matKhauCu, string matKhauMoi, string xacNhanMatKhau)
        {
            var username = HttpContext.Session.GetString("Username");
            if (string.IsNullOrEmpty(username))
                return RedirectToAction("Login");

            var user = _db.NguoiDungs.FirstOrDefault(u => u.TenDangNhap == username);
            if (user == null)
                return RedirectToAction("Login");

            if (!PasswordHelper.Verify(user, matKhauCu ?? string.Empty))
            {
                ViewBag.Error = "Mật khẩu hiện tại không đúng!";
                return View();
            }

            if (string.IsNullOrWhiteSpace(matKhauMoi) || matKhauMoi.Length < 6)
            {
                ViewBag.Error = "Mật khẩu mới phải có ít nhất 6 ký tự!";
                return View();
            }

            if (matKhauMoi != xacNhanMatKhau)
            {
                ViewBag.Error = "Xác nhận mật khẩu mới không khớp!";
                return View();
            }

            user.MatKhau = PasswordHelper.Hash(user, matKhauMoi);
            _db.SaveChanges();

            TempData["Success"] = "Đã đổi mật khẩu thành công!";
            return user.VaiTro == "KTV"
                ? RedirectToAction("Index", "YeuCauXuat")
                : RedirectToAction("Index", "Dashboard");
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }
    }
}
