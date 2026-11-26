using ShopApi.Endpoints;
using ShopApi.Models;
using ShopApi.Services;
using ShopApi.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
var connectionString = new SqliteConnectionStringBuilder(
    builder.Configuration.GetConnectionString("Shop") ?? "Data Source=shop.db");
if (connectionString.DataSource is not ("" or ":memory:") && !Path.IsPathRooted(connectionString.DataSource))
{
    connectionString.DataSource = Path.GetFullPath(connectionString.DataSource, builder.Environment.ContentRootPath);
}
builder.Services.AddDbContext<ShopDbContext>(options => options.UseSqlite(connectionString.ToString()));
builder.Services.AddScoped<ShopStore>();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var database = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
    var databaseCreated = await database.Database.EnsureCreatedAsync();

    if (databaseCreated)
    {
        database.Products.AddRange(
            new ProductRecord { Name = "Wireless Mouse", Category = "Accessories", Price = 850_000m, Stock = 12 },
            new ProductRecord { Name = "Mechanical Keyboard", Category = "Accessories", Price = 3_200_000m, Stock = 5 },
            new ProductRecord { Name = "27-inch Monitor", Category = "Displays", Price = 14_500_000m, Stock = 3 });
        await database.SaveChangesAsync();
    }
}

app.UseExceptionHandler();
app.MapOpenApi();

app.MapGet("/", () => Results.Redirect("/openapi/v1.json")).ExcludeFromDescription();
app.MapGet("/health", () => Results.Ok(new { status = "ok" })).WithTags("Health");
app.MapShopEndpoints();

app.Run();

public partial class Program;
