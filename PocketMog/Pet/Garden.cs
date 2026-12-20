using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

/// <summary>A qué hora crece mejor una planta.</summary>
public enum CropLight
{
    Any,
    Day,
    Night,
}

/// <summary>Cómo se dibuja la planta.</summary>
public enum CropShape
{
    Root,
    Leafy,
    Vine,
    Bush,
    Tree,
    Mandrake,
    Bulb,
}

/// <summary>
/// Un cultivo. Los tiempos son horas reales.
/// <paramref name="Regrow"/>: cuántas cosechas da (1 = se acaba al cosechar); tras la primera vuelve a dar fruto en <paramref name="RegrowHours"/>.
/// </summary>
public sealed record CropDef(
    string Id,
    int Level,
    int SeedPrice,
    int SellPrice,
    float GrowHours,
    float WaterHours,
    int Regrow,
    float RegrowHours,
    CropLight Light,
    float Fragile,
    CropShape Shape,
    float Hue)
{
    public string NameKey => "crop." + Id;

    /// <summary>El arbusto de nueces kupo da nueces para la despensa en vez de algo que vender.</summary>
    public bool GivesNuts => Id == "kupo_bush";
}

/// <summary>Calidad de una cosecha (se vende más cara).</summary>
public enum CropQuality
{
    Normal,
    Silver,
    Gold,
}

/// <summary>Hueco del huerto donde va un adorno (uno por hueco).</summary>
public enum GardenSlot
{
    Fence,
    Path,
    Left,
    Right,
    Scarecrow,
    Lights,
}

/// <summary>Los cultivos de Eorzea del huerto, los niveles y las parcelas.</summary>
public static class GardenCatalog
{
    public const int MaxPlots = 12;
    public const int FertilizerPrice = 20;
    public const int RemedyPrice = 35;

    public static readonly CropDef[] Crops =
    {
        new("coerthas_carrot", 1, 6, 14, 1f, 6f, 1, 0, CropLight.Any, 0.6f, CropShape.Root, 0.07f),
        new("popoto", 1, 8, 19, 1.5f, 7f, 1, 0, CropLight.Any, 0.7f, CropShape.Root, 0.11f),
        new("kupo_bush", 1, 15, 0, 3f, 6f, 4, 2.5f, CropLight.Any, 0.8f, CropShape.Bush, 0.08f),
        new("noscean_lettuce", 2, 10, 25, 2f, 5f, 1, 0, CropLight.Any, 1f, CropShape.Leafy, 0.3f),
        new("midland_cabbage", 2, 14, 38, 3f, 6f, 1, 0, CropLight.Any, 1f, CropShape.Leafy, 0.36f),
        new("ruby_tomato", 3, 18, 22, 4f, 5f, 3, 2.5f, CropLight.Day, 1.2f, CropShape.Vine, 0.0f),
        new("krakka_root", 3, 20, 62, 5f, 8f, 1, 0, CropLight.Night, 0.9f, CropShape.Root, 0.92f),
        new("kukuru_bean", 4, 24, 30, 6f, 6f, 3, 3f, CropLight.Any, 1f, CropShape.Vine, 0.12f),
        new("wizard_eggplant", 5, 32, 110, 8f, 6f, 1, 0, CropLight.Night, 1.1f, CropShape.Vine, 0.78f),
        new("pixie_plum", 6, 30, 45, 8f, 7f, 3, 4f, CropLight.Day, 1.1f, CropShape.Bush, 0.85f),
        new("sun_lemon", 7, 40, 55, 10f, 8f, 4, 5f, CropLight.Day, 1f, CropShape.Tree, 0.15f),
        new("mirror_apple", 8, 45, 68, 12f, 9f, 4, 6f, CropLight.Any, 1f, CropShape.Tree, 0.98f),
        new("mandrake", 9, 60, 190, 18f, 10f, 1, 0, CropLight.Night, 1.5f, CropShape.Mandrake, 0.25f),
        new("thavnairian_onion", 10, 80, 250, 24f, 12f, 1, 0, CropLight.Any, 1.3f, CropShape.Bulb, 0.82f),
    };

    private static readonly Dictionary<string, CropDef> ById = Crops.ToDictionary(c => c.Id);

