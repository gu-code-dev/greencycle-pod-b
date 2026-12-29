using GreenCycle.Domain;

namespace GreenCycle.UnitTests.Domain;

public class DomainModelTests
{
    [Theory]
    [InlineData(5, 4, 2, 6, 32)]
    [InlineData(0, 4, 3, 6, 18)]
    [InlineData(1.25, 4, 0.5, 6, 8)]
    public void PointsCalculator_CalculatesExpectedPoints(
        decimal paperKg, decimal paperRate, decimal plasticKg, decimal plasticRate, decimal expected)
    {
        var total = PointsCalculator.RoundPoints(
            PointsCalculator.CalculatePoints(paperKg, paperRate) +
            PointsCalculator.CalculatePoints(plasticKg, plasticRate));

        Assert.Equal(expected, total);
    }

    [Theory]
    [InlineData(9, 11, 10, 12, true)]
    [InlineData(9, 10, 10, 11, false)]
    [InlineData(8, 10, 11, 13, false)]
    public void TimeWindow_Overlaps_MatchesExpected(int s1, int e1, int s2, int e2, bool expected)
    {
        var w1 = new TimeWindow(new TimeOnly(s1, 0), new TimeOnly(e1, 0));
        var w2 = new TimeWindow(new TimeOnly(s2, 0), new TimeOnly(e2, 0));

        Assert.Equal(expected, w1.Overlaps(w2));
    }

    [Fact]
    public void Wallet_Balance_IsComputedFromEntriesAndThrowsOnInsufficientPoints()
    {
        var wallet = new Wallet();
        wallet.Credit(20, "Paper");
        wallet.Credit(12, "Plastic");

        Assert.Equal(32m, wallet.Balance);
        Assert.Throws<InsufficientPointsException>(() => wallet.Debit(50, "Redeem"));
    }

    [Fact]
    public void Collector_ReserveWindow_ThrowsWhenFull()
    {
        var collector = new Collector(Guid.NewGuid(), "Ravi", maxStopsPerWindow: 1);
        var window = new TimeWindow(new TimeOnly(9, 0), new TimeOnly(11, 0));

        collector.ReserveWindow(window);

        Assert.Throws<WindowFullException>(() => collector.ReserveWindow(window));
    }

    [Fact]
    public void PickupRequest_Complete_CreditsHouseholdWalletAndEmitsEvent()
    {
        var zoneId = Guid.NewGuid();
        var paperId = Guid.NewGuid();
        var plasticId = Guid.NewGuid();
        var household = new Household(Guid.NewGuid(), "Meena", zoneId);
        var request = new PickupRequest(
            Guid.NewGuid(),
            household.Id,
            new TimeWindow(new TimeOnly(10, 0), new TimeOnly(12, 0)),
            [new PickupItem(paperId, 5m), new PickupItem(plasticId, 2m)]);

        var awarded = request.Complete(
            new Dictionary<Guid, decimal> { [paperId] = 4m, [plasticId] = 6m },
            household);

        Assert.Equal(32m, awarded);
        Assert.Equal(32m, household.Wallet.Balance);
        Assert.Equal(PickupStatus.Completed, request.Status);
        Assert.Contains(request.DomainEvents, e => e is PickupCompleted);
    }
}