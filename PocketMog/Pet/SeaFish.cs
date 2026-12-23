using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

/// <summary>Lo que vive en alta mar. No es del lago: no va al museo ni cuenta en su álbum; el marinero tiene el suyo.</summary>
public static partial class SeaCatalog
{
    public const string Coast = "sea_coast";
    public const string Reef = "sea_reef";
    public const string Abyss = "sea_abyss";

    /// <summary>Las tres aguas, de la más tranquila a la más honda, y las velas que hacen falta para llegar.</summary>
    public static readonly SeaZoneDef[] Zones =
    {
        new(Coast, 0, 0x62C8D8, 0x2A6FA8),
        new(Reef, 1, 0x4FD0C0, 0x24608E),
        new(Abyss, 2, 0x3C78C0, 0x141E4C),
    };

    public static readonly FishDef[] Fish =
    {
        // Bahía Pompón, con caña.
        new("foam_herring", Coast, FishRarity.Common, FishShape.Slim, FishMood.Nervous, 12f, 28f, 0.25f, 0x8FB8DC, 0xF6FBFF, 0x5C86B4) { Pattern = FishPattern.Half, Cook = true, Asked = true },
        new("deck_mackerel", Coast, FishRarity.Common, FishShape.Classic, FishMood.Calm, 20f, 45f, 1.1f, 0x4FA6A0, 0xF2F8EE, 0x2E7470) { Pattern = FishPattern.Zigzag, Cook = true, Asked = true },
        new("sun_sole", Coast, FishRarity.Common, FishShape.Flat, FishMood.Calm, 18f, 42f, 1.2f, 0xE0B468, 0xFBEFD2, 0xB98234) { Pattern = FishPattern.Spots, Time = FishTime.Day, Cook = true, Asked = true },
        new("moon_squidlet", Coast, FishRarity.Common, FishShape.Squid, FishMood.Diver, 10f, 30f, 0.5f, 0xE6B6D8, 0xFFF0FA, 0xB878B0) { Pattern = FishPattern.Spots, Time = FishTime.Night, Cook = true, Asked = true },
        new("anchor_crab", Coast, FishRarity.Uncommon, FishShape.Crab, FishMood.Strong, 14f, 34f, 2.4f, 0x5C7CB0, 0xDCE8F8, 0x34507E) { Pattern = FishPattern.Spots, Asked = true },
        new("kupo_bass", Coast, FishRarity.Uncommon, FishShape.Classic, FishMood.Strong, 35f, 80f, 5.5f, 0xB8C4D4, 0xFFFFFF, 0xE05868) { Pattern = FishPattern.Scales, Extra = FishExtra.Pom, Cook = true, Asked = true },
        new("squall_flyer", Coast, FishRarity.Rare, FishShape.Slim, FishMood.Jumper, 22f, 48f, 0.9f, 0x5A6EC8, 0xE4ECFF, 0xF2D25A) { Pattern = FishPattern.Zigzag, Sky = FishSky.Storm },
        new("pearl_seahorse", Coast, FishRarity.Rare, FishShape.Seahorse, FishMood.Nervous, 9f, 22f, 0.12f, 0xF4DCE8, 0xFFFFFF, 0xD8A0C4) { Pattern = FishPattern.Rings, Extra = FishExtra.Crown, Time = FishTime.Twilight },

        // Arrecife Coral, con caña.
        new("clown_pom", Reef, FishRarity.Common, FishShape.Round, FishMood.Nervous, 8f, 18f, 0.2f, 0xF58A3C, 0xFFF4E4, 0xE05C28) { Pattern = FishPattern.Band, Extra = FishExtra.Pom, Time = FishTime.Day },
        new("coral_snapper", Reef, FishRarity.Common, FishShape.Tall, FishMood.Calm, 25f, 60f, 3.4f, 0xEE6E78, 0xFFE2DE, 0xC0404E) { Pattern = FishPattern.Scales, Cook = true, Asked = true },
        new("bubble_puffer", Reef, FishRarity.Common, FishShape.Puffer, FishMood.Diver, 14f, 36f, 2f, 0x74CDE0, 0xF4FDFF, 0x3E9AB8) { Pattern = FishPattern.Spots, Asked = true },
        new("ribbon_moray", Reef, FishRarity.Uncommon, FishShape.Eel, FishMood.Strong, 60f, 150f, 6f, 0x3E72D4, 0xF6E07A, 0xF2C63C) { Pattern = FishPattern.Stripes, Time = FishTime.Night },
        new("rainbow_jelly", Reef, FishRarity.Uncommon, FishShape.Jelly, FishMood.Calm, 20f, 55f, 1.4f, 0xC79AF0, 0xFFF2FF, 0x7FD8E8) { Pattern = FishPattern.Rings },
        new("imperial_shrimp", Reef, FishRarity.Uncommon, FishShape.Shrimp, FishMood.Jumper, 12f, 30f, 0.4f, 0xF08A6E, 0xFFE8DA, 0xC8543E) { Pattern = FishPattern.Stripes, Extra = FishExtra.Crown, Cook = true, Asked = true },
        new("thunder_sole", Reef, FishRarity.Rare, FishShape.Flat, FishMood.Strong, 30f, 75f, 4.6f, 0x6A62B8, 0xE8E4FF, 0xF6DC4E) { Pattern = FishPattern.Zigzag, Sky = FishSky.Storm },
        new("queen_angelfish", Reef, FishRarity.Rare, FishShape.Tall, FishMood.Nervous, 18f, 42f, 1.5f, 0x4C8CE4, 0xFFE88A, 0xF4C23E) { Pattern = FishPattern.Scales, Extra = FishExtra.Crown, Time = FishTime.Day, Sky = FishSky.Clear },

        // Fosa Estrellada, con caña.
        new("glass_fish", Abyss, FishRarity.Common, FishShape.Slim, FishMood.Nervous, 10f, 26f, 0.2f, 0xBFE6F2, 0xFFFFFF, 0x86C2DA) { Extra = FishExtra.Crystal },
        new("ink_squid", Abyss, FishRarity.Common, FishShape.Squid, FishMood.Diver, 25f, 80f, 4f, 0x5C4C92, 0xD6CCF4, 0x3A2E66) { Pattern = FishPattern.Spots, Cook = true, Asked = true },
        new("ghost_eel", Abyss, FishRarity.Common, FishShape.Eel, FishMood.Calm, 40f, 110f, 2.6f, 0xD4DCE8, 0xFFFFFF, 0x9CAAC4) { Pattern = FishPattern.Rings, Time = FishTime.Night },
        new("lamp_angler", Abyss, FishRarity.Uncommon, FishShape.Angler, FishMood.Strong, 30f, 85f, 9f, 0x6A4E64, 0xE0C8D0, 0x46303F) { Extra = FishExtra.Lamp },
        new("blue_tuna", Abyss, FishRarity.Uncommon, FishShape.Classic, FishMood.Strong, 90f, 220f, 160f, 0x2F5FA8, 0xEAF2FC, 0xF0C44A) { Pattern = FishPattern.Half, Cook = true, Asked = true },
        new("star_grouper", Abyss, FishRarity.Rare, FishShape.Round, FishMood.Strong, 60f, 140f, 48f, 0x3A4286, 0xC4CCF8, 0x6C78D8) { Pattern = FishPattern.Stars, Time = FishTime.Night },
        new("storm_marlin", Abyss, FishRarity.Rare, FishShape.Sword, FishMood.Jumper, 150f, 320f, 210f, 0x35508C, 0xDCE6FA, 0x7FA4F0) { Pattern = FishPattern.Stripes, Sky = FishSky.Storm },
        new("abyss_king", Abyss, FishRarity.Legend, FishShape.Angler, FishMood.Diver, 80f, 190f, 70f, 0x3E2A5C, 0xCBB2F0, 0x8A5CD8) { Pattern = FishPattern.Stars, Extra = FishExtra.Crown, Time = FishTime.Night },

        // Con arpón, de un solo tiro.
        new("silver_barracuda", Coast, FishRarity.Uncommon, FishShape.Slim, FishMood.Nervous, 60f, 150f, 14f, 0xA8B8C8, 0xF8FCFF, 0x6C7E94) { Pattern = FishPattern.Stripes, Hp = 1, Cook = true, Asked = true },
        new("sand_octopus", Coast, FishRarity.Uncommon, FishShape.Octopus, FishMood.Calm, 30f, 90f, 6f, 0xDE8E5E, 0xFFE2C8, 0xB0603A) { Pattern = FishPattern.Spots, Hp = 1, Cook = true, Asked = true },
        new("beach_ray", Coast, FishRarity.Common, FishShape.Manta, FishMood.Calm, 40f, 110f, 12f, 0xCDB088, 0xFBF2E0, 0x9C7E54) { Pattern = FishPattern.Spots, Hp = 1, Asked = true },
        new("needle_gar", Reef, FishRarity.Common, FishShape.Sword, FishMood.Nervous, 50f, 120f, 7f, 0x58B49C, 0xF0FFF8, 0x32806C) { Hp = 1, Cook = true, Asked = true },
        new("giant_lobster", Reef, FishRarity.Uncommon, FishShape.Shrimp, FishMood.Strong, 40f, 100f, 9f, 0xD84848, 0xFFD8C8, 0x9C2A30) { Pattern = FishPattern.Spots, Hp = 1, Cook = true, Asked = true },
        new("fire_octopus", Reef, FishRarity.Rare, FishShape.Octopus, FishMood.Nervous, 40f, 120f, 11f, 0xE8503C, 0xFFD890, 0xF4A83C) { Pattern = FishPattern.Rings, Time = FishTime.Night, Hp = 1 },
        new("eagle_ray", Reef, FishRarity.Uncommon, FishShape.Manta, FishMood.Calm, 90f, 210f, 80f, 0x3C5E96, 0xF4FAFF, 0x26406C) { Pattern = FishPattern.Stars, Time = FishTime.Day, Hp = 1, Asked = true },
        new("moon_sunfish", Abyss, FishRarity.Uncommon, FishShape.Tall, FishMood.Calm, 120f, 260f, 600f, 0xC2CBDC, 0xFFFFFF, 0x8E9AB4) { Pattern = FishPattern.Spots, Extra = FishExtra.Moon, Hp = 1 },
        new("frilled_eel", Abyss, FishRarity.Common, FishShape.Eel, FishMood.Strong, 90f, 200f, 20f, 0x7A5A6C, 0xE6CCD6, 0xC8485C) { Pattern = FishPattern.Stripes, Hp = 1, Asked = true },
        new("vampire_squid", Abyss, FishRarity.Rare, FishShape.Squid, FishMood.Diver, 40f, 110f, 8f, 0x8C2438, 0xF2B4B8, 0x54101F) { Pattern = FishPattern.Spots, Extra = FishExtra.Flame, Time = FishTime.Night, Hp = 1 },

        // Las grandes: aguantan varios arponazos y embisten.
        new("bandit_shark", Coast, FishRarity.Rare, FishShape.Shark, FishMood.Strong, 180f, 340f, 320f, 0x6E88A8, 0xF4F8FC, 0x4C6484) { Pattern = FishPattern.Half, Hp = 4, Worth = 50 },
        new("titan_crab", Coast, FishRarity.Rare, FishShape.Crab, FishMood.Strong, 120f, 240f, 180f, 0xD05A3C, 0xFFE0C4, 0x8E3222) { Pattern = FishPattern.Spots, Hp = 5, Worth = 58 },
        new("great_sword", Reef, FishRarity.Rare, FishShape.Sword, FishMood.Jumper, 240f, 460f, 540f, 0x3E6EA8, 0xEAF4FF, 0x24487A) { Pattern = FishPattern.Half, Time = FishTime.Day, Hp = 6, Worth = 75 },
        new("ghost_manta", Reef, FishRarity.Rare, FishShape.Manta, FishMood.Calm, 300f, 650f, 1300f, 0x8EA2D8, 0xFFFFFF, 0x6272B8) { Pattern = FishPattern.Rings, Extra = FishExtra.Moon, Time = FishTime.Night, Hp = 6, Worth = 80 },
        new("thunder_eel", Reef, FishRarity.Rare, FishShape.Eel, FishMood.Nervous, 280f, 600f, 260f, 0x3A4A9C, 0xFFF0A0, 0xFFD83C) { Pattern = FishPattern.Zigzag, Sky = FishSky.Storm, Hp = 7, Worth = 96 },
        new("iron_coelacanth", Abyss, FishRarity.Rare, FishShape.Armored, FishMood.Strong, 180f, 380f, 420f, 0x5E7486, 0xD8E2EA, 0x3A4C5C) { Pattern = FishPattern.Scales, Extra = FishExtra.Rune, Hp = 8, Worth = 105 },
        new("kraken", Abyss, FishRarity.Legend, FishShape.Octopus, FishMood.Strong, 700f, 1500f, 5200f, 0x6E3A8C, 0xF0C8F0, 0x42205C) { Pattern = FishPattern.Rings, Extra = FishExtra.Crown, Time = FishTime.Night, Hp = 12, Worth = 200 },
        new("sea_dragon", Abyss, FishRarity.Legend, FishShape.Dragon, FishMood.Jumper, 900f, 2100f, 7600f, 0x2E9C94, 0xF4F0C0, 0xF2B23E) { Pattern = FishPattern.Scales, Extra = FishExtra.Horn, Sky = FishSky.Storm, Hp = 14, Worth = 280 },
    };

