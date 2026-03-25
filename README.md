# NFCPay (MVP) — NFC + QR fare payments

NFCPay is an MVP backend for **driver-requested** fares and **passenger-confirmed** payments initiated via **NFC tap** (when supported) with **QR/deeplink fallback**.

## What this MVP is (and is not)

- **Initiation only over NFC/QR**: the payload is a **signed short-lived token** (no PAN/card/EMV data).
- **Settlement via backend only**: authorization, replay/idempotency controls, and all money movement happen on the server.
- **Closed-loop wallet**: balances are derived from an **immutable double-entry ledger** (pilot assumes preloaded/test balances).
- **Not included (yet)**: PSP top-ups/payouts, production auth (JWT), disputes/chargebacks, full device attestation, full compliance program.

## Architecture docs and diagrams

- **Architecture**: `docs/ARCHITECTURE.md`
- **Sequence diagrams**: `docs/DIAGRAMS.md`
- **Example OpenAPI**: `openapi/openapi.yaml`

## Repo layout

- **`src/NFCPay.Domain`**: entities/value objects + invariants (ledger, intents, attempts, sessions).
- **`src/NFCPay.Application`**: use-cases + abstractions (`PaymentService`, signer, replay/idempotency interfaces).
- **`src/NFCPay.Infrastructure`**: EF Core persistence + in-memory stores (replay/idempotency) + repository implementations.
- **`src/NFCPay.Api`**: ASP.NET Core Minimal API, rate limiting, correlation IDs, logging, health endpoints, webhook stubs.
- **`tests/NFCPay.UnitTests`**: unit tests for signing, replay, ledger invariants, idempotent execution.
- **`migrations/001_init.sql`**: reference PostgreSQL schema and indexes/constraints.

## Running locally

### Prereqs

- .NET SDK (this repo targets **`net10.0`**)

### Start the API

From the repo root:

```bash
dotnet run --project src/NFCPay.Api
```

The API exposes OpenAPI in development builds.

### Postgres (optional)

By default, the API will use a lightweight in-memory database if no connection string is provided. To use PostgreSQL, set:

- `ConnectionStrings__Postgres`

Example:

```bash
export ConnectionStrings__Postgres="Host=localhost;Port=5432;Database=nfcpay;Username=postgres;Password=postgres"
dotnet run --project src/NFCPay.Api
```

Apply the reference schema:

```bash
psql "$ConnectionStrings__Postgres" -f migrations/001_init.sql
```

## API quickstart (MVP auth stub)

This MVP uses a **header-based auth stub**:

- `X-User-Id`: UUID identifying the caller
- `X-Role`: `driver` or `passenger`

### Create intent (driver)

- Endpoint: `POST /v1/payment-intents`
- Headers: `X-User-Id`, `X-Role: driver`

### Resolve intent (passenger)

- Endpoint: `POST /v1/payment-intents/resolve`

### Execute payment (passenger, idempotent)

- Endpoint: `POST /v1/payment-attempts`
- Headers: `X-User-Id`, `X-Role: passenger`, **`Idempotency-Key`**

## Security checklist (MVP baseline)

- **No raw payment credentials** in NFC/QR payloads or logs.
- **Signed short-lived tokens** with expiry and key id (`kid`).
- **Replay prevention**: nonce marked-used for execution (single-use semantics).
- **Idempotency**: `Idempotency-Key` required on execution; cached responses returned on retries.
- **Rate limiting** on resolve/execute endpoints.
- **Device binding model**: device id is recorded/bound (attestation can be added later).
- **Auditability** via immutable ledger and structured logs with correlation IDs.

## NFC platform notes

- **Android** supports richer NFC modes; “tap-to-receive-token” flows are more broadly possible.
- **iOS** has more restrictive NFC capabilities; **QR/deeplink fallback is required** for reliable cross-platform MVP.

## Rollout plan (suggested)

- Pilot with limited users, limited balances, strict caps on amounts/velocity.
- Expand after adding: real auth (JWT), device attestation, improved risk rules, operational tooling, and external settlement adapters.

## Future roadmap

- PSP **top-ups** (cash-in) and merchant **payouts** (cash-out) via adapters + webhooks + outbox worker.
- Key rotation and KMS/HSM-backed signing (asymmetric option).
- Stronger risk engine: velocity rules, anomaly detection, geo/device signals.
- Expanded refund/dispute tooling and reporting.

