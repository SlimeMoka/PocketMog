using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Achievements;
using PocketMog.Pet;
using PocketMog.UI.Games;

namespace PocketMog.UI;

/// <summary>
/// Medallas de los logros: una moneda labrada del metal de su nivel, con esmalte de color y, dentro, un dibujo de lo que se consiguió
/// (el moogle de esa forma, el pez, el vecino, el plato...).
/// </summary>
internal static class AchievementPainter
{
    private static readonly uint L = MogPainter.Line;
    private static readonly uint Steel = Vg.Col(206, 216, 230);
    private static readonly uint Gold = Craft.Gold;
    private static readonly uint Paper = Vg.Col(255, 246, 222);

    /// <summary>Cuánto hay que encoger y mover cada dibujo para que quepa justo en su medalla (se mide la primera vez).</summary>
    private static readonly Dictionary<string, (float K, Vector2 Mid)> Fits = new();

    // ---------------- Medalla ----------------

    private static (uint Light, uint Mid, uint Dark) Metal(Tier tier) => tier switch
    {
        Tier.Bronze => (Vg.Col(248, 190, 140), Vg.Col(204, 128, 78), Vg.Col(136, 76, 44)),
        Tier.Silver => (Vg.Col(248, 251, 255), Vg.Col(188, 198, 214), Vg.Col(112, 122, 142)),
        Tier.Gold => (Vg.Col(255, 242, 172), Vg.Col(244, 190, 70), Vg.Col(172, 112, 34)),
        _ => (Vg.Col(240, 255, 255), Vg.Col(150, 214, 236), Vg.Col(76, 128, 176)),
    };

    private static uint Enamel(Badge badge) => badge switch
    {
        Badge.Egg => Vg.Col(255, 206, 214),
        Badge.Food => Vg.Col(255, 212, 150),
        Badge.Play => Vg.Col(255, 226, 132),
        Badge.Clean => Vg.Col(160, 226, 238),
        Badge.Heart => Vg.Col(255, 190, 208),
        Badge.Moon => Vg.Col(108, 112, 186),
        Badge.Shop => Vg.Col(236, 200, 160),
        Badge.Star => Vg.Col(140, 158, 226),
        Badge.Sword => Vg.Col(204, 112, 104),
        Badge.Coin => Vg.Col(150, 206, 158),
        Badge.Calendar => Vg.Col(160, 200, 240),
        Badge.Medal => Vg.Col(120, 196, 190),
        Badge.Crown => Vg.Col(166, 116, 196),
        Badge.Game => Vg.Col(196, 170, 238),
        Badge.Leaf => Vg.Col(178, 220, 142),
        Badge.Skull => Vg.Col(122, 116, 142),
        Badge.Medicine => Vg.Col(176, 230, 206),
        Badge.Fish => Vg.Col(122, 196, 232),
        _ => Vg.Col(186, 214, 122),
    };

    /// <summary>Medalla entera de radio <paramref name="r"/> píxeles. Si está por conseguir, sale toda en gris.</summary>
    public static void Medal(ImDrawListPtr dl, Vector2 c, float r, AchievementDef a, bool locked, float t)
    {
        var from = dl.VtxBuffer.Size;
        var (light, mid, dark) = Metal(a.Tier);
        var v = new Vg(dl, c, r / 24f);
        v.Circle(0, 1.6f, 23.4f, Vg.Col(0, 0, 0, 90));

        // Oro y platino llevan laurel; el platino, además, una gema arriba.
        if (a.Tier >= Tier.Gold)
        {
            foreach (var s in stackalloc[] { -1f, 1f })
            {
                for (var i = 0; i < 5; i++)
                {
                    var ang = 0.35f + (i * 0.34f);
                    var (sin, cos) = MathF.SinCos(ang);
                    var leaf = v.At(new Vector2(s * cos * 22, 2 + (sin * 20)), s * (0.7f - ang));
                    leaf.Ellipse(0, 0, 2.3f, 4.6f, i % 2 == 0 ? light : mid, L, 1);
                }
            }
        }

        // Canto dentado, aro de metal con luz y sombra, y el esmalte.
        var teeth = a.Tier == Tier.Bronze ? 0 : 20;
        for (var i = 0; i < teeth; i++)
        {
            var (s, k) = MathF.SinCos(i * MathF.Tau / teeth);
            v.Circle(k * 20.2f, s * 20.2f, 2.7f, mid, L, 1);
        }

        v.Circle(0, 0, 21, mid, L, 1.4f);
        v.Arc(0, 0, 19.4f, 19.4f, 3.3f, 5.3f, light, 1.8f);
        v.Arc(0, 0, 19.4f, 19.4f, 0.2f, 2.2f, dark, 1.8f);
        if (a.Tier == Tier.Bronze)
        {
            for (var i = 0; i < 8; i++)
            {
                var (s, k) = MathF.SinCos((i + 0.5f) * MathF.Tau / 8);
                v.Circle(k * 18.9f, s * 18.9f, 0.95f, light, dark, 0.6f);
            }
        }

        var enamel = Enamel(a.Badge);
        v.Circle(0, 0, 17, Vg.Darken(enamel, 0.24f), L, 1.2f);
        v.Circle(0, 0.6f, 15.8f, enamel);

        // Rayos muy suaves desde el centro.
        var ray = Vg.WithAlpha(Vg.Col(255, 255, 255), 0.2f);
        for (var i = 0; i < 8; i++)
        {
            var g = (i * MathF.Tau / 8) + (locked ? 0 : t * 0.08f);
            v.Tri(0, 0, MathF.Cos(g) * 15.6f, MathF.Sin(g) * 15.6f, MathF.Cos(g + 0.36f) * 15.6f, MathF.Sin(g + 0.36f) * 15.6f, ray);
        }

        if (locked && a.Hidden)
            Question(v);
        else
            Fitted(v, a, t);

        // Brillo del esmalte y, en platino, la gema.
        v.Arc(0, 0, 15.2f, 15.2f, 3.5f, 4.5f, Vg.Col(255, 255, 255, 170), 1.3f);
        if (a.Tier > Tier.Gold)
            v.Poly(new Vector2[] { new(0, -25), new(4, -21.4f), new(0, -16.4f), new(-4, -21.4f) }, Vg.Col(124, 236, 255), L, 1.1f);
        if (a.Tier > Tier.Gold)
            v.Poly(new Vector2[] { new(0, -23.8f), new(1.6f, -21.4f), new(-2.4f, -21.4f) }, Vg.Col(236, 255, 255));
        if (!locked && a.Tier >= Tier.Gold)
        {
            var k = MathF.Max(0, MathF.Sin((t * 1.7f) + (a.Id.Length * 1.3f)));
            v.Star(13.5f, -14, 3.6f * k, Vg.Col(255, 255, 255, 235), 0.4f);
        }

        if (locked)
            Grey(dl, from);
    }

    /// <summary>Pasa a gris azulado todo lo dibujado desde ese vértice.</summary>
    private static unsafe void Grey(ImDrawListPtr dl, int from)
    {
        var p = (ImDrawVert*)dl.VtxBuffer.Data;
        for (var i = from; i < dl.VtxBuffer.Size; i++)
        {
            var c = p[i].Col;
            var g = (((c & 0xFF) * 0.3f) + (((c >> 8) & 0xFF) * 0.55f) + (((c >> 16) & 0xFF) * 0.15f)) * 0.58f;
            p[i].Col = (c & 0xFF000000) | Vg.Col((int)(g + 6), (int)(g + 5), (int)(g + 12), 0);
        }
    }

    /// <summary>Dibuja lo de dentro y lo encaja en el centro, mida lo que mida (la primera vez se mide y se recuerda).</summary>
    private static unsafe void Fitted(Vg v, AchievementDef a, float t)
    {
        const float box = 26;
        if (Fits.TryGetValue(a.Id, out var fit))
        {
            Picture(v.At(-fit.Mid * fit.K, 0, fit.K), a, t);
            return;
        }

        using var whole = Vg.Whole();
        var dl = v.Dl;
        var from = dl.VtxBuffer.Size;
        Picture(v, a, t);
        var p = (ImDrawVert*)dl.VtxBuffer.Data;
        var (min, max) = (new Vector2(float.MaxValue), new Vector2(float.MinValue));
        for (var i = from; i < dl.VtxBuffer.Size; i++)
        {
            if ((p[i].Col >> 24) < 60 || !float.IsFinite(p[i].Pos.X + p[i].Pos.Y))
                continue;
            min = Vector2.Min(min, p[i].Pos);
            max = Vector2.Max(max, p[i].Pos);
        }

        if (max.X <= min.X || max.Y <= min.Y)
            return;
        var size = (max - min) / v.Scale;
        var mid = (((min + max) / 2) - v.Origin) / v.Scale;

        // Lo alargado puede asomar un poco más por el aro que lo cuadrado.
        var k = Math.Min(box * 1.12f / Math.Max(size.X, size.Y), box * 1.36f / size.Length());

        // A los moogles se les dejan las alas y el pompón por encima del aro, para que se les vea bien la cara.
        if (a.Badge == Badge.Egg || a.Id is "teen" or "adult" or "cranky" or "mimic" || a.Id.StartsWith("form_", StringComparison.Ordinal) || a.Id.StartsWith("friend_", StringComparison.Ordinal) || a.Id is "ascend_1" or "ascend_5")
            k *= 1.28f;
        Fits[a.Id] = (k, mid);
        for (var i = from; i < dl.VtxBuffer.Size; i++)
            p[i].Pos = v.Origin + ((p[i].Pos - v.Origin - (mid * v.Scale)) * k);
    }

    // ---------------- Qué va dentro ----------------

    private static void Mog(Vg v, MogLook look, float t, Eyes eyes = Eyes.Open, Mouth mouth = Mouth.Smile)
    {
        var pose = MogPose.Neutral;
        pose.Eyes = eyes;
        pose.Mouth = mouth;
        MogPainter.Draw(v.At(Vector2.Zero, 0, 0.4f), look, pose, t);
    }

    private static MogLook Of(Form form, bool ascended = false) => MogLook.Default with { Stage = Stage.Adult, Form = form, Ascended = ascended };

