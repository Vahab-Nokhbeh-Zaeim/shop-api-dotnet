using ShopApi.Models;
using ShopApi.Services;

namespace ShopApi.Tests;

public class ShopStoreTests
{
    private static ShopStore CreateStore() => new(
    [
        new ProductInput("Mouse", "Accessories", 100m, 5),
        new ProductInput("Monitor", "Displays", 1000m, 1),
    ]);

    [Fact]
    public void Filters_products_by_category_and_search()
    {
        var store = CreateStore();

        Assert.Single(store.GetProducts(category: "displays"));
        Assert.Single(store.GetProducts(search: "mou"));
        Assert.Equal(2, store.GetProducts().Count);
    }

    [Fact]
    public void Placing_an_order_reduces_stock_and_calculates_total()
    {
        var store = CreateStore();

        var order = store.PlaceOrder(new OrderInput("Sara", [new(1, 2), new(2, 1)]));

        Assert.Equal(1200m, order.Total);
        Assert.Equal(3, store.GetProduct(1)!.Stock);
        Assert.Equal(0, store.GetProduct(2)!.Stock);
    }

    [Fact]
    public void Duplicate_items_are_merged_before_checking_stock()
    {
        var store = CreateStore();

        Assert.Throws<OrderException>(() => store.PlaceOrder(new OrderInput("Ali", [new(2, 1), new(2, 1)])));
    }

    [Fact]
    public void Failed_order_does_not_change_any_stock()
    {
        var store = CreateStore();

        Assert.Throws<OrderException>(() => store.PlaceOrder(new OrderInput("Ali", [new(1, 2), new(2, 5)])));

        Assert.Equal(5, store.GetProduct(1)!.Stock);
        Assert.Equal(1, store.GetProduct(2)!.Stock);
    }

    [Fact]
    public void Unknown_product_is_rejected()
    {
        var store = CreateStore();

        var error = Assert.Throws<OrderException>(() => store.PlaceOrder(new OrderInput("Ali", [new(99, 1)])));
        Assert.Contains("does not exist", error.Message);
    }
}
