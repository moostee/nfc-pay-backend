# NFCPay MVP Architecture (NFC + QR fare payments)

## Executive summary
NFCPay is a **mobile-to-mobile** fare payment experience where:
- The **driver** creates a fare request (a `PaymentIntent`).
- The **passenger** initiates via **NFC tap** (when possible) or **QR/deeplink fallback**.
- The passenger **confirms** in-app.
- The backend executes settlement using a **closed-loop wallet** and an **immutable ledger**.

NFC is used strictly as a **proximity transport** to share a **short-lived signed intent token**. **All authorization and money movement occurs via backend APIs**.

## Goals and constraints
- **Minimal UX**: Driver enters amount → Passenger taps/scans → Passenger confirms → Receipt.
- **NFC for initiation**: NFC payload is a signed reference/token; **never raw card data**.
- **Server-side settlement**: backend validates token + runs risk checks + creates ledger entries atomically.
- **Closed-loop wallet (MVP)**: user balances are assumed preloaded/test for pilot; no external top-up rails.
- **Future-ready**: design seams for PSP top-ups/payouts, merchant acceptance, and external settlement.
- **Mandatory**: security, idempotency, replay protection, auditability, compliance awareness, observability.

## Non-goals (MVP)
- Storing or transmitting raw card data, PANs, track data, or EMV data.
- On-device offline settlement.
- Real PSP integration (only webhook + adapter stubs).
- Complex dispute workflows; basic refund only.

## Why NFC is initiation/transport, not the settlement rail
NFC between phones is a good **proximity signal**, but a poor settlement rail:
- **Security & compliance**: payment authorization requires server-side policy enforcement, audit trails, and strong controls. NFC payloads are susceptible to capture/replay if treated as “the payment”.
- **Reliability**: phone-to-phone NFC is intermittent and platform-constrained; settlement needs retries, durability, and consistent state transitions.
- **Control points**: the backend is the only place we can enforce idempotency, ledger atomicity, limits, risk checks, and (later) PSP rules.

Therefore the NFC payload is **only**: “here is a short-lived signed token identifying a server-side intent”.

## Platform limitations (Android vs iOS)
- **Android**:
  - Generally supports broader NFC capabilities (reader mode; HCE/tag emulation scenarios are possible).
  - Better fit for “tap-to-get-a-token” experiences.
- **iOS**:
  - NFC capabilities are more restricted; some peer-to-peer style flows are not consistently available.
  - Often requires explicit user action, and background behaviors are constrained.

**Design implication**: NFC is opportunistic. **QR + deeplink fallback is first-class** so the MVP works reliably across devices/platforms.

## High-level system architecture (modular monolith)

```mermaid
flowchart LR
  DriverApp[DriverMobileApp] -->|CreateIntent| Api[NFCPayApi]
  PassengerApp[PassengerMobileApp] -->|ResolveIntent_ConfirmPay| Api

  Api --> Db[(PostgreSQL)]
  Api --> Cache[(Redis)]
  Api --> Obs[Observability]
  Api --> Outbox[(OutboxTable)]
  Outbox --> Worker[BackgroundWorker]
  Worker --> Webhooks[PSPAdapter_WebhooksFuture]
```

### Backend modules (logical)
- **Identity & Devices**: users, roles, device binding, risk signals.
- **Payments**: intents, attempts, authorization, state machine.
- **Wallet & Ledger**: immutable ledger entries; balances derived.
- **Sessions (NFC/QR)**: tap/scan sessions, token hashes, telemetry.
- **Settlement**: internal settlement now; external settlement later.
- **Refunds**: compensating ledger entries + linked references.
- **Webhooks**: PSP webhook receiver stubs + signature verification.
- **Observability**: logs/metrics/traces with correlation IDs.

## Token design: signed short-lived payment intents
The NFC/QR payload is a **signed token** that includes:
- `nonce` (unique, random)
- `expiresAt` (short TTL, e.g. 60–180 seconds)
- `merchantId` (driver/merchant identity)
- `amount` (money)
- `signature` (server signature)

