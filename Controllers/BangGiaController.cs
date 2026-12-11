using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyKhoFPT.Data;

namespace QuanLyKhoFPT.Controllers
{
    public class BangGiaController : Controller
    {
        private readonly AppDbContext _db;

        public BangGiaController(AppDbContext db) => _db = db;

        private bool IsLoggedIn() => HttpContext.Session.GetString("User") != null;

        public IActionResult Index()
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var thietBis = _db.ThietBis
                .Include(t => t.LoaiThietBi)
                .OrderBy(t => t.MaCode ?? "")
                .ThenBy(t => t.MaTB)
                .ToList();

            return View(thietBis);
        }
    }
}
