using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using QuanLyKhoFPT.Models;

namespace QuanLyKhoFPT.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;

    public HomeController(ILogger<HomeController> logger)
    {
        _logger = logger;
    }

    public IActionResult Index()
    {
        var user = HttpContext.Session.GetString("User");
        if (string.IsNullOrEmpty(user))
        {
            return RedirectToAction("Login", "Account");
        }

        var role = HttpContext.Session.GetString("Role");
        return role == "KTV"
            ? RedirectToAction("Index", "YeuCauXuat")
            : RedirectToAction("Index", "Dashboard");
    }

    public IActionResult Privacy() => RedirectToAction("Index");

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
