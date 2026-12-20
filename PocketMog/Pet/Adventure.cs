using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

/// <summary>Rol con el que sale de aventura. Cada uno guarda su propio nivel.</summary>
public enum Role
{
    Tank,
    Healer,
    Melee,
    Ranged,
    Caster,
}

/// <summary>Huecos de equipo de aventura (solo se lleva puesto durante la aventura).</summary>
public enum GearSlot
{
    Head,
    Weapon,
    Body,
}

public enum Rarity
{
    Common,
    Rare,
    Epic,
}

public enum AdvOutcome
{
    /// <summary>Todo bien: vuelve con lo que ha encontrado.</summary>
    Success,

    /// <summary>Se retiró a media aventura, pero conserva lo encontrado.</summary>
    Partial,

    /// <summary>Le fue mal pronto: vuelve con las manos vacías.</summary>
    Fail,

    /// <summary>Le hiciste volver antes de tiempo: trae lo que llevaba, pero vuelve más cansado y triste.</summary>
    Recalled,
}

public enum AdvEventKind
{
    Walk,
    Win,
    Lose,
    Find,
    Rest,
    Retreat,

    /// <summary>Te preguntó qué hacer (o decidió él) y pasó algo.</summary>
    Choice,
}

/// <summary>Una pieza de equipo de aventura con sus estadísticas.</summary>
public sealed class GearItem
{
    public string Id { get; set; } = string.Empty;

    /// <summary>Tipo de pieza (gear.{Base} es su nombre).</summary>
    public string Base { get; set; } = string.Empty;

    public GearSlot Slot { get; set; }

    public Rarity Rarity { get; set; }

    public int Level { get; set; } = 1;

    /// <summary>Solo para armas: el rol que la puede llevar.</summary>
    public Role? Role { get; set; }

    public int Atk { get; set; }

    public int Mag { get; set; }

    public int Def { get; set; }

    public int Hp { get; set; }

    public int Luck { get; set; }
}

/// <summary>Algo que pasa durante la aventura, a una hora concreta desde la salida.</summary>
public sealed class AdvEvent
{
    public double At { get; set; }

    public AdvEventKind Kind { get; set; }

    public string? Enemy { get; set; }

    /// <summary>Iba a perder, pero una habilidad le salvó.</summary>
    public bool Rescued { get; set; }

    /// <summary>Perdió, pero se curó en seguida: no cuenta para retirarse ni deja herida.</summary>
    public bool Healed { get; set; }

    public GearItem? Loot { get; set; }

    /// <summary>Tesoro encontrado (se vende por nueces de oro).</summary>
    public string? Treasure { get; set; }

    /// <summary>Pregunta respondida (Kind = Choice).</summary>
    public string? Question { get; set; }

    /// <summary>Opción elegida.</summary>
    public int Option { get; set; }

    /// <summary>No respondiste a tiempo y decidió él.</summary>
    public bool Auto { get; set; }

    /// <summary>Cómo salió: calm, good, bad, healed, found, nothing o rest.</summary>
    public string? Result { get; set; }

    /// <summary>Se hizo daño por la decisión (cuenta como herida, salvo si se curó).</summary>
    public bool Hurt { get; set; }

    /// <summary>Descansó: vuelve menos cansado.</summary>
    public bool Rested { get; set; }

    /// <summary>Experiencia que le dio la decisión.</summary>
    public int Xp { get; set; }
}

/// <summary>La aventura en curso. Se decide entera al salir, así avanza también con el juego cerrado.</summary>
public sealed class ActiveAdventure
{
    public string Place { get; set; } = string.Empty;

    public double Hours { get; set; }

    public Role Role { get; set; }

    public DateTime StartUtc { get; set; }

    /// <summary>Cuándo vuelve (antes de lo previsto si se retira).</summary>
    public DateTime EndUtc { get; set; }

    public List<AdvEvent> Events { get; set; } = new();

    /// <summary>Preguntas que te hará (se quitan al responderlas).</summary>
    public List<AdvQuestion> Questions { get; set; } = new();

    public AdvOutcome Outcome { get; set; }

    public int Xp { get; set; }

    /// <summary>Combates perdidos: cada uno le quita algo de salud al volver.</summary>
    public int Wounds { get; set; }
}

/// <summary>Lo que pasó en la última aventura, para enseñarlo al volver.</summary>
public sealed class AdventureResult
{
    public string Place { get; set; } = string.Empty;

    public Role Role { get; set; }

    public double Hours { get; set; }

    public AdvOutcome Outcome { get; set; }

    public int Xp { get; set; }

    public int LevelsGained { get; set; }

    public int Wins { get; set; }

    public int Losses { get; set; }

    public List<GearItem> Loot { get; set; } = new();

    public List<string> Treasures { get; set; } = new();

    /// <summary>Cariño que ganó al volver.</summary>
    public float Love { get; set; }

    public bool Seen { get; set; }
}

/// <summary>Todo lo de las aventuras que se guarda con el moogle.</summary>
public sealed class AdventureData
{
    public Role Role { get; set; } = Role.Tank;

    public Dictionary<Role, int> Xp { get; set; } = new();

    /// <summary>Pieza puesta en cada hueco (id de la bolsa).</summary>
    public Dictionary<GearSlot, string> Equipped { get; set; } = new();

    public List<GearItem> Bag { get; set; } = new();

    /// <summary>Tesoros guardados (id → cuántos), para venderlos.</summary>
    public Dictionary<string, int> Treasures { get; set; } = new();

