using GreenCycle.DataGen.Generation;
using GreenCycle.DataGen.Options;

namespace GreenCycle.UnitTests;

public class HistoryGeneratorTests
{
    [Fact]
    public void Generate_SameSeed_GivesSameData()
    {
        var first = CreateGenerator().Generate(42);
        var second = CreateGenerator().Generate(42);

        Assert.Equal(first.Pickups, second.Pickups);
        Assert.Equal(first.Weighings, second.Weighings);
    }

    [Fact]
    public void SeasonFactor_FestivalAndMonsoon_ChangeVolume()
    {
        var generator = CreateGenerator();

        Assert.Equal(1.8, generator.SeasonFactor(new DateOnly(2025, 10, 20)));
        Assert.Equal(0.7, generator.SeasonFactor(new DateOnly(2025, 7, 1)));
        Assert.Equal(1.0, generator.SeasonFactor(new DateOnly(2025, 2, 1)));
    }

    private static HistoryGenerator CreateGenerator() => new(Microsoft.Extensions.Options.Options.Create(
        new GeneratorOptions
        {
            StartDate = new DateOnly(2025, 1, 1),
            EndDate = new DateOnly(2025, 12, 31),
            Zones = ["Sector 62"],
            HouseholdsPerZone = 5,
            MinCycleWeeks = 2,
            MaxCycleWeeks = 6,
            FestivalDates = [new DateOnly(2025, 10, 21)],
            FestivalWindowDays = 7,
            FestivalFactor = 1.8,
            MonsoonMonths = [7],
            MonsoonFactor = 0.7,
            FakeRate = 0.01,
            FakeMinFactor = 2.5,
            FakeMaxFactor = 4,
            Categories = [new CategoryOptions { Name = "Paper", TypicalKg = 4, PointsPerKg = 8 }],
        }));
}