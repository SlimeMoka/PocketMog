using System;
using System.Collections.Generic;

namespace PocketMog.Pet;

/// <summary>Qué es cada uno de los 6 hallazgos de un mapa.</summary>
public enum FindKind
{
    Fur,
    Pom,
    Wings,
    Toy,
    Furniture,
    GardenDecor,
}

/// <summary>Datos de un hallazgo, sacados de su id ("find_{mapa}_{n}").</summary>
public readonly record struct FindInfo(uint Map, int Index, FindKind Kind, float Hue, int Variant)
{
    public string Id => FindCatalog.Id(Map, Index);
}

/// <summary>
/// Objetos que el moogle encuentra (rara vez) en los mapas por los que pasas: seis por mapa
/// (un pelaje, un pompón, unas alas, un juguete, un mueble y un adorno del huerto), cada uno con un color propio de ese mapa.
/// No se venden ni se ganan con logros: solo se encuentran.
/// El «mapa» es el nombre del lugar del juego (PlaceName), así las versiones de un mismo sitio cuentan como uno.
/// </summary>
public static class FindCatalog
{
    public const int PerMap = 6;
    private const string Prefix = "find_";

    private static readonly Dictionary<string, ItemDef> Cache = new();

    /// <summary>Nombre del lugar en el idioma del juego (lo pone el servicio con los datos del juego).</summary>
    public static Func<uint, string?>? PlaceName { get; set; }

    public static string Id(uint map, int index) => $"{Prefix}{map}_{index}";

    public static bool IsFind(string? id) => id != null && id.StartsWith(Prefix, StringComparison.Ordinal);

    public static FindInfo? Parse(string? id)
    {
        if (!IsFind(id))
            return null;
        var rest = id.AsSpan(Prefix.Length);
        var sep = rest.IndexOf('_');
        if (sep <= 0 || !uint.TryParse(rest[..sep], out var map) || !int.TryParse(rest[(sep + 1)..], out var index) || index is < 0 or >= PerMap)
            return null;
        var h = Hash(map, index);
        return new FindInfo(map, index, (FindKind)index, (h & 0xFFFF) / 65536f, (int)((h >> 16) % 3));
    }

    /// <summary>El objeto de tienda equivalente, para que se pueda usar como los demás.</summary>
    public static ItemDef? Item(string id)
    {
        if (Cache.TryGetValue(id, out var def))
            return def;
        if (Parse(id) is not { } f)
            return null;
        def = f.Kind switch
        {
            FindKind.Fur => new ItemDef(id, ItemKind.Skin, 0) { Part = SkinPart.Fur, Found = true },
            FindKind.Pom => new ItemDef(id, ItemKind.Skin, 0) { Part = SkinPart.Pom, Found = true },
            FindKind.Wings => new ItemDef(id, ItemKind.Skin, 0) { Part = SkinPart.Wings, Found = true },
            FindKind.Toy => new ItemDef(id, ItemKind.Toy, 0) { Happy = 24 + (f.Variant * 3), Energy = 5, Found = true },
            FindKind.Furniture => new ItemDef(id, ItemKind.Furniture, 0) { Slot = FurnitureSlot(f.Variant), Found = true },
            _ => new ItemDef(id, ItemKind.GardenDecor, 0) { GardenSlot = GardenDecorSlot(f.Variant), Found = true },
        };
        Cache[id] = def;
        return def;
    }

    /// <summary>Parterre de flores, estatua o seto recortado.</summary>
    public static GardenSlot GardenDecorSlot(int variant) => variant switch
    {
        0 => GardenSlot.Left,
        1 => GardenSlot.Right,
        _ => GardenSlot.Scarecrow,
    };

    public static Slot FurnitureSlot(int variant) => variant switch
    {
        0 => Slot.WallLeft,
        1 => Slot.WallRight,
        _ => Slot.Rug,
    };

    /// <summary>"Pelaje de Limsa Lominsa": plantilla traducida + nombre del lugar.</summary>
    public static string Name(string id, Func<string, object[], string> translate)
    {
        if (Parse(id) is not { } f)
            return id;
        var kind = f.Kind switch
        {
            FindKind.Toy => "find.toy" + f.Variant,
            FindKind.Furniture => "find.furn" + f.Variant,
            FindKind.GardenDecor => "find.gdec" + f.Variant,
            _ => "find." + f.Kind.ToString().ToLowerInvariant(),
        };
        return translate(kind, new object[] { MapName(f.Map) });
    }

    public static string MapName(uint map)
    {
        var name = PlaceName?.Invoke(map);
        return string.IsNullOrWhiteSpace(name) ? $"#{map}" : name;
    }

    private static uint Hash(uint map, int index)
    {
        unchecked
        {
            var h = (map * 2654435761u) ^ ((uint)(index + 1) * 40503u);
            h ^= h >> 15;
            h *= 2246822519u;
            h ^= h >> 13;
            h *= 3266489917u;
            h ^= h >> 16;
            return h;
        }
    }
}
