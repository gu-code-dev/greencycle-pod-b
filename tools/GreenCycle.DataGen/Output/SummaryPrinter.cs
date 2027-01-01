using System.Globalization;

using GreenCycle.DataGen.Generation;

namespace GreenCycle.DataGen.Output;

public static class SummaryPrinter
{
    public static void Print(GeneratedData data)
    {
        var fakes = data.Weighings.Count(w => w.IsFake);
        Console.WriteLine($"Households: {data.Households.Count}, pickups: {data.Pickups.Count}");
        Console.WriteLine($"Weighings: {data.Weighings.Count}, planted fakes: {fakes}");

        var zoneOfPickup = data.Pickups.ToDictionary(p => p.Id, p => p.Zone);
        var byZone = data.Weighings
            .GroupBy(w => zoneOfPickup[w.PickupId])
            .Select(g => new { Zone = g.Key, Total = g.Sum(w => w.Kg), Average = g.Average(w => w.Kg) })
            .OrderByDescending(z => z.Total);

        foreach (var zone in byZone)
        {
            Console.WriteLine(string.Create(
                CultureInfo.InvariantCulture,
                $"{zone.Zone,-12} total {zone.Total,10:F1} kg, average {zone.Average:F2} kg"));
        }
    }
}