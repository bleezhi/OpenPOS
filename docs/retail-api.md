# OpenPOS retail API (development)

All endpoints use JSON. Except for health checks, login and initial administrator bootstrap, API operations require an `Authorization: Bearer <token>` header.

## First administrator and login

- `POST /api/v1/auth/bootstrap` — creates the first administrator only. It accepts requests from localhost only.
- `POST /api/v1/auth/login` — returns an eight-hour JWT access token.

Example bootstrap body: `{ "username": "admin", "password": "use-a-long-unique-password" }`.

The initial bootstrap request must be made on the server machine, for example with curl to `http://127.0.0.1:8765/api/v1/auth/bootstrap`. The endpoint permanently closes after the first account is created.

## Stores, users and registers

Admin role required:

- `POST /api/v1/admin/stores` — create a store (`code`, `name`, optional `address`).
- `GET /api/v1/admin/stores` — list stores.
- `POST /api/v1/admin/users` — create an admin, manager or cashier account (`username`, `password`, `role`). Password must be at least 12 characters.
- `POST /api/v1/admin/registers` — create a register or self-checkout (`storeId`, `code`, `name`, `deviceType`). The response includes a one-time registration token; save it securely.
- `GET /api/v1/admin/registers` — list register devices.

A device claims its registration token once using `POST /api/v1/registers/claim` with `registerId` and `registrationToken`. The token hash is cleared after a successful claim.

## Shifts and sales

- `POST /api/v1/shifts/open` — opens a shift for the signed-in cashier and selected register. Body: `registerId`, `openingFloat`.
- `POST /api/v1/shifts/{id}/close` — closes a shift. Body: `countedCash`. The response includes expected cash and variance.
- `POST /api/v1/sales` — creates a sale for an open shift. Body: `shiftId`, `lines` (productId and quantity), `paymentMethod` (`cash`, `card` or `other`), and `amountTendered`.
- `GET /api/v1/shifts/{id}/sales` — lists shift sales and lines.

Prices and tax are copied from the server's product catalog at sale time. Amounts use decimal arithmetic. Cash sales calculate change. The `card` and `other` values are accounting placeholders only: no payment-terminal integration or proof of settlement is performed.

## Self-checkout discovery

The tablet/desktop self-checkout client probes localhost and nearby IPv4 addresses on port 8765, then checks `/health/ready`. Manual server URLs may include a host and port or a reverse-proxy path, e.g. `https://pos.example.net/store-a`.

Discovery confirms reachability only. Device pairing needs the register ID and one-time token supplied by an administrator. The self-checkout client accepts the register ID and one-time token and posts them to the claim endpoint. The token is invalidated after successful pairing.

## Security and production boundary

The optional LAN listener is HTTP-only and intended solely for a trusted isolated network. It is not safe for public networks. Configure HTTPS and certificate trust before real deployment. Additional work remains for rate limiting, refresh/revocation, cashier PIN workflows, audit events, payment gateway settlement, refunds, fiscalization, inventory, offline sync, and end-to-end testing.