    private static int Goal(string id) => int.TryParse(id[(id.LastIndexOf('_') + 1)..], out var n) ? n : 0;

    private static void Picture(Vg v, AchievementDef a, float t)
    {
        var id = a.Id;
        if (id.StartsWith("form_", StringComparison.Ordinal) && Enum.TryParse<Form>(id[5..], true, out var form))
        {
            Mog(v, Of(form), t);
            return;
        }

        if (id.StartsWith("friend_", StringComparison.Ordinal) && OrderCatalog.Neighbors.FirstOrDefault(n => n.Id == id[7..]) is { } nb)
        {
            var look = new MogLook(Stage.Adult, nb.Form, nb.Fur, nb.Pom, nb.Wings, nb.Hat, nb.Accessory) { Body = BodyType.Round, Outfit = nb.Outfit };
            Mog(v, look, t, Eyes.Happy, Mouth.Open);
            return;
        }

        // Los que regalan un mueble del pueblo enseñan ese mueble.
        if ((id.StartsWith("story_", StringComparison.Ordinal) || id.StartsWith("heart_", StringComparison.Ordinal) || id.StartsWith("museum_", StringComparison.Ordinal))
            && Catalog.Furniture.FirstOrDefault(f => f.Achievement == id) is { } gift)
        {
            Item(v, gift.Id, t);
            return;
        }

        switch (id)
        {
            case "hatch": Mog(v, MogLook.Default with { Stage = Stage.Egg, HatchProgress = 0.8f }, t); break;
            case "generation_2":
                Mog(v.At(new Vector2(-9, -3), -0.12f, 0.86f), MogLook.Default with { Stage = Stage.Egg, Pom = "pom_blue" }, t);
                Mog(v.At(new Vector2(8, 0), 0.1f), MogLook.Default with { Stage = Stage.Egg }, t);
                break;
            case "child": Mog(v, MogLook.Default with { Stage = Stage.Child, Form = Form.None }, t); break;
            case "teen": Mog(v, MogLook.Default with { Stage = Stage.Teen, Form = Form.TeenGood }, t); break;
            case "adult": Mog(v, Of(Form.Classic), t, Eyes.Happy, Mouth.Open); break;
            case "ascend_1": Mog(v, Of(Form.Mage, true), t); break;
            case "ascend_5": Mog(v, Of(Form.Royal, true), t); break;
            case "forms_all": Crown(v); break;

            case "feed_10": Item(v, "cookie", t); break;
            case "feed_100": Item(v, "cake", t); break;
            case "feed_500": Item(v, "feast", t); break;
            case "foods_8": Item(v, "onigiri", t); break;
            case "foods_all": Item(v, "ramen", t); break;
            case "favorite": Item(v, "pudding", t); Heart(v.At(new Vector2(12, -11), 0.2f), 6); break;
            case "midnight_snack": Item(v, "milk", t); Crescent(v.At(new Vector2(12, -11)), 6); break;
            case "tummy_ache": CarePainter.Medicine(v, t); break;
            case "cure": Item(v, "medicine", t); break;
            case "boost_10": Item(v, "energy_drink", t); break;
            case "boost_rescue": Item(v, "hi_ether", t); break;
            case "cook_10": Item(v, "dish_veggie_soup", t); break;
            case "cook_100": Item(v, "dish_farm_stew", t); break;
            case "recipes_all": Item(v, "dish_royal_parfait", t); break;

            case "play_10": Item(v, "toy_ball", t); break;
            case "play_50": Item(v, "toy_kite", t); break;
            case "play_100": Item(v, "toy_rocket", t); break;
            case "clean_5": CarePainter.Bath(v, t); break;
            case "clean_25": Item(v, "toy_duck", t); break;
            case "poop_3": Broom(v); break;
            case "pet_25": CarePainter.Pet(v, t); break;
            case "pet_100" or "affection_max": Heart(v, 14); break;
            case "sleep_25": CarePainter.Moon(v, t); break;
            case "night_owl": Deco(v, "gdec_owl_post", t); break;
            case "cranky": Mog(v, Of(Form.Grumpy), t, Eyes.Open, Mouth.Smile); break;
            case "daily_early": CarePainter.Sun(v, t); break;
            case "perfect": Star(v, 14, t); break;

            case "duty_1": Sword(v.At(Vector2.Zero, 0.6f)); break;
            case "duty_10": Shield(v, Vg.Col(94, 142, 214)); break;
            case "duty_25": Swords(v); break;
            case "duty_100": Swords(v); Shield(v.At(new Vector2(0, 1), 0, 0.72f), Vg.Col(214, 82, 82)); break;
            case "duty_500" or "roulette_200": Crown(v); break;
            case "dungeon_1": Gate(v, t); break;
            case "dungeon_10": Torch(v, t); break;
            case "dungeon_50": Key(v); break;
            case "dungeon_100": Item(v, "furn_treasure", t); break;
            case "trial_1": Flame(v, Vg.Col(255, 128, 58), t); break;
            case "trial_10": Flame(v, Vg.Col(94, 176, 255), t); break;
            case "trial_50": Item(v, "furn_primal", t); break;
            case "extreme_1": Skull(v, true); break;
            case "extreme_10": Skull(v, true); Crown(v.At(new Vector2(0, -11), 0, 0.6f)); break;
            case "raid_1": Foe(v, "golem", t); break;
            case "raid_10": Foe(v, "griffin", t); break;
            case "raid_50": Foe(v, "drake", t); break;
            case "savage_1": Foe(v, "armor", t); break;
            case "savage_10": Helmet(v); break;
            case "ultimate_1": Trophy(v, t); break;
            case "deep_10": Item(v, "furn_tower_model", t); break;
            case "guildhest_5": Flag(v, Vg.Col(92, 168, 120)); break;
            case "roulette_1" or "roulette_10" or "roulette_50" or "roulette_5day": Wheel(v, t, id == "roulette_5day" ? 5 : id == "roulette_50" ? 3 : id == "roulette_10" ? 2 : 1); break;
            case "doubles_1": Nut(v.At(new Vector2(-6, -2), -0.2f, 0.8f), t); Nut(v.At(new Vector2(7, 3), 0.15f, 0.8f), t); break;
            case "doubles_30": Item(v, "food_goldnut", t); break;
            case "triple_double": Flag(v, Vg.Col(214, 92, 92)); break;
            case "deaths_10": Skull(v, false); break;
            case "levelup_1": LevelUp(v, Vg.Col(120, 208, 110)); break;
            case "levelup_5": LevelUp(v, Vg.Col(255, 186, 64)); break;

            case "stamps_25" or "stamps_100" or "stamps_500" or "stamps_spent_100": Stamps(v, id == "stamps_500" ? 3 : id == "stamps_25" ? 1 : 2, t); break;
            case "special_1": ItemPainter.GiftBox(v, Vg.Col(232, 96, 120), Vg.Col(255, 220, 110)); break;
            case "special_10": ItemPainter.GiftBox(v, Vg.Col(108, 164, 232), Vg.Col(255, 246, 236)); break;
            case "special_all": ItemPainter.GiftBox(v, Vg.Col(178, 126, 226), Vg.Col(255, 214, 92)); break;
            case "first_buy": Bag(v); break;
            case "nuts_1000": Nut(v, t); break;
            case "nuts_5000": Nut(v.At(new Vector2(-6, 0), -0.2f, 0.85f), t); Nut(v.At(new Vector2(7, 2), 0.2f, 0.85f), t); break;
            case "rich": Item(v, "furn_treasure", t); break;
            case "skill_reset": Book(v, Vg.Col(94, 142, 200)); break;
            case "skill_capstone": Book(v, Vg.Col(206, 84, 98)); break;

            case "duo_link": Heart(v.At(new Vector2(-6, -3), -0.2f), 9); Heart(v.At(new Vector2(7, 3), 0.2f), 9); break;
            case "duo_game_1": Pad(v, Vg.Col(108, 168, 232)); break;
            case "duo_win_10": Trophy(v, t); break;
            case "tennis_win_5" or "tennis_ace": GameProps.TennisBall(v, 0.4f); break;
            case "hangman_win_5": Tile(v, "A"); break;
            case "cards_win_5" or "cards_combo" or "cards_sweep":
                CardsGame.Back(v.At(new Vector2(-5, 1), -0.24f, 0.3f), Vg.Col(86, 142, 206));
                CardsGame.Card(v.At(new Vector2(4, 0), 0.12f, 0.36f), CardDeck.All.First(c => c.Id == (id == "cards_combo" ? "wisp" : id == "cards_sweep" ? "drake" : "slime")), 0, 0, t);
                break;
            case "snow_win_5" or "snow_clean": SnowGame.Pile(v, id == "snow_clean"); break;
            case "snow_face": SnowGame.Face(v); break;
            case "fleet_win_5": FleetGame.Ship(v.At(Vector2.Zero, -0.4f, 0.42f), 3, 0, false, t); break;
            case "fleet_salvo": FleetGame.Tool(v.At(Vector2.Zero, 0, 1.25f), FleetPower.Salvo, t); break;
            case "fleet_intact": FleetGame.Tool(v.At(Vector2.Zero, 0, 1.3f), FleetPower.Shield, t); break;
            case "rivals_all": Trophy(v, t); break;
            case "hangman_solve": Tile(v, "?"); break;
            case "bot_win_10": Robot(v, t); break;
            case "minigame_1": Pad(v, Vg.Col(236, 112, 128)); break;
            case "minigame_master" or "games_all": Trophy(v, t); break;
            case "games_hard_10": Rosette(v, Vg.Col(214, 78, 84)); break;
            case "catch_20" or "catch_50" or "catch_hard_30": Basket(v, id == "catch_20" ? 1 : 3, t); break;
            case "cups_10" or "cups_hard": GameProps.Cup(v, false, t); break;
            case "simon_8" or "simon_win": Notes(v, id == "simon_win"); break;
            case "flight_15": Wings(v); break;
            case "fish_20": Rod(v, t); break;
            case "sea_boat": BoatPainter.Whole(v, BoatLook.Plain, SeaCatalog.Parts.Length, t); break;
            case "sea_trip_10": Buoy(v, t); break;
            case "sea_caught_100": Fish(v, "blue_tuna", t); break;
            case "sea_album_20": Fish(v, "pearl_seahorse", t); break;
            case "sea_album_all": Fish(v, "queen_angelfish", t); Star(v.At(new Vector2(14, -14)), 7, t); break;
            case "sea_big_1": Fish(v, "bandit_shark", t); break;
            case "sea_big_10": BoatPainter.Upgrade(v, "harpoon", 3, t); break;
            case "sea_legends": Fish(v, "sea_dragon", t); break;
            case "sea_storm_15": Storm(v, t); break;
            case "sea_pirates_1": BoatPainter.Gull(v, t, false, true); break;
            case "sea_pirates_5": BoatPainter.PirateShip(v, t, 0, 0); break;
            case "sea_request_20": BoatPainter.Anchor(v); break;
            case "sea_heal_5": PaissaPainter.Nurse(v, false, t, false); break;
            case "cake_20": TallCake(v); break;
            case "memory_hard": Cards(v); break;
            case "whack_40": GardenPainter.Hammer(v, -0.2f); break;

            case "garden_plant_1": Sprout(v); break;
            case "garden_plant_50": GardenPainter.SeedPacket(v, "sun_corn", t); break;
            case "garden_harvest_10": Crop(v, "coerthas_carrot", t); break;
            case "garden_harvest_100": Crop(v, "ruby_tomato", t); break;
            case "garden_harvest_500": Crop(v, "harvest_pumpkin", t); break;
            case "garden_crops_all": Crop(v, "crystal_bloom", t); break;
            case "season_first": Crop(v, "sakura_radish", t); break;
            case "season_all": Crop(v, "sun_corn", t); break;
            case "garden_gold_10": Crop(v, "gold_pumpkin", t); break;
            case "garden_level_5": LevelUp(v, Vg.Col(108, 196, 96)); break;
            case "garden_level_10" or "garden_level_12": Rosette(v, Vg.Col(96, 172, 84)); break;
            case "farm_level_5": Deco(v, "gdec_shed", t); break;
            case "farm_level_15": Deco(v, "gdec_windmill", t); break;
            case "farm_level_25": Deco(v, "gdec_greenhouse", t); break;
            case "garden_nuts_1000": Crop(v, "kupo_bush", t); break;
            case "garden_water_100": GardenPainter.WateringCan(v, -0.25f); break;
            case "garden_rain": Rain(v, t); break;
            case "garden_cure_10": GardenPainter.Bottle(v); break;
            case "garden_full": Crop(v, "midland_cabbage", t); break;
            case "garden_decor_5": Deco(v, "gdec_gnome", t); break;
            case "garden_decor_new": Deco(v, "gdec_nophica", t); break;
            case "garden_decor_full": Deco(v, "gdec_fountain", t); break;
            case "garden_moved": Deco(v, "gdec_sign", t); break;
            case "garden_dead_1": GardenPainter.Status(v, "dead", t); break;
            case "garden_mandrake": Crop(v, "mandrake", t); break;
            case "garden_squash_100": GardenPainter.Bug(v, 0, t, 0, 1); break;
            case "garden_squash_500": GardenPainter.Bug(v, 1, t, 0, 1); break;
            case "garden_pests_clean": GardenPainter.Hammer(v, -0.2f); break;
            case "garden_pest_games_25": GardenPainter.Bug(v, 2, t, 0, 1); break;
            case "garden_compost_25": GardenPainter.Sack(v, Vg.Col(120, 172, 84)); break;
            case "garden_compost_100": Deco(v, "gdec_compost", t); break;
            case "garden_compost_bins": Deco(v, "gdec_wormery", t); break;
            case "garden_tree_10": Deco(v, "gdec_nuttree", t); break;
            case "garden_tree_golden_25": Item(v, "food_goldnut", t); break;
            case "garden_tree_caught_300": Basket(v, 3, t); break;
            case "garden_exotic": Crop(v, "cieldalaes_pineapple", t); break;
            case "garden_boost_3": Star(v, 14, t); break;
            case "garden_guardian": Deco(v, "gdec_scarecrow_mog", t); break;
            case "garden_butler" or "garden_butler_100": PaissaPainter.Draw(v.At(Vector2.Zero, 0, 0.4f), default, t, false, id == "garden_butler_100" ? 3 : 0); break;
            case "paissa_part_1": PaissaPainter.PartIcon(v, "bu_lens", t); break;
            case "orchard_plant_1": Tree(v, 0, 0.35f, 0, t); break;
            case "orchard_harvest_10": Tree(v, 0, 1, 3, t); break;
            case "orchard_harvest_50": Tree(v, 1, 1, 3, t); break;
            case "orchard_fruits_200": Crop(v, "mirror_apple", t); break;
            case "orchard_seeds_20": GardenPainter.SeedPacket(v, "mirror_apple", t); break;
            case "orchard_kinds_5": Tree(v, 2, 1, 3, t); break;
            case "orchard_all": Tree(v, GardenCatalog.Trees.Length - 1, 1, 3, t); break;

            case "orders_10": Letter(v); break;
            case "orders_50": Basket(v, 2, t); break;

            case "lake_10": Fish(v, FishRarity.Common, 0, t); break;
            case "lake_100": Fish(v, FishRarity.Uncommon, 1, t); break;
            case "lake_species_36": Fish(v, FishRarity.Rare, 2, t); break;
            case "lake_species_all": Fish(v, FishRarity.Legend, 0, t); break;
            case "lake_zones": Rod(v, t); break;
            case "lake_platinum": Item(v, "furn_platinum_fish", t); break;
            case "woods_10": Bug(v, FishRarity.Common, 0, t); break;
            case "woods_100": Bug(v, FishRarity.Common, 1, t); break;
            case "woods_species_40": Bug(v, FishRarity.Rare, 0, t); break;
            case "woods_species_all": Bug(v, FishRarity.Legend, 0, t); break;
            case "woods_zones": TacklePainter.NetIcon(v, NetCatalog.All[0].Id, t); break;
            case "woods_platinum": Item(v, "furn_bug_case", t); break;

            case "adv_first": Compass(v, t); break;
            case "adv_trips_25": Item(v, "furn_adv_lantern", t); break;
            case "adv_trips_100": Map(v); break;
            case "adv_wins_100": Swords(v); break;
            case "adv_wins_1000": Helmet(v); break;
            case "bestiary_10": Foe(v, "slime", t); break;
            case "bestiary_gold": Item(v, "furn_beast_case", t); break;
            case "tower_10": Item(v, "furn_tower_model", t); break;
            case "tower_30": Boss(v, "boss_clock", t); break;
            case "tower_50": Boss(v, "boss_tide", t); break;
            case "tower_100": Boss(v, "boss_king", t); break;
            case "adv_level_10": LevelUp(v, Vg.Col(206, 138, 84)); break;
            case "adv_level_30": LevelUp(v, Vg.Col(150, 176, 214)); break;
            case "adv_level_50": LevelUp(v, Vg.Col(255, 196, 72)); break;
            case "adv_roles_10": Shield(v, Vg.Col(94, 142, 214)); break;
            case "adv_spec": Sword(v.At(Vector2.Zero, 0.6f)); break;
            case "adv_places_10": Compass(v, t); break;
            case "adv_places_all": Item(v, "furn_globe", t); break;
            case "adv_starfall": Comet(v, t); break;
            case "adv_treasures_50": AdventurePainter.Chest(v, 0); break;
            case "adv_treasures_all": AdventurePainter.Chest(v, 1); break;
            case "adv_furniture_all": Item(v, "furn_adv_statue", t); break;
            case "adv_zoom": PaissaPainter.PartIcon(v, "bu_lens", t); break;

            case "museum_10": Hatted(v, "hat_antennae", t); break;
            case "museum_60": Hatted(v, "hat_diver", t); break;
            case "museum_160": Hatted(v, "hat_curator", t); break;
            case "museum_all": Item(v, "furn_museum_statue", t); break;
            case "museum_sets_5": Item(v, "furn_bug_case", t); break;
            case "museum_sets_20": Item(v, "furn_museum_dragon", t); break;
            case "town_visit_all": Map(v); break;
            case "town_work_1": ScenePainter.WorkGlyph(v.At(Vector2.Zero, 0, 1.1f), "bridge"); break;
            case "town_work_all": ScenePainter.WorkGlyph(v.At(Vector2.Zero, 0, 1.1f), "fountain"); break;
            case "town_talk_50": Heart(v, 14); break;
            case "town_gift_30": Heart(v, 14); break;
            case "duo_oven": Item(v, "furn_duo_oven", t); break;
            case "duo_race": Item(v, "furn_duo_race", t); break;
            case "duo_drawer": Item(v, "furn_duo_drawer", t); break;
            case "duo_anthem": Item(v, "furn_duo_anthem", t); break;
            case "case_1": Hatted(v, "hat_sleuth", t); break;
            case "case_6": Item(v, "furn_case_board", t); break;
            case "case_15": ScenePainter.Lens(v.At(new Vector2(-1, -2), 0, 1.35f), t); break;
            case "town_fixed_10": ScenePainter.Hammer(v.At(new Vector2(-1, 1), 0, 1), 1.35f); break;
            case "town_errand_10": Letter(v); break;
            case "town_errand_60": Basket(v, 2, t); break;
            case "town_parcel_30": Item(v, "furn_town_mailbox", t); break;
            case "town_quiz_30": Item(v, "furn_town_lectern", t); break;
            case "town_contract_10": Compass(v, t); break;
            case "town_plate_15": Item(v, "furn_town_pot", t); break;
            case "town_concert_10": Item(v, "furn_town_harp", t); break;
            case "town_concert_best": Notes(v, true); break;
            case "town_bottle_10": ScenePainter.MessageBottle(v.At(Vector2.Zero, 0.3f, 1.1f)); break;
            case "town_star_10": Comet(v, t); break;
            case "forge_temper": Item(v, "furn_town_anvil", t); break;
            case "forge_temper_25": ScenePainter.Hammer(v.At(new Vector2(0, 1), 0, 1.05f), 1.1f); break;
            case "forge_look": Helmet(v); break;
            case "forge_looks_20": Shield(v, Vg.Col(236, 150, 84)); break;
            case "farm_open": RanchPainter.CropIcon(v.At(Vector2.Zero, 0, 0.9f), "wheat", t); break;
            case "farm_tiles_100": RanchPainter.CropIcon(v.At(Vector2.Zero, 0, 0.9f), "corn", t); break;
            case "farm_tiles_1000": RanchPainter.CropIcon(v.At(Vector2.Zero, 0, 0.9f), "goldwheat", t); break;
            case "farm_crops_all": RanchPainter.CropIcon(v.At(Vector2.Zero, 0, 0.9f), "beet", t); break;
            case "farm_starts": RanchPainter.Tractor(v.At(new Vector2(-1, 13), 0, 0.29f), new TractorLook("old", 1, 1, 0, 0, 0, 0), FarmTool.None, 0, t, false); break;
            case "farm_tractor_max": RanchPainter.Tractor(v.At(new Vector2(-1, 13), 0, 0.29f), new TractorLook("old", 3, 3, 0, 0, 0, 3), FarmTool.None, 0, t, false); break;
            case "farm_skins_5": RanchPainter.Tractor(v.At(new Vector2(-1, 13), 0, 0.29f), TractorLook.New("loporrit"), FarmTool.None, 0, t, false); break;
            case "farm_pieces_25": RanchPainter.Piece(v, "piston", t); break;
            case "farm_beasts_all": RanchPainter.Beast(v.At(new Vector2(0, 15), 0, 0.5f), "karakul", new BeastPose(0, false, false, false, false, 0), t, 1); break;
            case "farm_love": Hatted(v, "hat_dodo", t); break;
            case "farm_goods_100": RanchPainter.Product(v, "milk", t); break;
            case "farm_crows_30": Item(v, "furn_farm_vane", t); break;
            case "farm_level_10": RanchPainter.CropIcon(v.At(Vector2.Zero, 0, 0.9f), "mooncarrot", t); break;
            case "farm_earned": RanchPainter.Product(v, "clover", t); break;
            case "farm_tasks_30": TaskBoard(v, t); break;
            case "farm_cares_25": ScenePainter.TaskIcon(v.At(Vector2.Zero, 0, 0.72f), "brush", t); break;
            case "farm_forage_100": ScenePainter.TaskIcon(v.At(Vector2.Zero, 0, 0.72f), "forage", t); break;
            case "farm_apples_100": ScenePainter.TaskIcon(v.At(Vector2.Zero, 0, 0.72f), "trees", t); break;
            case "farm_skip_7": ScenePainter.TaskIcon(v.At(Vector2.Zero, 0, 0.72f), "skip", t); break;
            case "farm_fetch_50": ScenePainter.TaskIcon(v.At(new Vector2(-1, -1), 0, 0.68f), "dog", t); break;
            case "farm_hay_50": ScenePainter.TaskIcon(v.At(new Vector2(0, -1), 0, 0.68f), "hay", t); break;
            case "farm_games_30": ScenePainter.TaskIcon(v.At(new Vector2(-1, 0), 0, 0.72f), "race", t); break;
            case "sand_dig_25": ClubPainter.Treasure(v, "jar", t); break;
            case "sand_castle": Item(v, "furn_club_castle", t); break;
            case "hill_fluff_30": ClubPainter.Treasure(v, "fluff", t); break;
            case "hill_echo_10": ClubPainter.Treasure(v, "horn", t); break;
            case "sky_all": Item(v, "furn_club_globe", t); break;
            case "out_stars_12": ClubPainter.Treasure(v, "cup", t); break;
            case "club_5": Hatted(v, "hat_acorn", t); break;
            case "club_all": ClubPainter.Squirrel(v.At(new Vector2(-6, 17), 0, 0.46f), t); break;

            case "furniture_all": Item(v, "furn_sofa_chester", t); break;
            case "backgrounds_10": Item(v, "bg_beach", t); break;
            case "backgrounds_all": Item(v, "bg_crystal", t); break;
            case "find_1": AdventurePainter.Chest(v, 0); break;
            case "find_10": AdventurePainter.Chest(v, 1); break;
            case "find_50": Item(v, "furn_treasure", t); break;
            case "map_complete_1" or "map_complete_5" or "maps_25" or "maps_100": Map(v); break;
            case "mimic": Mog(v, Of(Form.Playful), t, Eyes.Happy, Mouth.Open); break;
            case "mimic_dance": Notes(v, true); break;

            default:
                ByBadge(v, a, t);
                break;
        }
    }