    public ActiveAdventure? Active { get; set; }

    public AdventureResult? Last { get; set; }

    public int Count { get; set; }

    public int Successes { get; set; }

    /// <summary>Ya recibió el equipo de principiante.</summary>
    public bool StarterGiven { get; set; }

    /// <summary>Especialización elegida en cada rol.</summary>
    public Dictionary<Role, string> Specs { get; set; } = new();

    /// <summary>Rangos de habilidades, por rol: clave «Rol:habilidad».</summary>
    public Dictionary<string, int> Skills { get; set; } = new();
}

/// <summary>Un sitio al que ir de aventura.</summary>
public sealed record PlaceDef(string Id, int Level, string[] Enemies);

/// <summary>Un tesoro que se puede vender: de qué sitio sale y cuánto vale.</summary>
public sealed record TreasureDef(string Id, string Place, Rarity Rarity, int Price);

/// <summary>Una clase de pieza de equipo: hueco, rol (armas) y cómo reparte sus estadísticas.</summary>
public sealed record GearBase(string Id, GearSlot Slot, Role? Role, float Atk, float Mag, float Def, float Hp, float Luck);

public static class AdventureCatalog
{
    public const int MaxLevel = 30;

    /// <summary>Hueco máximo de la bolsa de equipo.</summary>
    public const int BagSize = 60;

    /// <summary>Duraciones que se pueden elegir, en horas.</summary>
    public static readonly double[] Durations = { 0.5, 1, 2, 4, 8 };

    /// <summary>Mínimo de energía, hambre y salud para salir.</summary>
    public const float MinNeed = 40;

    /// <summary>Energía de más que pierde si le haces volver antes de tiempo.</summary>
    public const float RecallTired = 15;

    /// <summary>Felicidad que pierde si le haces volver antes de tiempo (por no terminar la aventura).</summary>
    public const float RecallSad = 15;

    public static readonly PlaceDef[] Places =
    {
        new("meadow", 1, new[] { "slime", "bunny", "bee" }),
        new("forest", 5, new[] { "shroom", "wolf", "bee" }),
        new("coast", 10, new[] { "crab", "slime", "bird" }),
        new("cave", 15, new[] { "bat", "slime", "golem" }),
        new("ruins", 20, new[] { "ghost", "golem", "bat" }),
        new("mountain", 25, new[] { "yeti", "bird", "wolf" }),
    };

    public static readonly GearBase[] Bases =
    {
        new("cap", GearSlot.Head, null, 0.4f, 0.4f, 0.6f, 0.6f, 0.6f),
        new("helm", GearSlot.Head, null, 0.3f, 0, 1.2f, 1, 0),
        new("hood", GearSlot.Head, null, 0.5f, 0.3f, 0.4f, 0.4f, 1),
        new("circlet", GearSlot.Head, null, 0, 1.2f, 0.4f, 0.6f, 0.3f),
        new("tunic", GearSlot.Body, null, 0.6f, 0.6f, 0.8f, 1, 0.4f),
        new("plate", GearSlot.Body, null, 0.4f, 0, 1.8f, 1.6f, 0),
        new("leather", GearSlot.Body, null, 1, 0, 0.8f, 0.8f, 0.8f),
        new("robe", GearSlot.Body, null, 0, 1.6f, 0.6f, 0.8f, 0.4f),
        new("sword", GearSlot.Weapon, Role.Tank, 1.2f, 0, 1.2f, 1, 0),
        new("staff", GearSlot.Weapon, Role.Healer, 0.2f, 1.8f, 0.6f, 0.8f, 0.2f),
        new("axe", GearSlot.Weapon, Role.Melee, 2, 0, 0.4f, 0.6f, 0.4f),
        new("bow", GearSlot.Weapon, Role.Ranged, 1.8f, 0, 0.2f, 0.4f, 1),
        new("rod", GearSlot.Weapon, Role.Caster, 0, 2, 0.2f, 0.6f, 0.6f),
    };


    /// <summary>Tesoros de cada sitio. Se venden por nueces de oro según su rareza (más en los sitios difíciles).</summary>
    public static readonly TreasureDef[] Treasures =
    {
        new("tr_clover", "meadow", Rarity.Common, 30),
        new("tr_honey", "meadow", Rarity.Rare, 110),
        new("tr_sunstone", "meadow", Rarity.Epic, 320),
        new("tr_acorn", "forest", Rarity.Common, 45),
        new("tr_amber", "forest", Rarity.Rare, 150),
        new("tr_fairylamp", "forest", Rarity.Epic, 420),
        new("tr_shell", "coast", Rarity.Common, 60),
        new("tr_pearl", "coast", Rarity.Rare, 190),
        new("tr_bottle", "coast", Rarity.Epic, 520),
        new("tr_crystal", "cave", Rarity.Common, 75),
        new("tr_geode", "cave", Rarity.Rare, 230),
        new("tr_glowstone", "cave", Rarity.Epic, 620),
        new("tr_coin", "ruins", Rarity.Common, 90),
        new("tr_idol", "ruins", Rarity.Rare, 270),
        new("tr_crown", "ruins", Rarity.Epic, 720),
        new("tr_feather", "mountain", Rarity.Common, 105),
        new("tr_icelily", "mountain", Rarity.Rare, 310),
        new("tr_skyshard", "mountain", Rarity.Epic, 820),
    };

