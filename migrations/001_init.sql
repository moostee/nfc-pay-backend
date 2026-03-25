-- NFCPay MVP schema (PostgreSQL)
-- Note: This is a hand-written reference schema for MVP. EF Core migrations can be generated later.

create table if not exists users (
  id uuid primary key,
  role int not null,
  created_at timestamptz not null,
  email text null,
  phone text null
);

create table if not exists devices (
  id uuid primary key,
  user_id uuid not null references users(id),
  bound_at timestamptz not null,
  platform text not null,
  app_version text not null,
  device_public_key text null
);

create table if not exists merchants (
  id uuid primary key,
  display_name text not null,
  created_at timestamptz not null
);

create table if not exists payment_intents (
  id uuid primary key,
  merchant_id uuid not null references merchants(id),
  nonce text not null,
  amount numeric(18,2) not null,
  currency text not null,
  status int not null,
  created_at timestamptz not null,
  expires_at timestamptz not null,
  paid_at timestamptz null
);

create unique index if not exists ux_payment_intents_nonce on payment_intents(nonce);
create index if not exists ix_payment_intents_merchant on payment_intents(merchant_id, created_at desc);

create table if not exists payment_attempts (
  id uuid primary key,
  intent_id uuid not null references payment_intents(id),
  passenger_user_id uuid not null references users(id),
  device_id uuid not null references devices(id),
  idempotency_key text not null,
  status int not null,
  created_at timestamptz not null,
  completed_at timestamptz null,
  failure_reason text null,
  debit_ledger_entry_id uuid null,
  credit_ledger_entry_id uuid null
);

create unique index if not exists ux_payment_attempts_passenger_idem
  on payment_attempts(passenger_user_id, idempotency_key);
create index if not exists ix_payment_attempts_intent on payment_attempts(intent_id, created_at desc);

create table if not exists wallets (
  id uuid primary key,
  owner_type text not null,
  owner_id uuid not null,
  currency text not null,
  created_at timestamptz not null
);

create unique index if not exists ux_wallets_owner_currency on wallets(owner_type, owner_id, currency);

create table if not exists ledger_entries (
  id uuid primary key,
  wallet_id uuid not null references wallets(id),
  entry_type int not null,
  amount numeric(18,2) not null,
  currency text not null,
  reference_type text not null,
  reference_id uuid not null,
  created_at timestamptz not null
);

create index if not exists ix_ledger_entries_wallet_created on ledger_entries(wallet_id, created_at desc);
create index if not exists ix_ledger_entries_reference on ledger_entries(reference_type, reference_id);

create table if not exists nfc_sessions (
  id uuid primary key,
  session_type int not null,
  token_hash text not null,
  passenger_device_id uuid null references devices(id),
  created_at timestamptz not null
);

create index if not exists ix_nfc_sessions_token_hash on nfc_sessions(token_hash);

create table if not exists refunds (
  id uuid primary key,
  payment_attempt_id uuid not null references payment_attempts(id),
  amount numeric(18,2) not null,
  currency text not null,
  status int not null,
  created_at timestamptz not null
);

create table if not exists settlements (
  id uuid primary key,
  merchant_id uuid not null references merchants(id),
  amount numeric(18,2) not null,
  currency text not null,
  status int not null,
  created_at timestamptz not null
);

