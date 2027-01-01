namespace GreenCycle.DataGen.Options;

/// <summary>The "Generator" section of appsettings.json.</summary>
public sealed class GeneratorOptions
{
    public const string SectionName = "Generator";

    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public List<string> Zones { get; set; } = [];
    public int HouseholdsPerZone { get; set; }
    public int MinCycleWeeks { get; set; }
    public int MaxCycleWeeks { get; set; }
    public List<DateOnly> FestivalDates { get; set; } = [];
    public int FestivalWindowDays { get; set; }
    public double FestivalFactor { get; set; }
    public List<int> MonsoonMonths { get; set; } = [];
    public double MonsoonFactor { get; set; }
    public double FakeRate { get; set; }
    public double FakeMinFactor { get; set; }
    public double FakeMaxFactor { get; set; }
    public int ItemCount { get; set; }
    public List<CategoryOptions> Categories { get; set; } = [];
}