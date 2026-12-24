using MvcProjem.Models;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;

namespace MvcProjem.Services;

public sealed class StoreService
{
    private readonly object gate = new();
    private List<Product> products =
    [
        new(1, "Nova Gamer R5", "Hazır Sistem", "Ryzen 5 5600 · RTX 4060 · 16 GB RAM · 1 TB NVMe", 32999, 8, 72, "🖥️"),
        new(2, "Pulse Gamer i5", "Hazır Sistem", "Intel Core i5 · RTX 4070 · 32 GB RAM · 1 TB NVMe", 48999, 4, 88, "🎮"),
        new(3, "AMD Ryzen 5 5600", "İşlemci", "6 çekirdek, 12 izlek · AM4 soket", 3899, 12, 72, "⚙️"),
        new(4, "Intel Core i5-14400F", "İşlemci", "10 çekirdek · LGA1700 soket", 7299, 7, 86, "⚙️"),
        new(5, "GeForce RTX 4060 8 GB", "Ekran Kartı", "DLSS 3 · 8 GB GDDR6", 13999, 9, 72, "🎨"),
        new(6, "GeForce RTX 4070 12 GB", "Ekran Kartı", "12 GB GDDR6X · yüksek performans", 24999, 3, 92, "🎨"),
        new(7, "DDR5 32 GB 6000 MHz", "Bellek", "2x16 GB çift kanal bellek kiti", 3199, 16, 80, "🧠"),
        new(8, "NVMe SSD 1 TB", "Depolama", "PCIe Gen4 · yüksek hızlı depolama", 2499, 0, 75, "💾"),
        new(9, "B550M Wi-Fi Anakart", "Anakart", "AM4 soket · Wi-Fi 6 · DDR4", 4299, 6, 75, "🔌"),
        new(10, "B760 DDR5 Anakart", "Anakart", "LGA1700 soket · DDR5 · PCIe 4.0", 5899, 5, 85, "🔌"),
        new(11, "750 W 80+ Gold PSU", "Güç Kaynağı", "Tam modüler · 80+ Gold sertifikalı", 3799, 8, 90, "⚡"),
        new(12, "240 mm Sıvı Soğutma", "Soğutma", "Çift fanlı radyatör · ARGB", 2899, 7, 82, "❄️"),
        new(13, "AMD Ryzen 7 5700X", "İşlemci", "8 çekirdek, 16 izlek · AM4 soket", 6299, 6, 86, "⚙️"),
        new(14, "AMD Ryzen 7 7800X3D", "İşlemci", "8 çekirdek · 3D V-Cache · AM5 soket", 14999, 4, 98, "⚙️"),
        new(15, "Intel Core i7-14700F", "İşlemci", "20 çekirdek · LGA1700 soket", 12999, 5, 95, "⚙️"),
        new(16, "GeForce RTX 4060 Ti 8 GB", "Ekran Kartı", "DLSS 3 · 8 GB GDDR6", 17999, 6, 82, "🎨"),
        new(17, "Radeon RX 7800 XT 16 GB", "Ekran Kartı", "16 GB GDDR6 · 1440p oyun", 22999, 4, 93, "🎨"),
        new(18, "GeForce RTX 4080 SUPER", "Ekran Kartı", "16 GB GDDR6X · üst seviye", 49999, 2, 100, "🎨"),
        new(19, "Radeon RX 7600 8 GB", "Ekran Kartı", "8 GB GDDR6 · verimli 1080p", 10999, 8, 70, "🎨"),
        new(20, "DDR5 16 GB 5600 MHz", "Bellek", "2x8 GB çift kanal bellek kiti", 1899, 10, 68, "🧠"),
        new(21, "DDR4 32 GB 3600 MHz", "Bellek", "2x16 GB çift kanal bellek kiti", 2499, 12, 72, "🧠"),
        new(22, "NVMe SSD 2 TB Gen4", "Depolama", "PCIe Gen4 · 7000 MB/sn okuma", 4899, 7, 88, "💾"),
        new(23, "SATA SSD 1 TB", "Depolama", "2.5 inç · 550 MB/sn okuma", 1999, 9, 62, "💾"),
        new(24, "B650 Wi-Fi Anakart", "Anakart", "AM5 soket · DDR5 · Wi-Fi 6E", 7499, 4, 90, "🔌"),
        new(25, "Z790 Gaming Anakart", "Anakart", "LGA1700 soket · DDR5 · PCIe 5.0", 9999, 3, 96, "🔌"),
        new(26, "650 W 80+ Bronze PSU", "Güç Kaynağı", "650 W · sessiz 120 mm fan", 2199, 8, 70, "⚡"),
        new(27, "850 W 80+ Gold PSU", "Güç Kaynağı", "Tam modüler · ATX 3.0", 5499, 5, 96, "⚡"),
        new(28, "Kule Tipi Hava Soğutucu", "Soğutma", "120 mm PWM fan · 6 ısı borusu", 1599, 8, 70, "❄️"),
        new(29, "Çift Kule Hava Soğutucu", "Soğutma", "Çift fan · yüksek TDP desteği", 2699, 6, 88, "❄️"),
        new(30, "3.5 inç HDD 2 TB", "Depolama", "7200 RPM · geniş arşiv alanı", 1899, 10, 45, "💾"),
        new(31, "DDR4 16 GB 3200 MHz", "Bellek", "2x8 GB çift kanal bellek kiti", 1299, 14, 58, "🧠")
    ];
    private readonly HashSet<string> seededProductNames;
    private readonly List<StoreOrder> orders = [];
    private readonly List<TrashedProduct> trashedProducts = [];
    private readonly HashSet<string> permanentlyDeletedSeedProductNames = new(StringComparer.Ordinal);
    private readonly Dictionary<string, CartReservation> reservations = new(StringComparer.Ordinal);
    private readonly string storeFile;
    private readonly string productImagesDirectory;
    private int nextProductId = 32;
    private static readonly TimeSpan ReservationLifetime = TimeSpan.FromHours(2);
    private static readonly TimeSpan TrashLifetime = TimeSpan.FromDays(1);