### Recommended token format (MVP)
- **Compact string**: `base64url(payloadJson) + "." + base64url(signatureBytes)`
- **Signature**: HMAC-SHA256 (fast, symmetric) for MVP; upgrade path to ECDSA/RSA with key rotation.
- Include `kid` (key id) in payload for rotation.

### Server validations on resolve/execute
- signature valid for `kid`
- token not expired (`expiresAt`)
- `merchantId` exists and is active
- amount is within allowed bounds and matches stored intent (server source of truth)
- nonce not replayed / intent not already paid (see controls below)

## Core flows

### 1) Create fare intent (driver)
Driver requests an intent from backend. Backend stores `PaymentIntent` and returns `intentToken` for NFC/QR.

```mermaid
sequenceDiagram
  participant DriverApp
  participant Api
  participant Db
  participant Redis

  DriverApp->>Api: POST /v1/payment-intents {amount,currency,merchantId,expiresInSeconds}
  Api->>Db: INSERT PaymentIntent (status=Created, nonce, expiresAt, amount, merchantId)
  Api->>Redis: SET nonce (TTL=expiresAt)
  Api-->>DriverApp: {paymentIntentId, intentToken, expiresAt}
```

### 2) NFC tap / QR scan (initiation)
- **NFC path**: Passenger reads a token via NFC when the platform supports it for the chosen UX.
- **QR fallback**: Driver shows QR containing `intentToken` or a URL like `nfcpay://pay?t=...` plus https fallback.

```mermaid
sequenceDiagram
  participant DriverApp
  participant PassengerApp
  participant Api
  participant Db

  DriverApp-->>PassengerApp: NFC/QR provides intentToken
  PassengerApp->>Api: POST /v1/payment-intents/resolve {intentToken, deviceId}
  Api->>Db: SELECT PaymentIntent by nonce/hash
  Api-->>PassengerApp: intent details (merchant display, amount, expiresAt)
```

### 3) Payment confirmation (passenger)
Passenger confirms; backend performs idempotent execution and writes ledger entries atomically.

```mermaid
sequenceDiagram
  participant PassengerApp
  participant Api
  participant Redis
  participant Db

  PassengerApp->>Api: POST /v1/payment-attempts (Idempotency-Key) {intentToken, deviceId}
  Api->>Redis: Idempotency check/store
  Api->>Db: BEGIN TX
  Api->>Db: INSERT PaymentAttempt (Pending)
  Api->>Db: Validate intent status/expiresAt/merchant/amount + replay rules
  Api->>Db: INSERT LedgerEntry (debit passenger)
  Api->>Db: INSERT LedgerEntry (credit merchant)
  Api->>Db: UPDATE PaymentIntent status=Paid
  Api->>Db: UPDATE PaymentAttempt status=Succeeded
  Api->>Db: COMMIT
  Api-->>PassengerApp: receipt (attemptId, ledgerRefs)
```

### 4) Settlement (MVP internal, future PSP)
MVP settlement is “internal” because funds move within the closed-loop ledger. Future phases introduce:
- **Merchant payout**: create `Settlement` records and push to PSP rails asynchronously.
- **PSP webhooks**: update settlement states on webhook callbacks.

```mermaid
sequenceDiagram
  participant Worker
  participant Db
  participant PSP
  participant WebhookApi

  Worker->>Db: SELECT pending Settlement
  Worker->>PSP: Create payout (future)
  PSP-->>WebhookApi: POST /v1/webhooks/psp/provider (future)
  WebhookApi->>Db: UPDATE Settlement status
```

## Ledger-based wallet model (immutable)
All money movement is represented as **immutable ledger entries**; balances are derived from sums.

### Invariants
- Every payment creates **two entries** (double-entry):
  - Passenger wallet: **debit**
  - Merchant wallet: **credit**
- No updates to `LedgerEntry` amounts after creation.
- Refunds create compensating entries referencing original payment.
- `PaymentAttempt` and `PaymentIntent` are stateful, but ledger is append-only.

