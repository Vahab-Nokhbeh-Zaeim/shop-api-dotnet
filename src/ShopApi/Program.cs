using ShopApi.Endpoints;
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
    await ShopDatabaseMigrator.MigrateAsync(database);
}

app.UseExceptionHandler();
app.MapOpenApi();

app.MapGet("/", () => Results.Redirect("/openapi/v1.json")).ExcludeFromDescription();
app.MapGet("/health", () => Results.Ok(new { status = "ok" })).WithTags("Health");
app.MapShopEndpoints();

app.Run();

public partial class Program;