    public StoreService(IWebHostEnvironment environment)
    {
        var webRoot = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
        productImagesDirectory = Path.Combine(webRoot, "uploads", "products");
        storeFile = Path.Combine(environment.ContentRootPath, "App_Data", "store.json");
        var seededProducts = products;
        seededProductNames = seededProducts.Select(product => product.Name).ToHashSet(StringComparer.Ordinal);
        if (File.Exists(storeFile))
        {
            var snapshot = JsonSerializer.Deserialize<StoreSnapshot>(File.ReadAllText(storeFile));
            if (snapshot is not null)
            {
                products = snapshot.Products;
                orders.AddRange(snapshot.Orders);
                if (snapshot.TrashedProducts is not null)
                    trashedProducts.AddRange(snapshot.TrashedProducts);
                if (snapshot.PermanentlyDeletedSeedProductNames is not null)
                    permanentlyDeletedSeedProductNames.UnionWith(snapshot.PermanentlyDeletedSeedProductNames);
                if (snapshot.Reservations is not null)
                    foreach (var reservation in snapshot.Reservations)
                        reservations[reservation.Key] = reservation.Value;
                nextProductId = Math.Max(snapshot.NextProductId,
                    products.Select(product => product.Id).DefaultIfEmpty(0).Max() + 1);
                var catalogUpdated = false;
                foreach (var seededProduct in seededProducts.Where(product =>
                             products.All(existing => existing.Name != product.Name) &&
                             trashedProducts.All(item => item.Product.Name != product.Name) &&
                             !permanentlyDeletedSeedProductNames.Contains(product.Name)))
                {
                    products.Add(seededProduct with { Id = nextProductId++ });
                    catalogUpdated = true;
                }
                if (catalogUpdated)
                    SaveStore();
            }
        }
        if (reservations.Count > 0)
        {
            foreach (var reservation in reservations.Values)
                RestoreReservation(reservation);
            reservations.Clear();
            SaveStore();
        }
        PurgeExpiredTrash();
    }

    public IReadOnlyList<Product> GetProducts(string? category = null, string? search = null)
    {
        lock (gate)
        {
            ExpireReservations();
            IEnumerable<Product> result = products;
            if (!string.IsNullOrWhiteSpace(category))
                result = result.Where(product => product.Category == category);
            if (!string.IsNullOrWhiteSpace(search))
                result = result.Where(product =>
                    product.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    product.Description.Contains(search, StringComparison.OrdinalIgnoreCase));
            return result.ToList();
        }
    }

    public IReadOnlyList<Product> GetAllProducts() => GetProducts();

    public IReadOnlyList<TrashedProduct> GetTrashedProducts()
    {
        lock (gate)
        {
            PurgeExpiredTrashCore();
            return trashedProducts.OrderByDescending(item => item.DeletedAt).ToList();
        }
    }