    /// <summary>Los que no tienen un dibujo propio, según su categoría.</summary>
    private static void ByBadge(Vg v, AchievementDef a, float t)
    {
        switch (a.Badge)
        {
            case Badge.Egg: Mog(v, MogLook.Default with { Stage = Stage.Egg }, t); break;
            case Badge.Food: Item(v, "cake", t); break;
            case Badge.Play: Item(v, "toy_ball", t); break;
            case Badge.Clean: CarePainter.Bath(v, t); break;
            case Badge.Heart: Heart(v, 14); break;
            case Badge.Moon: CarePainter.Moon(v, t); break;
            case Badge.Shop: Bag(v); break;
            case Badge.Star: Star(v, 14, t); break;
            case Badge.Sword: Swords(v); break;
            case Badge.Coin: Nut(v, t); break;
            case Badge.Calendar: Calendar(v, Goal(a.Id)); break;
            case Badge.Medal: Rosette(v, Vg.Col(94, 142, 214)); break;
            case Badge.Crown: Crown(v); break;
            case Badge.Game: Pad(v, Vg.Col(236, 112, 128)); break;
            case Badge.Leaf: Sprout(v); break;
            case Badge.Skull: Skull(v, false); break;
            case Badge.Medicine: CarePainter.Medicine(v, t); break;
            case Badge.Fish: Fish(v, FishRarity.Common, 0, t); break;
            default: Bug(v, FishRarity.Common, 0, t); break;
        }
    }

