using Microsoft.AspNetCore.Mvc;
using MvcProjem.Services;

namespace MvcProjem.Controllers;

public class DarbogazController(StoreService store) : Controller
{
    [HttpGet]
    public IActionResult Index(int? cpuId, int? gpuId, int? memoryId, int? storageId, int? motherboardId, int? powerSupplyId, int? coolingId)
    {
        var products = store.GetProducts();
        ViewBag.Cpus = products.Where(product => product.Category == "İşlemci").ToList();
        ViewBag.Gpus = products.Where(product => product.Category == "Ekran Kartı").ToList();
        ViewBag.Memories = products.Where(product => product.Category == "Bellek").ToList();
        ViewBag.Storages = products.Where(product => product.Category == "Depolama").ToList();
        ViewBag.Motherboards = products.Where(product => product.Category == "Anakart").ToList();
        ViewBag.PowerSupplies = products.Where(product => product.Category == "Güç Kaynağı").ToList();
        ViewBag.Coolers = products.Where(product => product.Category == "Soğutma").ToList();
        ViewBag.Memory = memoryId.HasValue && store.GetProduct(memoryId.Value)?.Category == "Bellek" ? store.GetProduct(memoryId.Value) : null;
        ViewBag.Storage = storageId.HasValue && store.GetProduct(storageId.Value)?.Category == "Depolama" ? store.GetProduct(storageId.Value) : null;
        ViewBag.Motherboard = motherboardId.HasValue && store.GetProduct(motherboardId.Value)?.Category == "Anakart" ? store.GetProduct(motherboardId.Value) : null;
        ViewBag.PowerSupply = powerSupplyId.HasValue && store.GetProduct(powerSupplyId.Value)?.Category == "Güç Kaynağı" ? store.GetProduct(powerSupplyId.Value) : null;
        ViewBag.Cooler = coolingId.HasValue && store.GetProduct(coolingId.Value)?.Category == "Soğutma" ? store.GetProduct(coolingId.Value) : null;
        if (cpuId.HasValue && gpuId.HasValue)
        {
            var cpu = store.GetProduct(cpuId.Value);
            var gpu = store.GetProduct(gpuId.Value);
            if (cpu?.Category == "İşlemci" && gpu?.Category == "Ekran Kartı")
            {
                var difference = Math.Abs(cpu.PerformanceScore - gpu.PerformanceScore);
                ViewBag.Cpu = cpu;
                ViewBag.Gpu = gpu;
                ViewBag.Result = Math.Round(difference * 100d / Math.Max(cpu.PerformanceScore, gpu.PerformanceScore));
                ViewBag.Limit = cpu.PerformanceScore < gpu.PerformanceScore ? cpu.Name : gpu.Name;
            }
            else
                ModelState.AddModelError("", "Lütfen geçerli işlemci ve ekran kartı seçin.");
        }
        return View();
    }
}
