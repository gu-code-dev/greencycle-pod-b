using GreenCycle.DataGen.Options;

using Microsoft.Extensions.Options;

namespace GreenCycle.DataGen.Generation;

public sealed class HistoryGenerator(IOptions<GeneratorOptions> options)
{
    private const int DaysPerWeek = 7;
    private readonly GeneratorOptions _settings = options.Value;

    public GeneratedData Generate(int seed)
    {
        var rng = new Random(seed); // same seed, same data
        var data = new GeneratedData([], [], [], []);

        foreach (var zone in _settings.Zones)
        {
            for (var i = 0; i < _settings.HouseholdsPerZone; i++)
            {
                var cycle = rng.Next(_settings.MinCycleWeeks, _settings.MaxCycleWeeks + 1);
                var size = 0.5 + rng.NextDouble(); // small or big family: 0.5 to 1.5
                var household = new GeneratedData.Household(data.Households.Count + 1, zone, cycle, size);
                data.Households.Add(household);
                AddPickups(data, household, rng);
            }
        }

        return data;
    }

    public double SeasonFactor(DateOnly date)
    {
        var isFestival = _settings.FestivalDates.Any(festival =>
            date <= festival && date > festival.AddDays(-_settings.FestivalWindowDays));

        if (isFestival)
        {
            return _settings.FestivalFactor;
        }

        return _settings.MonsoonMonths.Contains(date.Month) ? _settings.MonsoonFactor : 1.0;
    }

    private void AddPickups(GeneratedData data, GeneratedData.Household household, Random rng)
    {
        var cycleDays = household.CycleWeeks * DaysPerWeek;
        var date = _settings.StartDate.AddDays(rng.Next(cycleDays));

        for (; date <= _settings.EndDate; date = date.AddDays(cycleDays))
        {
            var pickup = new GeneratedData.Pickup(data.Pickups.Count + 1, household.Id, household.Zone, date);
            data.Pickups.Add(pickup);

            // Each pickup has 1 to 3 different categories.
            var categories = _settings.Categories.OrderBy(_ => rng.Next()).Take(rng.Next(1, 4)).ToList();
            foreach (var category in categories)
            {
                AddWeighing(data, household, pickup, category, rng);
            }
        }
    }

    private void AddWeighing(
        GeneratedData data,
        GeneratedData.Household household,
        GeneratedData.Pickup pickup,
        CategoryOptions category,
        Random rng)
    {
        var noise = 0.85 + (rng.NextDouble() * 0.3); // plus or minus 15%
        var kg = category.TypicalKg * household.SizeFactor * SeasonFactor(pickup.Date) * noise;
        var trueKg = Math.Round((decimal)kg, 2);
        var recordedKg = trueKg;

        if (rng.NextDouble() < _settings.FakeRate)
        {
            var range = _settings.FakeMaxFactor - _settings.FakeMinFactor;
            var factor = _settings.FakeMinFactor + (rng.NextDouble() * range);
            recordedKg = Math.Round(trueKg * (decimal)factor, 2);
        }

        var weighing = new GeneratedData.Weighing(
            data.Weighings.Count + 1, pickup.Id, category.Name, recordedKg, trueKg);
        data.Weighings.Add(weighing);

        var points = Math.Round(recordedKg * category.PointsPerKg, 0, MidpointRounding.AwayFromZero);
        data.Ledger.Add(new GeneratedData.LedgerEntry(
            data.Ledger.Count + 1, household.Id, weighing.Id, pickup.Date, points));
    }
}