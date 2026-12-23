using System;
using System.Collections.Generic;

namespace PocketMog.Pet;

/// <summary>
/// Tipos en los que se agrupan los muebles y la ropa, para encontrarlos en la tienda y en la casa.
/// El nombre de cada uno está en los textos con la clave "group.{tipo}".
/// </summary>
public static class ItemGroups
{
    /// <summary>Todos los tipos, en el orden en que salen.</summary>
    public static readonly string[] Order =
    {
        "beds", "seats", "rugs", "lights", "plants", "wall", "storage", "music", "water", "decor",
        "fur", "pom", "wings", "hat", "accessory", "outfit",
    };

    private static readonly Dictionary<string, string> Furniture = new()
    {
        ["furn_bed"] = "beds",
        ["furn_cushion"] = "seats",
        ["furn_beanbag"] = "seats",
        ["furn_mogthrone"] = "seats",
        ["furn_lamp"] = "lights",
        ["furn_chandelier"] = "lights",
        ["furn_paperlanterns"] = "lights",
        ["furn_adv_lantern"] = "lights",
        ["furn_fireplace"] = "lights",
        ["furn_aurora"] = "lights",
        ["furn_plant"] = "plants",
        ["furn_cactus"] = "plants",
        ["furn_plantshelf"] = "plants",
        ["furn_adv_flowerpot"] = "plants",
        ["furn_window"] = "wall",
        ["furn_starwindow"] = "wall",
        ["furn_painting"] = "wall",
        ["furn_poster"] = "wall",
        ["furn_map"] = "wall",
        ["furn_mirror"] = "wall",
        ["furn_clock"] = "wall",
        ["furn_calendar"] = "wall",
        ["furn_banner"] = "wall",
        ["furn_adv_banner"] = "wall",
        ["furn_bookshelf"] = "storage",
        ["furn_wardrobe"] = "storage",
        ["furn_shelf"] = "storage",
        ["furn_toybox"] = "storage",
        ["furn_chest"] = "storage",
        ["furn_teatable"] = "storage",
        ["furn_piano"] = "music",
        ["furn_orchestrion"] = "music",
        ["furn_musicbox"] = "music",
        ["furn_easel"] = "music",
        ["furn_bathtub"] = "water",
        ["furn_aquarium"] = "water",
        ["furn_lake_tank"] = "water",
        ["furn_platinum_fish"] = "wall",
        ["furn_bug_case"] = "wall",
        ["furn_firefly_jar"] = "lights",
        ["furn_beast_case"] = "storage",
        ["furn_treasure"] = "storage",
        ["furn_pomfountain"] = "water",
        ["furn_adv_shell"] = "water",
        ["furn_town_throne"] = "seats",
        ["furn_town_harp"] = "music",
        ["furn_museum_tank"] = "water",
        ["furn_farm_rug"] = "rugs",
        ["furn_farm_vane"] = "wall",
        ["furn_smith_shield"] = "wall",
        ["furn_smith_horseshoe"] = "wall",
        ["furn_club_globe"] = "lights",
        ["furn_smith_lamp"] = "lights",
        ["furn_smith_brazier"] = "lights",
    };

    /// <summary>El tipo de un mueble o de una prenda; null si no se agrupa (comida, juguetes, fondos).</summary>
    public static string? Of(ItemDef item) => item.Kind switch
    {
        ItemKind.Skin => item.Part.ToString().ToLowerInvariant(),
        ItemKind.Furniture when item.Found => item.Slot == Slot.Rug ? "rugs" : "wall",
        ItemKind.Furniture when Furniture.TryGetValue(item.Id, out var group) => group,
        ItemKind.Furniture when item.Id == "furn_case_board" || item.Id.StartsWith("furn_photo_", StringComparison.Ordinal) || item.Id.StartsWith("furn_duo_", StringComparison.Ordinal) => "wall",
        ItemKind.Furniture when item.Id.StartsWith("furn_bed_", StringComparison.Ordinal) => "beds",
        ItemKind.Furniture when item.Id.StartsWith("furn_sofa_", StringComparison.Ordinal) => "seats",
        ItemKind.Furniture when item.Id.StartsWith("furn_rug_", StringComparison.Ordinal) => "rugs",
        ItemKind.Furniture => "decor",
        _ => null,
    };
}
