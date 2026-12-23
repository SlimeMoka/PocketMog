using System;
using System.Linq;
using PocketMog.Localization;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Nombres y frases del pueblo que se montan con varios textos.</summary>
public static class TownText
{
    public static string Name(string neighbor) => TownView.Neighbor(neighbor).Name;

    /// <summary>La cosa que ha perdido, dicha por su dueño (sección «perdidos» de sus charlas).</summary>
    public static string Lost(ErrandData e)
    {
        var list = TownTalk.Book(e.Neighbor).Of("perdidos");
        return list.Count == 0 ? Loc.T("town.pk.lost") : list[Math.Clamp(int.TryParse(e.Item, out var i) ? i : 0, 0, list.Count - 1)];
    }

    /// <summary>Nombre de un sitio por dentro.</summary>
    public static string Room(string room)
    {
        if (TownRooms.WingOf(room) is { } wing)
            return Loc.T("town.wing." + wing);
        if (TownMap.Building(room) is not { } b)
            return Loc.T("club.name");
        return b.Kind == TownKind.House ? Loc.T("town.house", Name(b.Owner!)) : Loc.T(b.NameKey);
    }

    /// <summary>Charlas cortas que hay entre dos vecinos (town.duo.Na y town.duo.Nb).</summary>
    public const int Duos = 16;

    /// <summary>Voces de quien vende en el bazar (town.bz.cry.N), saludos, charlas, despedidas y gracias.</summary>
    public const int Cries = 12;
    public const int SailorCries = 7;
    public const int VendorHellos = 5;
    public const int VendorChats = 10;
    public const int VendorThanks = 4;
    public const int VendorByes = 3;

    /// <summary>Un sitio con su artículo, para meterlo en una frase: «la plaza», «casa de Pukla», «su casa».</summary>
    public static string Place(string neighbor, string? place)
    {
        if (place == null)
            return Loc.T("town.pl.plaza");
        if (!place.StartsWith("house_", StringComparison.Ordinal))
            return Loc.T("town.pl." + place);
        var owner = place[6..];
        return owner == neighbor ? Loc.T("town.pl.own") : Loc.T("town.pl.house", Name(owner));
    }

    /// <summary>Lo que hace un vecino en ese rato: «trabajando en La Fragua», «de visita en casa de Pukla»...</summary>
    public static string Stay(string neighbor, TownStay stay) => stay.Kind switch
    {
        "home" or "sleep" or "stroll" => Loc.T("town.st." + stay.Kind),
        "spot" or "shop" => Loc.T("town.st.in", Place(neighbor, stay.Building ?? stay.Spot)),
        _ => Loc.T("town.st." + stay.Kind, Place(neighbor, stay.Building)),
    };

    /// <summary>Letrero de algo de una habitación.</summary>
    public static string Spot(string room, string spot)
    {
        if (spot.StartsWith("wing_", StringComparison.Ordinal))
            return Loc.T("town.wing." + TownRooms.WingOf("museum_" + spot[5..]));
        if (spot.StartsWith("set:", StringComparison.Ordinal))
            return MuseumCatalog.Set(spot[4..]) is { } s ? Set(s) : string.Empty;
        if (room.StartsWith("house_", StringComparison.Ordinal))
            return Loc.T("town.look");
        return Loc.T($"town.s.{room}.{spot}");
    }

    public static string Set(MuseumSet s) => Loc.T(s.NameKey ?? "town.set." + s.Id);
}
