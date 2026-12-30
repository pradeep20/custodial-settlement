using Custody.Application.Contracts;
using Custody.Domain.Entities;

namespace Custody.Application.Interfaces;

public interface ICustodyLedgerService
{
    Task<SettlementInstruction> IngestInstructionAsync(Sese023SettlementInstructed msg, CancellationToken ct);
    Task<SettlementInstruction?> ReconcileCustodianFeedAsync(Camt053StatementConfirmed feed, CancellationToken ct);
    Task<SettlementInstruction> ResolveBreakManuallyAsync(ResolveBreakCommand cmd, CancellationToken ct);
    Task DistributeCorporateActionAsync(Guid corpActionId, Guid omnibusDividendAccountId, IReadOnlyList<(Guid AccountId, decimal Units)> holdings, CancellationToken ct);
}

public interface ICustodyRealtimeNotifier
{
    Task NotifyStateChangedAsync(CustodyStateChangedNotification notification, CancellationToken ct);
}
