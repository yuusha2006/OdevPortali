using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OdevPortali.Models;
using OdevPortali.Repositories.Abstract;

namespace OdevPortali.Controllers;

public class HomeController : Controller
{
    private readonly IUnitOfWork _uow;

    public HomeController(IUnitOfWork uow) => _uow = uow;

    public async Task<IActionResult> Index()
    {
        // Ana sayfada genel duyurular (ders bağımsız) gösterilir
        var duyurular = await _uow.Duyurular.Query()
            .Where(d => d.DersId == null)
            .OrderByDescending(d => d.OlusturmaTarihi)
            .Take(5)
            .ToListAsync();
        return View(duyurular);
    }

    public IActionResult Privacy() => View();

    [Route("Home/StatusCode")]
    public IActionResult StatusCodePage(int code)
    {
        ViewBag.Code = code;
        return View("StatusCode");
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