    public void PurgeExpiredTrash()
    {
        lock (gate)
            PurgeExpiredTrashCore();
    }

    public Product? GetProduct(int id)
    {
        lock (gate)
        {
            ExpireReservations();
            return products.FirstOrDefault(product => product.Id == id);
        }
    }

    public Dictionary<int, int> SyncCartReservation(string sessionId, IReadOnlyDictionary<int, int> cart)
    {
        lock (gate)
        {
            ExpireReservations();
            var now = DateTime.UtcNow;
            if (reservations.TryGetValue(sessionId, out var current) &&
                SameQuantities(current.Items, cart) &&
                current.ExpiresAt > now.AddMinutes(30))
                return new Dictionary<int, int>(current.Items);

            var hadReservation = reservations.Remove(sessionId, out current);
            if (hadReservation)
                RestoreReservation(current!);

            var reserved = new Dictionary<int, int>();
            foreach (var item in cart.Where(item => item.Value > 0))
            {
                var index = products.FindIndex(product => product.Id == item.Key);
                if (index < 0)
                    continue;
                var quantity = Math.Min(item.Value, products[index].Stock);
                if (quantity <= 0)
                    continue;
                products[index] = products[index] with { Stock = products[index].Stock - quantity };
                reserved[item.Key] = quantity;
            }

            if (reserved.Count > 0)
                reservations[sessionId] = new CartReservation(reserved, now.Add(ReservationLifetime));
            if (hadReservation || reserved.Count > 0 || cart.Count > 0)
                SaveStore();
            return reserved;
        }
    }

    public bool AddStock(int productId, int quantity)
    {
        if (quantity <= 0)
            return false;
        lock (gate)
        {
            ExpireReservations();
            var index = products.FindIndex(product => product.Id == productId);
            if (index < 0)
                return false;
            products[index] = products[index] with { Stock = checked(products[index].Stock + quantity) };
            SaveStore();
            return true;
        }
    }

    public Product AddProduct(NewProductViewModel input, string? imagePath = null)
    {
        lock (gate)
        {
            ExpireReservations();
            var icon = input.Category switch
            {
                "İşlemci" => "⚙️",
                "Ekran Kartı" => "🎨",
                "Bellek" => "🧠",
                "Depolama" => "💾",
                "Anakart" => "🔌",
                "Güç Kaynağı" => "⚡",
                "Soğutma" => "❄️",
                _ => "🖥️"
            };
            var product = new Product(nextProductId++, input.Name.Trim(), input.Category,
                input.Description.Trim(), input.Price, input.Stock, input.PerformanceScore, icon, imagePath);
            products.Add(product);
            SaveStore();
            return product;
        }
    }

    public bool MoveProductToTrash(int productId)
    {
        lock (gate)
        {
            PurgeExpiredTrashCore();
            ExpireReservations();
            var index = products.FindIndex(product => product.Id == productId);
            if (index < 0)
                return false;

            var product = products[index];
            products.RemoveAt(index);
            foreach (var reservation in reservations.ToList())
            {
                if (reservation.Value.Items.Remove(productId, out var reservedQuantity))
                    product = product with { Stock = checked(product.Stock + reservedQuantity) };
                if (reservation.Value.Items.Count == 0)
                    reservations.Remove(reservation.Key);
            }
            trashedProducts.Add(new TrashedProduct(product, DateTime.UtcNow));
            SaveStore();
            return true;
        }
    }

    public bool RestoreProduct(int productId)
    {
        lock (gate)
        {
            PurgeExpiredTrashCore();
            var index = trashedProducts.FindIndex(item => item.Product.Id == productId);
            if (index < 0)
                return false;

            products.Add(trashedProducts[index].Product);
            trashedProducts.RemoveAt(index);
            SaveStore();
            return true;
        }
    }

    public bool PermanentlyDeleteTrashedProduct(int productId)
    {
        lock (gate)
        {
            PurgeExpiredTrashCore();
            var index = trashedProducts.FindIndex(item => item.Product.Id == productId);
            if (index < 0)
                return false;

            var product = trashedProducts[index].Product;
            DeleteProductImageFile(product.ImagePath);
            trashedProducts.RemoveAt(index);
            if (seededProductNames.Contains(product.Name))
                permanentlyDeletedSeedProductNames.Add(product.Name);
            SaveStore();
            return true;
        }
    }

