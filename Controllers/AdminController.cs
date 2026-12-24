using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MvcProjem.Models;
using MvcProjem.Services;

namespace MvcProjem.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController(
    StoreService store,
    AccountService accounts,
    AdminAuditService audit,
    IConfiguration configuration,
    IWebHostEnvironment environment) : Controller
{
    private const long MaxProductImageSize = 5 * 1024 * 1024;

    public IActionResult Index()
    {
        audit.Record(User.Identity!.Name!, "admin_dashboard_viewed", "customers and orders");
        PopulateDashboard();
        return View(store.GetAllProducts());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult StokEkle(int id, int quantity)
    {
        if (quantity <= 0 || !store.AddStock(id, quantity))
            TempData["Error"] = "Stok eklenemedi. Ürün ve miktarı kontrol edin.";
        else
            TempData["AdminStockNotice"] = "Ürün stoğu güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult UrunKaldir(int id)
    {
        if (!store.MoveProductToTrash(id))
            TempData["Error"] = "Kaldırılacak ürün bulunamadı.";
        else
            TempData["AdminProductNotice"] = "Ürün çöp kutusuna taşındı. 1 gün sonra kalıcı olarak silinecek.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult UrunGeriYukle(int id)
    {
        if (!store.RestoreProduct(id))
            TempData["Error"] = "Ürün çöp kutusunda bulunamadı veya kalıcı olarak silinmiş.";
        else
            TempData["AdminProductNotice"] = "Ürün çöp kutusundan geri yüklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult UrunKaliciSil(int id)
    {
        if (!store.PermanentlyDeleteTrashedProduct(id))
            TempData["Error"] = "Ürün çöp kutusunda bulunamadı veya süresi dolmuş.";
        else
            TempData["AdminProductNotice"] = "Ürün çöp kutusundan kalıcı olarak silindi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UrunEkle(NewProductViewModel model)
    {
        var validCategories = new[] { "Hazır Sistem", "İşlemci", "Ekran Kartı", "Bellek", "Depolama", "Anakart", "Güç Kaynağı", "Soğutma" };
        if (!validCategories.Contains(model.Category))
            ModelState.AddModelError(nameof(model.Category), "Geçerli bir kategori seçin.");
        if (model.Image is { Length: > 0 } image &&
            (image.Length > MaxProductImageSize ||
             !await HasSupportedImageSignature(image, HttpContext.RequestAborted)))
            ModelState.AddModelError(nameof(model.Image), "PNG, JPG veya WebP biçiminde, en fazla 5 MB bir görsel seçin.");
        if (!ModelState.IsValid)
        {
            PopulateDashboard(newProduct: model);
            return View("Index", store.GetAllProducts());
        }

        var imagePath = model.Image is { Length: > 0 } uploadedImage
            ? await SaveProductImage(uploadedImage)
            : null;
        store.AddProduct(model, imagePath);
        TempData["Success"] = "Yeni ürün kataloğa eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult YoneticiEkle(NewAdminAccountViewModel model)
    {
        var configuredUsername = configuration["Admin:Username"];
        if (!string.IsNullOrWhiteSpace(configuredUsername) &&
            string.Equals(model.Username.Trim(), configuredUsername, StringComparison.OrdinalIgnoreCase))
            ModelState.AddModelError(nameof(model.Username), "Bu ad yapılandırılmış ana yönetici hesabında kullanılıyor.");

        if (ModelState.IsValid && !accounts.CreateAdmin(model.Username, model.FullName, model.Password))
            ModelState.AddModelError(nameof(model.Username), "Bu yönetici adı zaten kullanılıyor.");

        if (!ModelState.IsValid)
        {
            PopulateDashboard(newAdmin: model);
            return View("Index", store.GetAllProducts());
        }

        audit.Record(User.Identity!.Name!, "admin_created", model.Username.Trim());
        TempData["Success"] = "Yönetici hesabı oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }

    private void PopulateDashboard(
        NewProductViewModel? newProduct = null,
        NewAdminAccountViewModel? newAdmin = null)
    {
        ViewBag.Orders = store.GetOrders();
        ViewBag.Customers = accounts.GetCustomers();
        ViewBag.Administrators = accounts.GetAdministrators();
        ViewBag.ConfiguredAdminUsername = configuration["Admin:Username"];
        ViewBag.AuditLogs = audit.GetRecent();
        ViewBag.TrashedProducts = store.GetTrashedProducts();
        ViewBag.NewProduct = newProduct ?? new NewProductViewModel();
        ViewBag.NewAdmin = newAdmin ?? new NewAdminAccountViewModel();
    }

    private static async Task<bool> HasSupportedImageSignature(
        IFormFile image,
        CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(image.FileName).ToLowerInvariant();
        if (extension is not (".jpg" or ".jpeg" or ".png" or ".webp"))
            return false;

        var header = new byte[12];
        await using var stream = image.OpenReadStream();
        var bytesRead = await stream.ReadAsync(header.AsMemory(), cancellationToken);
        return extension switch
        {
            ".jpg" or ".jpeg" => bytesRead >= 3 &&
                header[0] == 0xff && header[1] == 0xd8 && header[2] == 0xff,
            ".png" => bytesRead >= 8 &&
                header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4e && header[3] == 0x47 &&
                header[4] == 0x0d && header[5] == 0x0a && header[6] == 0x1a && header[7] == 0x0a,
            ".webp" => bytesRead >= 12 &&
                header[0] == 'R' && header[1] == 'I' && header[2] == 'F' && header[3] == 'F' &&
                header[8] == 'W' && header[9] == 'E' && header[10] == 'B' && header[11] == 'P',
            _ => false
        };
    }

    private async Task<string> SaveProductImage(IFormFile image)
    {
        var extension = Path.GetExtension(image.FileName).ToLowerInvariant();
        var fileName = $"{Guid.NewGuid():N}{extension}";
        var webRoot = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
        var uploadDirectory = Path.Combine(webRoot, "uploads", "products");
        Directory.CreateDirectory(uploadDirectory);

        var filePath = Path.Combine(uploadDirectory, fileName);
        await using var stream = new FileStream(
            filePath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        await image.CopyToAsync(stream, HttpContext.RequestAborted);
        return $"/uploads/products/{fileName}";
    }

}
