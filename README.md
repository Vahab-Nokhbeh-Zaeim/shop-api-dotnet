# Shop API (.NET)

A REST API for a small online store, built with **ASP.NET Core Minimal APIs on .NET 10**. It manages a product catalog and places orders with stock validation, and ships with unit and integration tests.

![tests](https://github.com/Vahab-Nokhbeh-Zaeim/shop-api-dotnet/actions/workflows/tests.yml/badge.svg)

## Features

- Product CRUD with filtering by category and search by name
- Product list pagination with `page` and `pageSize` (up to 100 per page)
- Orders with **all-or-nothing stock checks**: either every item is reserved or nothing changes
- Duplicate order lines are merged before checking stock
- Input validation with `ValidationProblem` responses and RFC 7807 problem details
- SQLite persistence through Entity Framework Core for products, orders and order lines
- EF Core migrations create and evolve the SQLite schema
- Existing databases created by the earlier EF Core startup flow are adopted without dropping product or order data
- Initial sample products are inserted by the first migration
- OpenAPI document generated at `/openapi/v1.json`
- 15 unit and integration tests (xUnit + `WebApplicationFactory`)

## Endpoints

| Method | Path | Description |
|---|---|---|
| `GET` | `/health` | Health check |
| `GET` | `/api/products?category=&search=&page=1&pageSize=20` | Filtered, paginated products and page metadata |
| `GET` | `/api/products/{id}` | Get a product |
| `POST` | `/api/products` | Create a product |
| `PUT` | `/api/products/{id}` | Update a product |
| `DELETE` | `/api/products/{id}` | Delete a product |
| `POST` | `/api/orders` | Place an order (`409 Conflict` if stock is not enough) |
| `GET` | `/api/orders/{id}` | Get an order |

### Example

```bash
curl -X POST http://localhost:5000/api/orders \
  -H "Content-Type: application/json" \
  -d '{"customerName": "Sara", "items": [{"productId": 1, "quantity": 2}]}'
```

```json
{
  "id": 1,
  "customerName": "Sara",
  "lines": [{ "productId": 1, "productName": "Wireless Mouse", "quantity": 2, "unitPrice": 850000, "lineTotal": 1700000 }],
  "total": 1700000
}
```

## Getting Started

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
git clone https://github.com/Vahab-Nokhbeh-Zaeim/shop-api-dotnet.git
cd shop-api-dotnet
dotnet run --project src/ShopApi
```

On first start, EF Core applies the checked-in migrations to create `src/ShopApi/shop.db` and insert sample products. Databases created by the earlier `EnsureCreated` startup flow are adopted without deleting their existing products, stock, or orders. The SQLite file is local and git-ignored, so data survives application restarts on the same machine. To use another database file, edit `ConnectionStrings:Shop` in `src/ShopApi/appsettings.json`.

To restore the pinned Entity Framework CLI and create a later migration:

```bash
dotnet tool restore
dotnet tool run dotnet-ef migrations add MigrationName --project src/ShopApi --startup-project src/ShopApi --output-dir Data/Migrations
```

### Product pagination

`GET /api/products` defaults to page 1 with 20 products. Use `page` and `pageSize` to select another slice; `pageSize` must be between 1 and 100. The response includes the selected items and the total number of matching products:

```bash
curl "http://localhost:5000/api/products?category=Accessories&page=1&pageSize=10"
```

```json
{
  "items": [
    { "id": 1, "name": "Wireless Mouse", "category": "Accessories", "price": 850000, "stock": 12 }
  ],
  "page": 1,
  "pageSize": 10,
  "totalItems": 2,
  "totalPages": 1
}
```

## Running Tests

```bash
dotnet test
```

The test suite includes integration coverage for the paginated API and for adopting an existing SQLite database while preserving its data.

## Project Structure

```
src/ShopApi/
  Data/         ShopDbContext and SQLite entity records
  Models/       Records for products, orders and request bodies
  Services/     ShopStore: EF Core queries and order logic
  Endpoints/    Minimal API route groups and validation
  Program.cs    App setup, OpenAPI and seed data
tests/ShopApi.Tests/
  ShopStoreTests.cs   Unit tests for business rules
  ApiTests.cs         Integration tests over HTTP
```

## License

[MIT](LICENSE) © Vahab Nokhbeh Zaeim