    // ---------------- Dibujos que ya existen en el juego ----------------

    private static void Hatted(Vg v, string hat, float t)
        => Mog(v, new MogLook(Stage.Adult, Form.Classic, "fur_white", "pom_red", "wing_purple", hat, "acc_none") { Body = BodyType.Round }, t, Eyes.Happy, Mouth.Open);

    private static void Item(Vg v, string id, float t) => ItemPainter.Icon(v, id, t);

    private static void Deco(Vg v, string id, float t) => GardenPainter.Object(v.At(Vector2.Zero, 0, 0.3f), id, t, false);

    private static void Crop(Vg v, string id, float t) => GardenPainter.Produce(v, id, t);

    private static void Foe(Vg v, string kind, float t) => AdventurePainter.Enemy(v.At(Vector2.Zero, 0, 0.5f), kind, t);

    private static void Boss(Vg v, string id, float t) => TowerBosses.Draw(v.At(new Vector2(0, 15), 0, 33 / TowerBosses.Height(id)), id, t, 1, false, 0, false);

    private static void Nut(Vg v, float t) => ItemPainter.GoldNut(v, t);

    private static void Tree(Vg v, int index, float growth, int fruit, float t) => GardenPainter.FruitTree(v.At(Vector2.Zero, 0, 0.28f), GardenCatalog.Trees[index].Id, growth, fruit, t);

    private static void Fish(Vg v, string id, float t) => FishPainter.Draw(v, SeaCatalog.Fish.First(f => f.Id == id), t);

    /// <summary>Boya que cabecea entre dos olas, con su banderín y su farol.</summary>
    private static void Buoy(Vg v, float t)
    {
        var o = v.At(new Vector2(0, 5), MathF.Sin(t * 1.4f) * 0.09f);
        var red = Vg.Col(232, 78, 70);
        o.Line(0, -9, 0, -23, L, 2.6f);
        o.Line(0, -9, 0, -23, Vg.Col(206, 212, 224), 1.4f);
        o.Poly(new Vector2[] { new(0.6f, -22), new(9, -19.4f), new(0.6f, -15.6f) }, Vg.Col(255, 206, 74), L, 1.1f);
        o.Line(2, -20.6f, 5.6f, -19.4f, Vg.Col(255, 244, 196), 0.8f);
        o.Poly(new Vector2[] { new(-4.4f, -10), new(4.4f, -10), new(8.6f, 2), new(-8.6f, 2) }, red, L, 1.3f);
        o.Poly(new Vector2[] { new(-6, -5.6f), new(6, -5.6f), new(7.4f, -1.4f), new(-7.4f, -1.4f) }, Vg.Col(255, 246, 238));
        o.Poly(new Vector2[] { new(-3.4f, -9), new(-1.4f, -9), new(-4.4f, 1.4f), new(-7, 1.4f) }, Vg.Col(255, 255, 255, 110));
        o.Poly(new Vector2[] { new(2.6f, -9.4f), new(4, -9.4f), new(8, 1.6f), new(5.2f, 1.6f) }, Vg.Col(80, 10, 40, 70));
        Craft.Round(o, -10.4f, 1, 10.4f, 5.6f, 2.2f, Vg.Darken(red, 0.12f), L, 1.3f);
        o.Line(-8.4f, 2.4f, 2, 2.4f, Vg.Lighten(red, 0.5f), 0.9f);
        foreach (var (y, k, col) in new[] { (6.4f, 0f, Vg.Col(92, 190, 226)), (9.6f, 1.6f, Vg.Col(50, 142, 200)) })
        {
            var p = new Vector2[18];
            for (var i = 0; i < 16; i++)
                p[i] = new Vector2(-16 + (i * 32 / 15f), y + (MathF.Sin((i * 0.86f) + k + (t * 1.6f)) * 1.3f));
            (p[16], p[17]) = (new(15, 15), new(-15, 15));
            v.Poly(p, col, L, 1.1f);
            for (var i = 1; i < 14; i++)
                v.Line(p[i].X, p[i].Y + 0.9f, p[i + 1].X, p[i + 1].Y + 0.9f, Vg.Col(236, 250, 255, 210), 0.9f);
        }
    }

