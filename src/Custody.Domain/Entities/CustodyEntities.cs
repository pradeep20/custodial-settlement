namespace Custody.Domain.Entities;

public enum EntryDirection { Debit = 1, Credit = 2 }

public enum SettlementStatus
{
    PendingInstruction = 1,
    Matched = 2,
    Settled = 3,
    BreakAmountMismatch = 4,
    BreakMissingCustodianFeed = 5,
    Failed = 6
}

public sealed class CustodialAccount
{
    public Guid Id { get; init; }
    public string AccountNumber { get; init; } = string.Empty;
    public string ClientCode { get; init; } = string.Empty;
    public string Currency { get; init; } = "USD";
    public decimal Balance { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class JournalEntry
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid TransactionId { get; init; }
    public Guid AccountId { get; init; }
    public string Currency { get; init; } = "USD";
    public EntryDirection Direction { get; init; }
    public decimal Amount { get; init; }
    public string Reference { get; init; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
}

public sealed class SettlementInstruction
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string MessageId { get; init; } = string.Empty; // ISO 20022 sese.023 MsgId
    public string Isin { get; init; } = string.Empty;
    public string Currency { get; init; } = "USD";
    public Guid DebitAccountId { get; init; }
    public Guid CreditAccountId { get; init; }
    public decimal ExpectedAmount { get; init; }
    public decimal? CustodianConfirmedAmount { get; set; }
    public SettlementStatus Status { get; set; } = SettlementStatus.PendingInstruction;
    public string? BreakReason { get; set; }
    public DateTimeOffset TradeDate { get; init; }
    public DateTimeOffset SettlementDate { get; init; }
    public string AuditTrailJson { get; set; } = "[]";
}

public sealed class CorporateActionEvent
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string CorpActionRef { get; init; } = string.Empty; // ISO 20022 seev.031
    public string Isin { get; init; } = string.Empty;
    public string ActionType { get; init; } = "DVCA"; // Cash Dividend
    public string Currency { get; init; } = "USD";
    public decimal TotalPoolAmount { get; init; }
    public DateTimeOffset ExDate { get; init; }
    public DateTimeOffset PayDate { get; init; }
    public bool IsDistributed { get; set; }
}
