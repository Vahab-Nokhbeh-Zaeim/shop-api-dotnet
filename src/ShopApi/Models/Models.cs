namespace ShopApi.Models;

public record Product(int Id, string Name, string Category, decimal Price, int Stock);

public record ProductInput(string Name, string Category, decimal Price, int Stock);

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalItems, int TotalPages);

public record OrderLine(int ProductId, string ProductName, int Quantity, decimal UnitPrice)
{
    public decimal LineTotal => UnitPrice * Quantity;
}

public record Order(int Id, string CustomerName, IReadOnlyList<OrderLine> Lines, DateTimeOffset CreatedAt)
{
    public decimal Total => Lines.Sum(line => line.LineTotal);
}

public record OrderItemInput(int ProductId, int Quantity);

public record OrderInput(string CustomerName, IReadOnlyList<OrderItemInput> Items);
