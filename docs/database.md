# OpenPOS Server database and setup

OpenPOS Server uses PostgreSQL through Entity Framework Core and the Npgsql provider.

## 1. Install and prepare PostgreSQL

Install PostgreSQL using its official installer or your distribution's package manager. OpenPOS does not silently install or configure a database server.

Run these statements as a PostgreSQL administrator (replace the example password):

```sql
CREATE ROLE openpos LOGIN PASSWORD 'replace-this-password';
CREATE DATABASE openpos OWNER openpos;
```

The `openpos` role should own the application database and should not be a PostgreSQL superuser.

## 2. First launch

Start OpenPOS Server interactively:

```sh
dotnet run --project src/OpenPOS.Server
```

On first launch, the terminal setup wizard asks for:

1. PostgreSQL host and port.
2. Database name and application username.
3. Database password (input is not echoed).
4. Web console port (default `8765`).

The wizard tests the connection, applies pending OpenPOS migrations, and saves the configuration encrypted at rest. It then starts the web server at `http://127.0.0.1:8765`.

The initial server binds to loopback only. LAN access is intentionally blocked until authentication and HTTPS are implemented.

On Windows, configuration is stored at `%APPDATA%\\OpenPOS\\Server\\config.dat` and protected with DPAPI for the current Windows user. See [configuration security](configuration-security.md).

For non-interactive deployments, set `OPENPOS_DATABASE` before launching. The connection string is imported into the encrypted configuration on first startup. `OPENPOS_URL` can override the default URL, but it must remain a loopback HTTP URL.

## 3. Manual migration and development

You can apply migrations manually from the repository root:

```sh
dotnet tool install --global dotnet-ef --version 10.0.0
dotnet ef database update --project src/OpenPOS.Server
```

Migrations are run by the first-run wizard and are not automatically applied on every normal server start.

## 4. Health endpoints

- `GET /health` — confirms that the process is responding.
- `GET /health/ready` — checks PostgreSQL connectivity.
- `GET /api/v1` — returns API metadata.

## 5. Product and category API

All endpoints are currently unauthenticated and must only be used through the local loopback server.

### Categories

- `GET /api/v1/categories` — list categories.
- `GET /api/v1/categories/{id}` — get one category.
- `POST /api/v1/categories` — create a category.
- `PUT /api/v1/categories/{id}` — update a category.
- `DELETE /api/v1/categories/{id}` — delete a category. Products in it remain and have their category cleared.

Example category request:

```json
{
  "name": "Beverages",
  "description": "Drinks and bottled water"
}
```

### Products

- `GET /api/v1/products` — list active products.
- `GET /api/v1/products?search=water` — search name, SKU or barcode.
- `GET /api/v1/products?includeInactive=true` — include archived products.
- `GET /api/v1/products/{id}` — get one product.
- `POST /api/v1/products` — create a product.
- `PUT /api/v1/products/{id}` — update a product.
- `DELETE /api/v1/products/{id}` — archive a product (not a physical delete).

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

Money and tax values are stored as fixed-precision PostgreSQL numeric columns, not floating-point values. SKU and non-null barcode values must be unique.

## Current implementation boundary

The server now has encrypted first-run configuration, PostgreSQL migration bootstrap, health checks, and product/category management. It is not yet a production-ready POS backend: cashier authentication, register pairing, shifts, sales, sale lines, payments, stock movements, audit trails, fiscalization, and offline synchronization still need implementation. Do not expose it to an untrusted network.
