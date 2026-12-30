using Custody.Application.Contracts;
using Custody.Application.Interfaces;
using MassTransit;

namespace Custody.Infrastructure.Messaging;

public sealed class Sese023Consumer : IConsumer<Sese023SettlementInstructed>
{
    private readonly ICustodyLedgerService _ledger;
    public Sese023Consumer(ICustodyLedgerService ledger) => _ledger = ledger;

    public async Task Consume(ConsumeContext<Sese023SettlementInstructed> context)
    {
        await _ledger.IngestInstructionAsync(context.Message, context.CancellationToken);
    }
}

public sealed class Camt053Consumer : IConsumer<Camt053StatementConfirmed>
{
    private readonly ICustodyLedgerService _ledger;
    public Camt053Consumer(ICustodyLedgerService ledger) => _ledger = ledger;

    public async Task Consume(ConsumeContext<Camt053StatementConfirmed> context)
    {
        await _ledger.ReconcileCustodianFeedAsync(context.Message, context.CancellationToken);
    }
}
