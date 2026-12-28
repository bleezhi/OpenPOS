# OpenPOS

An open-source, cross-platform point-of-sale ecosystem for retail environments.

OpenPOS is designed around three independently deployable components:

- **OpenPOS Server** — central API, database access, synchronization and audit services.
- **OpenPOS Register** — cashier-facing checkout application for scanning items, taking payments and managing cash drawers.
- **OpenPOS Terminal** — back-office application for products, prices, stock, users, registers, shifts and reports.

The target platforms are Windows and Linux.

## Design goals

- A fast, keyboard-first checkout workflow inspired by the practical ergonomics of classic supermarket tills.
- Distinct Register and Terminal applications with a consistent visual language.
- Resilient register operation during temporary network outages, with safe transaction synchronization.
- Support for barcode scanners, receipt printers and cash drawers, including both automatic drawer triggering and manual cash-drawer workflows.
- Auditable transactions, refunds, voids, shift openings/closings and cash movements.
- No dependency on Tesco, Lidl, Carrefour or any other retailer's proprietary software, assets or branding.

## Architecture

| Component | Implementation |
| --- | --- |
| Server | C# / ASP.NET Core 10 |
| Desktop applications | Avalonia UI |
| Central database | PostgreSQL |
| Local register database | SQLite (planned) |
| API | REST; WebSockets planned |
| Hardware integration | Pluggable device adapters (planned) |

## Repository layout

```
src/
  OpenPOS.Server/
  OpenPOS.Register/
  OpenPOS.Terminal/
docs/
```

## Getting started

See [docs/database.md](docs/database.md) for PostgreSQL preparation, first-run setup, migrations, health checks, and catalog API examples.

OpenPOS Server's first launch includes an interactive terminal wizard. It tests PostgreSQL connectivity, applies migrations, and stores its configuration encrypted at rest. On Windows, configuration is protected using DPAPI for the current user.

See [docs/configuration-security.md](docs/configuration-security.md) for the configuration storage design.

## Current development status

**Early development — not production-ready.**

Implemented in the server:
- First-run PostgreSQL setup wizard.
- Encrypted per-user server configuration.
- Initial PostgreSQL schema and migration bootstrap.
- Health and readiness endpoints.
- Product and category create, read, update, and archive/delete API operations.
- Localhost-only binding while authentication is not yet available.

Still to implement:
- Administrator and cashier authentication/authorization.
- Register provisioning and device pairing.
- Shifts, sales, sale lines, refunds and payment records.
- Inventory and stock movements.
- Audit log, synchronization protocol and offline conflict handling.
- Payment-terminal integrations, fiscalization and hardware adapters.

Do not expose the current development API to an untrusted network.

## License

OpenPOS is licensed under the MIT License. See [LICENSE](LICENSE).
