using System.Globalization;

using GreenCycle.DataGen.Generation;

namespace GreenCycle.DataGen.Output;

public static class CsvExporter
{
    public static void Write(GeneratedData data, string folder)
    {
        Directory.CreateDirectory(folder);
        var zones = data.Households.Select(h => h.Zone).Distinct().ToList();

        WriteFile(folder, "households.csv", "household_id,zone,cycle_weeks",
            data.Households.Select(h => Row(h.Id, h.Zone, h.CycleWeeks)));
        WriteFile(folder, "pickups.csv", "pickup_id,household_id,zone,date",
            data.Pickups.Select(p => Row(p.Id, p.HouseholdId, p.Zone, Iso(p.Date))));
        WriteFile(folder, "weighings.csv", "weighing_id,pickup_id,category,kg",
            data.Weighings.Select(w => Row(w.Id, w.PickupId, w.Category, w.Kg)));
        WriteFile(folder, "ledger.csv", "entry_id,household_id,weighing_id,date,points",
            data.Ledger.Select(l => Row(l.Id, l.HouseholdId, l.WeighingId, Iso(l.Date), l.Points)));
        WriteFile(folder, "weighing_truth.csv", "weighing_id,true_kg,recorded_kg",
            data.Weighings.Where(w => w.IsFake).Select(w => Row(w.Id, w.TrueKg, w.Kg)));
        WriteFile(folder, "weekly_kg_by_zone.csv", "week_start," + string.Join(',', zones),
            WeeklyRows(data, zones));
    }

    public static void WriteItems(IEnumerable<(string Name, string Label)> items, string path)
    {
        var folder = Path.GetDirectoryName(Path.GetFullPath(path))!;
        Directory.CreateDirectory(folder);
        WriteFile(folder, Path.GetFileName(path), "name,label", items.Select(i => Row(i.Name, i.Label)));
    }

    // One row per week and one column per zone, ready for a line chart.
    private static IEnumerable<string> WeeklyRows(GeneratedData data, List<string> zones)
    {
        var pickups = data.Pickups.ToDictionary(p => p.Id);

        return data.Weighings
            .GroupBy(w => Monday(pickups[w.PickupId].Date))
            .OrderBy(week => week.Key)
            .Select(week => Row([
                Iso(week.Key),
                .. zones.Select(zone => (object)week.Where(w => pickups[w.PickupId].Zone == zone).Sum(w => w.Kg))]));
    }

    private static DateOnly Monday(DateOnly date) => date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

    private static string Iso(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    // Invariant culture keeps "." as the decimal point on every laptop.
    private static string Row(params object[] values) =>
        string.Join(',', values.Select(v => Convert.ToString(v, CultureInfo.InvariantCulture)));

    private static void WriteFile(string folder, string name, string header, IEnumerable<string> rows)
    {
        using var writer = new StreamWriter(Path.Combine(folder, name)) { NewLine = "\n" };
        writer.WriteLine(header);
        foreach (var row in rows)
        {
            writer.WriteLine(row);
        }
    }
}