    /// <summary>Experiencia acumulada que hace falta para cada nivel (índice = nivel - 1).</summary>
    private static readonly int[] LevelXp = { 0, 40, 120, 250, 450, 720, 1080, 1550, 2150, 2900 };

    public static int MaxLevel => LevelXp.Length;

    public static CropDef? Get(string? id) => id != null && ById.TryGetValue(id, out var c) ? c : null;

    public static int LevelFor(int xp)
    {
        var level = 1;
        for (var i = 1; i < LevelXp.Length; i++)
        {
            if (xp >= LevelXp[i])
                level = i + 1;
        }

        return level;
    }

    /// <summary>Experiencia del nivel actual y del siguiente (para la barra). Al máximo, los dos iguales.</summary>
    public static (int From, int To) LevelRange(int level)
        => level >= MaxLevel ? (LevelXp[^1], LevelXp[^1]) : (LevelXp[level - 1], LevelXp[level]);

    /// <summary>Parcelas abiertas: 4 al principio y una más por nivel, hasta 12.</summary>
    public static int PlotsFor(int level) => Math.Min(MaxPlots, 3 + level);

    /// <summary>Nivel que hace falta para abrir la parcela <paramref name="index"/> (desde 0).</summary>
    public static int LevelForPlot(int index) => Math.Max(1, index - 2);

    public static float SellMultiplier(CropQuality q) => q switch
    {
        CropQuality.Silver => 1.25f,
        CropQuality.Gold => 1.6f,
        _ => 1f,
    };

    public static string BasketKey(string crop, CropQuality q) => $"{crop}|{(int)q}";

    public static (string Crop, CropQuality Quality) ParseKey(string key)
    {
        var bar = key.IndexOf('|');
        return bar < 0 ? (key, CropQuality.Normal) : (key[..bar], (CropQuality)int.Parse(key[(bar + 1)..]));
    }
}

/// <summary>Una parcela del huerto.</summary>
public sealed class PlotData
{
    /// <summary>Lo plantado (null = tierra vacía).</summary>
    public string? Crop { get; set; }

    /// <summary>Horas de crecimiento acumuladas desde que se plantó (o desde la última cosecha).</summary>
    public float Growth { get; set; }

    /// <summary>Agua en la tierra (1 = recién regada, 0 = seca).</summary>
    public float Water { get; set; }

    public float Health { get; set; } = 100;

    public bool Sick { get; set; }

    public bool Dead { get; set; }

    public bool Fertilized { get; set; }

    /// <summary>Cosechas ya dadas (para las que vuelven a dar fruto).</summary>
    public int Harvests { get; set; }

    /// <summary>Horas que lleva madura sin cosechar.</summary>
    public float RipeHours { get; set; }

    /// <summary>Horas pasadas sin agua y enferma en esta tanda (bajan la calidad).</summary>
    public float DryHours { get; set; }

    public float SickHours { get; set; }

    /// <summary>Le ha llovido mientras crecía.</summary>
    public bool Rained { get; set; }

    public bool Empty => Crop == null;
}

/// <summary>Todo lo del huerto que se guarda.</summary>
public sealed class GardenData
{
    public List<PlotData> Plots { get; set; } = new();

    /// <summary>Semillas guardadas: cultivo → unidades.</summary>
    public Dictionary<string, int> Seeds { get; set; } = new() { ["coerthas_carrot"] = 3, ["popoto"] = 2 };

    /// <summary>Cosecha en la cesta: "cultivo|calidad" → unidades.</summary>
    public Dictionary<string, int> Basket { get; set; } = new();

    /// <summary>Adorno puesto en cada hueco del huerto.</summary>
    public Dictionary<GardenSlot, string> Decor { get; set; } = new() { [GardenSlot.Fence] = "gdec_fence_wood", [GardenSlot.Path] = "gdec_path_dirt" };

    public int Fertilizer { get; set; } = 2;

    public int Remedy { get; set; } = 1;

    public int Xp { get; set; }

    /// <summary>Experiencia de granjero del moogle (sube con cada trabajo; da puntos de habilidad).</summary>
    public double FarmXp { get; set; }

    /// <summary>Habilidades del huerto aprendidas.</summary>
    public HashSet<string> Skills { get; set; } = new();

    public int SkillResets { get; set; }

    public DateTime LastUpdate { get; set; } = DateTime.UtcNow;

