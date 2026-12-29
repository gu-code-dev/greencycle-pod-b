namespace GreenCycle.Domain;

public enum PickupStatus
{
    Requested,
    Assigned,
    Completed,
    Cancelled
}

public enum LedgerEntryKind
{
    Credit,
    Debit,
    Bonus,
    Correction
}

public sealed class InsufficientPointsException : Exception
{
    public InsufficientPointsException(string message) : base(message) { }
}

public sealed class WindowFullException : Exception
{
    public WindowFullException(string message) : base(message) { }
}

public readonly record struct TimeWindow(TimeOnly Start,TimeOnly End)
{
    public TimeWindow Validate()
    {
        if (End <= Start)
            throw new ArgumentException("End time must be after start time.", nameof(End));
        return this;
    }

    public bool Overlaps(TimeWindow other) =>
        Start < other.End && other.Start < End;
}

public sealed record LedgerEntry(
    LedgerEntryKind Kind,
    decimal Points,
    string Reason,
    DateTimeOffset TimestampUtc,
    Guid? ReferenceId = null);

public sealed record PickupBooked(Guid PickupRequestId, Guid HouseholdId, TimeWindow Window, DateTimeOffset OccurredAtUtc);
public sealed record PickupCompleted(Guid PickupRequestId, Guid HouseholdId, decimal PointsAwarded, DateTimeOffset OccurredAtUtc);

public static class PointsCalculator
{
    public static decimal CalculatePoints(decimal weightKg, decimal ratePerKg)
    {
        if (weightKg < 0) throw new ArgumentOutOfRangeException(nameof(weightKg));
        if (ratePerKg < 0) throw new ArgumentOutOfRangeException(nameof(ratePerKg));

        return RoundPoints(weightKg * ratePerKg);
    }

    public static decimal RoundPoints(decimal value) =>
        Math.Round(value, 0, MidpointRounding.AwayFromZero);
}

public sealed class WasteCategory
{
    public Guid Id { get; }
    public string Name { get; private set; }
    public decimal PointsPerKg { get; private set; }

    public WasteCategory(Guid id, string name, decimal pointsPerKg)
    {
        if (id == Guid.Empty) throw new ArgumentException("Id is required.", nameof(id));
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));
        if (pointsPerKg < 0) throw new ArgumentOutOfRangeException(nameof(pointsPerKg));

        Id = id;
        Name = name.Trim();
        PointsPerKg = pointsPerKg;
    }

    public void UpdateRate(decimal pointsPerKg)
    {
        if (pointsPerKg < 0) throw new ArgumentOutOfRangeException(nameof(pointsPerKg));
        PointsPerKg = pointsPerKg;
    }
}

public sealed class Zone
{
    public Guid Id { get; }
    public string Name { get; private set; }

    public Zone(Guid id, string name)
    {
        if (id == Guid.Empty) throw new ArgumentException("Id is required.", nameof(id));
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));

        Id = id;
        Name = name.Trim();
    }
}

public sealed class Household
{
    public Guid Id { get; }
    public string Name { get; private set; }
    public Guid ZoneId { get; private set; }
    public Wallet Wallet { get; } = new();

    public Household(Guid id, string name, Guid zoneId)
    {
        if (id == Guid.Empty) throw new ArgumentException("Id is required.", nameof(id));
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));
        if (zoneId == Guid.Empty) throw new ArgumentException("ZoneId is required.", nameof(zoneId));

        Id = id;
        Name = name.Trim();
        ZoneId = zoneId;
    }
}

public sealed class Collector
{
    private readonly List<TimeWindow> _bookedWindows = [];

    public Guid Id { get; }
    public string Name { get; private set; }
    public int MaxStopsPerWindow { get; }
    public IReadOnlyList<TimeWindow> BookedWindows => _bookedWindows;

    public Collector(Guid id, string name, int maxStopsPerWindow = 5)
    {
        if (id == Guid.Empty) throw new ArgumentException("Id is required.", nameof(id));
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));
        if (maxStopsPerWindow <= 0) throw new ArgumentOutOfRangeException(nameof(maxStopsPerWindow));

        Id = id;
        Name = name.Trim();
        MaxStopsPerWindow = maxStopsPerWindow;
    }

    public void ReserveWindow(TimeWindow window)
    {
        window.Validate();
        int overlappingCount = _bookedWindows.Count(w => w.Overlaps(window));
        if (overlappingCount >= MaxStopsPerWindow)
            throw new WindowFullException($"Collector {Name} already has {overlappingCount} stops in this window.");

        _bookedWindows.Add(window);
    }
}

