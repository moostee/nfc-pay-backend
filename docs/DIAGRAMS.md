# NFCPay sequence diagrams (MVP)

## Create intent (driver)

```mermaid
sequenceDiagram
  participant DriverApp
  participant API
  participant DB
  participant Redis
  DriverApp->>API: POST /v1/payment-intents (driver)
  API->>DB: INSERT payment_intent (nonce, expiresAt, amount, merchantId)
  API->>Redis: SET nonce TTL (replay cache)
  API-->>DriverApp: {paymentIntentId, intentToken, expiresAt}
```

## NFC/QR initiation (passenger receives token)

```mermaid
sequenceDiagram
  participant DriverApp
  participant PassengerApp
  participant API
  participant DB
  DriverApp-->>PassengerApp: NFC tap / QR scan => intentToken
  PassengerApp->>API: POST /v1/payment-intents/resolve {intentToken, deviceId}
  API->>API: Verify signature + expiry
  API->>DB: SELECT payment_intent by nonce
  API-->>PassengerApp: intent details (merchant, amount, expiresAt)
```

## Confirmation + execution (idempotent)

```mermaid
sequenceDiagram
  participant PassengerApp
  participant API
  participant Redis
  participant DB
  PassengerApp->>API: POST /v1/payment-attempts (Idempotency-Key) {intentToken, deviceId}
  API->>Redis: Idempotency lookup (scope=user, key)
  alt cache hit
    API-->>PassengerApp: cached response
  else cache miss
    API->>API: Verify token signature + expiry
    API->>Redis: TryMarkUsed(nonce) (replay prevention)
    API->>DB: BEGIN TX
    API->>DB: INSERT payment_attempt (Pending)
    API->>DB: INSERT ledger_entry debit passenger
    API->>DB: INSERT ledger_entry credit merchant
    API->>DB: UPDATE payment_intent status=Paid
    API->>DB: UPDATE payment_attempt status=Succeeded
    API->>DB: COMMIT
    API->>Redis: Store idempotency response (TTL)
    API-->>PassengerApp: receipt (attemptId, ledger refs)
  end
```

## Settlement + refund (MVP internal; future PSP)

```mermaid
sequenceDiagram
  participant API
  participant DB
  participant Worker
  participant PSP
  participant WebhookAPI

  Note over API,DB: MVP settlement is internal (ledger to merchant wallet)

  opt future merchant payouts
    Worker->>DB: SELECT pending settlements
    Worker->>PSP: Create payout (adapter)
    PSP-->>WebhookAPI: POST /v1/webhooks/psp/{provider}
    WebhookAPI->>DB: Verify signature + update settlement state
  end

  opt refund (compensating entries)
    API->>DB: INSERT refund
    API->>DB: INSERT ledger_entry debit merchant
    API->>DB: INSERT ledger_entry credit passenger
  end
```