    // Totales para los logros.
    public int Planted { get; set; }

    public int Harvested { get; set; }

    /// <summary>Cosechas que se ha comido el moogle.</summary>
    public int Eaten { get; set; }

    public int Watered { get; set; }

    public int Died { get; set; }

    public int Cured { get; set; }

    public int GoldHarvests { get; set; }

    public long Earned { get; set; }

    public int RainWaterings { get; set; }

    public bool AllPlotsGrowing { get; set; }

    public HashSet<string> CropsHarvested { get; set; } = new();
}

/// <summary>Qué ha pasado en el huerto, para animar, sonar, hablar y contar logros.</summary>
public enum GardenEventKind
{
    Planted,
    Watered,
    Harvested,
    Died,
    GotSick,
    Cured,
    Fertilized,
    Cleared,
    Ripe,
    LevelUp,
    Rain,
    Sold,
    FarmLevelUp,
}

public readonly record struct GardenEvent(GardenEventKind Kind, int Plot, string? Crop = null, CropQuality Quality = CropQuality.Normal, int Amount = 0);

/// <summary>Resultado de una acción en el huerto.</summary>
public enum GardenResult
{
    Ok,
    NoMoogle,
    Asleep,
    Tired,
    Locked,
    Busy,
    Empty,
    NoSeeds,
    NotReady,
    NoItem,
    NotSick,
    NoNuts,
    Nothing,
    Away,
}

/// <summary>
/// El huerto: las plantas crecen en tiempo real (también con el juego cerrado, aunque allí la tierra se seca más despacio),
/// necesitan agua (la lluvia del juego riega todo), crecen mejor de día o de noche según la planta y,
/// si se las descuida, enferman y se mueren. El moogle hace el trabajo: si duerme o está agotado, no puede.
/// </summary>
public sealed class GardenSim
{
    private readonly PetSim sim;
    private readonly Random rng;
    private bool wasRaining;

    public GardenSim(PetSim sim, Random? rng = null)
    {
        this.sim = sim;
        this.rng = rng ?? new Random();
    }

    public event Action<GardenEvent>? Event;

    /// <summary>Suma de un bono pequeño de los adornos puestos en el huerto (con el mismo tope que los muebles).</summary>
    public float DecorBonus(Func<ItemDef, float> pick)
        => Math.Min(PetSim.BonusCap, BonusRules.Sum(Data.Decor.Values, pick));

    public GardenData Data => sim.Profile.Garden;

    public int Level => GardenCatalog.LevelFor(Data.Xp);

    public int OpenPlots => GardenCatalog.PlotsFor(Level);

    public bool Raining { get; private set; }

    /// <summary>Se asegura de que hay 12 parcelas (las cerradas no se usan).</summary>
    public void EnsurePlots()
    {
        while (Data.Plots.Count < GardenCatalog.MaxPlots)
            Data.Plots.Add(new PlotData());
    }

    // ---------------- Tiempo ----------------

    /// <summary>
    /// Avanza el huerto hasta ahora. <paramref name="raining"/>: llueve en el juego.
    /// <paramref name="hour"/>: hora del ciclo de día (para las plantas de día o de noche).
    /// </summary>
    public void Update(DateTime nowUtc, bool raining, float hour)
    {
        EnsurePlots();
        var elapsed = (nowUtc - Data.LastUpdate).TotalHours;
        Data.LastUpdate = nowUtc;
        if (elapsed <= 0)
            return;

        // Con el juego cerrado (un salto grande) la tierra se seca y enferma a la mitad de ritmo. Como mucho 3 días.
        var offline = elapsed > 0.2;
        elapsed = Math.Min(elapsed, 72);
        Raining = raining && !offline;
        if (Raining)
            Rain(!wasRaining);
        wasRaining = Raining;

        while (elapsed > 0)
        {
            var step = (float)Math.Min(elapsed, 0.25);
            elapsed -= step;
            for (var i = 0; i < OpenPlots; i++)
                Grow(i, Data.Plots[i], step, offline, offline ? -1 : hour);
        }

        var growing = Data.Plots.Take(OpenPlots).All(p => !p.Empty && !p.Dead);
        if (growing && OpenPlots >= 6 && !Data.AllPlotsGrowing)
        {
            Data.AllPlotsGrowing = true;
            sim.Touch();
        }
    }