    public static TreasureDef? Treasure(string? id) => Treasures.FirstOrDefault(t => t.Id == id);

    /// <summary>Lo que te dan por una pieza de equipo que ya no quieres.</summary>
    public static int GearPrice(GearItem g) => (int)((10 + (g.Level * 2)) * (g.Rarity switch { Rarity.Epic => 3f, Rarity.Rare => 1.8f, _ => 1f }));
    public static PlaceDef? Place(string? id) => Places.FirstOrDefault(p => p.Id == id);

    public static GearBase? Base(string id) => Bases.FirstOrDefault(b => b.Id == id);

    /// <summary>Experiencia total que hace falta para cada nivel.</summary>
    public static int XpFor(int level)
    {
        var n = Math.Clamp(level, 1, MaxLevel) - 1;
        return (40 * n) + (12 * n * n);
    }

    public static int LevelFor(int xp)
    {
        var level = 1;
        while (level < MaxLevel && xp >= XpFor(level + 1))
            level++;
        return level;
    }

    /// <summary>Estadísticas del rol a ese nivel, sin equipo.</summary>
    public static (float Atk, float Mag, float Def, float Hp, float Luck) RoleStats(Role role, int l) => role switch
    {
        Role.Tank => (2 + l, 1 + (0.3f * l), 4 + (2 * l), 30 + (8 * l), 1 + (0.2f * l)),
        Role.Healer => (1 + (0.5f * l), 3 + (1.6f * l), 2 + l, 25 + (6 * l), 2 + (0.3f * l)),
        Role.Melee => (4 + (2 * l), 1, 2 + (0.8f * l), 25 + (6 * l), 2 + (0.4f * l)),
        Role.Ranged => (3 + (1.8f * l), 1, 1 + (0.6f * l), 22 + (5 * l), 3 + (0.6f * l)),
        _ => (1, 4 + (2 * l), 1 + (0.5f * l), 20 + (5 * l), 2 + (0.4f * l)),
    };

    /// <summary>Fuerza total para los combates.</summary>
    public static float Power(float atk, float mag, float def, float hp) => atk + mag + (def * 0.8f) + (hp / 6);

    /// <summary>Lo que tiene que tener un aventurero normal para ir sin problemas a un sitio de ese nivel (con equipo común de su nivel).</summary>
    public static float Difficulty(int level)
    {
        var (a, m, d, h, _) = RoleStats(Role.Melee, level);
        // Cada pieza común da unas 2,5 veces su presupuesto de fuerza; se cuenta un 80 % del equipo de su nivel.
        return Power(a, m, d, h) + (0.8f * 3 * 2.5f * GearBudget(level));
    }

    /// <summary>Cuánto reparte de estadísticas una pieza común de ese nivel.</summary>
    public static float GearBudget(int level) => 1 + (level * 0.35f);

    /// <summary>Forma adulta que da un bonus a cada rol (el aventurero, a todos).</summary>
    public static float FormBonus(Form form, Role role) => (form, role) switch
    {
        (Form.Adventurer, _) => 0.06f,
        (Form.Royal or Form.Classic, Role.Tank) => 0.1f,
        (Form.Scholar or Form.Chef, Role.Healer) => 0.1f,
        (Form.Grumpy or Form.Playful, Role.Melee) => 0.1f,
        (Form.Bard or Form.Courier, Role.Ranged) => 0.1f,
        (Form.Mage or Form.Dreamer, Role.Caster) => 0.1f,
        _ => 0f,
    };

    /// <summary>Crea una pieza de equipo con sus estadísticas según el nivel y la rareza.</summary>
    public static GearItem MakeGear(Random rng, GearBase b, int level, Rarity rarity)
    {
        var mult = rarity switch { Rarity.Epic => 1.8f, Rarity.Rare => 1.35f, _ => 1f };
        var budget = GearBudget(level) * mult;
        int Stat(float weight, float scale = 1) => weight <= 0 ? 0 : Math.Max(1, (int)MathF.Round(budget * weight * scale * (0.85f + ((float)rng.NextDouble() * 0.3f))));
        return new GearItem
        {
            Id = Guid.NewGuid().ToString("N")[..10],
            Base = b.Id,
            Slot = b.Slot,
            Role = b.Role,
            Rarity = rarity,
            Level = level,
            Atk = Stat(b.Atk),
            Mag = Stat(b.Mag),
            Def = Stat(b.Def),
            Hp = Stat(b.Hp, 4),
            Luck = Stat(b.Luck),
        };
    }
}

/// <summary>Las aventuras del moogle: ficha, equipo, salida, lo que pasa y la vuelta.</summary>
public sealed class AdventureSim
{
    private readonly PetSim sim;
    private readonly Random rng;

    /// <summary>Multiplicador de rareza de la aventura que se está preparando (habilidades).</summary>
    private float rareBoost = 1;

    public AdventureSim(PetSim sim, Random rng)
    {
        this.sim = sim;
        this.rng = rng;
    }

    public AdventureData Data => sim.Profile.Adventure;

    /// <summary>Está de aventura.</summary>
    public bool Away => Data.Active != null;

    /// <summary>Ha vuelto y hay un resultado que enseñar.</summary>
    public bool HasNews => Data.Last is { Seen: false };

    public int Level(Role role) => AdventureCatalog.LevelFor(Data.Xp.GetValueOrDefault(role));

    public int Level() => Level(Data.Role);

    public GearItem? Equipped(GearSlot slot)
        => Data.Equipped.TryGetValue(slot, out var id) ? Data.Bag.FirstOrDefault(g => g.Id == id) : null;

