using System.Globalization;

using GreenCycle.DataGen.Generation;
using GreenCycle.DataGen.Import;
using GreenCycle.DataGen.Options;
using GreenCycle.DataGen.Output;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

const string usage = """
    Usage:
      generate [--seed 42] [--out data/generated] [--items data/items.csv]
      import --file <items.csv> [--out data/imported]
    """;

var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json")
    .Build();

var services = new ServiceCollection();
services.AddOptions<GeneratorOptions>()
    .Bind(configuration.GetSection(GeneratorOptions.SectionName))
    .Validate(
        o => o.Zones.Count > 0 && o.Categories.Count > 0 && o.EndDate > o.StartDate
            && o.MinCycleWeeks > 0 && o.MaxCycleWeeks >= o.MinCycleWeeks,
        "The Generator section in appsettings.json is not valid.");
services.AddSingleton<HistoryGenerator>();
services.AddSingleton<ItemListGenerator>();
using var provider = services.BuildServiceProvider();

string? Argument(string name)
{
    var index = Array.IndexOf(args, name);
    return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
}

switch (args.FirstOrDefault())
{
    case "generate":
        if (!int.TryParse(Argument("--seed") ?? "42", CultureInfo.InvariantCulture, out var seed))
        {
            Console.Error.WriteLine("--seed must be a whole number.");
            return 1;
        }

        var data = provider.GetRequiredService<HistoryGenerator>().Generate(seed);
        CsvExporter.Write(data, Argument("--out") ?? "data/generated");

        var items = provider.GetRequiredService<ItemListGenerator>().Generate(seed);
        CsvExporter.WriteItems(items, Argument("--items") ?? "data/items.csv");

        SummaryPrinter.Print(data);
        Console.WriteLine($"Item names: {items.Count}");
        return 0;

    case "import":
        var file = Argument("--file");
        if (file is null || !File.Exists(file))
        {
            Console.Error.WriteLine("--file must point to an existing CSV file.");
            return 1;
        }

        var labels = provider.GetRequiredService<IOptions<GeneratorOptions>>().Value
            .Categories.Select(c => c.Name).ToList();
        var (good, bad) = ItemImporter.Import(file, Argument("--out") ?? "data/imported", labels);
        Console.WriteLine($"Imported {good} rows, rejected {bad} rows.");
        return 0;

    default:
        Console.WriteLine(usage);
        return args.Length == 0 ? 0 : 1;
}