    private void Rain(bool started)
    {
        var any = false;
        for (var i = 0; i < OpenPlots; i++)
        {
            var p = Data.Plots[i];
            if (p.Empty || p.Dead)
                continue;
            if (p.Water < 0.95f)
                any = true;
            p.Water = 1;
            p.Rained = true;
        }

        if (started && any)
        {
            Data.RainWaterings++;
            Event?.Invoke(new GardenEvent(GardenEventKind.Rain, -1));
            sim.Touch();
        }
    }

    private void Grow(int index, PlotData p, float hours, bool offline, float hour)
    {
        if (p.Empty || p.Dead || GardenCatalog.Get(p.Crop) is not { } crop)
            return;

        var pace = offline ? 0.5f : 1f;
        // Bendición de Nophica: las plantas pierden salud a la mitad.
        var harm = Has("g_nophica") ? 0.5f : 1f;
        var wasRipe = IsRipe(p, crop);

        // Agua.
        p.Water = Math.Max(0, p.Water - (hours * pace / crop.WaterHours * (Has("g_soil") ? 0.75f : 1f) * (1 - DecorBonus(d => d.WaterSave))));
        var dry = p.Water <= 0;
        if (dry)
        {
            p.DryHours += hours;
            p.Health -= 8 * hours * pace * harm;
        }

        // Enfermedad: más probable si está seca, débil o se ha pasado de madura.
        var risk = (0.012f * crop.Fragile) + (dry ? 0.07f : 0) + (p.Health < 60 ? 0.04f : 0) + (p.RipeHours > 24 ? 0.03f : 0);
        if (Has("g_healthy"))
            risk *= 0.6f;
        risk *= 1 - DecorBonus(d => d.SickSave);
        if (!p.Sick && rng.NextDouble() < risk * hours * pace)
        {
            p.Sick = true;
            Event?.Invoke(new GardenEvent(GardenEventKind.GotSick, index, crop.Id));
        }

        if (p.Sick)
        {
            p.SickHours += hours;
            p.Health -= 5 * hours * pace * harm;
        }
        else if (!dry)
        {
            p.Health = Math.Min(100, p.Health + (4 * hours));
            if (!wasRipe)
                p.Growth += hours * LightMultiplier(crop, hour) * (p.Fertilized ? (Has("g_compost") ? 1.5f : 1.25f) : 1f) * GrowthBonus * (1 + DecorBonus(d => d.GrowBoost));
        }

        if (IsRipe(p, crop))
        {
            if (!wasRipe)
                Event?.Invoke(new GardenEvent(GardenEventKind.Ripe, index, crop.Id));
            p.RipeHours += hours;
            if (p.RipeHours > 24)
                p.Health -= 3 * hours * pace * harm;
        }

        if (p.Health <= 0)
        {
            p.Health = 0;
            p.Dead = true;
            p.Sick = false;
            Data.Died++;
            Event?.Invoke(new GardenEvent(GardenEventKind.Died, index, crop.Id));
            sim.Touch();
        }
    }

    /// <summary>De día o de noche, según la planta. Sin hora (con el juego cerrado) cuenta como término medio.</summary>
    private float LightMultiplier(CropDef crop, float hour)
    {
        if (hour < 0 || crop.Light == CropLight.Any)
            return 1;
        var day = hour is >= 6 and < 18;
        // Sol y luna: crecen bien a cualquier hora (sin perder el extra de su hora buena).
        return (crop.Light == CropLight.Day) == day ? 1.3f : Has("g_sunmoon") ? 1f : 0.7f;
    }

    /// <summary>Más rápido con Raíces fuertes (+10 %) y Bendición de Nophica (+25 %).</summary>
    public float GrowthBonus => 1f + (Has("g_roots") ? 0.1f : 0) + (Has("g_nophica") ? 0.25f : 0);

    // ---------------- Estado ----------------

    /// <summary>Horas que necesita para madurar ahora (la primera vez o para volver a dar fruto).</summary>
    public static float NeedHours(PlotData p, CropDef crop) => p.Harvests > 0 && crop.RegrowHours > 0 ? crop.RegrowHours : crop.GrowHours;

    public static bool IsRipe(PlotData p, CropDef crop) => !p.Dead && p.Growth >= NeedHours(p, crop);

