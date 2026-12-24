namespace MvcProjem.Models;

public sealed record CartLine(Product Product, int Quantity)
{
    public decimal Total => Product.Price * Quantity;
}

public sealed class CartViewModel
{
    public List<CartLine> Items { get; init; } = [];
    public decimal Total => Items.Sum(item => item.Total);
}
