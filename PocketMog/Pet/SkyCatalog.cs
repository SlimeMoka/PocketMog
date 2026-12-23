using System.Linq;
using System.Numerics;

namespace PocketMog.Pet;

/// <summary>Una constelación: sus estrellas en el orden en que se unen, en una caja de 100 × 80. <see cref="Closed"/>: la última vuelve a la primera.</summary>
public sealed record SkyFigure(string Id, bool Closed, Vector2[] Stars)
{
    public string NameKey => "sky." + Id;

    public string LoreKey => "sky." + Id + ".d";
}

/// <summary>El cielo de la colina: las doce constelaciones del atlas.</summary>
public static class SkyCatalog
{
    public static readonly SkyFigure[] All =
    {
        // Fáciles: cinco o seis estrellas.
        new("kite", true, new Vector2[] { new(50, 6), new(78, 34), new(50, 74), new(22, 34) }),
        new("wave", false, new Vector2[] { new(6, 58), new(26, 30), new(52, 16), new(70, 30), new(56, 46), new(94, 62) }),
        new("lantern", true, new Vector2[] { new(50, 4), new(72, 22), new(66, 62), new(34, 62), new(28, 22) }),
        new("boat", false, new Vector2[] { new(8, 52), new(24, 74), new(76, 74), new(92, 52), new(50, 52), new(50, 6), new(84, 42) }),
        new("mushroom", true, new Vector2[] { new(50, 6), new(86, 34), new(62, 40), new(64, 74), new(36, 74), new(38, 40), new(14, 34) }),
        new("key", false, new Vector2[] { new(18, 22), new(34, 8), new(46, 26), new(30, 38), new(62, 54), new(88, 70), new(94, 56) }),

        // Con más vueltas.
        new("nut", true, new Vector2[] { new(50, 4), new(66, 16), new(84, 26), new(74, 54), new(50, 76), new(26, 54), new(16, 26), new(34, 16) }),
        new("snail", false, new Vector2[] { new(4, 70), new(24, 72), new(80, 72), new(88, 42), new(66, 18), new(42, 32), new(48, 54), new(66, 48) }),
        new("teapot", true, new Vector2[] { new(50, 8), new(70, 26), new(94, 22), new(76, 52), new(66, 74), new(34, 74), new(22, 46), new(6, 30), new(30, 26) }),
        new("fish", true, new Vector2[] { new(6, 40), new(28, 18), new(56, 14), new(76, 36), new(96, 14), new(94, 66), new(76, 44), new(54, 66), new(26, 62) }),
        new("chocobo", false, new Vector2[] { new(10, 26), new(26, 14), new(38, 28), new(36, 46), new(62, 42), new(92, 20), new(80, 56), new(56, 62), new(54, 78) }),
        new("moogle", true, new Vector2[] { new(50, 2), new(56, 22), new(74, 12), new(78, 36), new(66, 54), new(72, 76), new(28, 76), new(34, 54), new(22, 36), new(26, 12), new(44, 22) }),
    };

    public static SkyFigure? Get(string id) => All.FirstOrDefault(f => f.Id == id);
}
