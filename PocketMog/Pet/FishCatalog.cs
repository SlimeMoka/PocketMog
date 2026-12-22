namespace PocketMog.Pet;

/// <summary>Los 108 peces del Lago Moguri: 9 por zona (4 comunes, 2 poco comunes, 2 raros y 1 legendario).</summary>
public static partial class LakeCatalog
{
    // Id, zona, rareza, forma, carácter al pelear, tamaño (cm) del más pequeño y del más grande, peso (kg) del más grande y colores (cuerpo, tripa y aletas).
    public static readonly FishDef[] Fish =
    {
        // dock
        new("pom_minnow", "dock", FishRarity.Common, FishShape.Slim, FishMood.Nervous, 5f, 12f, 0.02f, 0x9FC7E8, 0xF4FAFF, 0x6FA0CC) { Cook = true },
        new("plank_perch", "dock", FishRarity.Common, FishShape.Classic, FishMood.Calm, 12f, 28f, 0.4f, 0xC9A56B, 0xF7E8C8, 0xA87A42) { Pattern = FishPattern.Stripes, Asked = true },
        new("biscuit_bream", "dock", FishRarity.Common, FishShape.Round, FishMood.Calm, 15f, 32f, 0.8f, 0xE8B878, 0xFFF1D6, 0xC98A4A) { Pattern = FishPattern.Scales, Cook = true, Time = FishTime.Day },
        new("lantern_roach", "dock", FishRarity.Common, FishShape.Classic, FishMood.Nervous, 10f, 24f, 0.25f, 0x7C87C9, 0xDDE2FF, 0xF2C14E) { Pattern = FishPattern.Band, Asked = true, Time = FishTime.Night },
        new("pompom_carp", "dock", FishRarity.Uncommon, FishShape.Classic, FishMood.Strong, 25f, 55f, 2.6f, 0xF6F1EA, 0xFFFFFF, 0xE8506A) { Extra = FishExtra.Pom, Cook = true, Asked = true },
        new("parcel_puffer", "dock", FishRarity.Uncommon, FishShape.Puffer, FishMood.Diver, 14f, 30f, 1.2f, 0xD8A25E, 0xFBE9CC, 0x8E5A2E) { Pattern = FishPattern.Band, Asked = true },
        new("sunday_marlin", "dock", FishRarity.Rare, FishShape.Sword, FishMood.Jumper, 90f, 170f, 48f, 0x5B9BD8, 0xE8F4FF, 0x2F5F9E) { Pattern = FishPattern.Half, Time = FishTime.Day, Sky = FishSky.Clear },
        new("puddle_eel", "dock", FishRarity.Rare, FishShape.Eel, FishMood.Strong, 50f, 95f, 2.4f, 0x5D8F7B, 0xCFE8DA, 0x3E6B5A) { Pattern = FishPattern.Spots, Sky = FishSky.Rain },
        new("captain_kupo", "dock", FishRarity.Legend, FishShape.Koi, FishMood.Strong, 70f, 130f, 21f, 0xF7F2E6, 0xFFFFFF, 0xD9A93A) { Extra = FishExtra.Crown, Time = FishTime.Twilight },

        // reeds
        new("reed_dace", "reeds", FishRarity.Common, FishShape.Slim, FishMood.Nervous, 8f, 19f, 0.1f, 0xA9C46C, 0xF3F8DC, 0x7E9B45) { Pattern = FishPattern.Stripes, Cook = true },
        new("marsh_catfish", "reeds", FishRarity.Common, FishShape.Cat, FishMood.Strong, 28f, 60f, 3.1f, 0x8A7A5C, 0xE6DCC0, 0x5F5340) { Pattern = FishPattern.Spots, Cook = true },
        new("whistle_shrimp", "reeds", FishRarity.Common, FishShape.Shrimp, FishMood.Nervous, 5f, 12f, 0.03f, 0xE79A7B, 0xFFE3D4, 0xC96F50) { Pattern = FishPattern.Stripes, Asked = true },
        new("cricket_loach", "reeds", FishRarity.Common, FishShape.Eel, FishMood.Diver, 10f, 22f, 0.12f, 0xC2A35A, 0xF5EACB, 0x8C7136) { Pattern = FishPattern.Rings, Asked = true, Time = FishTime.Night },
        new("frog_goby", "reeds", FishRarity.Uncommon, FishShape.Round, FishMood.Jumper, 12f, 26f, 0.5f, 0x6DB266, 0xE2F5D2, 0x3F7F45) { Pattern = FishPattern.Spots, Cook = true, Asked = true },
        new("basket_crab", "reeds", FishRarity.Uncommon, FishShape.Crab, FishMood.Calm, 12f, 25f, 1.1f, 0xC98B52, 0xF6DDBB, 0x9A6234) { Pattern = FishPattern.Rings, Asked = true },
        new("gale_pike", "reeds", FishRarity.Rare, FishShape.Slim, FishMood.Strong, 60f, 115f, 11f, 0x7FA38C, 0xE6F2E8, 0x4F7763) { Pattern = FishPattern.Zigzag, Sky = FishSky.Wind },
        new("mud_monk", "reeds", FishRarity.Rare, FishShape.Angler, FishMood.Calm, 30f, 62f, 5.4f, 0x7C6551, 0xD8C6AE, 0xF0D479) { Extra = FishExtra.Lamp, Time = FishTime.Night },
        new("reed_dragon", "reeds", FishRarity.Legend, FishShape.Eel, FishMood.Strong, 140f, 240f, 32f, 0x5FA05A, 0xE8F0B0, 0xD9B13C) { Pattern = FishPattern.Scales, Extra = FishExtra.Horn, Time = FishTime.Twilight, Sky = FishSky.Rain },

        // lilies
        new("lily_guppy", "lilies", FishRarity.Common, FishShape.Koi, FishMood.Nervous, 4f, 9f, 0.02f, 0xF29AC0, 0xFFE6F1, 0xC96BE0) { Asked = true },
        new("pad_turtlefish", "lilies", FishRarity.Common, FishShape.Round, FishMood.Calm, 14f, 30f, 0.9f, 0x7DBE6B, 0xF1F7C9, 0x4E8D4A) { Pattern = FishPattern.Scales, Extra = FishExtra.Leaf, Cook = true },
        new("petal_angel", "lilies", FishRarity.Common, FishShape.Tall, FishMood.Calm, 10f, 22f, 0.3f, 0xF7C6D9, 0xFFF5FA, 0xE87BA6) { Pattern = FishPattern.Stripes, Asked = true, Time = FishTime.Day },
        new("pudding_carp", "lilies", FishRarity.Common, FishShape.Classic, FishMood.Calm, 22f, 46f, 1.6f, 0xF3D27A, 0xFFF7DC, 0xC98F38) { Pattern = FishPattern.Half, Cook = true },
        new("lotus_koi", "lilies", FishRarity.Uncommon, FishShape.Koi, FishMood.Strong, 35f, 70f, 5.2f, 0xFFFFFF, 0xFFFFFF, 0xEF6A5A) { Pattern = FishPattern.Spots, Extra = FishExtra.Flower, Asked = true },
        new("frogspawn_jelly", "lilies", FishRarity.Uncommon, FishShape.Jelly, FishMood.Diver, 10f, 24f, 0.4f, 0xA8E0C0, 0xE8FFF2, 0x6FC29A) { Pattern = FishPattern.Spots, Cook = true, Asked = true },
        new("moon_lily_fish", "lilies", FishRarity.Rare, FishShape.Tall, FishMood.Calm, 25f, 48f, 2.3f, 0xB9B4F0, 0xF3F1FF, 0x7E72D6) { Extra = FishExtra.Moon, Time = FishTime.Night, Sky = FishSky.Clear },
        new("spring_empress", "lilies", FishRarity.Rare, FishShape.Koi, FishMood.Jumper, 45f, 85f, 8.5f, 0xF9A8C6, 0xFFF0F6, 0xF2D16B) { Pattern = FishPattern.Scales, Extra = FishExtra.Flower, Season = Pet.Season.Spring },
        new("lily_sovereign", "lilies", FishRarity.Legend, FishShape.Koi, FishMood.Strong, 85f, 150f, 34f, 0xFFF3D0, 0xFFFFFF, 0xE85A74) { Pattern = FishPattern.Scales, Extra = FishExtra.Crown, Time = FishTime.Day, Sky = FishSky.Clear },

        // falls
        new("spray_trout", "falls", FishRarity.Common, FishShape.Slim, FishMood.Strong, 22f, 45f, 1.0f, 0x8FC3D6, 0xF2FBFF, 0xE8879B) { Pattern = FishPattern.Spots, Cook = true },
        new("pebble_sculpin", "falls", FishRarity.Common, FishShape.Round, FishMood.Diver, 8f, 18f, 0.15f, 0x9C9A94, 0xE4E2DC, 0x6E6C68) { Pattern = FishPattern.Spots, Asked = true },
        new("bubble_barb", "falls", FishRarity.Common, FishShape.Classic, FishMood.Nervous, 9f, 20f, 0.18f, 0x7FD8E0, 0xEFFFFF, 0x3FA5B8) { Pattern = FishPattern.Rings, Asked = true },
        new("foam_salmon", "falls", FishRarity.Common, FishShape.Slim, FishMood.Jumper, 40f, 78f, 4.8f, 0xF08E77, 0xFFE4DA, 0xC65F4C) { Pattern = FishPattern.Half, Cook = true, Time = FishTime.Day },
        new("rainbow_darter", "falls", FishRarity.Uncommon, FishShape.Slim, FishMood.Nervous, 14f, 30f, 0.4f, 0xF2C94C, 0xFFF8DA, 0x7B6BE0) { Pattern = FishPattern.Stripes, Asked = true },
        new("rapids_crab", "falls", FishRarity.Uncommon, FishShape.Crab, FishMood.Strong, 14f, 28f, 1.4f, 0x6FA8C8, 0xE3F3FB, 0x3E7596) { Cook = true, Asked = true },
        new("thunder_salmon", "falls", FishRarity.Rare, FishShape.Slim, FishMood.Jumper, 65f, 120f, 14f, 0x6A6FC2, 0xE2E4FF, 0xF5D84A) { Pattern = FishPattern.Zigzag, Sky = FishSky.Storm },
        new("veil_dancer", "falls", FishRarity.Rare, FishShape.Koi, FishMood.Nervous, 30f, 58f, 2.8f, 0xE6F4FF, 0xFFFFFF, 0x9FD0F0) { Time = FishTime.Twilight },
        new("rainbow_king", "falls", FishRarity.Legend, FishShape.Slim, FishMood.Jumper, 100f, 180f, 40f, 0xF27D9B, 0xFFF6E0, 0x56C7D9) { Pattern = FishPattern.Stripes, Extra = FishExtra.Crown, Time = FishTime.Day, Sky = FishSky.Rain },

        // forest
        new("acorn_chub", "forest", FishRarity.Common, FishShape.Round, FishMood.Calm, 12f, 27f, 0.5f, 0xA8743F, 0xF0D9B5, 0x7A4F27) { Pattern = FishPattern.Half, Cook = true },
        new("root_loach", "forest", FishRarity.Common, FishShape.Eel, FishMood.Diver, 12f, 28f, 0.2f, 0x7E6145, 0xD9C3A3, 0x573F2B) { Pattern = FishPattern.Stripes, Asked = true },
        new("moss_tench", "forest", FishRarity.Common, FishShape.Classic, FishMood.Calm, 20f, 42f, 1.4f, 0x6F8F4E, 0xDDE8B8, 0x46652F) { Pattern = FishPattern.Scales, Cook = true },
        new("owl_perch", "forest", FishRarity.Common, FishShape.Round, FishMood.Nervous, 14f, 30f, 0.6f, 0x8E7BA8, 0xE9DDF5, 0xF0B94C) { Pattern = FishPattern.Rings, Asked = true, Time = FishTime.Night },
        new("mushroom_jelly", "forest", FishRarity.Uncommon, FishShape.Jelly, FishMood.Calm, 12f, 26f, 0.5f, 0xD9644E, 0xFFF0E4, 0xF7D9C4) { Pattern = FishPattern.Spots, Asked = true },
        new("hazel_trout", "forest", FishRarity.Uncommon, FishShape.Slim, FishMood.Strong, 28f, 55f, 1.9f, 0xB98553, 0xF8E5C6, 0x8A5A33) { Pattern = FishPattern.Spots, Extra = FishExtra.Leaf, Cook = true, Asked = true },
        new("autumn_flounder", "forest", FishRarity.Rare, FishShape.Flat, FishMood.Diver, 30f, 58f, 3.0f, 0xD9772F, 0xFBD9A6, 0xA8481F) { Pattern = FishPattern.Spots, Extra = FishExtra.Leaf, Season = Pet.Season.Autumn },
        new("fox_carp", "forest", FishRarity.Rare, FishShape.Koi, FishMood.Nervous, 40f, 74f, 5.5f, 0xF08A3C, 0xFFF4E6, 0xC4521E) { Pattern = FishPattern.Half, Extra = FishExtra.Flame, Time = FishTime.Twilight, Sky = FishSky.Clear },
        new("ancient_sturgeon", "forest", FishRarity.Legend, FishShape.Slim, FishMood.Strong, 160f, 290f, 130f, 0x5F7A5A, 0xDCE6C4, 0xC9A54A) { Pattern = FishPattern.Scales, Extra = FishExtra.Rune, Time = FishTime.Night },

        // mist
        new("mire_mudfish", "mist", FishRarity.Common, FishShape.Cat, FishMood.Calm, 18f, 40f, 1.0f, 0x746A5A, 0xCFC7B4, 0x50483C) { Cook = true },
        new("ghost_shrimp", "mist", FishRarity.Common, FishShape.Shrimp, FishMood.Nervous, 6f, 14f, 0.04f, 0xD5DDEA, 0xFFFFFF, 0xA5B4CC) { Cook = true },
        new("bog_piranha", "mist", FishRarity.Common, FishShape.Tall, FishMood.Strong, 12f, 26f, 0.6f, 0x8A9A5B, 0xE4EBC4, 0xC24A3C) { Pattern = FishPattern.Spots, Asked = true },
        new("willow_wisp", "mist", FishRarity.Common, FishShape.Jelly, FishMood.Diver, 7f, 16f, 0.1f, 0x8FD6E8, 0xE8FCFF, 0x5AAFD0) { Extra = FishExtra.Lamp, Asked = true, Time = FishTime.Night },
        new("masked_loach", "mist", FishRarity.Uncommon, FishShape.Eel, FishMood.Diver, 25f, 52f, 0.9f, 0x5C5470, 0xD6CEE8, 0xA08BD0) { Pattern = FishPattern.Band, Cook = true, Asked = true },
        new("cauldron_crab", "mist", FishRarity.Uncommon, FishShape.Crab, FishMood.Strong, 16f, 32f, 1.9f, 0x5E5A72, 0xC9C3DC, 0x8FC45A) { Pattern = FishPattern.Spots, Asked = true },
        new("fog_walker", "mist", FishRarity.Rare, FishShape.Angler, FishMood.Strong, 38f, 72f, 7.5f, 0x8C94A6, 0xDDE2EA, 0xE8F0B8) { Extra = FishExtra.Lamp, Sky = FishSky.Fog },
        new("witch_ray", "mist", FishRarity.Rare, FishShape.Flat, FishMood.Diver, 45f, 85f, 7.0f, 0x6B4F8E, 0xD9C8F0, 0x3D2B5C) { Pattern = FishPattern.Stars, Time = FishTime.Night },
        new("mire_mother", "mist", FishRarity.Legend, FishShape.Cat, FishMood.Strong, 130f, 230f, 88f, 0x4F5C4A, 0xC8D4B0, 0xB7D86A) { Pattern = FishPattern.Rings, Extra = FishExtra.Crown, Time = FishTime.Night, Sky = FishSky.Fog },

        // ice
        new("ice_smelt", "ice", FishRarity.Common, FishShape.Slim, FishMood.Nervous, 9f, 20f, 0.08f, 0xC6E4F5, 0xFFFFFF, 0x8DBFE0) { Cook = true },
        new("snowball_cod", "ice", FishRarity.Common, FishShape.Round, FishMood.Calm, 24f, 50f, 2.2f, 0xEAF2FA, 0xFFFFFF, 0xA9C2DA) { Pattern = FishPattern.Spots, Cook = true },
        new("mitten_crab", "ice", FishRarity.Common, FishShape.Crab, FishMood.Calm, 10f, 22f, 0.7f, 0xD86A72, 0xFFE2E4, 0xFFFFFF) { Asked = true },
        new("aurora_tetra", "ice", FishRarity.Common, FishShape.Classic, FishMood.Nervous, 5f, 12f, 0.03f, 0x5FD0B0, 0xE2FFF5, 0x8F7BE8) { Pattern = FishPattern.Band, Asked = true, Time = FishTime.Night },
        new("scarf_seahorse", "ice", FishRarity.Uncommon, FishShape.Seahorse, FishMood.Diver, 12f, 26f, 0.3f, 0x7FB2E5, 0xEDF6FF, 0xE0525E) { Pattern = FishPattern.Rings, Asked = true },
        new("penguin_fish", "ice", FishRarity.Uncommon, FishShape.Classic, FishMood.Jumper, 30f, 60f, 3.0f, 0x3E4A66, 0xFFFFFF, 0xF0A040) { Pattern = FishPattern.Half, Cook = true, Asked = true },
        new("blizzard_char", "ice", FishRarity.Rare, FishShape.Slim, FishMood.Strong, 60f, 110f, 11f, 0x7D9FE0, 0xF4F9FF, 0xFFFFFF) { Pattern = FishPattern.Spots, Extra = FishExtra.Frost, Sky = FishSky.Snow },
        new("icicle_unicorn", "ice", FishRarity.Rare, FishShape.Slim, FishMood.Jumper, 70f, 130f, 16f, 0xDCEBFF, 0xFFFFFF, 0x9FB8F0) { Extra = FishExtra.Horn, Season = Pet.Season.Winter },
        new("frost_whale", "ice", FishRarity.Legend, FishShape.Round, FishMood.Strong, 170f, 320f, 260f, 0x8FB8E8, 0xFFFFFF, 0x5F8AC8) { Pattern = FishPattern.Stars, Extra = FishExtra.Frost, Time = FishTime.Night, Sky = FishSky.Snow },

        // crystal
        new("quartz_tetra", "crystal", FishRarity.Common, FishShape.Classic, FishMood.Nervous, 5f, 13f, 0.04f, 0xC9B8F5, 0xF7F2FF, 0x9A82E0) { Asked = true },
        new("blind_cavefish", "crystal", FishRarity.Common, FishShape.Classic, FishMood.Calm, 10f, 22f, 0.2f, 0xF2D5CF, 0xFFF6F3, 0xD9A29A) { Cook = true },
        new("geode_puffer", "crystal", FishRarity.Common, FishShape.Puffer, FishMood.Diver, 12f, 26f, 0.9f, 0x8C86A0, 0xE6E2F2, 0xB070E0) { Pattern = FishPattern.Spots, Asked = true },
        new("echo_shrimp", "crystal", FishRarity.Common, FishShape.Shrimp, FishMood.Nervous, 6f, 15f, 0.05f, 0x9FE0E8, 0xF0FFFF, 0x58B6C8) { Pattern = FishPattern.Rings, Cook = true },
        new("amethyst_angel", "crystal", FishRarity.Uncommon, FishShape.Tall, FishMood.Calm, 18f, 36f, 0.9f, 0xA06AD8, 0xF0E0FF, 0x6B3FA8) { Pattern = FishPattern.Stripes, Extra = FishExtra.Crystal, Asked = true },
        new("miner_catfish", "crystal", FishRarity.Uncommon, FishShape.Cat, FishMood.Strong, 30f, 64f, 3.6f, 0x6E7C8E, 0xDCE4EC, 0xF2C24A) { Extra = FishExtra.Lamp, Cook = true, Asked = true },
        new("prism_ray", "crystal", FishRarity.Rare, FishShape.Flat, FishMood.Diver, 40f, 78f, 5.8f, 0x7FD0F0, 0xF2FCFF, 0xE88AD0) { Pattern = FishPattern.Rings, Extra = FishExtra.Crystal, Time = FishTime.Day },
        new("bat_ray", "crystal", FishRarity.Rare, FishShape.Flat, FishMood.Nervous, 38f, 70f, 4.6f, 0x4B4560, 0xB8AED0, 0xE06A8A) { Time = FishTime.Night },
        new("diamond_oracle", "crystal", FishRarity.Legend, FishShape.Angler, FishMood.Calm, 90f, 160f, 45f, 0xBFE6FF, 0xFFFFFF, 0xF5F0A0) { Pattern = FishPattern.Stars, Extra = FishExtra.Crystal, Time = FishTime.Night, Sky = FishSky.Clear },

        // springs
        new("steam_goby", "springs", FishRarity.Common, FishShape.Round, FishMood.Calm, 8f, 19f, 0.2f, 0xF0A890, 0xFFEDE4, 0xC9705A) { Asked = true },
        new("egg_bream", "springs", FishRarity.Common, FishShape.Round, FishMood.Calm, 14f, 30f, 0.7f, 0xFFF0C8, 0xFFFFFF, 0xF2B53C) { Pattern = FishPattern.Half, Cook = true },
        new("ember_tetra", "springs", FishRarity.Common, FishShape.Classic, FishMood.Nervous, 5f, 11f, 0.03f, 0xF26B3A, 0xFFD8B8, 0xF5B53A) { Asked = true },
        new("soap_eel", "springs", FishRarity.Common, FishShape.Eel, FishMood.Nervous, 22f, 48f, 0.6f, 0xA6D8D0, 0xF0FFFC, 0x5FA89E) { Pattern = FishPattern.Band, Cook = true },
        new("sauna_crab", "springs", FishRarity.Uncommon, FishShape.Crab, FishMood.Strong, 14f, 30f, 1.5f, 0xE8553F, 0xFFD9CC, 0xB8321F) { Cook = true, Asked = true },
        new("magma_loach", "springs", FishRarity.Uncommon, FishShape.Eel, FishMood.Diver, 28f, 58f, 1.1f, 0x5A3A3A, 0xF2A03C, 0xE8502A) { Pattern = FishPattern.Zigzag, Asked = true },
        new("sunstroke_sword", "springs", FishRarity.Rare, FishShape.Sword, FishMood.Jumper, 95f, 180f, 55f, 0xF28A3A, 0xFFE8C8, 0xC93F2A) { Pattern = FishPattern.Half, Extra = FishExtra.Flame, Sky = FishSky.Heat },
        new("geyser_jelly", "springs", FishRarity.Rare, FishShape.Jelly, FishMood.Jumper, 25f, 50f, 2.4f, 0xF5B8A0, 0xFFF4EC, 0xE87A5A) { Pattern = FishPattern.Rings, Time = FishTime.Twilight },
        new("phoenix_carp", "springs", FishRarity.Legend, FishShape.Koi, FishMood.Strong, 80f, 145f, 30f, 0xF2542E, 0xFFE28A, 0xFFC23C) { Pattern = FishPattern.Scales, Extra = FishExtra.Flame, Time = FishTime.Day, Sky = FishSky.Clear },

        // ruins
        new("relic_minnow", "ruins", FishRarity.Common, FishShape.Slim, FishMood.Nervous, 7f, 16f, 0.06f, 0xC8B88A, 0xF7F0D8, 0x8F7F50) { Pattern = FishPattern.Rings, Asked = true },
        new("mosaic_perch", "ruins", FishRarity.Common, FishShape.Classic, FishMood.Calm, 16f, 34f, 0.7f, 0x5AA8B0, 0xF2E6C4, 0xD98A4A) { Pattern = FishPattern.Scales, Cook = true },
        new("pillar_octo", "ruins", FishRarity.Common, FishShape.Squid, FishMood.Strong, 15f, 35f, 1.0f, 0xD98A9E, 0xFFE4EC, 0xB85C78) { Pattern = FishPattern.Spots, Cook = true },
        new("moat_crab", "ruins", FishRarity.Common, FishShape.Crab, FishMood.Calm, 10f, 22f, 0.6f, 0x8A9A9E, 0xE4ECEE, 0x5C6C70) { Pattern = FishPattern.Stripes, Asked = true },
        new("jar_eel", "ruins", FishRarity.Uncommon, FishShape.Eel, FishMood.Diver, 40f, 85f, 2.2f, 0xB8764A, 0xF4DDC0, 0x7A4628) { Pattern = FishPattern.Rings, Cook = true, Asked = true },
        new("statue_grouper", "ruins", FishRarity.Uncommon, FishShape.Round, FishMood.Strong, 45f, 90f, 13f, 0xA6A294, 0xEAE6D8, 0x767264) { Asked = true },
        new("rune_turbot", "ruins", FishRarity.Rare, FishShape.Flat, FishMood.Diver, 35f, 68f, 4.8f, 0x4F6E8E, 0xD6E6F2, 0x8FE8E0) { Extra = FishExtra.Rune, Time = FishTime.Night },
        new("guardian_angler", "ruins", FishRarity.Rare, FishShape.Angler, FishMood.Strong, 45f, 88f, 14f, 0x6B5B4A, 0xD8CBB4, 0x7FF0D0) { Pattern = FishPattern.Band, Extra = FishExtra.Lamp, Sky = FishSky.Fog },
        new("drowned_emperor", "ruins", FishRarity.Legend, FishShape.Sword, FishMood.Strong, 150f, 270f, 140f, 0x3E5C8A, 0xE8D9A0, 0xD9B040) { Pattern = FishPattern.Scales, Extra = FishExtra.Crown, Time = FishTime.Twilight, Sky = FishSky.Clear },

        // lagoon
        new("salt_sardine", "lagoon", FishRarity.Common, FishShape.Slim, FishMood.Nervous, 10f, 22f, 0.1f, 0x8FB0C8, 0xF8FCFF, 0x5B7F9E) { Pattern = FishPattern.Spots, Cook = true },
        new("sand_flounder", "lagoon", FishRarity.Common, FishShape.Flat, FishMood.Diver, 18f, 40f, 1.1f, 0xDCC08A, 0xFBF1D8, 0xB0925A) { Pattern = FishPattern.Spots, Cook = true },
        new("clownish_fish", "lagoon", FishRarity.Common, FishShape.Classic, FishMood.Nervous, 7f, 15f, 0.08f, 0xF58A32, 0xFFFFFF, 0x2F2A35) { Pattern = FishPattern.Stripes, Asked = true },
        new("star_puffer", "lagoon", FishRarity.Common, FishShape.Puffer, FishMood.Calm, 14f, 32f, 1.4f, 0xF2D060, 0xFFFBE6, 0xD09A30) { Pattern = FishPattern.Spots, Asked = true, Time = FishTime.Day },
        new("coral_seahorse", "lagoon", FishRarity.Uncommon, FishShape.Seahorse, FishMood.Diver, 14f, 30f, 0.4f, 0xF28C9E, 0xFFEAEE, 0xF5C04A) { Pattern = FishPattern.Rings, Asked = true },
        new("butter_lobster", "lagoon", FishRarity.Uncommon, FishShape.Shrimp, FishMood.Strong, 24f, 50f, 2.6f, 0xD9483A, 0xFFD2C4, 0xA82E24) { Pattern = FishPattern.Band, Cook = true, Asked = true },
        new("parrot_wrasse", "lagoon", FishRarity.Rare, FishShape.Classic, FishMood.Nervous, 40f, 76f, 7.2f, 0x3FB8A0, 0xFFF2B8, 0xF0588A) { Pattern = FishPattern.Scales, Time = FishTime.Day, Sky = FishSky.Clear },
        new("gust_flyer", "lagoon", FishRarity.Rare, FishShape.Slim, FishMood.Jumper, 28f, 52f, 1.6f, 0x6F9FF0, 0xF0F6FF, 0xBFD8FF) { Sky = FishSky.Wind },
        new("siren_ray", "lagoon", FishRarity.Legend, FishShape.Flat, FishMood.Diver, 120f, 220f, 95f, 0x4F8FD8, 0xF4FAFF, 0xF2A8D0) { Pattern = FishPattern.Stars, Extra = FishExtra.Flower, Time = FishTime.Twilight, Season = Pet.Season.Summer },

        // stars
        new("comet_minnow", "stars", FishRarity.Common, FishShape.Slim, FishMood.Nervous, 6f, 14f, 0.05f, 0xF5E08A, 0xFFFCEB, 0xF0A04A) { Asked = true },
        new("night_guppy", "stars", FishRarity.Common, FishShape.Koi, FishMood.Calm, 6f, 13f, 0.05f, 0x4A56A8, 0xCFD6FF, 0xF2D878) { Pattern = FishPattern.Stars, Asked = true },
        new("cloud_bream", "stars", FishRarity.Common, FishShape.Round, FishMood.Calm, 18f, 38f, 1.0f, 0xF4F8FF, 0xFFFFFF, 0xB8CCF0) { Cook = true },
        new("meteor_carp", "stars", FishRarity.Common, FishShape.Classic, FishMood.Strong, 22f, 46f, 1.9f, 0xA86A58, 0xF6DCCB, 0xF0803C) { Pattern = FishPattern.Spots, Cook = true },
        new("zodiac_seahorse", "stars", FishRarity.Uncommon, FishShape.Seahorse, FishMood.Diver, 15f, 32f, 0.5f, 0x8A7AE8, 0xECE8FF, 0xF5D860) { Pattern = FishPattern.Stars, Asked = true },
        new("saturn_squid", "stars", FishRarity.Uncommon, FishShape.Squid, FishMood.Strong, 25f, 55f, 2.3f, 0xE8A860, 0xFFF0D8, 0x9A6AD0) { Pattern = FishPattern.Rings, Cook = true, Asked = true },
        new("eclipse_angel", "stars", FishRarity.Rare, FishShape.Tall, FishMood.Calm, 30f, 58f, 3.2f, 0x3A3458, 0xF5C860, 0xF08A4A) { Pattern = FishPattern.Half, Extra = FishExtra.Moon, Time = FishTime.Twilight },
        new("nebula_jelly", "stars", FishRarity.Rare, FishShape.Jelly, FishMood.Diver, 35f, 68f, 4.0f, 0xB070D8, 0xFFE4F8, 0x6AC8F0) { Pattern = FishPattern.Stars, Time = FishTime.Night, Sky = FishSky.Clear },
        new("star_dragon", "stars", FishRarity.Legend, FishShape.Eel, FishMood.Jumper, 190f, 340f, 75f, 0x4456B8, 0xFFF2B8, 0xF5D058) { Pattern = FishPattern.Stars, Extra = FishExtra.Horn, Time = FishTime.Night, Sky = FishSky.Clear },
    };
}