    public bool IsRipe(int index) => Plot(index) is { } p && GardenCatalog.Get(p.Crop) is { } c && IsRipe(p, c);

    /// <summary>Etapa para dibujar: 0 semilla, 1 brote, 2 pequeña, 3 grande, 4 lista para cosechar.</summary>
    public static int Stage(PlotData p, CropDef crop)
    {
        if (IsRipe(p, crop))
            return 4;
        if (p.Harvests > 0)
            return 3;
        var k = p.Growth / crop.GrowHours;
        return k < 0.15f ? 0 : k < 0.45f ? 1 : k < 0.75f ? 2 : 3;
    }

    public PlotData? Plot(int index) => index >= 0 && index < OpenPlots ? Data.Plots[index] : null;

    public bool Thirsty(PlotData p) => !p.Empty && !p.Dead && p.Water < 0.15f;

    /// <summary>Se puede regar: tiene planta viva y no está ya empapada (lo mismo para una parcela que para «Regar todo»).</summary>
    public static bool CanWater(PlotData p) => !p.Empty && !p.Dead && p.Water < 0.9f;

    // Energía que gasta el moogle en cada parcela (la lluvia riega gratis).
    public const float PlantCost = 3;
    public const float WaterCost = 2;
    public const float HarvestCost = 3;
    public const float CureCost = 2;
    public const float FertilizeCost = 1;
    public const float ClearCost = 2;

    public bool Has(string skill) => Data.Skills.Contains(skill);

    /// <summary>Lo que cuesta de verdad un trabajo, con las habilidades de la rama Incansable.</summary>
    private float Cost(float baseCost, string? cheaper)
    {
        var c = baseCost - (cheaper != null && Has(cheaper) ? 1 : 0);
        if (Has("e_breath"))
            c *= 0.5f;
        return Math.Max(0.5f, c);
    }

    public float PlantEnergy => Cost(PlantCost, "e_hands");
    public float WaterEnergy => Cost(WaterCost, "e_can");
    public float HarvestEnergy => Cost(HarvestCost, "e_light");
    public float CureEnergy => Cost(CureCost, null);
    public float FertilizeEnergy => Cost(FertilizeCost, null);
    public float ClearEnergy => Cost(ClearCost, "e_hands");

    /// <summary>Energía por debajo de la cual no trabaja (con Segundo aliento aguanta hasta casi cero).</summary>
    public float MinEnergy => Has("e_breath") ? 1 : 5;

    public int FarmLevel => GardenSkills.LevelFor(Data.FarmXp);

    /// <summary>Suma experiencia de granjero (más con Aprendiz rápido) y avisa si sube de nivel.</summary>
    private void FarmXp(double xp)
    {
        var before = FarmLevel;
        Data.FarmXp += xp * (Has("e_learn") ? 1.25 : 1);
        if (FarmLevel > before)
            Event?.Invoke(new GardenEvent(GardenEventKind.FarmLevelUp, -1, Amount: FarmLevel));
    }

    /// <summary>Aprende una habilidad gastando puntos.</summary>
    public SkillResult Learn(string id)
    {
        var r = GardenSkills.Check(Data, id);
        if (r != SkillResult.Ok)
            return r;
        Data.Skills.Add(id);
        if (GardenSkills.Get(id) is { Capstone: true })
            sim.Profile.Flags.Add("skill_capstone");
        sim.Touch();
        return SkillResult.Ok;
    }

    /// <summary>Olvida todas las habilidades (cuesta nueces) y devuelve los puntos.</summary>
    public SkillResult ResetSkills()
    {
        if (Data.Skills.Count == 0)
            return SkillResult.Nothing;
        if (sim.Profile.Nuts < GardenSkills.ResetPrice)
            return SkillResult.NoNuts;
        sim.Profile.Nuts -= GardenSkills.ResetPrice;
        Data.Skills.Clear();
        Data.SkillResets++;
        sim.Touch();
        return SkillResult.Ok;
    }

    /// <summary>El moogle puede trabajar (existe, está despierto y le queda energía para el trabajo que cuesta <paramref name="cost"/>).</summary>
    public GardenResult CanWork(float cost = 0)
    {
        var pet = sim.Pet;
        if (!pet.Created || pet.Stage == Pet.Stage.Egg)
            return GardenResult.NoMoogle;
        if (sim.Away)
            return GardenResult.Away;
        if (pet.Sleeping)
            return GardenResult.Asleep;
        if (pet.Energy < Math.Max(MinEnergy, cost))
            return GardenResult.Tired;
        return GardenResult.Ok;
    }