    /// <summary>Estadísticas del rol actual con el equipo y el bonus de la forma adulta.</summary>
    public (int Atk, int Mag, int Def, int Hp, int Luck, float Power) Stats(Role? forRole = null)
    {
        var role = forRole ?? Data.Role;
        var (a, m, d, h, l) = AdventureCatalog.RoleStats(role, Level(role));
        foreach (var slot in Enum.GetValues<GearSlot>())
        {
            if (Equipped(slot) is not { } g || (g.Role != null && g.Role != role))
                continue;
            a += g.Atk;
            m += g.Mag;
            d += g.Def;
            h += g.Hp;
            l += g.Luck;
        }

        // Habilidades y especialización: porcentajes sobre cada estadística.
        a *= 1 + (Effect(role, SkillEffect.Atk) / 100);
        m *= 1 + (Effect(role, SkillEffect.Mag) / 100);
        d *= 1 + (Effect(role, SkillEffect.Def) / 100);
        h *= 1 + (Effect(role, SkillEffect.Hp) / 100);
        l *= 1 + (Effect(role, SkillEffect.Luck) / 100);

        var bonus = 1 + FormBonus(role);
        var power = AdventureCatalog.Power(a, m, d, h) * bonus;
        return ((int)a, (int)m, (int)d, (int)h, (int)l, power);
    }

    public float FormBonus(Role role) => sim.Pet.Stage == Stage.Adult ? AdventureCatalog.FormBonus(sim.Pet.Form, role) : 0;

    /// <summary>Fuerza frente a la del sitio (1 = justo para él).</summary>
    public float Ratio(PlaceDef place) => Stats().Power / AdventureCatalog.Difficulty(place.Level);

    /// <summary>Probabilidad de ganar cada combate en ese sitio.</summary>
    public float WinChance(PlaceDef place) => Math.Clamp(0.75f + ((Ratio(place) - 1) * 1.1f) + (Effect(Data.Role, SkillEffect.Win) / 100), 0.1f, 0.97f);

    public void SetRole(Role role)
    {
        if (Away)
            return;
        Data.Role = role;
        sim.Touch();
    }

    /// <summary>Pone una pieza (las armas, solo con su rol). Devuelve false si no se puede.</summary>
    public bool Equip(string id)
    {
        if (Away || Data.Bag.FirstOrDefault(g => g.Id == id) is not { } g || (g.Role != null && g.Role != Data.Role))
            return false;
        Data.Equipped[g.Slot] = g.Id;
        sim.Touch();
        return true;
    }

    public void Unequip(GearSlot slot)
    {
        if (Away)
            return;
        Data.Equipped.Remove(slot);
        sim.Touch();
    }

    /// <summary>Tira una pieza de la bolsa (si está puesta, se quita).</summary>
    public void Discard(string id)
    {
        if (Away)
            return;
        foreach (var (slot, eq) in Data.Equipped.ToList())
        {
            if (eq == id)
                Data.Equipped.Remove(slot);
        }

        Data.Bag.RemoveAll(g => g.Id == id);
        sim.Touch();
    }


    /// <summary>La primera vez le da un equipo de principiante: gorrito, túnica y un arma de cada rol (puestos los de su rol).</summary>
    public void EnsureStarter()
    {
        if (Data.StarterGiven)
            return;
        Data.StarterGiven = true;
        foreach (var id in new[] { "cap", "tunic", "sword", "staff", "axe", "bow", "rod" })
        {
            var g = AdventureCatalog.MakeGear(rng, AdventureCatalog.Base(id)!, 1, Rarity.Common);
            Data.Bag.Add(g);
            if (g.Role == null || g.Role == Data.Role)
                Data.Equipped[g.Slot] = g.Id;
        }

        sim.Touch();
    }

    // ---------------- Especialización y habilidades ----------------

    public string? Spec(Role role) => Data.Specs.GetValueOrDefault(role);

    private static string Key(Role role, string skill) => $"{role}:{skill}";

    public int Rank(Role role, string skill) => Data.Skills.GetValueOrDefault(Key(role, skill));

    /// <summary>Puntos gastados en un rol.</summary>
    public int Spent(Role role) => Data.Skills.Where(kv => kv.Key.StartsWith(role + ":", StringComparison.Ordinal)).Sum(kv => kv.Value);

    /// <summary>Puntos que le quedan por repartir en un rol (uno por nivel a partir del 2).</summary>
    public int Points(Role role) => Math.Max(0, Level(role) - 1 - Spent(role));

    /// <summary>Suma de un efecto para un rol: habilidades aprendidas más el bonus fijo de su especialización.</summary>
    public float Effect(Role role, SkillEffect effect)
    {
        var total = 0f;
        foreach (var (key, rank) in Data.Skills)
        {
            var colon = key.IndexOf(':');
            if (colon < 0 || key[..colon] != role.ToString() || SkillCatalog.Skill(key[(colon + 1)..]) is not { } s || s.Effect != effect)
                continue;
            total += s.PerRank * rank;
        }

        if (SkillCatalog.Spec(Spec(role)) is { } spec)
            total += spec.Passive.Where(p => p.Effect == effect).Sum(p => p.Value);
        return total;
    }

