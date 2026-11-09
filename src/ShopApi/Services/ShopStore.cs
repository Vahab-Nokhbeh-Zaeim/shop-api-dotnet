using ShopApi.Models;

namespace ShopApi.Services;

public class OrderException(string message) : Exception(message);

/// <summary>Thread-safe in-memory store for products and orders.</summary>
public class ShopStore
{
    private readonly Lock _lock = new();
    private readonly Dictionary<int, Product> _products = new();
    private readonly List<Order> _orders = new();
    private int _nextProductId = 1;
    private int _nextOrderId = 1001;

    public ShopStore(IEnumerable<ProductInput>? seed = null)
    {
        foreach (var input in seed ?? [])
        {
            Add(input);
        }
    }

    public IReadOnlyList<Product> GetProducts(string? category = null, string? search = null)
    {
        lock (_lock)
        {
            IEnumerable<Product> query = _products.Values;
            if (!string.IsNullOrWhiteSpace(category))
            {
                query = query.Where(p => p.Category.Equals(category, StringComparison.OrdinalIgnoreCase));
            }
            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(p => p.Name.Contains(search, StringComparison.OrdinalIgnoreCase));
            }
            return query.OrderBy(p => p.Id).ToList();
        }
    }

    public Product? GetProduct(int id)
    {
        lock (_lock)
        {
            return _products.GetValueOrDefault(id);
        }
    }

    public Product Add(ProductInput input)
    {
        lock (_lock)
        {
            var product = new Product(_nextProductId++, input.Name.Trim(), input.Category.Trim(), input.Price, input.Stock);
            _products[product.Id] = product;
            return product;
        }
    }

    public Product? Update(int id, ProductInput input)
    {
        lock (_lock)
        {
            if (!_products.ContainsKey(id))
            {
                return null;
            }
            var product = new Product(id, input.Name.Trim(), input.Category.Trim(), input.Price, input.Stock);
            _products[id] = product;
            return product;
        }
    }

    public bool Delete(int id)
    {
        lock (_lock)
        {
            return _products.Remove(id);
        }
    }

    /// <summary>Creates an order and reduces stock. Either all items succeed or nothing changes.</summary>
    public Order PlaceOrder(OrderInput input)
    {
        lock (_lock)
        {
            var requested = input.Items
                .GroupBy(item => item.ProductId)
                .Select(group => (ProductId: group.Key, Quantity: group.Sum(item => item.Quantity)))
                .ToList();

            foreach (var (productId, quantity) in requested)
            {
                if (!_products.TryGetValue(productId, out var product))
                {
                    throw new OrderException($"Product {productId} does not exist.");
                }
                if (quantity > product.Stock)
                {
                    throw new OrderException($"Only {product.Stock} of '{product.Name}' left in stock.");
                }
            }

            var lines = new List<OrderLine>();
            foreach (var (productId, quantity) in requested)
            {
                var product = _products[productId];
                _products[productId] = product with { Stock = product.Stock - quantity };
                lines.Add(new OrderLine(product.Id, product.Name, quantity, product.Price));
            }

            var order = new Order(_nextOrderId++, input.CustomerName.Trim(), lines, DateTimeOffset.UtcNow);
            _orders.Add(order);
            return order;
        }
    }

    public Order? GetOrder(int id)
    {
        lock (_lock)
        {
            return _orders.FirstOrDefault(order => order.Id == id);
        }
    }
}
