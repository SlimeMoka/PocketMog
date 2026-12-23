using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

/// <summary>Una pregunta de Kupalo: su texto (con lo que va en el hueco) y tres respuestas, con la buena en <paramref name="Right"/>.</summary>
public sealed record QuizQuestion(string Key, string SubjectKey, string[] OptionKeys, int Right);

/// <summary>Lo que se hace en los negocios y en las zonas del pueblo.</summary>
public sealed partial class TownSim
{
    public bool DidToday(string what) => Data.DoneToday.Contains(what);

    // ---------------- La Marmita Feliz ----------------

    public const int PlateNuts = 15;
    public const float PlateEnergy = 6;

    /// <summary>El plato del día: una receta distinta cada día.</summary>
    public RecipeDef PlateOfDay
    {
        get
        {
            EnsureDay();
            var list = CookingCatalog.Recipes.Where(r => r.Season == null && !r.Sea).ToArray();
            return list[DayRandom(0x50e7).Next(list.Length)];
        }
    }

    /// <summary>«¿Qué lleva?»: el ingrediente bueno y dos que no.</summary>
    public (string[] Options, int Right) PlateGuess
    {
        get
        {
            var dish = PlateOfDay;
            var r = DayRandom(0x6e55);
            var inside = dish.Needs.Select(n => n.Crop).ToHashSet();
            var good = dish.Needs.Select(n => n.Crop).Where(c => c != LakeCatalog.AnyCook).OrderBy(_ => r.Next()).First();
            var bad = GardenCatalog.Crops.Where(c => !c.Rare && !c.GivesNuts && !inside.Contains(c.Id)).Select(c => c.Id).OrderBy(_ => r.Next()).Take(2);
            var all = bad.Append(good).OrderBy(_ => r.Next()).ToArray();
            return (all, Array.IndexOf(all, good));
        }
    }

    /// <summary>Come el plato del día: llena mucho y alegra. Una vez al día.</summary>
    public bool EatPlate()
    {
        EnsureDay();
        if (DidToday("plate") || sim.Profile.Nuts < PlateNuts)
            return false;
        sim.Profile.Nuts -= PlateNuts;
        Data.DoneToday.Add("plate");
        Data.Plates++;
        var p = sim.Pet;
        p.Hunger = Math.Min(100, p.Hunger + 50);
        p.Happiness = Math.Min(100, p.Happiness + sim.MealJoy(14));
        p.Energy = Math.Min(100, p.Energy + PlateEnergy);
        AddBond("pukla", 4);
        return true;
    }

    /// <summary>Responde qué llevaba el plato. Si acierta, invita la casa.</summary>
    public bool? Guess(int option)
    {
        EnsureDay();
        if (!DidToday("plate") || !Data.DoneToday.Add("guess"))
            return null;
        var right = option == PlateGuess.Right;
        if (right)
        {
            Pay(PlateNuts, 1);
            Tell(new TownNews("guess", "pukla", PlateNuts, 1));
            AddBond("pukla", 4);
        }

        sim.Touch();
        return right;
    }

    // ---------------- Teatro del Pompón ----------------

    /// <summary>Acaba un concierto. <paramref name="score"/>, de 0 a 100. Solo paga el primero del día.</summary>
    public int Concert(int score)
    {
        EnsureDay();
        var d = Data;
        d.Concerts++;
        d.ConcertBest = Math.Max(d.ConcertBest, score);
        // El primero del día alegra del todo; los demás son por gusto y animan bastante menos.
        sim.Pet.Happiness = Math.Min(100, sim.Pet.Happiness + sim.PlayJoy((6 + (score / 12f)) * (DidToday("concert") ? 0.3f : 1)));
        var nuts = 0;
        if (d.DoneToday.Add("concert"))
        {
            nuts = 10 + (score / 4);
            Pay(nuts, score >= 80 ? 1 : 0);
            Tell(new TownNews("concert", "momimo", nuts, score >= 80 ? 1 : 0, score));
            AddBond("momimo", 6);
        }

        sim.Touch();
        return nuts;
    }

    // ---------------- Las preguntas de Kupalo ----------------

    public bool QuizOpen => Data.QuizStep < TownCatalog.QuizPerDay;