    /// <summary>Por qué no se puede subir esa habilidad (null = se puede).</summary>
    public string? CantLearn(Role role, AdvSkillDef s)
    {
        if (Away)
            return "adv.skill_away";
        if (!SkillCatalog.Fits(s, role) || (s.Spec != null && s.Spec != Spec(role)))
            return "adv.skill_spec";
        if (Rank(role, s.Id) >= s.MaxRank)
            return "adv.skill_max";
        if (s.Tier > 0 && SkillCatalog.Branch(s.Branch, role, Spec(role)).Where(o => o.Tier == s.Tier - 1).Sum(o => Rank(role, o.Id)) <= 0)
            return "adv.skill_prev";
        if (Points(role) <= 0)
            return "adv.skill_points";
        return null;
    }

    public bool Learn(Role role, string id)
    {
        if (SkillCatalog.Skill(id) is not { } s || CantLearn(role, s) != null)
            return false;
        Data.Skills[Key(role, id)] = Rank(role, id) + 1;
        sim.Touch();
        return true;
    }

    /// <summary>Elige especialización (desde el nivel <see cref="SkillCatalog.SpecLevel"/>). Si cambia, devuelve los puntos de la rama de la anterior.</summary>
    public bool SetSpec(Role role, string id)
    {
        if (Away || SkillCatalog.Spec(id) is not { } spec || spec.Role != role || Level(role) < SkillCatalog.SpecLevel)
            return false;
        if (Spec(role) is { } old && old != id)
        {
            foreach (var s in SkillCatalog.Skills.Where(s => s.Spec == old))
                Data.Skills.Remove(Key(role, s.Id));
        }

        Data.Specs[role] = id;
        sim.Touch();
        return true;
    }

    /// <summary>Devuelve todos los puntos de un rol a cambio de nueces de oro.</summary>
    public bool ResetSkills(Role role)
    {
        var cost = SkillCatalog.ResetCost(Level(role));
        if (Away || Spent(role) == 0 || sim.Profile.Nuts < cost)
            return false;
        sim.Profile.Nuts -= cost;
        foreach (var key in Data.Skills.Keys.Where(k => k.StartsWith(role + ":", StringComparison.Ordinal)).ToList())
            Data.Skills.Remove(key);
        sim.Touch();
        return true;
    }
    /// <summary>Por qué no puede salir ahora (null = puede).</summary>
    public string? CantGo()
    {
        var pet = sim.Pet;
        if (Away)
            return "adv.why_away";
        if (!pet.Created || pet.Stage is Stage.Egg or Stage.Baby)
            return "adv.why_baby";
        if (pet.Sleeping)
            return "adv.why_asleep";
        if (pet.Sick)
            return "adv.why_sick";
        if (pet.Energy < AdventureCatalog.MinNeed)
            return "adv.why_tired";
        if (pet.Hunger < AdventureCatalog.MinNeed)
            return "adv.why_hungry";
        if (pet.Health < AdventureCatalog.MinNeed)
            return "adv.why_hurt";
        return null;
    }

