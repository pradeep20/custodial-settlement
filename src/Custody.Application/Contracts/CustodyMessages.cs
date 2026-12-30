using Custody.Domain.Entities;

namespace Custody.Application.Contracts;

public sealed record Sese023SettlementInstructed(
    string MessageId,
    string Isin,
    string Currency,
    Guid DebitAccountId,
    Guid CreditAccountId,
    decimal ExpectedAmount,
    DateTimeOffset TradeDate,
    DateTimeOffset SettlementDate);

public sealed record Camt053StatementConfirmed(
    string StatementId,
    string RelatedMessageId,
    string Currency,
    decimal ConfirmedAmount,
    DateTimeOffset ValueDate);

public sealed record ResolveBreakCommand(
    Guid SettlementId,
    string OperatorId,
    string ResolutionNote,
    bool ForceApproveCustodianAmount);

public sealed record CustodyStateChangedNotification(
    string EventType,
    SettlementInstruction? Settlement,
    IReadOnlyList<CustodialAccount>? UpdatedAccounts,
    DateTimeOffset OccurredAt);