    /// <summary>Nubarrón con rayo sobre una ola encrespada.</summary>
    private static void Storm(Vg v, float t)
    {
        var flash = MathF.Max(0, MathF.Sin(t * 2.2f));
        v.Soft(1, 0, 13, 11, Vg.Col(255, 240, 150), 0.25f + (flash * 0.35f));
        v.Poly(new Vector2[] { new(1.6f, -8), new(-5.4f, 3), new(-0.4f, 3), new(-3.4f, 12), new(7, -0.6f), new(1.8f, -0.6f), new(6, -8) }, Vg.Col(255, 220, 74), L, 1.3f);
        v.Poly(new Vector2[] { new(2.2f, -7), new(-3.4f, 2.2f), new(-1.8f, 2.2f), new(4, -7) }, Vg.Col(255, 250, 206));
        var dark = Vg.Col(94, 100, 148);
        var puffs = new[] { (-9f, -10f, 6f), (9.4f, -10f, 5.6f), (-3f, -14.6f, 7f), (4.6f, -14f, 6.4f), (0f, -9f, 6.4f) };
        foreach (var (x, y, r) in puffs)
            v.Circle(x, y, r + 1, L);
        foreach (var (x, y, r) in puffs)
            v.Circle(x, y, r, dark);
        foreach (var (x, y, r) in puffs)
            v.Soft(x - (r * 0.3f), y - (r * 0.4f), r * 0.66f, r * 0.5f, Vg.Col(196, 204, 240), 0.8f);
        foreach (var (x, k) in new[] { (-11f, 0f), (-7.4f, 0.4f), (9f, 0.2f), (12f, 0.7f) })
        {
            var y = -2.4f + (((t * 1.4f) + k) % 1 * 6);
            v.Line(x, y, x - 1.2f, y + 3.4f, Vg.Col(166, 214, 246), 1.3f);
        }

        var sea = Vg.Col(50, 128, 190);
        v.Poly(new Vector2[] { new(-15, 15), new(-15.6f, 9), new(-11, 7), new(-7.4f, 9.6f), new(-3, 7.2f), new(1, 9.8f), new(4.4f, 5.6f), new(9, 3.4f), new(13.4f, 5), new(14.6f, 8.4f), new(12, 7), new(9.6f, 8), new(10.6f, 10.6f), new(16, 11), new(15.4f, 15) }, sea, L, 1.2f);
        v.Curve(-14.6f, 9.6f, -11, 6.8f, -7.4f, 10.4f, Vg.Col(236, 250, 255), 1);
        v.Curve(-6.6f, 10.2f, -3, 7.4f, 1, 10.6f, Vg.Col(236, 250, 255), 1);
        v.Curve(2, 9.8f, 6, 2.6f, 13.6f, 6.4f, Vg.Col(236, 250, 255), 1.4f);
    }

    private static void Fish(Vg v, FishRarity rarity, int index, float t) => FishPainter.Draw(v, LakeCatalog.Fish.Where(f => f.Rarity == rarity).ElementAt(index), t);

    private static void Bug(Vg v, FishRarity rarity, int index, float t) => BugPainter.Draw(v, WoodsCatalog.Bugs.Where(b => b.Rarity == rarity).ElementAt(index), t, 0.3f);

    private static void Rod(Vg v, float t) => TacklePainter.RodIcon(v, TackleCatalog.Rods[0].Id, t);

    private static void Heart(Vg v, float r) => NeedPainter.BigHeart(v, r, Vg.Col(244, 86, 126));

    private static void Stamps(Vg v, int n, float t)
    {
        for (var i = 0; i < n; i++)
            ItemPainter.KupoStamp(v.At(new Vector2((i - ((n - 1) / 2f)) * 11, i % 2 == 0 ? 2 : -5), (i - ((n - 1) / 2f)) * 0.22f, n == 1 ? 1 : 0.8f), t);
    }

    // ---------------- Dibujos propios ----------------

    /// <summary>Pieza con volumen: contorno, sombra y luz.</summary>
    private static void Solid(Vg v, uint col, float thick, params Vector2[] pts)
    {
        var mid = Vector2.Zero;
        foreach (var p in pts)
            mid += p / pts.Length;
        MogPainter.Solid(v, mid, pts, col, Vg.Darken(col, 0.24f), L, thick, 0.86f, -0.4f, -0.6f);
    }

    private static void Question(Vg v)
    {
        v.Arc(0, -4, 5, 5, 3.2f, 7.2f, L, 6);
        v.Curve(2.6f, 0, 0, 1.6f, 0, 5, L, 6);
        v.Circle(0, 11, 3.1f, L);
        v.Arc(0, -4, 5, 5, 3.2f, 7.2f, Paper, 3.2f);
        v.Curve(2.6f, 0, 0, 1.6f, 0, 5, Paper, 3.2f);
        v.Circle(0, 11, 1.8f, Paper);
    }

    internal static void Crown(Vg v)
    {
        Solid(v, Gold, 1.4f, new(-13, 7), new(-15, -7), new(-7, -1), new(0, -12), new(7, -1), new(15, -7), new(13, 7));
        Craft.Round(v, -13.4f, 5, 13.4f, 10.4f, 1.6f, Vg.Col(232, 164, 58), L, 1.3f);
        v.Line(-11.6f, 6.6f, 11.6f, 6.6f, Vg.Col(255, 240, 180), 1);
        foreach (var (x, y, col) in stackalloc[] { (-15f, -8f, Vg.Col(110, 190, 255)), (0f, -13f, Vg.Col(240, 82, 96)), (15f, -8f, Vg.Col(110, 190, 255)) })
        {
            v.Circle(x, y, 2.5f, col, L, 1.1f);
            v.Circle(x - 0.7f, y - 0.8f, 0.8f, Vg.Col(255, 255, 255, 220));
        }

        foreach (var x in stackalloc[] { -8f, 0f, 8f })
            v.Ellipse(x, 7.8f, 1.9f, 1.5f, x == 0 ? Vg.Col(94, 206, 140) : Vg.Col(240, 82, 96), L, 0.8f);
        v.Curve(-9, 3, -5, 3, -2, -5, Vg.Col(255, 246, 200), 1.3f);
    }

    private static void Star(Vg v, float r, float t)
    {
        GardenPainter.FatStar(v, 0, 0, r, Vg.Col(255, 212, 82));
        v.Ellipse(-r * 0.24f, r * 0.02f, r * 0.07f, r * 0.11f, L);
        v.Ellipse(r * 0.24f, r * 0.02f, r * 0.07f, r * 0.11f, L);
        v.Curve(-r * 0.12f, r * 0.2f, 0, r * 0.32f, r * 0.12f, r * 0.2f, L, 1.1f);
        v.Ellipse(-r * 0.42f, r * 0.17f, r * 0.11f, r * 0.07f, Vg.Col(255, 146, 116, 190));
        v.Ellipse(r * 0.42f, r * 0.17f, r * 0.11f, r * 0.07f, Vg.Col(255, 146, 116, 190));
    }

    private static void Crescent(Vg v, float r) => GardenPainter.Crescent(v, 0, 0, r, Vg.Col(255, 230, 140));

    private static void Sword(Vg v)
    {
        v.Poly(new Vector2[] { new(-2.8f, 5), new(-2.8f, -14), new(0, -19), new(2.8f, -14), new(2.8f, 5) }, Steel, L, 1.3f);
        v.Poly(new Vector2[] { new(0, 5), new(0, -18), new(2.2f, -13.6f), new(2.2f, 5) }, Vg.Col(158, 172, 196));
        v.Line(-1.5f, 3, -1.5f, -13, Vg.Col(255, 255, 255), 1);
        Craft.Round(v, -7, 4, 7, 7.4f, 1.6f, Gold, L, 1.2f);
        Craft.Round(v, -1.7f, 7.4f, 1.7f, 14, 1, Vg.Col(150, 82, 54), L, 1.1f);
        v.Line(-1.5f, 9.6f, 1.5f, 8.8f, Vg.Col(222, 160, 108), 0.9f);
        v.Line(-1.5f, 12, 1.5f, 11.2f, Vg.Col(222, 160, 108), 0.9f);
        v.Circle(0, 15.4f, 2.3f, Vg.Col(232, 76, 88), L, 1.1f);
        v.Circle(-0.6f, 14.7f, 0.7f, Vg.Col(255, 255, 255, 220));
    }

    private static void Swords(Vg v)
    {
        Sword(v.At(new Vector2(0, 0), -0.75f));
        Sword(v.At(new Vector2(0, 0), 0.75f));
    }

    /// <summary>El tablón de la granja, con tres notas clavadas y su tejadillo.</summary>
    private static void TaskBoard(Vg v, float t)
    {
        foreach (var x in new[] { -10f, 10f })
        {
            v.Line(x, -4, x, 16, Craft.L, 4.4f);
            v.Line(x, -4, x, 16, Craft.Walnut, 2.4f);
        }

        Craft.Wood(v, -15, -8, 15, 9, Craft.Oak, 1.6f);
        foreach (var (x, a, col) in new[] { (-9f, -0.08f, Vg.Col(255, 246, 220)), (0f, 0.05f, Vg.Col(255, 232, 238)), (9f, -0.04f, Vg.Col(228, 244, 255)) })
        {
            var n = v.At(new Vector2(x, 0.6f), a);
            n.Rect(-3.6f, -5, 3.6f, 5.4f, col, Craft.L, 1.1f);
            for (var i = 0; i < 2; i++)
                n.Line(-2, 0 + (i * 2.4f), 2, 0 + (i * 2.4f), Vg.Col(170, 150, 150), 0.8f);
            n.Circle(0, -4, 1.3f, Vg.Col(226, 82, 86), Craft.L, 0.7f);
        }

        v.Poly(new Vector2[] { new(-19, -8), new(0, -18), new(19, -8), new(16, -5), new(0, -13), new(-16, -5) }, Vg.Col(212, 92, 84), Craft.L, 1.6f);
        v.Line(-13, -9.6f, -1, -15.8f, Vg.Col(255, 200, 180, 190), 1.2f);
        GardenPainter.FatStar(v, 11, 11, 7.4f + (MathF.Sin(t * 3) * 0.4f), Craft.L);
        GardenPainter.FatStar(v, 11, 11, 5.8f, Craft.Gold);
    }

