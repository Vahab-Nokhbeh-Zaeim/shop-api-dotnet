using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using ShopApi.Models;

namespace ShopApi.Tests;

public class ApiTests(ShopApiFactory factory) : IClassFixture<ShopApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Health_endpoint_returns_ok()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Lists_seeded_products()
    {
        var result = await _client.GetFromJsonAsync<PagedResult<Product>>("/api/products");

        Assert.NotNull(result);
        Assert.True(result.Items.Count >= 3);
        Assert.Equal(1, result.Page);
        Assert.Equal(20, result.PageSize);
        Assert.True(result.TotalItems >= 3);
    }

    [Fact]
    public async Task Product_list_uses_page_and_page_size()
    {
        var firstPage = await _client.GetFromJsonAsync<PagedResult<Product>>("/api/products?page=1&pageSize=2");
        var secondPage = await _client.GetFromJsonAsync<PagedResult<Product>>("/api/products?page=2&pageSize=2");

        Assert.NotNull(firstPage);
        Assert.NotNull(secondPage);
        Assert.Equal(1, firstPage.Page);
        Assert.Equal(2, firstPage.PageSize);
        Assert.Equal(firstPage.TotalItems, secondPage.TotalItems);
        Assert.Equal((int)Math.Ceiling(firstPage.TotalItems / 2d), firstPage.TotalPages);
        Assert.NotEqual(firstPage.Items.Last().Id, secondPage.Items.First().Id);
    }

    [Fact]
    public async Task Product_list_rejects_invalid_paging_values()
    {
        var response = await _client.GetAsync("/api/products?page=0&pageSize=101");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Creates_and_fetches_a_product()
    {
        var response = await _client.PostAsJsonAsync("/api/products", new ProductInput("USB Hub", "Accessories", 450_000m, 20));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<Product>();
        var fetched = await _client.GetFromJsonAsync<Product>($"/api/products/{created!.Id}");
        Assert.Equal("USB Hub", fetched!.Name);
    }

    [Fact]
    public async Task Rejects_invalid_product()
    {
        var response = await _client.PostAsJsonAsync("/api/products", new ProductInput("", "Accessories", -1m, 1));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Returns_404_for_missing_product()
    {
        var response = await _client.GetAsync("/api/products/9999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Order_exceeding_stock_returns_conflict()
    {
        var response = await _client.PostAsJsonAsync("/api/orders", new OrderInput("Sara", [new(3, 500)]));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Places_an_order()
    {
        var response = await _client.PostAsJsonAsync("/api/orders", new OrderInput("Reza", [new(1, 1)]));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var order = await response.Content.ReadFromJsonAsync<Order>();
        Assert.Equal(850_000m, order!.Total);

        var fetched = await _client.GetFromJsonAsync<Order>($"/api/orders/{order.Id}");
        Assert.Equal(order.Total, fetched!.Total);
    }
}
