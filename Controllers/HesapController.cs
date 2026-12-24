using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using MvcProjem.Models;
using MvcProjem.Services;

namespace MvcProjem.Controllers;

public class HesapController(
    AccountService accounts,
    AdminAuditService audit,
    IConfiguration configuration) : Controller
{
    [HttpGet]
    public IActionResult Giris(string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(LoginViewModel model, string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        if (!ModelState.IsValid)
            return View(model);
        var account = accounts.Validate(model.Email, model.Password);
        if (account is null)
        {
            ModelState.AddModelError("", "E-posta veya şifre hatalı.");
            return View(model);
        }
        await SignInAsync(account.Email, account.FullName, "Customer");
        return LocalRedirect(ValidReturnUrl(returnUrl) ?? Url.Action("Index", "Home")!);
    }

    [HttpGet]
    public IActionResult Kayit() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);
        if (!accounts.Register(model.Email, model.FullName, model.Password))
        {
            ModelState.AddModelError(nameof(model.Email), "Bu e-posta adresi zaten kayıtlı.");
            return View(model);
        }
        await SignInAsync(model.Email, model.FullName, "Customer");
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult AdminGiris() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AdminGiris(AdminLoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);
        var username = configuration["Admin:Username"];
        var password = configuration["Admin:Password"];
        var administrator = accounts.ValidateAdmin(model.Username, model.Password);
        var configuredAdmin = !string.IsNullOrWhiteSpace(username) &&
                              !string.IsNullOrWhiteSpace(password) &&
                              string.Equals(model.Username, username, StringComparison.Ordinal) &&
                              string.Equals(model.Password, password, StringComparison.Ordinal);
        if (administrator is null && !configuredAdmin &&
            (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password)))
        {
            ModelState.AddModelError("", "Yönetici girişi yapılandırılmamış. Admin__Username ve Admin__Password ortam değişkenlerini tanımlayın.");
            return View(model);
        }
        if (administrator is null && !configuredAdmin)
        {
            ModelState.AddModelError("", "Yönetici adı veya şifre hatalı.");
            return View(model);
        }
        var signedInUsername = administrator?.Username ?? username!;
        var fullName = administrator?.FullName ?? "Yönetici";
        audit.Record(signedInUsername, "admin_login");
        await SignInAsync(signedInUsername, fullName, "Admin");
        return RedirectToAction("Index", "Admin");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    private Task SignInAsync(string email, string name, string role)
    {
        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, email),
            new Claim(ClaimTypes.Name, name),
            new Claim(ClaimTypes.Email, email),
            new Claim(ClaimTypes.Role, role)
        ], CookieAuthenticationDefaults.AuthenticationScheme);
        return HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));
    }

    private string? ValidReturnUrl(string? url) => Url.IsLocalUrl(url) ? url : null;
}