    /// <summary>Sale de aventura: decide ya todo lo que va a pasar.</summary>
    public bool Start(string placeId, double hours)
    {
        if (CantGo() != null || AdventureCatalog.Place(placeId) is not { } place || !AdventureCatalog.Durations.Contains(hours))
            return false;

        var stats = Stats();
        var win = WinChance(place);
        var role = Data.Role;
        var maxLosses = (role is Role.Tank or Role.Healer ? 4 : 3) + (int)Effect(role, SkillEffect.Grit);
        var lootMult = 1 + (Effect(role, SkillEffect.Loot) / 100);
        var rescue = Effect(role, SkillEffect.Rescue) / 100;
        var heal = Math.Min(0.6f, Effect(role, SkillEffect.Heal) / 100);
        rareBoost = 1 + (Effect(role, SkillEffect.Rare) / 100);
        var count = Math.Clamp((int)Math.Round(3 + (hours * 3.2)), 4, 28);
        var adv = new ActiveAdventure { Place = place.Id, Hours = hours, Role = role, StartUtc = sim.Now };
        var level = Level();
        var xpWin = 6 + (place.Level * 2);
        var losses = 0;
        var luck = stats.Luck;

        for (var i = 0; i < count; i++)
        {
            var at = hours * (i + 0.5 + ((rng.NextDouble() - 0.5) * 0.6)) / count;
            var roll = rng.NextDouble();
            var ev = new AdvEvent { At = at };
            if (roll < 0.58)
            {
                ev.Enemy = place.Enemies[rng.Next(place.Enemies.Length)];
                if (rng.NextDouble() < win)
                {
                    ev.Kind = AdvEventKind.Win;
                    adv.Xp += xpWin;
                    if (rng.NextDouble() < (0.25 + (luck * 0.002)) * lootMult)
                    {
                        if (rng.NextDouble() < 0.6)
                            ev.Treasure = RollTreasure(place, luck);
                        else
                            ev.Loot = RollLoot(place, luck);
                    }
                }
                else if (rng.NextDouble() < rescue)
                {
                    // Iba perdiendo, pero una habilidad le salva en el último momento.
                    ev.Kind = AdvEventKind.Win;
                    ev.Rescued = true;
                    adv.Xp += xpWin;
                }
                else
                {
                    ev.Kind = AdvEventKind.Lose;

                    // Paladín y mago blanco pueden curarse al momento: la derrota no cuenta.
                    if (rng.NextDouble() < heal)
                        ev.Healed = true;
                    else
                        losses++;
                }
            }
            else if (roll < 0.58 + Math.Min(0.3, 0.17 * lootMult))
            {
                ev.Kind = AdvEventKind.Find;
                if (rng.NextDouble() < 0.55)
                    ev.Treasure = RollTreasure(place, luck);
                else
                    ev.Loot = RollLoot(place, luck);
                adv.Xp += 3;
            }
            else
            {
                ev.Kind = rng.NextDouble() < 0.5 ? AdvEventKind.Rest : AdvEventKind.Walk;
                adv.Xp += 2;
            }

            adv.Events.Add(ev);

            // Demasiados golpes: se retira. Si es pronto, vuelve con las manos vacías.
            if (losses >= maxLosses)
            {
                var retreatAt = at + Math.Min(0.25, hours * 0.05);
                adv.Events.Add(new AdvEvent { At = retreatAt, Kind = AdvEventKind.Retreat });
                adv.Outcome = (i + 1) < count / 2 ? AdvOutcome.Fail : AdvOutcome.Partial;
                adv.EndUtc = adv.StartUtc.AddHours(retreatAt + Math.Min(0.25, hours * 0.05));
                break;
            }
        }

        if (losses < maxLosses)
        {
            adv.Outcome = AdvOutcome.Success;
            adv.EndUtc = adv.StartUtc.AddHours(hours);
            adv.Xp += (int)(xpWin * hours);
        }

        // Preguntas: te pregunta qué hacer de vez en cuando; si no respondes en 15 minutos, decide él.
        var lastAt = adv.Events.FirstOrDefault(e => e.Kind == AdvEventKind.Retreat)?.At ?? (adv.EndUtc - adv.StartUtc).TotalHours;
        var asks = hours switch { <= 1 => 1, <= 2 => 2, <= 4 => 3, _ => 4 };
        // Las del sitio salen antes que las generales.
        var pool = QuestionCatalog.All.Where(x => x.Place == null || x.Place == place.Id).OrderBy(x => rng.NextDouble() * (x.Place != null ? 0.4 : 1)).ToList();
        for (var q = 0; q < asks; q++)
        {
            var qAt = lastAt * (0.12 + (0.7 * (q + (rng.NextDouble() * 0.8)) / asks));
            var window = Math.Min(QuestionCatalog.Window, (lastAt - qAt) * 0.8);
            if (window >= 0.03)
                adv.Questions.Add(new AdvQuestion { At = qAt, Deadline = qAt + window, Id = pool[q % pool.Count].Id });
        }

        // Ir a un sitio muy por debajo de su nivel apenas enseña nada.
        if (level > place.Level + 10)
            adv.Xp = Math.Max(1, adv.Xp / 3);
        adv.Xp = (int)(adv.Xp * (1 + FormBonus(role) + (Effect(role, SkillEffect.Xp) / 100)));
        adv.Wounds = losses;
        Data.Active = adv;
        sim.Pet.Sleeping = false;
        sim.Touch();
        return true;
    }

    /// <summary>Equipo encontrado: del nivel del sitio, más raro con suerte.</summary>
    private GearItem RollLoot(PlaceDef place, int luck)
    {
        var r = rng.NextDouble() * 100;
        var epic = (5 + (luck * 0.08)) * rareBoost;
        var rare = (25 + (luck * 0.2)) * rareBoost;
        var rarity = r < epic ? Rarity.Epic : r < epic + rare ? Rarity.Rare : Rarity.Common;

        // Las armas salen sobre todo del rol con el que va (así su equipo le sirve).
        var pool = AdventureCatalog.Bases.Where(b => b.Role == null || b.Role == Data.Role || rng.NextDouble() < 0.25).ToArray();
        var b = pool[rng.Next(pool.Length)];
        var level = Math.Clamp(place.Level + rng.Next(0, 5), 1, AdventureCatalog.MaxLevel);
        return AdventureCatalog.MakeGear(rng, b, level, rarity);
    }


    /// <summary>Tesoro del sitio: los raros y épicos salen menos (más con suerte).</summary>
    private string RollTreasure(PlaceDef place, int luck)
    {
        var r = rng.NextDouble() * 100;
        var epic = (4 + (luck * 0.06)) * rareBoost;
        var rare = (22 + (luck * 0.15)) * rareBoost;
        var rarity = r < epic ? Rarity.Epic : r < epic + rare ? Rarity.Rare : Rarity.Common;
        return AdventureCatalog.Treasures.First(t => t.Place == place.Id && t.Rarity == rarity).Id;
    }

    public int TreasureCount(string id) => Data.Treasures.GetValueOrDefault(id);

    /// <summary>Vende tesoros por nueces de oro. Devuelve lo ganado.</summary>
    public int SellTreasure(string id, int units)
    {
        if (AdventureCatalog.Treasure(id) is not { } t || TreasureCount(id) <= 0)
            return 0;
        units = Math.Min(units, TreasureCount(id));
        Data.Treasures[id] = TreasureCount(id) - units;
        if (Data.Treasures[id] <= 0)
            Data.Treasures.Remove(id);
        var nuts = t.Price * units;
        sim.AddNuts(nuts, quiet: true);
        sim.Touch();
        return nuts;
    }

    /// <summary>Vende una pieza de equipo (si está puesta, se quita). Devuelve lo ganado.</summary>
    public int SellGear(string id)
    {
        if (Away || Data.Bag.FirstOrDefault(g => g.Id == id) is not { } g)
            return 0;
        Discard(id);
        var nuts = AdventureCatalog.GearPrice(g);
        sim.AddNuts(nuts, quiet: true);
        return nuts;
    }


