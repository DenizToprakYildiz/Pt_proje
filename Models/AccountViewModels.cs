using System.ComponentModel.DataAnnotations;

namespace MvcProjem.Models;

public sealed class LoginViewModel
{
    [Required, EmailAddress, Display(Name = "E-posta")]
    public string Email { get; set; } = "";

    [Required, DataType(DataType.Password), Display(Name = "Şifre")]
    public string Password { get; set; } = "";
}

public sealed class RegisterViewModel
{
    [Required, StringLength(80, MinimumLength = 2), Display(Name = "Ad soyad")]
    public string FullName { get; set; } = "";

    [Required, EmailAddress, Display(Name = "E-posta")]
    public string Email { get; set; } = "";

    [Required, StringLength(100, MinimumLength = 8), DataType(DataType.Password), Display(Name = "Şifre")]
    public string Password { get; set; } = "";

    [Required, Compare(nameof(Password), ErrorMessage = "Şifreler aynı olmalı."), DataType(DataType.Password), Display(Name = "Şifre tekrar")]
    public string ConfirmPassword { get; set; } = "";
}

public sealed class AdminLoginViewModel
{
    [Required, Display(Name = "Yönetici adı")]
    public string Username { get; set; } = "";

    [Required, DataType(DataType.Password), Display(Name = "Şifre")]
    public string Password { get; set; } = "";
}

public sealed class NewAdminAccountViewModel
{
    [Required, StringLength(50, MinimumLength = 3), Display(Name = "Yönetici kullanıcı adı")]
    public string Username { get; set; } = "";

    [Required, StringLength(80, MinimumLength = 2), Display(Name = "Ad soyad")]
    public string FullName { get; set; } = "";

    [Required, StringLength(100, MinimumLength = 8), DataType(DataType.Password), Display(Name = "Şifre")]
    public string Password { get; set; } = "";

    [Required, Compare(nameof(Password), ErrorMessage = "Şifreler aynı olmalı."), DataType(DataType.Password), Display(Name = "Şifre tekrar")]
    public string ConfirmPassword { get; set; } = "";
}

public sealed class NewProductViewModel
{
    [Required, StringLength(100), Display(Name = "Ürün adı")]
    public string Name { get; set; } = "";

    [Required, Display(Name = "Kategori")]
    public string Category { get; set; } = "";

    [Required, StringLength(400), Display(Name = "Kısa açıklama")]
    public string Description { get; set; } = "";

    [Range(1, 100000000), Display(Name = "Fiyat (TL)")]
    public decimal Price { get; set; }

    [Range(0, 100000), Display(Name = "Başlangıç stoğu")]
    public int Stock { get; set; }

    [Range(1, 1000), Display(Name = "Performans puanı")]
    public int PerformanceScore { get; set; }

    [Display(Name = "Ürün görseli")]
    public IFormFile? Image { get; set; }
}