public sealed record PickupItem(Guid CategoryId, decimal WeightKg)
{
    public decimal CalculatePoints(decimal ratePerKg) =>
        PointsCalculator.CalculatePoints(WeightKg, ratePerKg);
}

public sealed class PickupRequest
{
    private readonly List<PickupItem> _items = [];
    private readonly List<object> _domainEvents = [];

    public Guid Id { get; }
    public Guid HouseholdId { get; }
    public Guid? CollectorId { get; private set; }
    public TimeWindow Window { get; private set; }
    public PickupStatus Status { get; private set; }
    public IReadOnlyList<PickupItem> Items => _items;
    public IReadOnlyList<object> DomainEvents => _domainEvents;

    public PickupRequest(Guid id, Guid householdId, TimeWindow window, IEnumerable<PickupItem> items)
    {
        if (id == Guid.Empty) throw new ArgumentException("Id is required.", nameof(id));
        if (householdId == Guid.Empty) throw new ArgumentException("HouseholdId is required.", nameof(householdId));
        window.Validate();

        var itemList = items?.ToList() ?? throw new ArgumentNullException(nameof(items));
        if (itemList.Count == 0) throw new ArgumentException("At least one item is required.", nameof(items));

        Id = id;
        HouseholdId = householdId;
        Window = window;
        Status = PickupStatus.Requested;
        _items.AddRange(itemList);
        _domainEvents.Add(new PickupBooked(Id, HouseholdId, Window, DateTimeOffset.UtcNow));
    }

    public void AssignCollector(Collector collector)
    {
        ArgumentNullException.ThrowIfNull(collector);
        if (Status != PickupStatus.Requested)
            throw new InvalidOperationException($"Cannot assign collector when status is {Status}.");

        collector.ReserveWindow(Window);
        CollectorId = collector.Id;
        Status = PickupStatus.Assigned;
    }

    public decimal Complete(IReadOnlyDictionary<Guid, decimal> ratesByCategoryId, Household household)
    {
        ArgumentNullException.ThrowIfNull(ratesByCategoryId);
        ArgumentNullException.ThrowIfNull(household);

        if (Status == PickupStatus.Cancelled)
            throw new InvalidOperationException("Cannot complete a cancelled pickup.");

        decimal totalPoints = 0m;
        foreach (var item in _items)
        {
            if (!ratesByCategoryId.TryGetValue(item.CategoryId, out var rate))
                throw new KeyNotFoundException($"Missing rate for category {item.CategoryId}.");

            totalPoints += item.CalculatePoints(rate);
        }

        totalPoints = PointsCalculator.RoundPoints(totalPoints);
        household.Wallet.Credit(totalPoints, $"Pickup {Id} completed", Id);
        Status = PickupStatus.Completed;
        _domainEvents.Add(new PickupCompleted(Id, HouseholdId, totalPoints, DateTimeOffset.UtcNow));
        return totalPoints;
    }
}

public sealed class Wallet
{
    private readonly List<LedgerEntry> _entries = [];

    public IReadOnlyList<LedgerEntry> Entries => _entries;

    public decimal Balance => _entries.Sum(e => e.Kind == LedgerEntryKind.Debit ? -e.Points : e.Points);

    public void Credit(decimal points, string reason, Guid? referenceId = null) =>
        AddEntry(LedgerEntryKind.Credit, points, reason, referenceId);

    public void Bonus(decimal points, string reason, Guid? referenceId = null) =>
        AddEntry(LedgerEntryKind.Bonus, points, reason, referenceId);

    public void Correction(decimal pointsDelta, string reason, Guid? referenceId = null)
    {
        if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Reason is required.", nameof(reason));
        _entries.Add(new LedgerEntry(LedgerEntryKind.Correction, PointsCalculator.RoundPoints(pointsDelta), reason.Trim(), DateTimeOffset.UtcNow, referenceId));
    }

    public void Debit(decimal points, string reason, Guid? referenceId = null)
    {
        if (points <= 0) throw new ArgumentOutOfRangeException(nameof(points));
        decimal rounded = PointsCalculator.RoundPoints(points);
        if (Balance < rounded)
            throw new InsufficientPointsException($"Balance {Balance} is less than requested {rounded}.");

        AddEntry(LedgerEntryKind.Debit, rounded, reason, referenceId);
    }

    private void AddEntry(LedgerEntryKind kind, decimal points, string reason, Guid? referenceId)
    {
        if (points < 0) throw new ArgumentOutOfRangeException(nameof(points));
        if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Reason is required.", nameof(reason));

        _entries.Add(new LedgerEntry(kind, PointsCalculator.RoundPoints(points), reason.Trim(), DateTimeOffset.UtcNow, referenceId));
    }
}