    /// <summary>
    /// Le haces volver ya: trae lo que ha conseguido hasta ahora y la experiencia de lo que ha hecho (sin el premio por terminar),
    /// pero vuelve más cansado y triste. Si ya se estaba retirando, vuelve con el resultado que tenía.
    /// </summary>
    public bool Recall()
    {
        if (Data.Active is not { } a || AdventureCatalog.Place(a.Place) is not { } place)
            return false;
        DecideExpired();
        a.Questions.Clear();
        var done = SoFar.ToList();
        if (done.Any(e => e.Kind == AdvEventKind.Retreat))
            return FinishNow();

        var xpWin = 6 + (place.Level * 2);
        var xp = done.Sum(e => e.Kind switch { AdvEventKind.Win => xpWin, AdvEventKind.Find => 3, AdvEventKind.Lose => 0, AdvEventKind.Choice => e.Xp, _ => 2 });
        if (Level(a.Role) > place.Level + 10)
            xp = Math.Max(done.Count > 0 ? 1 : 0, xp / 3);
        a.Xp = (int)(xp * (1 + FormBonus(a.Role) + (Effect(a.Role, SkillEffect.Xp) / 100)));
        a.Events = done;
        a.Wounds = done.Count(e => (e.Kind == AdvEventKind.Lose || e.Hurt) && !e.Healed);
        a.Outcome = AdvOutcome.Recalled;
        a.Hours = Elapsed;
        a.EndUtc = sim.Now;
        return CheckReturn();
    }

    /// <summary>Sube el rol actual a ese nivel si está por debajo (código de pruebas). Devuelve si ha subido.</summary>
    public bool RaiseTo(int level)
    {
        var role = Data.Role;
        if (Level(role) >= level)
            return false;
        Data.Xp[role] = AdventureCatalog.XpFor(Math.Min(level, AdventureCatalog.MaxLevel));
        sim.Touch();
        return true;
    }
    /// <summary>Hace volver al moogle ya mismo (código de pruebas): la aventura termina con lo que tenía previsto.</summary>
    public bool FinishNow()
    {
        if (Data.Active is not { } a)
            return false;
        var shift = a.EndUtc - sim.Now;
        a.StartUtc -= shift;
        a.EndUtc = sim.Now;
        return CheckReturn();
    }
    // ---------------- Preguntas ----------------

    /// <summary>La pregunta que te está haciendo ahora mismo (null si ninguna).</summary>
    public AdvQuestion? OpenQuestion
    {
        get
        {
            if (Data.Active is not { } a)
                return null;
            var e = Elapsed;
            return a.Questions.FirstOrDefault(q => q.At <= e && e < q.Deadline);
        }
    }

    /// <summary>Horas que le quedan a la pregunta antes de que decida él.</summary>
    public double QuestionLeft(AdvQuestion q) => Math.Max(0, q.Deadline - Elapsed);

    /// <summary>Respondes a la pregunta abierta. Devuelve lo que pasó (null si ya no había pregunta).</summary>
    public AdvEvent? Answer(int option)
    {
        if (Data.Active is not { } a || OpenQuestion is not { } q)
            return null;
        return Resolve(a, q, option, false, Elapsed);
    }

    /// <summary>Las preguntas que no respondiste a tiempo: decide él (al azar entre las opciones).</summary>
    public void DecideExpired()
    {
        if (Data.Active is not { } a)
            return;
        var e = Elapsed;
        foreach (var q in a.Questions.Where(q => q.Deadline <= e).OrderBy(q => q.At).ToList())
        {
            var n = QuestionCatalog.Get(q.Id)?.Options.Length ?? 2;
            Resolve(a, q, rng.Next(n), true, q.Deadline);
        }
    }

    private AdvEvent Resolve(ActiveAdventure a, AdvQuestion q, int option, bool auto, double at)
    {
        a.Questions.Remove(q);
        var def = QuestionCatalog.Get(q.Id);
        var options = def?.Options ?? new[] { ChoiceKind.Safe };
        option = Math.Clamp(option, 0, options.Length - 1);
        var ev = new AdvEvent { At = at, Kind = AdvEventKind.Choice, Question = q.Id, Option = option, Auto = auto };
        if (AdventureCatalog.Place(a.Place) is not { } place)
            return ev;

        var luck = Stats(a.Role).Luck;
        var mult = 1 + FormBonus(a.Role) + (Effect(a.Role, SkillEffect.Xp) / 100);
        var xpWin = 6 + (place.Level * 2);
        rareBoost = 1 + (Effect(a.Role, SkillEffect.Rare) / 100);
        switch (options[option])
        {
            case ChoiceKind.Safe:
                ev.Result = "calm";
                ev.Xp = (int)(xpWin * mult);
                break;
            case ChoiceKind.Rest:
                ev.Result = "rest";
                ev.Rested = true;
                ev.Xp = (int)(2 * mult);
                break;
            case ChoiceKind.Explore:
            {
                var r = rng.NextDouble();
                if (r < 0.45)
                {
                    ev.Loot = RollLoot(place, luck);
                    ev.Result = "found";
                }
                else if (r < 0.75)
                {
                    ev.Treasure = RollTreasure(place, luck);
                    ev.Result = "found";
                }
                else
                {
                    ev.Result = "nothing";
                }

                ev.Xp = (int)(3 * mult);
                break;
            }

            default:
                // Arriesgado: más de la mitad de las veces sale bien y el tesoro suele ser mejor; si no, se hace daño.
                if (rng.NextDouble() < 0.55 + (luck * 0.002))
                {
                    rareBoost *= 1.8f;
                    ev.Treasure = RollTreasure(place, luck);
                    ev.Result = "good";
                    ev.Xp = (int)(xpWin * mult);
                }
                else
                {
                    ev.Hurt = true;
                    ev.Healed = rng.NextDouble() < Math.Min(0.6f, Effect(a.Role, SkillEffect.Heal) / 100);
                    ev.Result = ev.Healed ? "healed" : "bad";
                    if (!ev.Healed)
                        a.Wounds++;
                }

                break;
        }

        a.Xp += ev.Xp;
        var index = a.Events.FindIndex(x => x.At > at);
        a.Events.Insert(index < 0 ? a.Events.Count : index, ev);
        sim.Touch();
        return ev;
    }