    private static void Shield(Vg v, uint col)
    {
        Solid(v, Gold, 1.4f, new(0, -15), new(6, -12), new(13, -12), new(13, -1), new(9, 9), new(0, 16), new(-9, 9), new(-13, -1), new(-13, -12), new(-6, -12));
        v.Fan(new Vector2(0, 0), new Vector2[] { new(0, -11.6f), new(5, -9.4f), new(10, -9.4f), new(10, -1), new(7, 7), new(0, 12.4f), new(-7, 7), new(-10, -1), new(-10, -9.4f), new(-5, -9.4f) }, col, L, 1.1f);
        v.Poly(new Vector2[] { new(0, -11), new(-4.8f, -9), new(-9.4f, -9), new(-9.4f, -1), new(-6.6f, 6.6f), new(0, 11.8f) }, Vg.Lighten(col, 0.2f));

        // Un pompón de emblema.
        v.Curve(0, 6, 0, 0, 2, -2, Vg.Col(255, 246, 226), 1.7f);
        v.Circle(2, -3.4f, 3.7f, Vg.Col(255, 246, 226), L, 1);
        v.Circle(1, -4.6f, 1.1f, Vg.Col(255, 255, 255));
    }

    private static void Flag(Vg v, uint col)
    {
        Craft.Round(v, -11.5f, -15, -9, 16, 1.2f, Vg.Col(168, 108, 64), L, 1.2f);
        v.Circle(-10.2f, -16, 2.2f, Gold, L, 1.1f);
        Solid(v, col, 1.4f, new(-9, -13), new(0, -11), new(12, -14), new(9, -6), new(13, 2), new(1, 4), new(-9, 2));
        v.Star(0.6f, -4.8f, 5, Vg.Col(255, 240, 190));
    }

    private static void Gate(Vg v, float t)
    {
        Solid(v, Vg.Col(150, 152, 168), 1.4f, new(-14, 15), new(-14, -4), new(-9, -12), new(0, -15), new(9, -12), new(14, -4), new(14, 15));
        v.Fan(new Vector2(0, 2), new Vector2[] { new(-8.6f, 14.4f), new(-8.6f, -2), new(-5, -7), new(0, -9), new(5, -7), new(8.6f, -2), new(8.6f, 14.4f) }, Vg.Col(44, 34, 58), L, 1.2f);
        for (var i = -1; i <= 1; i++)
            v.Line(i * 4.4f, 14, i * 4.4f, -7 + (Math.Abs(i) * 1.6f), Vg.Col(120, 108, 116), 1.4f);
        v.Line(-8, 3, 8, 3, Vg.Col(120, 108, 116), 1.4f);
        foreach (var (x, y) in stackalloc[] { (-11.4f, 2f), (11.4f, 7f), (-11.4f, 10f), (10.6f, -4f) })
            v.Line(x - 2, y, x + 2, y, Vg.Col(96, 98, 116), 1);
        foreach (var s in stackalloc[] { -1f, 1f })
            v.Circle(s * 2.6f, -1.4f, 1, Vg.Col(255, 214, 90, (int)(160 + (90 * MathF.Sin(t * 3)))));
    }

    private static void Torch(Vg v, float t)
    {
        v.Poly(new Vector2[] { new(-3, -1), new(3, -1), new(1.7f, 16), new(-1.7f, 16) }, Vg.Col(156, 98, 58), L, 1.3f);
        v.Line(-1, 2, -0.6f, 14, Vg.Col(206, 146, 94), 1);
        Flame(v.At(new Vector2(0, -8), 0, 0.72f), Vg.Col(255, 140, 56), t);
        Craft.Round(v, -5, -3.6f, 5, 0.6f, 1.2f, Vg.Col(120, 118, 130), L, 1.2f);
    }

    private static void Flame(Vg v, uint col, float t)
    {
        var w = MathF.Sin(t * 5) * 0.8f;
        var o = Craft.Soft(new(0 + w, -16), new(6, -7), new(10, 2), new(6, 11), new(0, 13), new(-6, 11), new(-10, 2), new(-7, -4), new(-4, -6));
        MogPainter.Solid(v, new Vector2(0, 3), o, col, Vg.Darken(col, 0.2f), L, 1.4f);
        v.Poly(Craft.Soft(new(0 - w, -6), new(4, 2), new(4, 8), new(0, 11), new(-4, 8), new(-4, 2)), Vg.Lighten(col, 0.45f));
        v.Ellipse(0, 7, 2.2f, 3, Vg.Col(255, 252, 226));
    }

    private static void Key(Vg v)
    {
        var k = v.At(Vector2.Zero, 0.7f);
        k.Circle(0, -8, 7, Gold, L, 1.4f);
        k.Circle(0, -8, 3, Vg.Col(120, 72, 44), L, 1.1f);
        Craft.Round(k, -1.8f, -1.6f, 1.8f, 16, 1, Gold, L, 1.3f);
        Craft.Round(k, 1.4f, 8, 6.4f, 11, 0.8f, Gold, L, 1.2f);
        Craft.Round(k, 1.4f, 12.6f, 5.4f, 15.4f, 0.8f, Gold, L, 1.2f);
        k.Arc(0, -8, 5, 5, 3.4f, 4.8f, Vg.Col(255, 248, 206), 1.3f);
        k.Line(-0.7f, 0, -0.7f, 14, Vg.Col(255, 248, 206), 0.9f);
    }

    private static void Skull(Vg v, bool horns)
    {
        if (horns)
        {
            foreach (var s in stackalloc[] { -1f, 1f })
                v.Poly(new Vector2[] { new(s * 7, -9), new(s * 17, -17), new(s * 15, -6), new(s * 11, -2) }, Vg.Col(206, 82, 78), L, 1.3f);
        }

        Craft.Round(v, -6.6f, 4, 6.6f, 13.4f, 2.6f, Vg.Col(236, 232, 222), L, 1.4f);
        v.Ellipse(0, -2.6f, 12.4f, 11, Vg.Col(222, 216, 208), L, 1.4f);
        v.Ellipse(-0.8f, -3.6f, 10.8f, 9.2f, Vg.Col(252, 250, 242));
        Craft.Round(v, -5.4f, 4, 5.4f, 9, 1, Vg.Col(252, 250, 242));
        foreach (var s in stackalloc[] { -1f, 1f })
        {
            v.Ellipse(s * 5, -1.4f, 3.4f, 3.9f, L);
            v.Circle((s * 5) - 0.8f, -2.6f, 1, horns ? Vg.Col(255, 110, 80) : Vg.Col(255, 255, 255, 220));
        }

        v.Tri(-1.5f, 4.6f, 1.5f, 4.6f, 0, 2, L);
        foreach (var x in stackalloc[] { -3f, 0f, 3f })
            v.Line(x, 8.4f, x, 12.6f, L, 1.1f);
        v.Ellipse(-5.4f, -8.4f, 3, 1.5f, Vg.Col(255, 255, 255));
    }

    private static void Helmet(Vg v)
    {
        v.Poly(Craft.Soft(new(0, -9), new(3, -17), new(13, -15), new(16, -5), new(9, -9)), Vg.Col(222, 66, 74), L, 1.3f);
        Solid(v, Steel, 1.4f, new(-12, 9), new(-13, -2), new(-9, -10), new(0, -13), new(9, -10), new(13, -2), new(12, 9), new(5, 14), new(-5, 14));
        v.Poly(new Vector2[] { new(-9.6f, -2.4f), new(9.6f, -2.4f), new(8.4f, 2), new(-8.4f, 2) }, Vg.Col(38, 34, 50), L, 1.2f);
        foreach (var s in stackalloc[] { -1f, 1f })
            v.Circle(s * 4, -0.2f, 1.2f, Vg.Col(255, 214, 92));
        v.Line(0, 2, 0, 13, Vg.Col(126, 140, 166), 1.4f);
        foreach (var y in stackalloc[] { 5f, 8f, 11f })
        {
            v.Line(-5, y, -2, y, Vg.Col(98, 110, 136), 1.1f);
            v.Line(2, y, 5, y, Vg.Col(98, 110, 136), 1.1f);
        }

        v.Line(0, -12.4f, 0, -3, Gold, 1.8f);
        v.Arc(0, -1, 10, 10, 3.6f, 4.4f, Vg.Col(255, 255, 255), 1.5f);
    }

    private static void LevelUp(Vg v, uint col)
    {
        for (var i = 0; i < 2; i++)
        {
            var y = i == 0 ? 7 : -4;
            Solid(v, i == 0 ? Vg.Darken(col, 0.12f) : col, 1.5f, new(-13, y + 5), new(0, y - 9), new(13, y + 5), new(13, y + 10), new(0, y - 2), new(-13, y + 10));
            v.Line(-10, y + 3, 0, y - 7.4f, Vg.Lighten(col, 0.6f), 1.3f);
        }

        v.Star(-10.5f, -9, 3.2f, Vg.Col(255, 255, 240));
        v.Star(11, -11, 2.6f, Vg.Col(255, 255, 240));
    }

    internal static void Rosette(Vg v, uint col)
    {
        foreach (var s in stackalloc[] { -1f, 1f })
            v.Poly(new Vector2[] { new(s * 1, 4), new(s * 8, 3), new(s * 11, 17), new(s * 6.6f, 14.6f), new(s * 3.4f, 18) }, Vg.Darken(col, s < 0 ? 0.1f : 0.24f), L, 1.2f);
        for (var i = 0; i < 10; i++)
        {
            var (s, k) = MathF.SinCos(i * MathF.Tau / 10);
            v.Circle(k * 8.6f, -4 + (s * 8.6f), 3.4f, i % 2 == 0 ? col : Vg.Lighten(col, 0.28f), L, 1.1f);
        }

        v.Circle(0, -4, 8, Gold, L, 1.2f);
        v.Circle(-0.5f, -4.6f, 6.6f, Vg.Col(255, 226, 132));
        v.Star(0, -4, 5, Vg.Col(255, 252, 232));
    }

