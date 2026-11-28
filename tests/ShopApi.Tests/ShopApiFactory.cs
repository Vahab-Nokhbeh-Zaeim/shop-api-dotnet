using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;

namespace ShopApi.Tests;

public sealed class ShopApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _databaseAnchor = new(
        "Data Source=shop-api-tests;Mode=Memory;Cache=Shared;Pooling=False");

    public ShopApiFactory()
    {
        _databaseAnchor.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Shop"] = _databaseAnchor.ConnectionString,
            }));
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _databaseAnchor.Dispose();
        }
    }
}
