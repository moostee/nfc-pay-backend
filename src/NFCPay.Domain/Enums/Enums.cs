namespace NFCPay.Domain.Enums;

public enum UserRole
{
    Passenger = 1,
    Driver = 2,
    Ops = 3,
}

public enum PaymentIntentStatus
{
    Created = 1,
    Paid = 2,
    Expired = 3,
    Cancelled = 4,
}

public enum PaymentAttemptStatus
{
    Pending = 1,
    Succeeded = 2,
    Failed = 3,
    Rejected = 4,
}

public enum LedgerEntryType
{
    Debit = 1,
    Credit = 2,
}

public enum SessionType
{
    Nfc = 1,
    Qr = 2,
}

public enum SettlementStatus
{
    NotRequired = 1,
    Pending = 2,
    Submitted = 3,
    Settled = 4,
    Failed = 5,
}

public enum RefundStatus
{
    Pending = 1,
    Succeeded = 2,
    Failed = 3,
}

