# OpenPOS

An open-source, cross-platform point-of-sale ecosystem for retail environments.

OpenPOS is designed around three independently deployable components:

- **OpenPOS Server** — central API, database access, authentication, synchronization and audit services.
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

## Planned architecture

| Component | Planned implementation |
| --- | --- |
| Server | C# / ASP.NET Core |
| Desktop applications | Avalonia UI |
| Central database | PostgreSQL |
| Local register database | SQLite |
| API | REST + WebSockets |
| Hardware integration | Pluggable device adapters (ESC/POS, barcode scanners, cash drawers) |

## Repository layout

```
src/
  OpenPOS.Server/
  OpenPOS.Register/
  OpenPOS.Terminal/
docs/
```

## Database setup

See [docs/database.md](docs/database.md) for PostgreSQL configuration, migrations, and the initial product/category API.

## Server configuration security

See [docs/configuration-security.md](docs/configuration-security.md) for encrypted per-user configuration storage and platform-specific protection.

## Development status

**Early development.** The repository is being initialized. Hardware integrations, payment-provider integrations, fiscalization and production deployment are not yet implemented.

## License

OpenPOS is licensed under the MIT License. See [LICENSE](LICENSE).