    /// <summary>Trabajar cansa un poquito y le gusta un poquito.</summary>
    private void Work(float energy, double xp)
    {
        // Trabajo feliz: a veces no se cansa, y siempre le alegra más.
        var happy = Has("e_happy");
        if (happy && rng.NextDouble() < 0.2)
            energy = 0;
        sim.Pet.Energy = Math.Max(0, sim.Pet.Energy - energy);
        sim.Pet.Happiness = Math.Min(100, sim.Pet.Happiness + (happy ? 1.4f : 0.4f));
        FarmXp(xp);
        sim.Touch();
    }

    // ---------------- Acciones ----------------

    public GardenResult Plant(int index, string cropId)
    {
        if (CanWork(PlantEnergy) is var can && can != GardenResult.Ok)
            return can;
        if (Plot(index) is not { } p)
            return GardenResult.Locked;
        if (!p.Empty)
            return GardenResult.Busy;
        if (GardenCatalog.Get(cropId) is not { } crop || !Data.Seeds.TryGetValue(cropId, out var n) || n <= 0)
            return GardenResult.NoSeeds;

        Data.Seeds[cropId] = n - 1;
        if (n - 1 <= 0)
            Data.Seeds.Remove(cropId);
        p.Crop = crop.Id;
        p.Growth = 0;
        p.Water = Raining ? 1 : 0.35f;
        p.Health = 100;
        p.Sick = p.Dead = p.Fertilized = p.Rained = false;
        if (Has("g_compost") && rng.NextDouble() < 0.25)
            p.Fertilized = true;
        p.Harvests = 0;
        p.RipeHours = p.DryHours = p.SickHours = 0;
        Data.Planted++;
        Work(PlantEnergy, GardenSkills.XpPlant);
        Event?.Invoke(new GardenEvent(GardenEventKind.Planted, index, crop.Id));
        return GardenResult.Ok;
    }

    public GardenResult Water(int index)
    {
        if (CanWork(WaterEnergy) is var can && can != GardenResult.Ok)
            return can;
        if (Plot(index) is not { } p || p.Empty || p.Dead)
            return GardenResult.Nothing;
        if (!CanWater(p))
            return GardenResult.Nothing;
        p.Water = 1;
        Data.Watered++;
        Work(WaterEnergy, GardenSkills.XpWater);
        Event?.Invoke(new GardenEvent(GardenEventKind.Watered, index, p.Crop));
        return GardenResult.Ok;
    }

    /// <summary>Riega todo lo que lo necesita. Devuelve cuántas ha regado.</summary>
    public int WaterAll()
    {
        var count = 0;
        for (var i = 0; i < OpenPlots; i++)
        {
            if (CanWater(Data.Plots[i]) && Water(i) == GardenResult.Ok)
                count++;
        }

        return count;
    }

    public GardenResult Harvest(int index)
    {
        if (CanWork(HarvestEnergy) is var can && can != GardenResult.Ok)
            return can;
        if (Plot(index) is not { } p || GardenCatalog.Get(p.Crop) is not { } crop || p.Dead)
            return GardenResult.Nothing;
        if (!IsRipe(p, crop))
            return GardenResult.NotReady;

        var quality = QualityOf(p, crop, Has("m_eye") ? 0.1f : 0);
        var amount = crop.Shape is CropShape.Vine or CropShape.Bush or CropShape.Tree ? 2 + rng.Next(2) : 1;
        if (Has("m_abundant") && rng.NextDouble() < 0.3)
            amount++;
        if (crop.GivesNuts)
        {
            sim.Profile.Pantry["kupo_nut"] = sim.PantryCount("kupo_nut") + amount + 1;
        }
        else
        {
            var key = GardenCatalog.BasketKey(crop.Id, quality);
            Data.Basket[key] = (Data.Basket.TryGetValue(key, out var have) ? have : 0) + amount;
        }

        var before = Level;
        Data.Xp += Math.Max(2, (crop.SellPrice + crop.SeedPrice) / 3) + (quality == CropQuality.Gold ? 5 : 0);
        Data.Harvested++;
        Data.CropsHarvested.Add(crop.Id);
        if (quality == CropQuality.Gold)
            Data.GoldHarvests++;

        p.Harvests++;
        if (p.Harvests >= crop.Regrow)
        {
            p.Crop = null;
            p.Water = Math.Min(p.Water, 0.5f);
        }
        else
        {
            p.Growth = 0;
            p.RipeHours = 0;
            p.DryHours = p.SickHours = 0;
            p.Fertilized = false;
        }

        Work(HarvestEnergy, GardenSkills.XpHarvest);
        Event?.Invoke(new GardenEvent(GardenEventKind.Harvested, index, crop.Id, quality, amount));
        if (Level > before)
            Event?.Invoke(new GardenEvent(GardenEventKind.LevelUp, -1, Amount: Level));
        return GardenResult.Ok;
    }

