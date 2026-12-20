using System;

namespace PocketMog.Pet;

/// <summary>
/// Nombres de moogle al azar: a veces uno de la lista, a veces uno nuevo hecho con sílabas
/// al estilo moogle (Mog-, Ku-, Pu-, -li, -nel, -po...).
/// </summary>
public static class MogNames
{
    private static readonly string[] Classic =
    {
        "Mogli", "Kupek", "Moglin", "Pukla", "Momomo", "Kupo", "Mogtaro", "Pukno", "Moglet", "Kupli",
        "Mogsy", "Pipimo", "Mogwin", "Kumop", "Moguri", "Puksi", "Mogmi", "Kuponel", "Mognet", "Pomkin",
        "Mogrin", "Kukulo", "Moppo", "Pukmo", "Mogella", "Kupalo", "Momimo", "Pomopo", "Mogmon", "Kuplu",
    };

    private static readonly string[] Starts = { "Mog", "Ku", "Pu", "Mo", "Po", "Pom", "Mu", "Ki", "Mi", "Pi" };

    private static readonly string[] Middles = { "", "", "po", "ku", "mo", "pi", "li", "ri", "ka" };

    private static readonly string[] Ends = { "li", "nel", "po", "mo", "ki", "lin", "pu", "ry", "sy", "to", "ni", "kin", "let", "mu" };

    public static string Random(Random? rng = null)
    {
        rng ??= System.Random.Shared;
        if (rng.Next(2) == 0)
            return Classic[rng.Next(Classic.Length)];

        var name = Starts[rng.Next(Starts.Length)] + Middles[rng.Next(Middles.Length)] + Ends[rng.Next(Ends.Length)];
        return name.Length > 12 ? name[..12] : name;
    }
}