### Balance computation
\[
balance = \sum credits - \sum debits
\]

## Fraud/risk controls (MVP)
### Replay prevention
- Token includes `nonce` and short `expiresAt`.
- Server stores `nonce` in Redis with TTL and enforces:
  - resolve allowed while TTL valid
  - execute allowed **once**, or bounded attempts (e.g., max 2) to support transient failures
- DB uniqueness constraints to prevent nonce reuse across intents.

### Duplicate payment prevention
- Require `Idempotency-Key` on `POST /v1/payment-attempts`.
- Persist idempotency records and return the original response for retries.
- Enforce unique constraint: `(userId, idempotencyKey)` on `PaymentAttempt` (or separate table).

### Rate limiting
- Per user/device/IP for resolve/execute.
- Aggressive on token resolve to reduce enumeration.

### Device binding
- `Device` is registered/bound to `User` at login/first use.
- Require `deviceId` and a rotating device secret (later) to reduce token sharing abuse.
- Store device metadata (OS/app version); add attestation later.

### Authorization controls
- Passenger must be authenticated to execute payment.
- Driver must be authenticated to create intents.
- MerchantId must match the driver’s merchant/driver profile.

## Idempotency and state transitions
### State machine (simplified)
- `PaymentIntent`: Created → Resolved (optional) → Paid | Expired | Cancelled
- `PaymentAttempt`: Pending → Succeeded | Failed | Rejected
- `Settlement`: NotRequired (MVP) | Pending → Submitted → Settled | Failed (future)

## Data model overview
All entities required by the plan are first-class:
- `User`, `Device`, `MerchantDriver`
- `Wallet`, `LedgerEntry`
- `PaymentIntent`, `PaymentAttempt`
- `NfcSession`
- `Settlement`, `Refund`

## Compliance awareness (MVP posture)
This MVP is a **closed-loop stored value** style model. Depending on jurisdiction, it may implicate:
- e-money / stored value regulation (licensing, safeguarding)
- AML/KYC thresholds (even if limited in pilot)
- consumer protection (receipts, refunds)

MVP mitigations:
- keep pilot small and closed (limited users, limited balance/amount caps)
- strong audit logs + immutable ledger
- data minimization (no card data, limit PII)
- clear ToS and operational procedures for refunds

## Observability & auditability
- **Correlation IDs**: every request stamped with a trace/correlation id.
- **Structured logs**: include `paymentIntentId`, `paymentAttemptId`, `userId`, `merchantId`, `deviceId` (hashed where appropriate).
- **Metrics**: attempts/success/fail, latency, replay rejections, idempotency hits, rate limit hits.
- **Tracing**: end-to-end traces for payment execution and background settlement.
- **Audit log table**: append-only records of state changes with actor and timestamp.

## Future roadmap (beyond MVP)
- **Top-ups**: PSP card/bank rails + webhooks; introduce `CashIn` intents and settlement adapters.
- **Merchant acceptance**: support multiple merchant types, terminals, dynamic fees, receipts.
- **Payouts**: scheduled merchant settlement; chargebacks/disputes where relevant.
- **Hardening**: device attestation, velocity rules, geofencing, anomaly detection.
- **Key management**: rotate signing keys using KMS/HSM; adopt asymmetric signing for intent tokens.

## API contract notes (MVP)
- **Idempotency**: `POST /v1/payment-attempts` requires `Idempotency-Key`. The server must return the original response on client retries.
- **Correlation**: client may pass `X-Correlation-Id`; the API echoes it back for trace/log correlation.
- **Error model**: consistent `{ "error": { "code", "message", "detail?" } }`.
- **OpenAPI examples**: see `openapi/openapi.yaml`.

## Operational posture (MVP)
- Keep pilot small and limits strict (amount/velocity/balance caps) while risk controls mature.
- Prefer **data minimization**: avoid logging tokens; log token hashes and reference IDs.
- Define retention policies for sessions/logs and establish incident response playbooks early.

