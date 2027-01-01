using GreenCycle.DataGen.Options;

using Microsoft.Extensions.Options;

namespace GreenCycle.DataGen.Generation;

public sealed class ItemListGenerator(IOptions<GeneratorOptions> options)
{
    private static readonly Dictionary<string, string> s_baseNames = new()
    {
        ["Paper"] = "newspaper,cardboard box,notebook,magazine,textbook,office paper,envelope,paper bag," +
            "carton,pizza box,shoe box,calendar,diary,pamphlet,brochure,wrapping paper,paper cup,register," +
            "file folder,chart paper,printout,tissue roll core,greeting card,phone directory",
        ["Plastic"] = "plastic bottle,milk packet,shampoo bottle,bucket,plastic chair,food container," +
            "plastic bag,mug,toothbrush,detergent bottle,oil can,plastic crate,thermocol box,bubble wrap," +
            "water jar,plastic toy,lunch box,pvc pipe,plastic hanger,curd cup,chips wrapper,dustbin," +
            "plastic plate,straw",
        ["Glass"] = "glass bottle,jam jar,pickle jar,drinking glass,window pane,mirror,beer bottle," +
            "sauce bottle,medicine bottle,glass bowl,glass plate,perfume bottle,coffee jar,honey jar," +
            "glass vase,tumbler,squash bottle,wine bottle,glass lid,aquarium,table top glass,ink bottle," +
            "spice jar,glass jug",
        ["Metal"] = "aluminium can,tin can,iron rod,copper wire,steel utensil,pressure cooker,frying pan," +
            "brass pot,metal scrap,nails,old keys,lock,aluminium foil,paint tin,iron chair,steel plate," +
            "spoon,bicycle rim,window grill,metal pipe,tawa,kadai,bolt,wire mesh",
        ["EWaste"] = "mobile phone,phone charger,laptop,keyboard,computer mouse,earphones,remote control," +
            "battery,television,monitor,printer,router,power bank,ceiling fan motor,mixer grinder," +
            "electric iron,set top box,speaker,camera,calculator,led bulb,extension board,hard disk,cpu",
    };

    public List<(string Name, string Label)> Generate(int seed)
    {
        var rng = new Random(seed);
        var labels = options.Value.Categories.Select(c => c.Name).ToList();
        var perLabel = options.Value.ItemCount / labels.Count;

        return labels
            .SelectMany(label => Variants(s_baseNames[label].Split(','), rng)
                .Distinct()
                .Take(perLabel)
                .Select(name => (name, label)))
            .ToList();
    }

    private static IEnumerable<string> Variants(string[] names, Random rng)
    {
        // Lazy: clean names come first, then the noisy ones, until the caller has enough.
        string[] prefixes = ["", "old ", "purana ", "used "];
        foreach (var prefix in prefixes)
        {
            foreach (var name in names)
            {
                yield return prefix + name;
            }
        }

        foreach (var name in names)
        {
            yield return DropLetter(name, rng); // "newspapr"
            yield return SwapLetters(name, rng); // "botlte"
            yield return name.Replace('c', 'k'); // "plastik"
            yield return "broken " + name;
        }
    }

    private static string DropLetter(string name, Random rng) => name.Remove(rng.Next(1, name.Length), 1);

    private static string SwapLetters(string name, Random rng)
    {
        var letters = name.ToCharArray();
        var i = rng.Next(0, letters.Length - 1);
        (letters[i], letters[i + 1]) = (letters[i + 1], letters[i]);
        return new string(letters);
    }
}