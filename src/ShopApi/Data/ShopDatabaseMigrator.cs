using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Data.Common;

namespace ShopApi.Data;

public static class ShopDatabaseMigrator
{
    private static readonly (string Table, string[] Columns)[] LegacyTables =
    [
        ("products", ["Id", "Name", "Category", "Price", "Stock"]),
        ("orders", ["Id", "CustomerName", "CreatedAt"]),
        ("order_lines", ["Id", "OrderId", "ProductId", "ProductName", "Quantity", "UnitPrice"]),
    ];

    /// <summary>Applies migrations, adopting the original EnsureCreated schema without dropping user data.</summary>
    public static async Task MigrateAsync(ShopDbContext database)
    {
        await AdoptLegacyEnsureCreatedDatabaseAsync(database);
        await database.Database.MigrateAsync();
    }

    private static async Task AdoptLegacyEnsureCreatedDatabaseAsync(ShopDbContext database)
    {
        var connection = database.Database.GetDbConnection();
        var shouldClose = connection.State != ConnectionState.Open;
        if (shouldClose)
        {
            await connection.OpenAsync();
        }

        try
        {
            if (await TableExistsAsync(connection, "__EFMigrationsHistory"))
            {
                return;
            }

            foreach (var (table, columns) in LegacyTables)
            {
                if (!await HasColumnsAsync(connection, table, columns))
                {
                    return;
                }
            }

            var initialMigration = database.Database.GetMigrations().FirstOrDefault();
            if (initialMigration is null)
            {
                return;
            }

            await using var command = connection.CreateCommand();
            command.CommandText = """
                CREATE TABLE "__EFMigrationsHistory" (
                    "MigrationId" TEXT NOT NULL CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY,
                    "ProductVersion" TEXT NOT NULL
                );
                INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
                VALUES ($migrationId, $productVersion);
                CREATE INDEX IF NOT EXISTS "IX_products_Category" ON "products" ("Category");
                CREATE INDEX IF NOT EXISTS "IX_order_lines_OrderId" ON "order_lines" ("OrderId");
                """;
            command.Parameters.Add(CreateParameter(command, "$migrationId", initialMigration));
            command.Parameters.Add(CreateParameter(
                command,
                "$productVersion",
                typeof(DbContext).Assembly.GetName().Version?.ToString(3) ?? "10.0.14"));
            await command.ExecuteNonQueryAsync();
        }
        finally
        {
            if (shouldClose)
            {
                await connection.CloseAsync();
            }
        }
    }

    private static async Task<bool> TableExistsAsync(DbConnection connection, string table)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT 1 FROM sqlite_master WHERE type = 'table' AND name = $table LIMIT 1";
        command.Parameters.Add(CreateParameter(command, "$table", table));
        return await command.ExecuteScalarAsync() is not null;
    }

    private static async Task<bool> HasColumnsAsync(DbConnection connection, string table, string[] requiredColumns)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = $"PRAGMA table_info(\"{table}\")";
        await using var reader = await command.ExecuteReaderAsync();
        var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        while (await reader.ReadAsync())
        {
            columns.Add(reader.GetString(1));
        }

        return requiredColumns.All(columns.Contains);
    }

    private static DbParameter CreateParameter(DbCommand command, string name, object value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        return parameter;
    }
}