    public bool TryCreateOrder(
        string email,
        string address,
        string sessionId,
        IReadOnlyDictionary<int, int> cart,
        out StoreOrder? order,
        string paymentMethod = "Kapıda Ödeme",
        string paymentStatus = "Ödeme kapıda",
        string? cardLastFour = null)
    {
        lock (gate)
        {
            PurgeExpiredTrashCore();
            ExpireReservations();
            order = null;
            if (!reservations.TryGetValue(sessionId, out var reservation) ||
                !SameQuantities(reservation.Items, cart))
                return false;
            var selected = cart.Select(entry => (Id: entry.Key, Product: products.FirstOrDefault(item => item.Id == entry.Key), entry.Value))
                .ToList();
            if (selected.Count == 0 || selected.Any(item => item.Product is null || item.Value <= 0))
                return false;

            var lines = selected.Select(item =>
                new OrderLine(item.Product!.Name, item.Value, item.Product.Price)).ToList();

            order = new StoreOrder(Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(),
                email, address, lines, lines.Sum(line => line.UnitPrice * line.Quantity), DateTime.UtcNow,
                paymentMethod, paymentStatus, cardLastFour);
            orders.Add(order);
            reservations.Remove(sessionId);
            SaveStore();
            return true;
        }
    }

    public IReadOnlyList<StoreOrder> GetOrdersForCustomer(string email)
    {
        lock (gate)
            return orders.Where(order => string.Equals(order.CustomerEmail, email, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(order => order.CreatedAt).ToList();
    }

    public IReadOnlyList<StoreOrder> GetOrders()
    {
        lock (gate)
            return orders.OrderByDescending(order => order.CreatedAt).ToList();
    }

    private void SaveStore()
    {
        var directory = Path.GetDirectoryName(storeFile)!;
        Directory.CreateDirectory(directory);
        var temporaryFile = storeFile + ".tmp";
        File.WriteAllText(temporaryFile, JsonSerializer.Serialize(
            new StoreSnapshot(products, orders, nextProductId, reservations, trashedProducts,
                permanentlyDeletedSeedProductNames.ToList())));
        File.Move(temporaryFile, storeFile, true);
    }

    private void PurgeExpiredTrashCore()
    {
        var expired = trashedProducts
            .Where(item => item.DeletedAt + TrashLifetime <= DateTime.UtcNow)
            .ToList();
        if (expired.Count == 0)
            return;

        foreach (var item in expired)
        {
            DeleteProductImageFile(item.Product.ImagePath);
            trashedProducts.Remove(item);
            if (seededProductNames.Contains(item.Product.Name))
                permanentlyDeletedSeedProductNames.Add(item.Product.Name);
        }
        SaveStore();
    }

    private void DeleteProductImageFile(string? imagePath)
    {
        const string imagePrefix = "/uploads/products/";
        if (imagePath is null || !imagePath.StartsWith(imagePrefix, StringComparison.Ordinal))
            return;

        var filePath = Path.Combine(productImagesDirectory, Path.GetFileName(imagePath));
        if (File.Exists(filePath))
            File.Delete(filePath);
    }

    private void ExpireReservations()
    {
        var expired = reservations.Where(item => item.Value.ExpiresAt <= DateTime.UtcNow).ToList();
        if (expired.Count == 0)
            return;
        foreach (var reservation in expired)
        {
            RestoreReservation(reservation.Value);
            reservations.Remove(reservation.Key);
        }
        SaveStore();
    }

    private void RestoreReservation(CartReservation reservation)
    {
        foreach (var item in reservation.Items)
        {
            var index = products.FindIndex(product => product.Id == item.Key);
            if (index >= 0)
                products[index] = products[index] with { Stock = checked(products[index].Stock + item.Value) };
        }
    }

    private static bool SameQuantities(
        IReadOnlyDictionary<int, int> left,
        IReadOnlyDictionary<int, int> right) =>
        left.Count == right.Count && left.All(item => right.TryGetValue(item.Key, out var quantity) && quantity == item.Value);

    private sealed record CartReservation(Dictionary<int, int> Items, DateTime ExpiresAt);

    private sealed record StoreSnapshot(
        List<Product> Products,
        List<StoreOrder> Orders,
        int NextProductId,
        Dictionary<string, CartReservation>? Reservations = null,
        List<TrashedProduct>? TrashedProducts = null,
        List<string>? PermanentlyDeletedSeedProductNames = null);
}
