namespace Custody.Domain.Services;

public sealed record PositionWeight(Guid AccountId, decimal UnitsHeld);
public sealed record AllocationResult(Guid AccountId, decimal AllocatedAmount);

public static class CorporateActionAllocator
{
    public static IReadOnlyList<AllocationResult> AllocateProRata(
        decimal totalDividendPool,
        IReadOnlyList<PositionWeight> positions,
        int scale = 4)
    {
        if (positions.Count == 0 || totalDividendPool <= 0)
            return Array.Empty<AllocationResult>();

        var totalUnits = positions.Sum(p => p.UnitsHeld);
        if (totalUnits <= 0)
            throw new InvalidOperationException("Total held units must be greater than zero.");

        var factor = (decimal)Math.Pow(10, scale);
        var tick = 1m / factor;

        var rawAllocations = positions.Select(p =>
        {
            var exact = totalDividendPool * (p.UnitsHeld / totalUnits);
            var floored = Math.Floor(exact * factor) / factor;
            var remainder = exact - floored;
            return new { p.AccountId, Floored = floored, Remainder = remainder };
        }).ToList();

        var allocatedSum = rawAllocations.Sum(x => x.Floored);
        var remainingTicks = (int)Math.Round((totalDividendPool - allocatedSum) * factor);

        var ordered = rawAllocations
            .OrderByDescending(x => x.Remainder)
            .ThenBy(x => x.AccountId)
            .Select((item, idx) => new AllocationResult(
                item.AccountId,
                item.Floored + (idx < remainingTicks ? tick : 0m)))
            .ToList();

        return ordered;
    }
}
