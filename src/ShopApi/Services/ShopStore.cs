using Microsoft.EntityFrameworkCore;
using ShopApi.Data;
using ShopApi.Models;

namespace ShopApi.Services;

public class OrderException(string message) : Exception(message);

/// <summary>Persists products and orders with SQLite through Entity Framework Core.</summary>
public sealed class ShopStore(ShopDbContext database)
{
    public async Task<PagedResult<Product>> GetProductsAsync(
        string? category,
        string? search,
        int page,
        int pageSize)
    {
        IQueryable<ProductRecord> query = database.Products.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(category))
        {
            var normalizedCategory = category.Trim().ToLower();
            query = query.Where(product => product.Category.ToLower() == normalizedCategory);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalizedSearch = search.Trim().ToLower();
            query = query.Where(product => product.Name.ToLower().Contains(normalizedSearch));
        }

        var totalItems = await query.CountAsync();
        var offset = (int)Math.Min((long)(page - 1) * pageSize, int.MaxValue);
        var records = await query
            .OrderBy(product => product.Id)
            .Skip(offset)
            .Take(pageSize)
            .ToListAsync();
        var products = records.Select(ToProduct).ToList();
        var totalPages = (int)Math.Ceiling((double)totalItems / pageSize);

        return new PagedResult<Product>(products, page, pageSize, totalItems, totalPages);
    }

    public async Task<Product?> GetProductAsync(int id)
    {
        var record = await database.Products.AsNoTracking().FirstOrDefaultAsync(product => product.Id == id);
        return record is null ? null : ToProduct(record);
    }

    public async Task<Product> AddAsync(ProductInput input)
    {
        var record = new ProductRecord
        {
            Name = input.Name.Trim(),
            Category = input.Category.Trim(),
            Price = input.Price,
            Stock = input.Stock,
        };

        database.Products.Add(record);
        await database.SaveChangesAsync();
        return ToProduct(record);
    }

    public async Task<Product?> UpdateAsync(int id, ProductInput input)
    {
        var record = await database.Products.FirstOrDefaultAsync(product => product.Id == id);
        if (record is null)
        {
            return null;
        }

        record.Name = input.Name.Trim();
        record.Category = input.Category.Trim();
        record.Price = input.Price;
        record.Stock = input.Stock;
        await database.SaveChangesAsync();
        return ToProduct(record);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var record = await database.Products.FirstOrDefaultAsync(product => product.Id == id);
        if (record is null)
        {
            return false;
        }

        database.Products.Remove(record);
        await database.SaveChangesAsync();
        return true;
    }

    /// <summary>Creates an order and reduces stock atomically.</summary>
    public async Task<Order> PlaceOrderAsync(OrderInput input)
    {
        await using var transaction = await database.Database.BeginTransactionAsync();

        var requested = input.Items
            .GroupBy(item => item.ProductId)
            .Select(group => (ProductId: group.Key, Quantity: group.Sum(item => item.Quantity)))
            .ToList();
        var productIds = requested.Select(item => item.ProductId).ToList();
        var products = await database.Products
            .Where(product => productIds.Contains(product.Id))
            .ToDictionaryAsync(product => product.Id);

        foreach (var (productId, quantity) in requested)
        {
            if (!products.TryGetValue(productId, out var product))
            {
                throw new OrderException($"Product {productId} does not exist.");
            }
            if (quantity > product.Stock)
            {
                throw new OrderException($"Only {product.Stock} of '{product.Name}' left in stock.");
            }
        }

        var order = new OrderRecord
        {
            CustomerName = input.CustomerName.Trim(),
            CreatedAt = DateTimeOffset.UtcNow,
            Lines = requested.Select(item =>
            {
                var product = products[item.ProductId];
                product.Stock -= item.Quantity;
                return new OrderLineRecord
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    Quantity = item.Quantity,
                    UnitPrice = product.Price,
                };
            }).ToList(),
        };

        database.Orders.Add(order);
        await database.SaveChangesAsync();
        await transaction.CommitAsync();
        return ToOrder(order);
    }

    public async Task<Order?> GetOrderAsync(int id)
    {
        var record = await database.Orders
            .AsNoTracking()
            .Include(order => order.Lines)
            .FirstOrDefaultAsync(order => order.Id == id);
        return record is null ? null : ToOrder(record);
    }

    private static Product ToProduct(ProductRecord record) =>
        new(record.Id, record.Name, record.Category, record.Price, record.Stock);

    private static Order ToOrder(OrderRecord record) => new(
        record.Id,
        record.CustomerName,
        record.Lines.Select(line => new OrderLine(
            line.ProductId,
            line.ProductName,
            line.Quantity,
            line.UnitPrice)).ToList(),
        record.CreatedAt);
}
