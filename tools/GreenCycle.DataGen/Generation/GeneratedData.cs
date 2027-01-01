namespace GreenCycle.DataGen.Generation;

public sealed record GeneratedData(
    List<GeneratedData.Household> Households,
    List<GeneratedData.Pickup> Pickups,
    List<GeneratedData.Weighing> Weighings,
    List<GeneratedData.LedgerEntry> Ledger)
{
    public sealed record Household(int Id, string Zone, int CycleWeeks, double SizeFactor);

    public sealed record Pickup(int Id, int HouseholdId, string Zone, DateOnly Date);

    // TrueKg differs from Kg only for a planted fake.
    public sealed record Weighing(int Id, int PickupId, string Category, decimal Kg, decimal TrueKg)
    {
        public bool IsFake => Kg != TrueKg;
    }

    public sealed record LedgerEntry(int Id, int HouseholdId, int WeighingId, DateOnly Date, decimal Points);
}