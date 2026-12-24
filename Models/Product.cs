namespace MvcProjem.Models;

public sealed record Product(
    int Id,
    string Name,
    string Category,
    string Description,
    decimal Price,
    int Stock,
    int PerformanceScore,
    string Icon,
    string? ImagePath = null);

public sealed record TrashedProduct(Product Product, DateTime DeletedAt);
