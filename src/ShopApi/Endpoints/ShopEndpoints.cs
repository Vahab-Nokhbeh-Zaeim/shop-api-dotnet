using ShopApi.Models;
using ShopApi.Services;

namespace ShopApi.Endpoints;

public static class ShopEndpoints
{
    public static void MapShopEndpoints(this IEndpointRouteBuilder app)
    {
        var products = app.MapGroup("/api/products").WithTags("Products");

        products.MapGet("/", (ShopStore store, string? category, string? search) =>
            Results.Ok(store.GetProducts(category, search)));

        products.MapGet("/{id:int}", (ShopStore store, int id) =>
            store.GetProduct(id) is { } product ? Results.Ok(product) : Results.NotFound());

        products.MapPost("/", (ShopStore store, ProductInput input) =>
        {
            if (Validate(input) is { } errors)
            {
                return Results.ValidationProblem(errors);
            }
            var product = store.Add(input);
            return Results.Created($"/api/products/{product.Id}", product);
        });

        products.MapPut("/{id:int}", (ShopStore store, int id, ProductInput input) =>
        {
            if (Validate(input) is { } errors)
            {
                return Results.ValidationProblem(errors);
            }
            return store.Update(id, input) is { } product ? Results.Ok(product) : Results.NotFound();
        });

        products.MapDelete("/{id:int}", (ShopStore store, int id) =>
            store.Delete(id) ? Results.NoContent() : Results.NotFound());

        var orders = app.MapGroup("/api/orders").WithTags("Orders");

        orders.MapPost("/", (ShopStore store, OrderInput input) =>
        {
            if (Validate(input) is { } errors)
            {
                return Results.ValidationProblem(errors);
            }
            try
            {
                var order = store.PlaceOrder(input);
                return Results.Created($"/api/orders/{order.Id}", order);
            }
            catch (OrderException error)
            {
                return Results.Problem(error.Message, statusCode: StatusCodes.Status409Conflict);
            }
        });

        orders.MapGet("/{id:int}", (ShopStore store, int id) =>
            store.GetOrder(id) is { } order ? Results.Ok(order) : Results.NotFound());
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
