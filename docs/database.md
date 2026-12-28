# Server database setup

OpenPOS Server uses PostgreSQL through Entity Framework Core and the Npgsql provider.

## 1. Create a database and role

Run these statements as a PostgreSQL administrator (change the password before using this outside a local development machine):

```sql
CREATE ROLE openpos LOGIN PASSWORD 'replace-this-password';
CREATE DATABASE openpos OWNER openpos;
```

## 2. Configure the connection

Set the `OPENPOS_DATABASE` environment variable:

```text
Host=localhost;Port=5432;Database=openpos;Username=openpos;Password=replace-this-password
```

Alternatively, set `ConnectionStrings:OpenPOS` in the ASP.NET Core configuration system. Do not commit real credentials to Git.

## 3. Apply the schema

From the repository root:

```sh
dotnet tool install --global dotnet-ef --version 10.0.0
dotnet ef database update --project src/OpenPOS.Server
```

The initial migration creates the `categories` and `products` tables and their unique/search indexes. Migrations are deliberately not run automatically at server startup; deploy schema changes as an explicit operational step.

## 4. Start and check the server

```sh
dotnet run --project src/OpenPOS.Server
```

- `GET /health` checks that the process is responding.
- `GET /health/ready` checks that PostgreSQL can be reached.
- `GET /api/v1/categories` lists categories.
- `POST /api/v1/categories` creates a category.
- `GET /api/v1/products` lists active products. Use `?search=...` to search by name, SKU or barcode.
- `GET /api/v1/products/{id}` gets one product.
- `POST /api/v1/products` creates a product.

Example product request:

```json
{
  "sku": "DRINK-001",
  "name": "Still Water 500 ml",
  "description": "500 ml bottle",
  "barcode": "5900000000001",
  "unitPrice": 1.99,
  "taxRate": 23.00,
  "categoryId": null
}
```

Money and tax values are stored as fixed-precision PostgreSQL numeric columns, not floating-point values.

## Current scope

This is the first persistence slice, not the complete retail schema. Product/category read and create operations are implemented. Register identity, cashier accounts, shifts, sales, sale lines, payments, stock movements, audit records, authentication and offline synchronization still need their own models, migrations and API workflows. Do not expose this development API to an untrusted network yet.
