using System.ComponentModel.DataAnnotations;

namespace MvcProjem.Models;

public sealed class CheckoutViewModel
{
    [Required(ErrorMessage = "Teslimat adresi gerekli.")]
    [StringLength(500, MinimumLength = 10, ErrorMessage = "Adres en az 10 karakter olmalı.")]
    [Display(Name = "Teslimat adresi")]
    public string Address { get; set; } = "";

    [Required(ErrorMessage = "Bir ödeme yöntemi seçin.")]
    [Display(Name = "Ödeme yöntemi")]
    public string PaymentMethod { get; set; } = "Kapıda Ödeme";

    [StringLength(100)]
    [Display(Name = "Kart sahibi")]
    public string CardholderName { get; set; } = "";

    [StringLength(16)]
    [Display(Name = "Kart numarası")]
    public string CardNumber { get; set; } = "";

    [StringLength(5)]
    [Display(Name = "Son kullanma tarihi")]
    public string CardExpiry { get; set; } = "";

    [StringLength(4)]
    [Display(Name = "Güvenlik kodu")]
    public string CardCvc { get; set; } = "";

    public CartViewModel Cart { get; set; } = new();
}

public sealed record OrderLine(string ProductName, int Quantity, decimal UnitPrice);

public sealed record StoreOrder(
    string OrderNumber,
    string CustomerEmail,
    string Address,
    IReadOnlyList<OrderLine> Items,
    decimal Total,
    DateTime CreatedAt,
    string PaymentMethod = "Kapıda Ödeme",
    string PaymentStatus = "Ödeme kapıda",
    string? CardLastFour = null);
