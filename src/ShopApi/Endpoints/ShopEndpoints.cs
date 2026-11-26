using ShopApi.Models;
using ShopApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace ShopApi.Endpoints;

public static class ShopEndpoints
{
    public static void MapShopEndpoints(this IEndpointRouteBuilder app)
    {
        var products = app.MapGroup("/api/products").WithTags("Products");

        products.MapGet("/", async Task<IResult> (
            ShopStore store,
            [FromQuery] string? category,
            [FromQuery] string? search,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20) =>
        {
            var errors = new Dictionary<string, string[]>();
            if (page < 1)
            {
                errors["page"] = ["Page must be at least 1."];
            }
            if (pageSize is < 1 or > 100)
            {
                errors["pageSize"] = ["Page size must be between 1 and 100."];
            }
            if (errors.Count > 0)
            {
                return Results.ValidationProblem(errors);
            }

            return Results.Ok(await store.GetProductsAsync(category, search, page, pageSize));
        });

        products.MapGet("/{id:int}", async Task<IResult> (ShopStore store, int id) =>
            await store.GetProductAsync(id) is { } product ? Results.Ok(product) : Results.NotFound());

        products.MapPost("/", async Task<IResult> (ShopStore store, ProductInput input) =>
        {
            if (Validate(input) is { } errors)
            {
                return Results.ValidationProblem(errors);
            }
            var product = await store.AddAsync(input);
            return Results.Created($"/api/products/{product.Id}", product);
        });

        products.MapPut("/{id:int}", async Task<IResult> (ShopStore store, int id, ProductInput input) =>
        {
            if (Validate(input) is { } errors)
            {
                return Results.ValidationProblem(errors);
            }
            return await store.UpdateAsync(id, input) is { } product ? Results.Ok(product) : Results.NotFound();
        });

        products.MapDelete("/{id:int}", async Task<IResult> (ShopStore store, int id) =>
            await store.DeleteAsync(id) ? Results.NoContent() : Results.NotFound());

        var orders = app.MapGroup("/api/orders").WithTags("Orders");

        orders.MapPost("/", async Task<IResult> (ShopStore store, OrderInput input) =>
        {
            if (Validate(input) is { } errors)
            {
                return Results.ValidationProblem(errors);
            }
            try
            {
                var order = await store.PlaceOrderAsync(input);
                return Results.Created($"/api/orders/{order.Id}", order);
            }
            catch (OrderException error)
            {
                return Results.Problem(error.Message, statusCode: StatusCodes.Status409Conflict);
            }
        });

        orders.MapGet("/{id:int}", async Task<IResult> (ShopStore store, int id) =>
            await store.GetOrderAsync(id) is { } order ? Results.Ok(order) : Results.NotFound());
    }

    private static Dictionary<string, string[]>? Validate(ProductInput input)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(input.Name))
        {
            errors["name"] = ["Name is required."];
        }
        if (string.IsNullOrWhiteSpace(input.Category))
        {
            errors["category"] = ["Category is required."];
        }
        if (input.Price <= 0)
        {
            errors["price"] = ["Price must be greater than zero."];
        }
        if (input.Stock < 0)
        {
            errors["stock"] = ["Stock cannot be negative."];
        }
        return errors.Count > 0 ? errors : null;
    }

    private static Dictionary<string, string[]>? Validate(OrderInput input)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(input.CustomerName))
        {
            errors["customerName"] = ["Customer name is required."];
        }
        if (input.Items is null || input.Items.Count == 0)
        {
            errors["items"] = ["An order needs at least one item."];
        }
        else if (input.Items.Any(item => item.Quantity < 1))
        {
            errors["items"] = ["Every item needs a quantity of at least 1."];
        }
        return errors.Count > 0 ? errors : null;
    }
}