    /// <summary>La pregunta que toca hoy. Salen de lo que hay en el lago, los bosques, el huerto y las aventuras.</summary>
    public QuizQuestion Question
    {
        get
        {
            EnsureDay();
            var step = Math.Min(Data.QuizStep, TownCatalog.QuizPerDay - 1);
            var r = DayRandom(0x9a11 + (step * 977));

            // Tres temas distintos cada día.
            var topic = Enumerable.Range(0, 6).OrderBy(i => (new Random(DayRandom(0x1c4).Next()).Next() * (long)(i + 3) * 7919) % 1009).ElementAt(step);
            QuizQuestion Make(string key, string subject, string right, IEnumerable<string> wrong)
            {
                var all = wrong.Where(w => w != right).Distinct().OrderBy(_ => r.Next()).Take(2).Append(right).OrderBy(_ => r.Next()).ToArray();
                return new QuizQuestion(key, subject, all, Array.IndexOf(all, right));
            }

            switch (topic)
            {
                case 0:
                {
                    var f = LakeCatalog.Fish[r.Next(LakeCatalog.Fish.Length)];
                    return Make("town.quiz.fish", f.NameKey, LakeCatalog.Zone(f.Zone)!.NameKey, LakeCatalog.Zones.Select(z => z.NameKey));
                }

                case 1:
                {
                    var b = WoodsCatalog.Bugs[r.Next(WoodsCatalog.Bugs.Length)];
                    return Make("town.quiz.bug", b.NameKey, WoodsCatalog.Zone(b.Zone)!.NameKey, WoodsCatalog.Zones.Select(z => z.NameKey));
                }

                case 2:
                {
                    var t = AdventureCatalog.Treasures[r.Next(AdventureCatalog.Treasures.Length)];
                    return Make("town.quiz.treasure", "adv.tr." + t.Id, "adv.place." + t.Place, AdventureCatalog.Places.Select(p => "adv.place." + p.Id));
                }

                case 3:
                {
                    var dishes = CookingCatalog.Recipes.Where(x => !x.Sea && x.Needs.Any(n => GardenCatalog.Get(n.Crop) != null)).ToArray();
                    var dish = dishes[r.Next(dishes.Length)];
                    var crops = dish.Needs.Select(n => n.Crop).Where(c => GardenCatalog.Get(c) != null).ToArray();
                    return Make("town.quiz.dish", "item." + dish.Dish, "crop." + crops[r.Next(crops.Length)], GardenCatalog.Crops.Where(c => !c.Rare && !c.GivesNuts && !crops.Contains(c.Id)).Select(c => c.NameKey));
                }

                case 4:
                {
                    var seasonal = GardenCatalog.Crops.Where(c => c.Season != null).ToArray();
                    var c = seasonal[r.Next(seasonal.Length)];
                    return Make("town.quiz.season", c.NameKey, Seasons.Key(c.Season!.Value), Enum.GetValues<Season>().Select(Seasons.Key));
                }

                default:
                {
                    var shops = TownMap.Buildings.Where(b => b.Kind == TownKind.Shop).ToArray();
                    var s = shops[r.Next(shops.Length)];
                    return Make("town.quiz.owner", s.NameKey, "neighbor." + s.Owner, OrderCatalog.Neighbors.Select(n => "neighbor." + n.Id));
                }
            }
        }
    }

    /// <summary>Responde a la pregunta y pasa a la siguiente. Al acabar las tres, paga.</summary>
    public bool Answer(int option)
    {
        // Si ha cambiado el día con la pregunta delante, ya es otra: no cuenta.
        var day = Data.Day;
        EnsureDay();
        if (Data.Day != day)
            return false;
        if (!QuizOpen)
            return false;
        var d = Data;
        var right = option == Question.Right;
        d.QuizStep++;
        if (right)
        {
            d.QuizHits++;
            d.QuizRight++;
        }

        if (d.QuizStep >= TownCatalog.QuizPerDay)
        {
            var nuts = 5 + (d.QuizHits * 12);
            var stamps = d.QuizHits == TownCatalog.QuizPerDay ? 1 : 0;
            Pay(nuts, stamps);
            Tell(new TownNews("quiz", "kupalo", nuts, stamps, d.QuizHits));
            AddBond("kupalo", 6);
        }

        sim.Touch();
        return right;
    }

    // ---------------- La plaza, la playa y la colina ----------------

    /// <summary>Echa una nuez a la fuente y pide un deseo.</summary>
    public bool Wish()
    {
        EnsureDay();
        if (!Has("fountain") || sim.Profile.Nuts < 1 || !Data.DoneToday.Add("wish"))
            return false;
        sim.Profile.Nuts--;
        sim.Pet.Happiness = Math.Min(100, sim.Pet.Happiness + 10);
        sim.Touch();
        return true;
    }

    /// <summary>Número de mensajes distintos que puede traer la botella.</summary>
    public const int BottleTexts = 12;

    /// <summary>Abre la botella de la playa. Devuelve qué mensaje trae.</summary>
    public int? OpenBottle()
    {
        EnsureDay();
        if (!Has("bridge") || !Data.DoneToday.Add("bottle"))
            return null;
        Data.Bottles++;
        Pay(12, Data.Bottles % 5 == 0 ? 2 : 0);
        Tell(new TownNews("bottle", null, 12, Data.Bottles % 5 == 0 ? 2 : 0));
        return (Data.Bottles - 1) % BottleTexts;
    }

    /// <summary>Número de constelaciones que se pueden ver.</summary>
    public const int StarTexts = 10;

    /// <summary>Mira por el telescopio. Devuelve qué constelación toca.</summary>
    public int? LookAtStars()
    {
        EnsureDay();
        if (!Has("stairs") || !Data.DoneToday.Add("stars"))
            return null;
        Data.Stars++;
        sim.Pet.Happiness = Math.Min(100, sim.Pet.Happiness + 8);
        Pay(0, 1);
        Tell(new TownNews("stars", null, 0, 1));
        return (Data.Stars - 1) % StarTexts;
    }

    public void Visit(string building)
    {
        if (Data.Visited.Add(building))
            sim.Touch();
    }
}
