using ShopApi.Endpoints;
using ShopApi.Models;
using ShopApi.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddSingleton(new ShopStore(
[
    new ProductInput("Wireless Mouse", "Accessories", 850_000m, 12),
    new ProductInput("Mechanical Keyboard", "Accessories", 3_200_000m, 5),
    new ProductInput("27-inch Monitor", "Displays", 14_500_000m, 3),
]));

var app = builder.Build();

app.UseExceptionHandler();
app.MapOpenApi();

app.MapGet("/", () => Results.Redirect("/openapi/v1.json")).ExcludeFromDescription();
app.MapGet("/health", () => Results.Ok(new { status = "ok" })).WithTags("Health");
app.MapShopEndpoints();

app.Run();

public partial class Program;
