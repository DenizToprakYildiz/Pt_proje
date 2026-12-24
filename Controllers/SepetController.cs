using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MvcProjem.Models;
using MvcProjem.Services;

namespace MvcProjem.Controllers;

public class SepetController(StoreService store) : Controller
{
    private const string CartKey = "cart";

    public IActionResult Index()
    {
        var cart = GetCart();
        var lines = cart.Select(entry => (Product: store.GetProduct(entry.Key), entry.Value))
            .Where(item => item.Product is not null && item.Value > 0)
            .Select(item => new CartLine(item.Product!, item.Value))
            .ToList();
        return View(new CartViewModel { Items = lines });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Ekle(int id)
    {
        string message;
        var succeeded = false;
        var product = store.GetProduct(id);
        if (product is null)
            message = "Bu ürün şu anda stokta yok.";
        else
        {
            var cart = GetCart();
            var requestedQuantity = cart.GetValueOrDefault(id) + 1;
            cart[id] = requestedQuantity;
            var reservedCart = store.SyncCartReservation(HttpContext.Session.Id, cart);
            SaveCart(reservedCart);
            if (reservedCart.GetValueOrDefault(id) != requestedQuantity)
                message = "Ürün stoğu bu miktar için yeterli değil.";
            else
            {
                message = "Ürün sepete eklendi; stok sepet süresince ayrıldı.";
                succeeded = true;
            }
        }

        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            return Json(new { success = succeeded, message, remainingStock = store.GetProduct(id)?.Stock });

        TempData["CartNotice"] = message;
        return Redirect($"{Url.Action("Index", "Home")}#urunler");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Guncelle(int id, int quantity)
    {
        var cart = GetCart();
        if (quantity <= 0)
            cart.Remove(id);
        else if (store.GetProduct(id) is not null)
            cart[id] = quantity;
        var reservedCart = store.SyncCartReservation(HttpContext.Session.Id, cart);
        SaveCart(reservedCart);
        if (quantity > 0 && reservedCart.GetValueOrDefault(id) != quantity)
            TempData["Error"] = "Stok miktarı değişti; sepet adedi mevcut stoğa göre güncellendi.";
        else if (quantity <= 0)
            TempData["Success"] = "Ürün sepetten çıkarıldı ve stok serbest bırakıldı.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize, HttpGet]
    public IActionResult Odeme()
    {
        var model = new CheckoutViewModel { Cart = BuildCart() };
        if (model.Cart.Items.Count == 0)
            return RedirectToAction(nameof(Index));
        return View(model);
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public IActionResult Odeme(CheckoutViewModel model)
    {
        model = new CheckoutViewModel
        {
            Address = model.Address,
            PaymentMethod = model.PaymentMethod,
            CardholderName = model.CardholderName,
            CardNumber = model.CardNumber,
            CardExpiry = model.CardExpiry,
            CardCvc = model.CardCvc,
            Cart = BuildCart()
        };
        if (model.PaymentMethod == "Kart")
            ValidateDemoCard(model);

        if (!ModelState.IsValid || model.Cart.Items.Count == 0)
            return InvalidCheckout(model);

        string paymentStatus;
        string? cardLastFour = null;
        if (model.PaymentMethod == "Kart")
        {
            paymentStatus = "Kartla ödeme tamamlandı";
            cardLastFour = model.CardNumber[^4..];
        }
        else if (model.PaymentMethod == "Kapıda Ödeme")
            paymentStatus = "Ödeme kapıda";
        else
        {
            ModelState.AddModelError(nameof(model.PaymentMethod), "Geçerli bir ödeme yöntemi seçin.");
            return InvalidCheckout(model);
        }

        var email = User.FindFirst(System.Security.Claims.ClaimTypes.Email)!.Value;
        if (!store.TryCreateOrder(email, model.Address, HttpContext.Session.Id, GetCart(), out var order,
                model.PaymentMethod, paymentStatus, cardLastFour))
        {
            ModelState.AddModelError("", "Stok değişmiş olabilir. Sepetinizi kontrol edip tekrar deneyin.");
            return InvalidCheckout(model);
        }

        SaveCart([]);
        TempData["OrderNumber"] = order!.OrderNumber;
        TempData["PaymentStatus"] = order.PaymentStatus;
        return RedirectToAction(nameof(Tamamlandi));
    }

    [Authorize]
    public IActionResult Tamamlandi() => View();

    [Authorize]
    public IActionResult Siparislerim() =>
        View(store.GetOrdersForCustomer(User.FindFirst(System.Security.Claims.ClaimTypes.Email)!.Value));

    private void ValidateDemoCard(CheckoutViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.CardholderName) || model.CardholderName.Trim().Length < 2)
            ModelState.AddModelError(nameof(model.CardholderName), "Kart sahibi adını kontrol edin.");

        if (string.IsNullOrWhiteSpace(model.CardNumber) || !Regex.IsMatch(model.CardNumber, @"^\d{16}$"))
            ModelState.AddModelError(nameof(model.CardNumber), "Kart numarası 16 haneli olmalı.");

        if (string.IsNullOrWhiteSpace(model.CardExpiry) ||
            !DateTime.TryParseExact(model.CardExpiry, "MM/yy", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var expiry) ||
            expiry.AddMonths(1) <= DateTime.Now)
            ModelState.AddModelError(nameof(model.CardExpiry), "İleri tarihli AA/YY biçiminde bir tarih girin.");

        if (string.IsNullOrWhiteSpace(model.CardCvc) || !Regex.IsMatch(model.CardCvc, @"^\d{3}$"))
            ModelState.AddModelError(nameof(model.CardCvc), "Güvenlik kodu 3 haneli olmalı.");
    }

    private IActionResult InvalidCheckout(CheckoutViewModel model)
    {
        model.Cart = BuildCart();
        ClearInvalidField(nameof(model.Address), () => model.Address = "");
        ClearInvalidField(nameof(model.PaymentMethod), () => model.PaymentMethod = "Kapıda Ödeme");
        ClearInvalidField(nameof(model.CardholderName), () => model.CardholderName = "");
        ClearInvalidField(nameof(model.CardNumber), () => model.CardNumber = "");
        ClearInvalidField(nameof(model.CardExpiry), () => model.CardExpiry = "");
        ClearInvalidField(nameof(model.CardCvc), () => model.CardCvc = "");
        return View(nameof(Odeme), model);
    }

    private void ClearInvalidField(string fieldName, Action clearValue)
    {
        if (ModelState.TryGetValue(fieldName, out var entry) && entry.Errors.Count > 0)
        {
            clearValue();
            ModelState.Remove(fieldName);
        }
    }

    private CartViewModel BuildCart()
    {
        var items = GetCart()
            .Select(entry => (Product: store.GetProduct(entry.Key), entry.Value))
            .Where(item => item.Product is not null && item.Value > 0)
            .Select(item => new CartLine(item.Product!, item.Value)).ToList();
        return new CartViewModel { Items = items };
    }

    private Dictionary<int, int> GetCart()
    {
        var json = HttpContext.Session.GetString(CartKey);
        Dictionary<int, int> cart = string.IsNullOrEmpty(json)
            ? []
            : JsonSerializer.Deserialize<Dictionary<int, int>>(json) ?? [];
        var reservedCart = store.SyncCartReservation(HttpContext.Session.Id, cart);
        if (cart.Count != reservedCart.Count || cart.Any(item =>
                !reservedCart.TryGetValue(item.Key, out var quantity) || quantity != item.Value))
        {
            SaveCart(reservedCart);
            TempData["Error"] = "Sepet stoğu güncellendi; stok değişikliği kontrol edildi.";
        }
        return reservedCart;
    }

    private void SaveCart(Dictionary<int, int> cart) =>
        HttpContext.Session.SetString(CartKey, JsonSerializer.Serialize(cart));
}
