# OpenPOS

An open-source, cross-platform point-of-sale ecosystem for retail environments.

## Components

- **OpenPOS Server** — ASP.NET Core API and PostgreSQL database.
- **OpenPOS Register** — cashier workstation.
- **OpenPOS Terminal** — back-office administration workstation.
- **OpenPOS Self-Checkout** — Windows and Android tablet app with local server discovery and manual server address entry.

The visual direction takes inspiration from the speed and practicality of classic supermarket tills, without copying proprietary retailer software or branding.

## Current server capabilities

- Encrypted first-run PostgreSQL configuration and automatic migrations.
- JWT bearer authentication, PBKDF2 password hashing and initial administrator bootstrap.
- Store, staff user and register provisioning APIs.
- Register pairing-token issuance and claim endpoint.
- Cash shift opening and closing with expected-cash variance.
- Sales with product snapshots, quantities, tax calculation, cash tender and change calculation.
- Product and category CRUD endpoints.

## Self-checkout discovery

The self-checkout client checks localhost and nearby IPv4 subnets for an OpenPOS server on TCP/HTTP port 8765. It also accepts a manual address such as 192.168.1.20:8765, pos.example.net:8765, or https://pos.example.net/store-a.

If discovery fails, it displays that manual registration is required. Discovery only confirms server reachability; device pairing still requires a registration token created by an administrator.

## First launch

Run OpenPOS Server interactively. The setup wizard connects to an existing PostgreSQL installation, applies migrations and stores settings encrypted at rest. It can bind to localhost or, with explicit opt-in, a trusted LAN.

**LAN mode currently uses HTTP.** It is intended only for an isolated, trusted development/store network. Do not expose it to the public internet or send credentials over an untrusted network. HTTPS, certificate provisioning and hardened device pairing are required before production deployment.

After first launch, create the initial administrator through POST /api/v1/auth/bootstrap, then sign in through POST /api/v1/auth/login.

See docs/database.md for database setup and API details.

## Build artifacts

GitHub Actions workflow OpenPOS desktop and Android builds publishes a Windows x64 self-checkout executable, Windows x64 server executable and Android self-checkout APK. Artifacts are attached to the workflow run, not yet published as a signed public release.

## Architecture

| Layer | Technology |
|---|---|
| Server | .NET 10 / ASP.NET Core |
| Desktop and tablet UI | Avalonia UI |
| Database | PostgreSQL |
| Authentication | JWT bearer + PBKDF2 |
| License | MIT |

## Not production-ready yet

The current revision is an early functional backend foundation, not a complete certified retail system. Card-terminal integration, fiscalization, refunds/voids, stock movements, audit trail, offline register synchronization, robust device identity/rotation, HTTPS, and end-to-end tests remain outstanding. Do not use it to process real customer payments.

## License

MIT. See LICENSE.