    private static readonly Dictionary<string, FishDef> ById = Fish.ToDictionary(f => f.Id);

    public static FishDef? Get(string? id) => id != null && ById.TryGetValue(id, out var f) ? f : null;

    public static bool Is(string id) => ById.ContainsKey(id);

    public static SeaZoneDef Zone(string? id) => Zones.FirstOrDefault(z => z.Id == id) ?? Zones[0];

    /// <summary>Lo que sale con caña, lo que se arponea de un tiro y lo grande.</summary>
    public static IEnumerable<FishDef> Rod(string zone) => Fish.Where(f => f.Zone == zone && f.Hp == 0);

    public static IEnumerable<FishDef> Small(string zone) => Fish.Where(f => f.Zone == zone && f.Hp == 1);

    public static IEnumerable<FishDef> Big(string zone) => Fish.Where(f => f.Zone == zone && f.Hp > 1);

    /// <summary>Todo lo que vale para cocinar «con pescado».</summary>
    public static readonly FishDef[] Cooked = Fish.Where(f => f.Cook).ToArray();
}

/// <summary>Unas aguas: nivel de velas que piden y sus colores, arriba y en lo hondo.</summary>
public sealed record SeaZoneDef(string Id, int Sails, uint Top, uint Deep)
{
    public string NameKey => "sea.zone." + Id[4..];
}
