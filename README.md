# Shop API (.NET)

A REST API for a small online store, built with **ASP.NET Core Minimal APIs on .NET 10**. It manages a product catalog and places orders with stock validation, and ships with unit and integration tests.

![tests](https://github.com/Vahab-Nokhbeh-Zaeim/shop-api-dotnet/actions/workflows/tests.yml/badge.svg)

## Features

- Product CRUD with filtering by category and search by name
- Orders with **all-or-nothing stock checks**: either every item is reserved or nothing changes
- Duplicate order lines are merged before checking stock
- Input validation with `ValidationProblem` responses and RFC 7807 problem details
- Thread-safe in-memory store, easy to swap for a database
- OpenAPI document generated at `/openapi/v1.json`
- 12 unit and integration tests (xUnit + `WebApplicationFactory`)

## Endpoints

| Method | Path | Description |
|---|---|---|
| `GET` | `/health` | Health check |
| `GET` | `/api/products?category=&search=` | List products |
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
  "id": 1001,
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

## Running Tests

```bash
dotnet test
```

## Project Structure

```
src/ShopApi/
  Models/       Records for products, orders and request bodies
  Services/     ShopStore: in-memory data and order logic
  Endpoints/    Minimal API route groups and validation
  Program.cs    App setup, OpenAPI and seed data
tests/ShopApi.Tests/
  ShopStoreTests.cs   Unit tests for business rules
  ApiTests.cs         Integration tests over HTTP
```

## License

[MIT](LICENSE) © Vahab Nokhbeh Zaeim