    /// <summary>Horas que lleva fuera.</summary>
    public double Elapsed => Data.Active is { } a ? Math.Max(0, (sim.Now - a.StartUtc).TotalHours) : 0;

    /// <summary>Lo que ha pasado hasta ahora.</summary>
    public IEnumerable<AdvEvent> SoFar => Data.Active is { } a ? a.Events.Where(e => e.At <= Elapsed) : Enumerable.Empty<AdvEvent>();

    /// <summary>Si ya ha llegado la hora, vuelve a casa con lo que traiga. Devuelve true si acaba de volver.</summary>
    public bool CheckReturn()
    {
        if (Data.Active is not { } a || sim.Now < a.EndUtc)
            return false;

        DecideExpired();
        a.Questions.Clear();
        var level0 = Level(a.Role);
        var loot = a.Outcome == AdvOutcome.Fail ? new List<GearItem>() : a.Events.Where(e => e.Loot != null).Select(e => e.Loot!).ToList();
        var space = Math.Max(0, AdventureCatalog.BagSize - Data.Bag.Count);
        Data.Bag.AddRange(loot.Take(space));
        var treasures = a.Outcome == AdvOutcome.Fail ? new List<string>() : a.Events.Where(e => e.Treasure != null).Select(e => e.Treasure!).ToList();
        foreach (var t in treasures)
            Data.Treasures[t] = TreasureCount(t) + 1;
        var xp = a.Outcome == AdvOutcome.Fail ? a.Xp / 3 : a.Xp;
        Data.Xp[a.Role] = Math.Min(AdventureCatalog.XpFor(AdventureCatalog.MaxLevel), Data.Xp.GetValueOrDefault(a.Role) + xp);
        Data.Count++;
        if (a.Outcome == AdvOutcome.Success)
            Data.Successes++;

        // Vuelve cansado, con hambre, algo sucio y, si le ha ido mal, herido.
        var pet = sim.Pet;
        var h = (float)a.Hours;
        // Habilidades de viaje: menos hambre, menos cansancio y heridas más leves (como mucho un 60 % y un 80 % menos).
        var food = 1 - Math.Min(0.6f, Effect(a.Role, SkillEffect.Food) / 100);
        var stamina = 1 - Math.Min(0.6f, Effect(a.Role, SkillEffect.Stamina) / 100);
        if (a.Events.Any(e => e.Rested))
            stamina *= 0.7f;
        var mend = 1 - Math.Min(0.8f, Effect(a.Role, SkillEffect.Mend) / 100);
        pet.Hunger = Math.Max(5, pet.Hunger - ((8 + (7 * h)) * food));
        // Si le haces volver antes de tiempo, el viaje de vuelta a toda prisa le cansa más.
        var recalled = a.Outcome == AdvOutcome.Recalled;
        pet.Energy = Math.Max(5, pet.Energy - (((10 + (8 * h)) * stamina) + (recalled ? AdventureCatalog.RecallTired : 0)));
        pet.Hygiene = Math.Max(5, pet.Hygiene - (5 + (4 * h)));
        pet.Health = Math.Max(10, pet.Health - (a.Wounds * 12 * mend));
        pet.Happiness = Math.Clamp(pet.Happiness + a.Outcome switch { AdvOutcome.Success => 8, AdvOutcome.Partial => 0, AdvOutcome.Recalled => -AdventureCatalog.RecallSad, _ => -8 }, 0, 100);

        // Te ha echado de menos: vuelva como vuelva, se alegra de verte (más cuanto más tiempo y mejor le haya ido).
        var love = a.Outcome switch { AdvOutcome.Success => 3 + (1.5f * h), AdvOutcome.Partial => 2 + h, AdvOutcome.Recalled => 1 + (0.5f * h), _ => 2 + (0.5f * h) };
        var before = pet.Affection;
        sim.Love(love);

        Data.Last = new AdventureResult
        {
            Place = a.Place,
            Role = a.Role,
            Hours = a.Hours,
            Outcome = a.Outcome,
            Xp = xp,
            LevelsGained = Level(a.Role) - level0,
            Wins = a.Events.Count(e => e.Kind == AdvEventKind.Win),
            Losses = a.Events.Count(e => e.Kind == AdvEventKind.Lose),
            Loot = loot,
            Treasures = treasures,
            Love = pet.Affection - before,
        };
        Data.Active = null;
        sim.Touch();
        return true;
    }

    public void MarkSeen()
    {
        if (Data.Last != null)
            Data.Last.Seen = true;
        sim.Touch();
    }
}