    private static void Trophy(Vg v, float t)
    {
        foreach (var s in stackalloc[] { -1f, 1f })
        {
            v.Arc(s * 9, -6, 5.4f, 5.4f, 0, MathF.Tau, L, 4);
            v.Arc(s * 9, -6, 5.4f, 5.4f, 0, MathF.Tau, Vg.Col(240, 182, 70), 1.9f);
        }

        Solid(v, Gold, 1.4f, new(-9.6f, -14), new(9.6f, -14), new(8.4f, -4), new(4, 3), new(0, 4.6f), new(-4, 3), new(-8.4f, -4));
        v.Ellipse(0, -14, 9.8f, 2.4f, Vg.Col(198, 128, 42), L, 1.2f);
        v.Poly(new Vector2[] { new(-1.8f, 4), new(1.8f, 4), new(2.6f, 9), new(-2.6f, 9) }, Vg.Col(232, 170, 62), L, 1.2f);
        Craft.Round(v, -8, 9, 8, 15, 1.4f, Vg.Col(140, 86, 56), L, 1.3f);
        Craft.Round(v, -4, 10.6f, 4, 13.4f, 0.6f, Vg.Col(255, 226, 132), L, 0.8f);
        v.Star(0, -5.6f, 4.4f, Vg.Col(255, 252, 226));
        v.Curve(-7, -10, -6.4f, -4, -3.4f, -0.4f, Vg.Col(255, 250, 212), 1.4f);
    }

    /// <summary>Hoja de calendario con argollas; con número si lo hay y una marca verde si no.</summary>
    private static void Calendar(Vg v, int number)
    {
        Craft.Round(v, -13, -11, 13, 15, 2.6f, Vg.Col(222, 206, 178), L, 1.4f);
        Craft.Round(v, -12, -11, 11.4f, 13.6f, 2, Paper);
        Craft.Round(v, -13, -12, 13, -4.6f, 2.4f, Vg.Col(228, 82, 88), L, 1.4f);
        v.Line(-10.6f, -10, 10.6f, -10, Vg.Col(255, 166, 160), 1.1f);
        foreach (var x in stackalloc[] { -7f, 7f })
            Craft.Round(v, x - 1.4f, -15.4f, x + 1.4f, -8, 1.4f, Steel, L, 1.1f);
        if (number > 0)
        {
            var text = number.ToString();
            var size = text.Length > 2 ? 13f : 17f;
            var w = UiKit.Measure(text, size * v.Scale);
            UiKit.Write(v.Dl, text, size * v.Scale, v.P(0, 4.6f) - (w / 2), Vg.Col(88, 54, 46));
            return;
        }

        v.Dl.PathLineTo(v.P(-6, 4));
        v.Dl.PathLineTo(v.P(-1.6f, 9));
        v.Dl.PathLineTo(v.P(7, -1));
        v.Dl.PathStroke(Vg.Col(84, 176, 92), ImDrawFlags.None, v.W(3.2f));
    }

    private static void Wheel(Vg v, float t, int stars)
    {
        v.Circle(0, 0, 15, Gold, L, 1.4f);
        ReadOnlySpan<uint> cols = stackalloc uint[] { Vg.Col(236, 96, 100), Vg.Col(255, 226, 132), Vg.Col(96, 176, 232), Vg.Col(120, 200, 118) };
        for (var i = 0; i < 8; i++)
        {
            var g = i * MathF.Tau / 8;
            Span<Vector2> pts = stackalloc Vector2[5];
            pts[0] = Vector2.Zero;
            for (var k = 0; k < 4; k++)
                pts[k + 1] = new Vector2(MathF.Cos(g + (k * MathF.Tau / 24)), MathF.Sin(g + (k * MathF.Tau / 24))) * 12.2f;
            v.Poly(pts, cols[i % 4], L, 0.9f);
        }

        v.Circle(0, 0, 4, Vg.Col(255, 246, 226), L, 1.2f);
        v.Poly(new Vector2[] { new(-3.4f, -18), new(3.4f, -18), new(0, -10) }, Vg.Col(255, 255, 255), L, 1.3f);
        for (var i = 0; i < stars; i++)
            v.Star((i - ((stars - 1) / 2f)) * 6.4f, 15, 3.6f, Vg.Col(255, 250, 214));
    }

    private static void Pad(Vg v, uint col)
    {
        MogPainter.Solid(v, new Vector2(0, 1), Craft.Soft(new(-9, -8), new(0, -6.6f), new(9, -8), new(15, -2), new(16, 9), new(11, 11), new(6, 5), new(-6, 5), new(-11, 11), new(-16, 9), new(-15, -2)), col, Vg.Darken(col, 0.22f), L, 1.4f);
        Craft.Round(v, -10.6f, -2.6f, -4.4f, -0.4f, 0.7f, Paper, L, 0.9f);
        Craft.Round(v, -8.6f, -4.6f, -6.4f, 1.6f, 0.7f, Paper, L, 0.9f);
        v.Rect(-9.8f, -2, -5.2f, -1, Paper);
        foreach (var (x, y, c) in stackalloc[] { (7.6f, -4.6f, Vg.Col(255, 220, 92)), (10.4f, -1.6f, Vg.Col(112, 212, 128)), (4.8f, -1.6f, Vg.Col(112, 180, 250)), (7.6f, 1.4f, Vg.Col(250, 132, 156)) })
            v.Circle(x, y, 1.7f, c, L, 0.9f);
        v.Curve(-11, -5.6f, -4, -6.6f, 0, -5, Vg.Lighten(col, 0.6f), 1.2f);
    }

    private static void Tile(Vg v, string letter)
    {
        var k = v.At(Vector2.Zero, -0.1f);
        Craft.Round(k, -12, -12, 12, 13, 3, Vg.Col(206, 156, 100), L, 1.4f);
        Craft.Round(k, -11, -12, 11, 10.4f, 2.6f, Vg.Col(255, 236, 196));
        var w = UiKit.Measure(letter, 22 * v.Scale);
        UiKit.Write(v.Dl, letter, 22 * v.Scale, v.P(0, -0.6f) - (w / 2), Vg.Col(104, 62, 44));
        k.Line(-9, -10, 6, -10, Vg.Col(255, 252, 238), 1.2f);
    }

    private static void Robot(Vg v, float t)
    {
        v.Line(0, -9, 0, -15, L, 2.4f);
        v.Circle(0, -16, 2.8f, Vg.Col(240, 86, 100), L, 1.2f);
        foreach (var s in stackalloc[] { -1f, 1f })
            Craft.Round(v, (s * 13) - 2, -4, (s * 13) + 2, 4, 1.4f, Gold, L, 1.2f);
        Craft.Round(v, -12, -10, 12, 10, 4, Vg.Col(140, 160, 184), L, 1.4f);
        Craft.Round(v, -11, -10, 10.4f, 8, 3.4f, Vg.Col(194, 210, 228));
        Craft.Round(v, -9, -6, 9, 4.6f, 2.6f, Vg.Col(40, 48, 66), L, 1.1f);
        var open = t % 3.7f > 0.18f ? 2.2f : 0.5f;
        foreach (var s in stackalloc[] { -1f, 1f })
            v.Ellipse(s * 4.2f, -1.4f, 1.9f, open, Vg.Col(112, 240, 224));
        v.Curve(-2.4f, 2, 0, 3.6f, 2.4f, 2, Vg.Col(112, 240, 224), 1.1f);
        v.Line(-8, -8.2f, 2, -8.2f, Vg.Col(240, 247, 255), 1.3f);
    }

    private static void Basket(Vg v, int nuts, float t)
    {
        for (var i = 0; i < nuts; i++)
            Nut(v.At(new Vector2((i - ((nuts - 1) / 2f)) * 7, -5 - (i % 2 * 3)), (i - 1) * 0.3f, 0.6f), t);
        Solid(v, Vg.Col(206, 144, 84), 1.4f, new(-14, 0), new(14, 0), new(10.6f, 14), new(-10.6f, 14));
        for (var i = 0; i < 3; i++)
        {
            var y = 3.4f + (i * 3.6f);
            for (var x = -10 + (i % 2 * 3); x < 10; x += 6)
                v.Line(x, y, x + 3.4f, y, Vg.Col(142, 88, 50), 1.3f);
        }

        Craft.Round(v, -15.4f, -2, 15.4f, 2, 1.8f, Vg.Col(232, 176, 112), L, 1.3f);
    }

    private static void Notes(Vg v, bool many)
    {
        PaissaPainter.NoteAt(v, 0, 2, Vg.Col(236, 92, 130), 20, many);
    }

    private static void Wings(Vg v)
    {
        // Nube con alas.
        foreach (var s in stackalloc[] { -1f, 1f })
        {
            for (var i = 2; i >= 0; i--)
                v.At(new Vector2(s * 9, -3), s * (0.5f + (i * 0.42f))).Ellipse(s * 0, -7 + i, 3.4f, 8 - i, i == 0 ? Craft.White : Vg.Col(226, 236, 250), L, 1.2f);
        }

        foreach (var pass in stackalloc[] { 0, 1 })
        {
            foreach (var (x, y, r) in stackalloc[] { (-7f, 4f, 5.6f), (7f, 4f, 5.6f), (0f, 0f, 8f), (0f, 5f, 6f) })
                v.Circle(x, y, r + (pass == 0 ? 1.3f : 0), pass == 0 ? L : Craft.White);
        }

        foreach (var s in stackalloc[] { -1f, 1f })
        {
            v.Ellipse(s * 3, 1, 0.95f, 1.5f, L);
            v.Ellipse(s * 5.6f, 3.6f, 1.5f, 0.9f, Vg.Col(255, 166, 180, 200));
        }

        v.Curve(-1.6f, 3.6f, 0, 5.2f, 1.6f, 3.6f, L, 1.1f);
    }

