using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using MvcProjem.Models;
using MvcProjem.Services;

namespace MvcProjem.Controllers;

public class HomeController(StoreService store) : Controller
{
    public IActionResult Index(string? kategori, string? ara)
    {
        ViewBag.Kategori = kategori;
        ViewBag.Ara = ara;
        var products = store.GetProducts(kategori, ara)
            .OrderBy(product => product.Category, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(product => product.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        return View(products);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