    public int HarvestAll()
    {
        var count = 0;
        for (var i = 0; i < OpenPlots; i++)
        {
            if (IsRipe(i) && Harvest(i) == GardenResult.Ok)
                count++;
        }

        return count;
    }

    /// <summary>Calidad: salud, días sin agua, enfermedad, abono y lluvia.</summary>
    private static CropQuality QualityOf(PlotData p, CropDef crop, float bonus)
    {
        var need = Math.Max(1, NeedHours(p, crop));
        var score = (p.Health / 100f) - (p.DryHours / need * 0.6f) - (p.SickHours / need * 0.8f) + (p.Fertilized ? 0.2f : 0) + (p.Rained ? 0.05f : 0) + bonus;
        return score >= 1.02f ? CropQuality.Gold : score >= 0.8f ? CropQuality.Silver : CropQuality.Normal;
    }

    public GardenResult Cure(int index)
    {
        if (CanWork(CureEnergy) is var can && can != GardenResult.Ok)
            return can;
        if (Plot(index) is not { } p || p.Empty || p.Dead)
            return GardenResult.Nothing;
        if (!p.Sick)
            return GardenResult.NotSick;
        if (Data.Remedy <= 0)
            return GardenResult.NoItem;
        Data.Remedy--;
        p.Sick = false;
        p.Health = Math.Min(100, p.Health + 25);
        Data.Cured++;
        Work(CureEnergy, GardenSkills.XpCure);
        Event?.Invoke(new GardenEvent(GardenEventKind.Cured, index, p.Crop));
        return GardenResult.Ok;
    }

    public GardenResult Fertilize(int index)
    {
        if (CanWork(FertilizeEnergy) is var can && can != GardenResult.Ok)
            return can;
        if (Plot(index) is not { } p || p.Empty || p.Dead || p.Fertilized)
            return GardenResult.Nothing;
        if (Data.Fertilizer <= 0)
            return GardenResult.NoItem;
        Data.Fertilizer--;
        p.Fertilized = true;
        Work(FertilizeEnergy, GardenSkills.XpFertilize);
        Event?.Invoke(new GardenEvent(GardenEventKind.Fertilized, index, p.Crop));
        return GardenResult.Ok;
    }

    /// <summary>Quita una planta muerta (o una viva, si se quiere replantar).</summary>
    public GardenResult Clear(int index)
    {
        if (CanWork(ClearEnergy) is var can && can != GardenResult.Ok)
            return can;
        if (Plot(index) is not { } p || p.Empty)
            return GardenResult.Nothing;
        p.Crop = null;
        p.Dead = p.Sick = false;
        p.Health = 100;
        Work(ClearEnergy, GardenSkills.XpClear);
        Event?.Invoke(new GardenEvent(GardenEventKind.Cleared, index));
        return GardenResult.Ok;
    }

    // ---------------- Tienda y cesta ----------------

    public GardenResult BuySeeds(string cropId, int units)
    {
        if (GardenCatalog.Get(cropId) is not { } crop)
            return GardenResult.NoSeeds;
        if (crop.Level > Level)
            return GardenResult.Locked;
        var cost = SeedPrice(crop) * units;
        if (sim.Profile.Nuts < cost)
            return GardenResult.NoNuts;
        sim.Profile.Nuts -= cost;
        Data.Seeds[cropId] = (Data.Seeds.TryGetValue(cropId, out var n) ? n : 0) + units;
        sim.Profile.Flags.Add("bought");
        sim.Touch();
        return GardenResult.Ok;
    }

