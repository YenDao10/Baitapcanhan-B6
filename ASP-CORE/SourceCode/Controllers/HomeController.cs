using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using _89244020117_DaoNgocHoangYen.Models;

namespace _89244020117_DaoNgocHoangYen.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
