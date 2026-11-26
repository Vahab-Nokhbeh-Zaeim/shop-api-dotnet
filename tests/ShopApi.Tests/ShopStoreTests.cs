using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ShopApi.Data;
using ShopApi.Models;
using ShopApi.Services;

namespace ShopApi.Tests;

public class ShopStoreTests
{
    private sealed class StoreFixture(
        SqliteConnection connection,
        ShopDbContext database,
        ShopStore store) : IAsyncDisposable
    {
        public ShopStore Store { get; } = store;

        public async ValueTask DisposeAsync()
        {
            await database.DisposeAsync();
            await connection.DisposeAsync();
        }
    }

    private static async Task<StoreFixture> CreateStoreAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<ShopDbContext>()
            .UseSqlite(connection)
            .Options;
        var database = new ShopDbContext(options);
        await database.Database.EnsureCreatedAsync();
        database.Products.AddRange(
            new ProductRecord { Name = "Mouse", Category = "Accessories", Price = 100m, Stock = 5 },
            new ProductRecord { Name = "Monitor", Category = "Displays", Price = 1000m, Stock = 1 });
        await database.SaveChangesAsync();

        return new StoreFixture(connection, database, new ShopStore(database));
    }

    [Fact]
    public async Task Filters_products_by_category_and_search()
    {
        await using var fixture = await CreateStoreAsync();

        var displays = await fixture.Store.GetProductsAsync("displays", null, 1, 20);
        var mouse = await fixture.Store.GetProductsAsync(null, "mou", 1, 20);
        var all = await fixture.Store.GetProductsAsync(null, null, 1, 20);

        Assert.Single(displays.Items);
        Assert.Single(mouse.Items);
        Assert.Equal(2, all.TotalItems);
    }

    [Fact]
    public async Task Placing_an_order_reduces_stock_and_calculates_total()
    {
        await using var fixture = await CreateStoreAsync();

        var order = await fixture.Store.PlaceOrderAsync(new OrderInput("Sara", [new(1, 2), new(2, 1)]));

        Assert.Equal(1200m, order.Total);
        Assert.Equal(3, (await fixture.Store.GetProductAsync(1))!.Stock);
        Assert.Equal(0, (await fixture.Store.GetProductAsync(2))!.Stock);
    }

    [Fact]
    public async Task Duplicate_items_are_merged_before_checking_stock()
    {
        await using var fixture = await CreateStoreAsync();

        await Assert.ThrowsAsync<OrderException>(() =>
            fixture.Store.PlaceOrderAsync(new OrderInput("Ali", [new(2, 1), new(2, 1)])));
    }

    [Fact]
    public async Task Failed_order_does_not_change_any_stock()
    {
        await using var fixture = await CreateStoreAsync();

        await Assert.ThrowsAsync<OrderException>(() =>
            fixture.Store.PlaceOrderAsync(new OrderInput("Ali", [new(1, 2), new(2, 5)])));

        Assert.Equal(5, (await fixture.Store.GetProductAsync(1))!.Stock);
        Assert.Equal(1, (await fixture.Store.GetProductAsync(2))!.Stock);
    }

    [Fact]
    public async Task Unknown_product_is_rejected()
    {
        await using var fixture = await CreateStoreAsync();

        var error = await Assert.ThrowsAsync<OrderException>(() =>
            fixture.Store.PlaceOrderAsync(new OrderInput("Ali", [new(99, 1)])));
        Assert.Contains("does not exist", error.Message);
    }
}