    /// <summary>La tarta gigante: tres pisos de sabores distintos con nata, y una guinda.</summary>
    private static void TallCake(Vg v)
    {
        v.Ellipse(0, 14.4f, 16, 3, Vg.Darken(Paper, 0.12f), L, 1.2f);
        (float W, float Y, uint Body)[] floors = { (12.4f, 13.6f, Vg.Col(240, 150, 172)), (9.4f, 5, Vg.Col(150, 98, 72)), (6.4f, -3.4f, Vg.Col(150, 208, 150)) };
        foreach (var (w, y, body) in floors)
        {
            Craft.Round(v, -w, y - 8.6f, w, y, 1.8f, body, L, 1.3f);
            v.Rect(-w + 1.4f, y - 3.6f, w - 1.4f, y - 2.4f, Vg.Lighten(body, 0.4f));
            Craft.Round(v, -w, y - 9.4f, w, y - 6.4f, 1.5f, Vg.Col(255, 250, 238), L, 1.1f);
            for (var x = -w + 2.4f; x < w - 1; x += 3.6f)
                v.Circle(x, y - 6, 1.5f, Vg.Col(255, 250, 238));
        }

        v.Curve(0.4f, -14.6f, 1, -18, 4, -19, L, 1.2f);
        v.Circle(0, -13.4f, 2.7f, Vg.Col(226, 62, 74), L, 1.1f);
        v.Circle(-0.8f, -14.2f, 0.8f, Vg.Col(255, 220, 220));
    }

    private static void Cards(Vg v)
    {
        for (var i = 0; i < 2; i++)
        {
            var c = v.At(new Vector2(i == 0 ? -5 : 5, i == 0 ? -1 : 1), i == 0 ? -0.22f : 0.2f);
            Craft.Round(c, -7.6f, -12, 7.6f, 12, 2.2f, Paper, L, 1.4f);
            Craft.Round(c, -6, -10.4f, 6, 10.4f, 1.4f, Vg.Col(120, 150, 226), L, 0.9f);
            c.Heart(0, -0.6f, 4.6f, Vg.Col(255, 130, 154));
        }
    }

    private static void Sprout(Vg v)
    {
        MogPainter.Solid(v, new Vector2(0, 11), Craft.Soft(new(-13, 14), new(-9, 8), new(0, 6), new(9, 8), new(13, 14)), Vg.Col(150, 96, 62), Vg.Col(118, 72, 48), L, 1.4f);
        v.Curve(0, 8, -1, 0, 0, -5, L, 4.4f);
        v.Curve(0, 8, -1, 0, 0, -5, Vg.Col(122, 194, 82), 2.2f);
        foreach (var s in stackalloc[] { -1f, 1f })
        {
            var leaf = Craft.Soft(new(0, -4), new(s * 5, -12), new(s * 14, -13), new(s * 11, -5), new(s * 5, -2));
            MogPainter.Solid(v, new Vector2(s * 7, -7.4f), leaf, Vg.Col(138, 210, 92), Vg.Col(92, 164, 66), L, 1.4f);
            v.Curve(s * 2, -5, s * 6, -8.4f, s * 11, -10.6f, Vg.Col(212, 246, 160), 1.1f);
        }
    }

    private static void Rain(Vg v, float t)
    {
        foreach (var pass in stackalloc[] { 0, 1 })
        {
            foreach (var (x, y, r) in stackalloc[] { (-8f, -4f, 6f), (8f, -4f, 6f), (-1f, -8f, 8f), (0f, -3f, 6.6f) })
                v.Circle(x, y, r + (pass == 0 ? 1.3f : 0), pass == 0 ? L : Vg.Col(214, 226, 244));
        }

        v.Ellipse(-3, -11.4f, 3.6f, 2, Craft.White);
        for (var i = 0; i < 4; i++)
        {
            var (x, y) = (-9 + (i * 6), 8 + (i % 2 * 4) + (MathF.Sin((t * 3) + i) * 0.8f));
            v.Poly(new Vector2[] { new(x, y - 4), new(x + 2.2f, y), new(x, y + 2.4f), new(x - 2.2f, y) }, Vg.Col(86, 166, 240), L, 1);
        }
    }

    private static void Broom(Vg v)
    {
        var k = v.At(Vector2.Zero, 0.6f);
        Craft.Round(k, -1.5f, -18, 1.5f, 4, 1, Vg.Col(176, 116, 70), L, 1.2f);
        Solid(k, Vg.Col(244, 206, 108), 1.4f, new(-3.6f, 4), new(3.6f, 4), new(8, 17), new(-8, 17));
        foreach (var x in stackalloc[] { -4f, -1.4f, 1.4f, 4f })
            k.Line(x * 0.6f, 7, x, 15.6f, Vg.Col(194, 144, 60), 1.1f);
        Craft.Round(k, -4.4f, 2.4f, 4.4f, 5.6f, 1, Vg.Col(224, 84, 90), L, 1.1f);
    }

    private static void Bag(Vg v)
    {
        v.Arc(0, -7, 5.6f, 7, MathF.PI, MathF.Tau, L, 4);
        v.Arc(0, -7, 5.6f, 7, MathF.PI, MathF.Tau, Vg.Col(255, 226, 150), 1.8f);
        Solid(v, Vg.Col(236, 112, 118), 1.4f, new(-11, -7), new(11, -7), new(13, 14), new(-13, 14));
        v.Line(-9.6f, -4.6f, 9, -4.6f, Vg.Col(255, 186, 180), 1.3f);
        ItemPainter.MogFace(v.At(new Vector2(0, 6)), 0.5f, Vg.Col(255, 220, 110), true);
    }

    internal static void Book(Vg v, uint col)
    {
        var k = v.At(Vector2.Zero, -0.12f);
        Craft.Round(k, -11, -13, 12, 14, 2, Vg.Darken(col, 0.3f), L, 1.4f);
        Craft.Round(k, -9, 9, 11, 13, 0.8f, Paper, L, 0.9f);
        Craft.Round(k, -11, -13, 11, 10, 2, col, L, 1.3f);
        k.Line(-7.6f, -12, -7.6f, 9, Vg.Darken(col, 0.24f), 1.4f);
        k.Rect(-4.6f, -9.6f, 8, 6.4f, Vg.WithAlpha(Gold, 0), Gold, 1.1f);
        k.Star(1.7f, -1.6f, 5, Vg.Col(255, 226, 132));
        k.Poly(new Vector2[] { new(5, 9), new(8.4f, 9), new(8.4f, 17), new(6.7f, 15), new(5, 17) }, Vg.Col(255, 206, 90), L, 0.9f);
    }

    private static void Letter(Vg v)
    {
        var k = v.At(Vector2.Zero, -0.1f);
        Craft.Round(k, -15, -9.6f, 15, 11, 2, Vg.Col(226, 206, 170), L, 1.4f);
        Craft.Round(k, -14, -9.6f, 14, 9.4f, 1.6f, Paper);
        k.Line(-13.4f, 9.6f, -3, 0, Vg.Col(206, 180, 140), 1.1f);
        k.Line(13.4f, 9.6f, 3, 0, Vg.Col(206, 180, 140), 1.1f);
        k.Poly(new Vector2[] { new(-14.4f, -9), new(14.4f, -9), new(0, 4) }, Vg.Col(255, 252, 238), L, 1.2f);
        k.Circle(0, 2.4f, 4.4f, Vg.Col(222, 70, 82), L, 1.2f);
        k.Heart(0, 2.2f, 2.4f, Vg.Col(255, 200, 200));
    }

    private static void Map(Vg v)
    {
        for (var i = 0; i < 3; i++)
        {
            var (x, d) = (-15 + (i * 10), i % 2 == 0 ? 0 : 3f);
            v.Poly(new Vector2[] { new(x, -11 + d), new(x + 10, -8 - d), new(x + 10, 14 - d), new(x, 11 + d) }, i % 2 == 0 ? Vg.Col(250, 226, 170) : Vg.Col(228, 196, 136), L, 1.3f);
        }

        v.Ellipse(-9, -3, 3.4f, 2.6f, Vg.Col(150, 200, 116));
        v.Ellipse(9, 6, 3.6f, 2.4f, Vg.Col(130, 190, 224));
        foreach (var (x, y) in stackalloc[] { (-9f, 6f), (-5.4f, 4f), (-2f, 5f), (1.4f, 3f), (4f, 0f) })
            v.Circle(x, y, 1, Vg.Col(176, 74, 62));
        v.Line(5.4f, -5.4f, 10, -0.8f, Vg.Col(214, 58, 62), 2.2f);
        v.Line(10, -5.4f, 5.4f, -0.8f, Vg.Col(214, 58, 62), 2.2f);
    }

    private static void Compass(Vg v, float t)
    {
        v.Circle(0, -15, 3, Vg.Col(232, 170, 62), L, 1.2f);
        v.Circle(0, 0, 14, Gold, L, 1.4f);
        v.Circle(0, 0, 11, Vg.Col(255, 250, 234), L, 1.2f);
        for (var i = 0; i < 8; i++)
        {
            var (s, k) = MathF.SinCos(i * MathF.Tau / 8);
            v.Line(k * 8, s * 8, k * 9.8f, s * 9.8f, Vg.Col(148, 104, 70), i % 2 == 0 ? 1.6f : 0.9f);
        }

        var n = v.At(Vector2.Zero, 0.6f + (MathF.Sin(t * 1.3f) * 0.14f));
        n.Poly(new Vector2[] { new(0, -9), new(2.8f, 0), new(-2.8f, 0) }, Vg.Col(232, 74, 80), L, 1);
        n.Poly(new Vector2[] { new(0, 9), new(2.8f, 0), new(-2.8f, 0) }, Vg.Col(108, 138, 190), L, 1);
        v.Circle(0, 0, 1.6f, Gold, L, 0.9f);
        v.Arc(0, 0, 12.6f, 12.6f, 3.4f, 4.6f, Vg.Col(255, 248, 206), 1.3f);
    }

    private static void Comet(Vg v, float t)
    {
        foreach (var (o, col, w) in stackalloc[] { (0f, Vg.Col(150, 190, 255, 230), 5f), (4.5f, Vg.Col(255, 206, 240, 230), 4f), (-4.5f, Vg.Col(255, 240, 170, 230), 4f) })
            v.Poly(new Vector2[] { new(-14 + (o * 0.6f), -14 - (o * 0.6f)), new(5 + o + (w * 0.4f), 5 - o - (w * 0.4f)), new(5 + o - (w * 0.4f), 5 - o + (w * 0.4f)) }, col);
        Star(v.At(new Vector2(6, 6), 0.2f), 9.4f, t);
    }
}
