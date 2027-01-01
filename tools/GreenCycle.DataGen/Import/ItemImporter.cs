namespace GreenCycle.DataGen.Import;

/// <summary>Reads a "name,label" CSV. Bad rows are reported and the import keeps going.</summary>
public static class ItemImporter
{
    public static (int Good, int Bad) Import(string file, string outFolder, IReadOnlyCollection<string> labels)
    {
        Directory.CreateDirectory(outFolder);
        using var clean = new StreamWriter(Path.Combine(outFolder, "clean_items.csv")) { NewLine = "\n" };
        using var report = new StreamWriter(Path.Combine(outFolder, "bad_rows.csv")) { NewLine = "\n" };
        clean.WriteLine("name,label");
        report.WriteLine("line,reason");

        var (good, bad, line) = (0, 0, 1);
        foreach (var row in File.ReadLines(file).Skip(1)) // streams the file, skips the header
        {
            line++;
            var parts = row.Split(',', StringSplitOptions.TrimEntries);
            var reason = parts switch
            {
                { Length: not 2 } => "expected 2 columns",
                ["", _] => "name is empty",
                _ when !labels.Contains(parts[1]) => "unknown label",
                _ => null,
            };

            if (reason is null)
            {
                clean.WriteLine($"{parts[0]},{parts[1]}");
                good++;
            }
            else
            {
                report.WriteLine($"{line},{reason}");
                bad++;
            }
        }

        return (good, bad);
    }
}