    public GardenResult BuyFertilizer(int units)
    {
        var cost = GardenCatalog.FertilizerPrice * units;
        if (sim.Profile.Nuts < cost)
            return GardenResult.NoNuts;
        sim.Profile.Nuts -= cost;
        Data.Fertilizer += units;
        sim.Touch();
        return GardenResult.Ok;
    }

    public GardenResult BuyRemedy(int units)
    {
        var cost = GardenCatalog.RemedyPrice * units;
        if (sim.Profile.Nuts < cost)
            return GardenResult.NoNuts;
        sim.Profile.Nuts -= cost;
        Data.Remedy += units;
        sim.Touch();
        return GardenResult.Ok;
    }

    public static int PriceOf(string key)
    {
        var (crop, q) = GardenCatalog.ParseKey(key);
        return GardenCatalog.Get(crop) is { } c ? (int)MathF.Round(c.SellPrice * GardenCatalog.SellMultiplier(q)) : 0;
    }

    public int BasketValue => Data.Basket.Sum(kv => Price(kv.Key) * kv.Value);

    /// <summary>Cuántas unidades de esa cosecha hay en la cesta.</summary>
    public int BasketCount(string key) => Data.Basket.TryGetValue(key, out var n) ? n : 0;

    /// <summary>Saca una unidad de la cesta para comérsela (no da nueces).</summary>
    internal bool TakeFromBasket(string key)
    {
        if (!Data.Basket.TryGetValue(key, out var have) || have <= 0)
            return false;
        if (have <= 1)
            Data.Basket.Remove(key);
        else
            Data.Basket[key] = have - 1;
        Data.Eaten++;
        return true;
    }

    /// <summary>Precio de venta con las habilidades de Comercio (Regateo, Marca kupo y Rey del mercado).</summary>
    public int Price(string key)
    {
        var (crop, q) = GardenCatalog.ParseKey(key);
        if (GardenCatalog.Get(crop) is not { } c)
            return 0;
        var quality = Has("m_king") ? q switch { CropQuality.Gold => 1.8f, CropQuality.Silver => 1.5f, _ => 1f } : GardenCatalog.SellMultiplier(q);
        var bonus = 1f + (Has("m_haggle") ? 0.1f : 0) + (Has("m_brand") ? 0.15f : 0) + DecorBonus(d => d.SellBoost);
        return (int)MathF.Round(c.SellPrice * quality * bonus);
    }

    /// <summary>Semillas un 20 % más baratas con Semillas de oferta.</summary>
    public int SeedPrice(CropDef crop) => Has("m_seeds") ? Math.Max(1, (int)MathF.Round(crop.SeedPrice * 0.8f)) : crop.SeedPrice;

    /// <summary>Vende la cosecha de la cesta por nueces kupo. Devuelve las nueces ganadas.</summary>
    public int Sell(string key, int units)
    {
        if (!Data.Basket.TryGetValue(key, out var have) || have <= 0)
            return 0;
        units = Math.Min(units, have);
        var nuts = Price(key) * units;
        if (have - units <= 0)
            Data.Basket.Remove(key);
        else
            Data.Basket[key] = have - units;
        Data.Earned += nuts;
        sim.AddNuts(nuts, quiet: true);
        Event?.Invoke(new GardenEvent(GardenEventKind.Sold, -1, Amount: nuts));
        sim.Touch();
        return nuts;
    }

    public int SellAll() => Data.Basket.Keys.ToList().Sum(k => Sell(k, int.MaxValue));

    /// <summary>Pone o quita un adorno del huerto.</summary>
    /// <summary>Pone o quita un adorno. Devuelve false si no se puede poner porque ya hay dos con bono.</summary>
    public bool ToggleDecor(string id)
    {
        if (Catalog.Get(id) is not { Kind: ItemKind.GardenDecor } item || !sim.Has(id))
            return true;
        if (Data.Decor.TryGetValue(item.GardenSlot, out var cur) && cur == id)
            Data.Decor.Remove(item.GardenSlot);
        else if (BonusRules.WouldExceed(Data.Decor, item.GardenSlot, item))
            return false;
        else
            Data.Decor[item.GardenSlot] = id;
        sim.Touch();
        return true;
    }
}
