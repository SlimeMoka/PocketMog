namespace PocketMog.Pet;

/// <summary>Los 120 bichos de los Bosques Moguris: 10 por bosque (4 comunes, 3 poco comunes, 2 raros y 1 legendario).</summary>
public static partial class WoodsCatalog
{
    // Id, bosque, rareza, forma, cómo se mueve, tamaño (cm) del más pequeño y del más grande, peso (g) del más grande y colores (cuerpo, tripa o alas claras, y dibujo).
    public static readonly BugDef[] Bugs =
    {
        // oaks
        new("acorn_beetle", "oaks", FishRarity.Common, BugShape.Beetle, BugMood.Crawl, 1.5f, 3.6f, 4f, 0xB07A45, 0xE8C088, 0x7A4E2A) { Pattern = FishPattern.Half },
        new("oak_blue", "oaks", FishRarity.Common, BugShape.Butterfly, BugMood.Flutter, 3f, 6.5f, 0.6f, 0x6FA8E8, 0xCFE4FF, 0x3F6FB8) { Pattern = FishPattern.Rings },
        new("leaf_hopper", "oaks", FishRarity.Common, BugShape.Hopper, BugMood.Hop, 2f, 5f, 1.5f, 0x8CC25E, 0xE2F2B8, 0x5C9440) { Pattern = FishPattern.Stripes, Extra = FishExtra.Leaf, Time = FishTime.Day },
        new("porch_moth", "oaks", FishRarity.Common, BugShape.Moth, BugMood.Spiral, 3f, 7f, 0.9f, 0xC9B08C, 0xF2E4CC, 0x8E7250) { Pattern = FishPattern.Band, Time = FishTime.Night },
        new("pompom_bee", "oaks", FishRarity.Uncommon, BugShape.Bee, BugMood.Spiral, 2f, 4.6f, 1.8f, 0xF6C84C, 0xFFF3C4, 0x6A4A3A) { Pattern = FishPattern.Stripes, Extra = FishExtra.Pom },
        new("oak_stag", "oaks", FishRarity.Uncommon, BugShape.Stag, BugMood.Crawl, 4f, 8.5f, 9f, 0x7A5038, 0xC89A6A, 0x4E3226),
        new("rainy_snail", "oaks", FishRarity.Uncommon, BugShape.Snail, BugMood.Crawl, 3f, 7f, 14f, 0xD8B88C, 0xF4E2C4, 0x9A6E4C) { Pattern = FishPattern.Rings, Sky = FishSky.Rain },
        new("gold_mantis", "oaks", FishRarity.Rare, BugShape.Mantis, BugMood.Dart, 6f, 12f, 7f, 0xC6C04A, 0xF2F0B4, 0x8A8428) { Time = FishTime.Day, Sky = FishSky.Clear },
        new("whisper_moth", "oaks", FishRarity.Rare, BugShape.Moth, BugMood.Blink, 6f, 13f, 2.4f, 0x8E86B8, 0xDAD6F2, 0x5C548C) { Style = 1, Pattern = FishPattern.Stars, Extra = FishExtra.Moon, Time = FishTime.Night, Sky = FishSky.Clear },
        new("oak_king", "oaks", FishRarity.Legend, BugShape.Stag, BugMood.Spiral, 9f, 17f, 32f, 0x5E7A3E, 0xD2DCA0, 0xC8A040) { Style = 1, Pattern = FishPattern.Scales, Extra = FishExtra.Crown, Time = FishTime.Twilight },

        // mushrooms
        new("cap_ladybug", "mushrooms", FishRarity.Common, BugShape.Ladybug, BugMood.Crawl, 1f, 2.6f, 1f, 0xE05A50, 0xFFE0D0, 0x4A3240) { Pattern = FishPattern.Spots },
        new("spore_moth", "mushrooms", FishRarity.Common, BugShape.Moth, BugMood.Flutter, 2.5f, 6f, 0.7f, 0xD8C4E4, 0xF6EEFA, 0xA486BC) { Pattern = FishPattern.Spots },
        new("damp_worm", "mushrooms", FishRarity.Common, BugShape.Caterpillar, BugMood.Crawl, 3f, 8f, 5f, 0xC8A0B0, 0xF4DCE4, 0x96687C) { Pattern = FishPattern.Stripes, Sky = FishSky.Rain },
        new("truffle_ant", "mushrooms", FishRarity.Common, BugShape.Ant, BugMood.Crawl, 1f, 2.4f, 0.5f, 0x6E4E48, 0xB08C7C, 0x46302E) { Time = FishTime.Day },
        new("bell_cricket", "mushrooms", FishRarity.Uncommon, BugShape.Hopper, BugMood.Hop, 2f, 4.8f, 1.4f, 0x7A6A58, 0xC8B898, 0x4C4036) { Style = 1, Time = FishTime.Night },
        new("parasol_spider", "mushrooms", FishRarity.Uncommon, BugShape.Spider, BugMood.Crawl, 2.5f, 6f, 3f, 0xE8D2B0, 0xFFF4DE, 0xC06A54) { Pattern = FishPattern.Spots },
        new("glowcap_fly", "mushrooms", FishRarity.Uncommon, BugShape.Firefly, BugMood.Blink, 1.8f, 4f, 0.6f, 0x5C7C8C, 0xA8E8D8, 0x6CF0C0) { Extra = FishExtra.Lamp, Time = FishTime.Night },
        new("fog_snail", "mushrooms", FishRarity.Rare, BugShape.Snail, BugMood.Blink, 6f, 13f, 38f, 0x9AA4B8, 0xDCE2EC, 0x64708C) { Style = 1, Pattern = FishPattern.Rings, Sky = FishSky.Fog },
        new("velvet_weevil", "mushrooms", FishRarity.Rare, BugShape.Beetle, BugMood.Hop, 4f, 8f, 8f, 0xA04A6C, 0xF0C0D0, 0x6C2C48) { Style = 3, Pattern = FishPattern.Stars, Time = FishTime.Twilight },
        new("spore_oracle", "mushrooms", FishRarity.Legend, BugShape.Moth, BugMood.Blink, 12f, 22f, 9f, 0x7C5AA8, 0xE8D4FF, 0xF0A050) { Style = 2, Pattern = FishPattern.Rings, Extra = FishExtra.Rune, Time = FishTime.Night },

        // bamboo
        new("cane_stick", "bamboo", FishRarity.Common, BugShape.Stick, BugMood.Crawl, 6f, 14f, 3f, 0xA8BC6A, 0xDCE8A8, 0x748A3C),
        new("panda_beetle", "bamboo", FishRarity.Common, BugShape.Beetle, BugMood.Crawl, 2f, 4.4f, 4f, 0xF2F0EA, 0xFFFFFF, 0x3A363E) { Pattern = FishPattern.Half },
        new("paper_wasp", "bamboo", FishRarity.Common, BugShape.Bee, BugMood.Dart, 2f, 4.4f, 1.1f, 0xE8B24C, 0xFFF0C8, 0x8A4E32) { Style = 1, Pattern = FishPattern.Stripes, Time = FishTime.Day },
        new("reed_cicada", "bamboo", FishRarity.Common, BugShape.Cicada, BugMood.Spiral, 3f, 6.4f, 3.2f, 0x7E9C6A, 0xD8E8C4, 0x50683E) { Time = FishTime.Day, Season = Pet.Season.Summer },
        new("jade_fly", "bamboo", FishRarity.Uncommon, BugShape.Dragonfly, BugMood.Dart, 5f, 10f, 1.6f, 0x5CC09A, 0xD0F6E6, 0x2E8A68) { Pattern = FishPattern.Stripes, Time = FishTime.Day },
        new("lantern_moth", "bamboo", FishRarity.Uncommon, BugShape.Moth, BugMood.Spiral, 4f, 9f, 1.4f, 0xE87A5A, 0xFFE0C8, 0xB04838) { Style = 1, Pattern = FishPattern.Band, Extra = FishExtra.Lamp, Time = FishTime.Night },
        new("gust_hopper", "bamboo", FishRarity.Uncommon, BugShape.Hopper, BugMood.Hop, 3f, 6.6f, 2.6f, 0xB8D06A, 0xF0F8C8, 0x7E9A3A) { Pattern = FishPattern.Zigzag, Sky = FishSky.Wind },
        new("ink_spider", "bamboo", FishRarity.Rare, BugShape.Spider, BugMood.Crawl, 5f, 10f, 8f, 0x3E4660, 0xA8B4D8, 0xD84A5A) { Style = 1, Pattern = FishPattern.Zigzag, Time = FishTime.Night },
        new("storm_mantis", "bamboo", FishRarity.Rare, BugShape.Mantis, BugMood.Dart, 8f, 15f, 10f, 0x4C9C8C, 0xC4ECE0, 0xE8D45C) { Style = 1, Pattern = FishPattern.Zigzag, Sky = FishSky.Rain },
        new("bamboo_sage", "bamboo", FishRarity.Legend, BugShape.Stick, BugMood.Dart, 16f, 30f, 14f, 0x6E9A4A, 0xE0F0B0, 0xD8B048) { Style = 1, Pattern = FishPattern.Rings, Extra = FishExtra.Leaf, Time = FishTime.Twilight },

        // cherry
        new("petal_white", "cherry", FishRarity.Common, BugShape.Butterfly, BugMood.Flutter, 2.6f, 5.8f, 0.4f, 0xFFE4EE, 0xFFFFFF, 0xF0A0BE),
        new("blossom_bug", "cherry", FishRarity.Common, BugShape.Ladybug, BugMood.Crawl, 1f, 2.6f, 0.9f, 0xF28CB0, 0xFFE8F0, 0x8C3C5C) { Pattern = FishPattern.Spots, Extra = FishExtra.Flower },
        new("tea_ant", "cherry", FishRarity.Common, BugShape.Ant, BugMood.Crawl, 1f, 2.6f, 0.5f, 0x9C6A54, 0xD8B098, 0x6A4236) { Time = FishTime.Day },
        new("pink_cater", "cherry", FishRarity.Common, BugShape.Caterpillar, BugMood.Crawl, 3f, 7f, 4f, 0xF6B4C8, 0xFFEAF2, 0xD06C90) { Pattern = FishPattern.Spots },
        new("silk_moth", "cherry", FishRarity.Uncommon, BugShape.Moth, BugMood.Flutter, 4f, 9f, 1.6f, 0xF8F2E8, 0xFFFFFF, 0xE0C49C) { Style = 1, Pattern = FishPattern.Band, Time = FishTime.Night },
        new("sakura_bee", "cherry", FishRarity.Uncommon, BugShape.Bee, BugMood.Spiral, 2f, 4.6f, 1.4f, 0xF4A8C0, 0xFFF0F4, 0xB45478) { Pattern = FishPattern.Stripes, Time = FishTime.Day },
        new("ribbon_fly", "cherry", FishRarity.Uncommon, BugShape.Dragonfly, BugMood.Dart, 5f, 10f, 1.4f, 0xE878A8, 0xFFDCEA, 0xB84478) { Style = 1, Pattern = FishPattern.Half },
        new("spring_swallow", "cherry", FishRarity.Rare, BugShape.Butterfly, BugMood.Flutter, 8f, 15f, 2.2f, 0xFFB8D0, 0xFFF0F6, 0xE86A94) { Style = 1, Pattern = FishPattern.Scales, Extra = FishExtra.Flower, Time = FishTime.Day, Season = Pet.Season.Spring },
        new("moonpetal", "cherry", FishRarity.Rare, BugShape.Moth, BugMood.Blink, 7f, 13f, 2.2f, 0xC8B4F0, 0xF6F0FF, 0xF6D878) { Style = 2, Pattern = FishPattern.Rings, Extra = FishExtra.Moon, Time = FishTime.Night, Sky = FishSky.Clear },
        new("hanami_queen", "cherry", FishRarity.Legend, BugShape.Butterfly, BugMood.Spiral, 13f, 24f, 6f, 0xFF9CC0, 0xFFFFFF, 0xF4C858) { Style = 1, Pattern = FishPattern.Stars, Extra = FishExtra.Crown, Time = FishTime.Day, Sky = FishSky.Clear },

        // autumn
        new("rust_leafwing", "autumn", FishRarity.Common, BugShape.Butterfly, BugMood.Flutter, 3f, 7f, 0.7f, 0xD8743C, 0xF8D090, 0x9A4824) { Style = 2, Pattern = FishPattern.Scales },
        new("chestnut_beetle", "autumn", FishRarity.Common, BugShape.Beetle, BugMood.Crawl, 1.8f, 4.2f, 5f, 0x8C4A2E, 0xD89C6C, 0x5C2C1C),
        new("drum_cricket", "autumn", FishRarity.Common, BugShape.Hopper, BugMood.Hop, 2f, 4.8f, 1.6f, 0xA87040, 0xE4C08C, 0x6E4424) { Style = 1, Pattern = FishPattern.Stripes, Time = FishTime.Night },
        new("amber_ant", "autumn", FishRarity.Common, BugShape.Ant, BugMood.Crawl, 1f, 2.6f, 0.6f, 0xE09A3C, 0xF8D898, 0xA8622A) { Time = FishTime.Day },
        new("maple_moth", "autumn", FishRarity.Uncommon, BugShape.Moth, BugMood.Flutter, 4f, 9f, 1.3f, 0xC84C38, 0xF4B47C, 0x8A2C28) { Style = 1, Pattern = FishPattern.Rings, Extra = FishExtra.Leaf },
        new("harvest_spider", "autumn", FishRarity.Uncommon, BugShape.Spider, BugMood.Crawl, 3f, 7f, 3f, 0xC88A48, 0xF0D0A0, 0x7C4C28) { Pattern = FishPattern.Stripes, Time = FishTime.Day },
        new("gale_leaf", "autumn", FishRarity.Uncommon, BugShape.Stick, BugMood.Dart, 6f, 13f, 2.4f, 0xB07038, 0xE8BC78, 0x7C4820) { Extra = FishExtra.Leaf, Sky = FishSky.Wind },
        new("pumpkin_bug", "autumn", FishRarity.Rare, BugShape.Ladybug, BugMood.Hop, 5f, 10f, 18f, 0xEC8A34, 0xFFD8A0, 0x5E3A24) { Style = 1, Pattern = FishPattern.Stripes, Season = Pet.Season.Autumn },
        new("ember_stag", "autumn", FishRarity.Rare, BugShape.Stag, BugMood.Crawl, 7f, 13f, 20f, 0xA83C2C, 0xF0A070, 0xF4B040) { Style = 1, Extra = FishExtra.Flame, Time = FishTime.Twilight },
        new("golden_monarch", "autumn", FishRarity.Legend, BugShape.Butterfly, BugMood.Flutter, 14f, 25f, 7f, 0xF2B23C, 0xFFF0B8, 0xB4582C) { Style = 1, Pattern = FishPattern.Stripes, Extra = FishExtra.Crown, Time = FishTime.Twilight },

        // jungle
        new("emerald_weevil", "jungle", FishRarity.Common, BugShape.Beetle, BugMood.Crawl, 2f, 4.6f, 5f, 0x3CB878, 0xB8F0D0, 0x1C7C50) { Style = 3, Pattern = FishPattern.Scales },
        new("banana_cater", "jungle", FishRarity.Common, BugShape.Caterpillar, BugMood.Crawl, 4f, 9f, 7f, 0xF2D44C, 0xFFF8C8, 0xA88428) { Pattern = FishPattern.Stripes },
        new("vine_hopper", "jungle", FishRarity.Common, BugShape.Hopper, BugMood.Hop, 3f, 7f, 2.6f, 0x58B04C, 0xD8F4B8, 0x2E7430) { Pattern = FishPattern.Spots, Time = FishTime.Day },
        new("sweat_cicada", "jungle", FishRarity.Common, BugShape.Cicada, BugMood.Spiral, 3f, 7f, 4f, 0x6A8C50, 0xC8DCA0, 0xE8883C) { Style = 1, Pattern = FishPattern.Stripes, Time = FishTime.Day },
        new("morpho", "jungle", FishRarity.Uncommon, BugShape.Butterfly, BugMood.Flutter, 6f, 13f, 1.6f, 0x2E8CF0, 0xA8DCFF, 0x1C4CA0) { Pattern = FishPattern.Half },
        new("tiger_spider", "jungle", FishRarity.Uncommon, BugShape.Spider, BugMood.Crawl, 5f, 10f, 10f, 0xE88C30, 0xFFD8A0, 0x4A2C24) { Style = 1, Pattern = FishPattern.Stripes, Time = FishTime.Night },
        new("rain_dragonfly", "jungle", FishRarity.Uncommon, BugShape.Dragonfly, BugMood.Dart, 6f, 12f, 2f, 0x3CA4B4, 0xC0F0F4, 0x1C6C80) { Pattern = FishPattern.Rings, Sky = FishSky.Rain },
        new("hercules", "jungle", FishRarity.Rare, BugShape.Stag, BugMood.Crawl, 10f, 18f, 42f, 0xC8B44C, 0xF4ECB0, 0x3A3428) { Style = 2, Pattern = FishPattern.Spots, Extra = FishExtra.Horn, Time = FishTime.Night },
        new("orchid_mantis", "jungle", FishRarity.Rare, BugShape.Mantis, BugMood.Dart, 7f, 13f, 8f, 0xF8C4E0, 0xFFF4FA, 0xD86CA8) { Style = 2, Extra = FishExtra.Flower, Time = FishTime.Day, Sky = FishSky.Clear },
        new("jungle_emperor", "jungle", FishRarity.Legend, BugShape.Beetle, BugMood.Spiral, 12f, 22f, 60f, 0x1C9C6C, 0xA0F0CC, 0xF0C040) { Style = 2, Pattern = FishPattern.Zigzag, Extra = FishExtra.Crown, Time = FishTime.Day, Sky = FishSky.Heat },

        // pines
        new("frost_fly", "pines", FishRarity.Common, BugShape.Firefly, BugMood.Blink, 1.6f, 3.6f, 0.4f, 0x8CB4DC, 0xE8F6FF, 0xB8F0FF) { Extra = FishExtra.Frost, Time = FishTime.Night },
        new("pinecone_bug", "pines", FishRarity.Common, BugShape.Beetle, BugMood.Crawl, 2f, 4.8f, 6f, 0x9A7250, 0xD8B88C, 0x64442E) { Pattern = FishPattern.Scales },
        new("wool_moth", "pines", FishRarity.Common, BugShape.Moth, BugMood.Flutter, 3f, 7f, 1.2f, 0xEFEAF4, 0xFFFFFF, 0xA8A4C4),
        new("snow_flea", "pines", FishRarity.Common, BugShape.Hopper, BugMood.Hop, 1f, 2.6f, 0.3f, 0x6C84B0, 0xD0E0F8, 0x40547C) { Pattern = FishPattern.Spots, Sky = FishSky.Snow },
        new("mitten_cater", "pines", FishRarity.Uncommon, BugShape.Caterpillar, BugMood.Crawl, 4f, 9f, 8f, 0xE06C6C, 0xFFE4E0, 0xF8F4F0) { Pattern = FishPattern.Stripes },
        new("icicle_fly", "pines", FishRarity.Uncommon, BugShape.Dragonfly, BugMood.Dart, 5f, 10f, 1.4f, 0x9CD4F4, 0xF0FAFF, 0x5C9CD0) { Extra = FishExtra.Crystal, Time = FishTime.Day },
        new("sled_ant", "pines", FishRarity.Uncommon, BugShape.Ant, BugMood.Dart, 2f, 4.6f, 1.4f, 0x4C5C84, 0xA8B8DC, 0xD85C5C) { Time = FishTime.Day },
        new("blizzard_moth", "pines", FishRarity.Rare, BugShape.Moth, BugMood.Spiral, 8f, 15f, 3.4f, 0xC4DCF4, 0xFFFFFF, 0x7CA0D0) { Style = 2, Pattern = FishPattern.Stars, Extra = FishExtra.Frost, Sky = FishSky.Snow },
        new("winter_stag", "pines", FishRarity.Rare, BugShape.Stag, BugMood.Crawl, 7f, 13f, 20f, 0x5C7CB4, 0xDCECFF, 0xF0F8FF) { Pattern = FishPattern.Rings, Extra = FishExtra.Frost, Season = Pet.Season.Winter },
        new("aurora_moth", "pines", FishRarity.Legend, BugShape.Moth, BugMood.Blink, 14f, 25f, 6f, 0x58C8B4, 0xD8FFF4, 0xA078E8) { Style = 1, Pattern = FishPattern.Zigzag, Extra = FishExtra.Moon, Time = FishTime.Night, Sky = FishSky.Clear },

        // fireflies
        new("classic_firefly", "fireflies", FishRarity.Common, BugShape.Firefly, BugMood.Blink, 1.4f, 3.2f, 0.3f, 0x5A5048, 0xF8EC90, 0xF8F06C) { Time = FishTime.Night },
        new("dusk_white", "fireflies", FishRarity.Common, BugShape.Butterfly, BugMood.Flutter, 3f, 6.6f, 0.6f, 0xB4A8DC, 0xF0ECFF, 0x7C6CB4) { Pattern = FishPattern.Spots },
        new("night_beetle", "fireflies", FishRarity.Common, BugShape.Beetle, BugMood.Crawl, 2f, 4.8f, 5f, 0x3C3C5C, 0x9C9CC8, 0x6C6CA4),
        new("lullaby_cricket", "fireflies", FishRarity.Common, BugShape.Hopper, BugMood.Hop, 2f, 5f, 1.6f, 0x5C6C8C, 0xB8C8E0, 0x38445C) { Style = 1, Extra = FishExtra.Moon, Time = FishTime.Night },
        new("blue_firefly", "fireflies", FishRarity.Uncommon, BugShape.Firefly, BugMood.Blink, 2f, 4.4f, 0.5f, 0x3C4C6C, 0xA8E0FF, 0x6CC8FF) { Time = FishTime.Night },
        new("dream_moth", "fireflies", FishRarity.Uncommon, BugShape.Moth, BugMood.Flutter, 5f, 10f, 1.5f, 0x8C74C8, 0xE4D8FF, 0xF4C0E0) { Style = 1, Pattern = FishPattern.Band },
        new("lamp_snail", "fireflies", FishRarity.Uncommon, BugShape.Snail, BugMood.Crawl, 4f, 8.6f, 18f, 0x4C4870, 0xC4BCEC, 0xF8E47C) { Pattern = FishPattern.Stars, Extra = FishExtra.Lamp, Time = FishTime.Night },
        new("rose_firefly", "fireflies", FishRarity.Rare, BugShape.Firefly, BugMood.Blink, 3f, 6f, 0.8f, 0x6C3C54, 0xFFC4DC, 0xFF8CC0) { Extra = FishExtra.Flower, Time = FishTime.Twilight },
        new("hush_spider", "fireflies", FishRarity.Rare, BugShape.Spider, BugMood.Crawl, 6f, 11f, 8f, 0x4C3C74, 0xC0B0EC, 0xF4E890) { Pattern = FishPattern.Stars, Time = FishTime.Night, Sky = FishSky.Fog },
        new("lantern_queen", "fireflies", FishRarity.Legend, BugShape.Firefly, BugMood.Spiral, 6f, 12f, 3f, 0x4C4060, 0xFFF4B0, 0xFFE060) { Extra = FishExtra.Crown, Time = FishTime.Night, Sky = FishSky.Clear },

        // swamp
        new("mud_beetle", "swamp", FishRarity.Common, BugShape.Beetle, BugMood.Crawl, 2f, 4.8f, 6f, 0x6C6448, 0xBCB48C, 0x44402C) { Pattern = FishPattern.Spots },
        new("pond_skater", "swamp", FishRarity.Common, BugShape.Ant, BugMood.Dart, 2f, 5f, 0.8f, 0x5C7468, 0xA8C8B8, 0x38504A),
        new("mangrove_snail", "swamp", FishRarity.Common, BugShape.Snail, BugMood.Crawl, 3f, 7f, 12f, 0x8C9C64, 0xD8E0B4, 0x5C6C3C) { Pattern = FishPattern.Stripes },
        new("murk_moth", "swamp", FishRarity.Common, BugShape.Moth, BugMood.Flutter, 3f, 7f, 0.8f, 0x84907C, 0xD0D8C4, 0x586450) { Pattern = FishPattern.Band, Time = FishTime.Night },
        new("reed_dragonfly", "swamp", FishRarity.Uncommon, BugShape.Dragonfly, BugMood.Dart, 5f, 11f, 1.6f, 0xD85C4C, 0xFFD0C0, 0x8C2C2C) { Pattern = FishPattern.Stripes, Time = FishTime.Day },
        new("leech_cater", "swamp", FishRarity.Uncommon, BugShape.Caterpillar, BugMood.Crawl, 5f, 10f, 9f, 0x5C5C74, 0xB4B4D4, 0x84C46C) { Pattern = FishPattern.Zigzag, Sky = FishSky.Rain },
        new("fog_firefly", "swamp", FishRarity.Uncommon, BugShape.Firefly, BugMood.Blink, 2f, 4.6f, 0.5f, 0x4C5C54, 0xD0F0C0, 0xA0F088) { Time = FishTime.Night },
        new("witch_spider", "swamp", FishRarity.Rare, BugShape.Spider, BugMood.Crawl, 6f, 12f, 11f, 0x5C3C6C, 0xD0A8E0, 0x94D45C) { Style = 1, Pattern = FishPattern.Rings, Time = FishTime.Night },
        new("mist_walker", "swamp", FishRarity.Rare, BugShape.Stick, BugMood.Blink, 12f, 22f, 8f, 0x7C8490, 0xD0D8E0, 0x545C68) { Style = 1, Sky = FishSky.Fog },
        new("swamp_idol", "swamp", FishRarity.Legend, BugShape.Beetle, BugMood.Crawl, 14f, 25f, 70f, 0x4C7C5C, 0xC4E8C4, 0xB88CF0) { Style = 2, Pattern = FishPattern.Rings, Extra = FishExtra.Rune, Time = FishTime.Night, Sky = FishSky.Rain },

        // oasis
        new("sand_ant", "oasis", FishRarity.Common, BugShape.Ant, BugMood.Crawl, 1.4f, 3.4f, 0.8f, 0xD8A058, 0xF8DCA8, 0x9C6430) { Time = FishTime.Day },
        new("date_beetle", "oasis", FishRarity.Common, BugShape.Beetle, BugMood.Crawl, 2f, 4.8f, 6f, 0x7C3C2C, 0xD09070, 0x4C2018),
        new("dune_hopper", "oasis", FishRarity.Common, BugShape.Hopper, BugMood.Hop, 3f, 7f, 2.4f, 0xE4C078, 0xFFF0CC, 0xA87C3C) { Pattern = FishPattern.Stripes },
        new("palm_white", "oasis", FishRarity.Common, BugShape.Butterfly, BugMood.Flutter, 3f, 6.6f, 0.6f, 0xFFF4D0, 0xFFFFFF, 0xE0B050) { Style = 2, Pattern = FishPattern.Band, Time = FishTime.Day },
        new("scarab", "oasis", FishRarity.Uncommon, BugShape.Beetle, BugMood.Crawl, 3f, 6.6f, 9f, 0x3C7CC8, 0xB0D8FF, 0xE8BC4C) { Style = 1, Pattern = FishPattern.Half, Time = FishTime.Day },
        new("sun_wasp", "oasis", FishRarity.Uncommon, BugShape.Bee, BugMood.Dart, 3f, 6f, 1.8f, 0xF08830, 0xFFE4B0, 0x7C2C2C) { Style = 1, Pattern = FishPattern.Half, Time = FishTime.Day },
        new("moon_scorp", "oasis", FishRarity.Uncommon, BugShape.Spider, BugMood.Crawl, 4f, 8.6f, 8f, 0x6C5C94, 0xC8BCE8, 0xE8D07C) { Pattern = FishPattern.Band, Time = FishTime.Night },
        new("mirage_fly", "oasis", FishRarity.Rare, BugShape.Butterfly, BugMood.Blink, 8f, 15f, 2f, 0xF8C880, 0xFFF4DC, 0x68C8C8) { Style = 1, Pattern = FishPattern.Rings, Sky = FishSky.Heat },
        new("sand_cicada", "oasis", FishRarity.Rare, BugShape.Cicada, BugMood.Spiral, 6f, 11f, 10f, 0xC88848, 0xF8E0A8, 0x3CA0A0) { Style = 1, Pattern = FishPattern.Zigzag, Time = FishTime.Twilight },
        new("sun_scarab", "oasis", FishRarity.Legend, BugShape.Beetle, BugMood.Spiral, 12f, 22f, 55f, 0xF4C430, 0xFFF4B4, 0xD84C3C) { Style = 1, Pattern = FishPattern.Stars, Extra = FishExtra.Flame, Time = FishTime.Day, Sky = FishSky.Clear },

        // crystals
        new("glass_wing", "crystals", FishRarity.Common, BugShape.Butterfly, BugMood.Flutter, 3f, 7f, 0.4f, 0xC8F0F4, 0xF4FFFF, 0x78B4C8) { Pattern = FishPattern.Half },
        new("gravel_beetle", "crystals", FishRarity.Common, BugShape.Beetle, BugMood.Crawl, 2f, 4.8f, 9f, 0x8C84A4, 0xD0CCE4, 0x5C5478) { Pattern = FishPattern.Spots },
        new("quartz_ant", "crystals", FishRarity.Common, BugShape.Ant, BugMood.Crawl, 1.6f, 3.6f, 1.2f, 0xC4A8E8, 0xF0E4FF, 0x8464B8),
        new("prism_hopper", "crystals", FishRarity.Common, BugShape.Hopper, BugMood.Hop, 3f, 6.6f, 2.6f, 0x7CB4F0, 0xE0F0FF, 0x4C78C0) { Pattern = FishPattern.Zigzag, Time = FishTime.Day },
        new("crystal_snail", "crystals", FishRarity.Uncommon, BugShape.Snail, BugMood.Crawl, 5f, 10f, 34f, 0xA48CDC, 0xECE4FF, 0x6CD0E8) { Style = 1, Pattern = FishPattern.Scales, Extra = FishExtra.Crystal },
        new("opal_ladybug", "crystals", FishRarity.Uncommon, BugShape.Ladybug, BugMood.Crawl, 2.4f, 5f, 4f, 0xB8E0E8, 0xFFFFFF, 0xB078D8) { Style = 1, Pattern = FishPattern.Spots },
        new("spark_fly", "crystals", FishRarity.Uncommon, BugShape.Firefly, BugMood.Blink, 2f, 4.6f, 0.8f, 0x4C3C84, 0xD4C0FF, 0xC890FF) { Time = FishTime.Night },
        new("amethyst_stag", "crystals", FishRarity.Rare, BugShape.Stag, BugMood.Crawl, 8f, 14f, 30f, 0x7C4CC0, 0xDCC4FF, 0xF0B0F8) { Style = 2, Pattern = FishPattern.Scales, Extra = FishExtra.Crystal },
        new("storm_glass", "crystals", FishRarity.Rare, BugShape.Dragonfly, BugMood.Dart, 10f, 18f, 4f, 0x5C6CD0, 0xD0DCFF, 0xF8E870) { Style = 1, Pattern = FishPattern.Zigzag, Sky = FishSky.Storm },
        new("diamond_mantis", "crystals", FishRarity.Legend, BugShape.Mantis, BugMood.Dart, 14f, 25f, 28f, 0xB4E8F8, 0xFFFFFF, 0x8C8CF0) { Style = 2, Pattern = FishPattern.Stars, Extra = FishExtra.Crystal, Time = FishTime.Night, Sky = FishSky.Clear },

        // greattree
        new("bark_bug", "greattree", FishRarity.Common, BugShape.Beetle, BugMood.Crawl, 2f, 4.6f, 5f, 0x84684C, 0xCCB490, 0x54402C) { Pattern = FishPattern.Stripes },
        new("sky_white", "greattree", FishRarity.Common, BugShape.Butterfly, BugMood.Flutter, 3f, 6.6f, 0.5f, 0xD8ECFF, 0xFFFFFF, 0x8CB4E0) { Pattern = FishPattern.Spots },
        new("sap_ant", "greattree", FishRarity.Common, BugShape.Ant, BugMood.Crawl, 1.4f, 3.2f, 0.7f, 0xC07C2C, 0xF4CC80, 0x84501C) { Time = FishTime.Day },
        new("moss_cater", "greattree", FishRarity.Common, BugShape.Caterpillar, BugMood.Crawl, 4f, 8.6f, 6f, 0x7CA85C, 0xD4ECB4, 0x4C7838) { Pattern = FishPattern.Scales, Extra = FishExtra.Leaf },
        new("wind_dragonfly", "greattree", FishRarity.Uncommon, BugShape.Dragonfly, BugMood.Dart, 6f, 12f, 1.8f, 0x8CD0B0, 0xE8FFF4, 0x4C9C7C) { Style = 1, Pattern = FishPattern.Half, Sky = FishSky.Wind },
        new("rune_beetle", "greattree", FishRarity.Uncommon, BugShape.Beetle, BugMood.Crawl, 4f, 8.6f, 12f, 0x5C6C8C, 0xC0CCE4, 0x7CE0F0) { Style = 1, Extra = FishExtra.Rune },
        new("hollow_moth", "greattree", FishRarity.Uncommon, BugShape.Moth, BugMood.Spiral, 5f, 11f, 1.8f, 0xA08060, 0xECD8B8, 0xE0A850) { Style = 1, Pattern = FishPattern.Rings, Time = FishTime.Night },
        new("canopy_mantis", "greattree", FishRarity.Rare, BugShape.Mantis, BugMood.Dart, 9f, 16f, 12f, 0x5CA84C, 0xDCF4B4, 0xE8E47C) { Pattern = FishPattern.Half, Extra = FishExtra.Leaf, Time = FishTime.Day },
        new("star_beetle", "greattree", FishRarity.Rare, BugShape.Beetle, BugMood.Spiral, 6f, 12f, 18f, 0x3C3C84, 0xC0C8FF, 0xFFE47C) { Style = 2, Pattern = FishPattern.Stars, Time = FishTime.Night, Sky = FishSky.Clear },
        new("world_moth", "greattree", FishRarity.Legend, BugShape.Moth, BugMood.Flutter, 20f, 36f, 14f, 0x6CB878, 0xF4FFD8, 0xF4D060) { Style = 2, Pattern = FishPattern.Scales, Extra = FishExtra.Rune, Time = FishTime.Twilight },
    };
}
