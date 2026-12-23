using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace PocketMog.Pet;

/// <summary>Una subida a la torre en curso: el piso al que va, cómo está y lo que lleva ganado desde el último jefe.</summary>
public sealed class TowerRun
{
    /// <summary>Piso que le toca pelear ahora.</summary>
    public int Floor { get; set; } = 1;

    /// <summary>Piso por el que empezó.</summary>
    public int Start { get; set; } = 1;

    /// <summary>De aquí salen las criaturas de cada piso: así se pueden enseñar antes de entrar y no cambian al volver.</summary>
    public int Seed { get; set; }

    /// <summary>Vida que le queda, de 0 a 1.</summary>
    public float Hp { get; set; } = 1;

    public int Mana { get; set; } = CombatSkills.MaxMana;

    /// <summary>Medidor del Límite, de 0 a 1.</summary>
    public float Gauge { get; set; }

    public int Potions { get; set; } = TowerCatalog.StartPotions;

    public int Ethers { get; set; } = TowerCatalog.StartEthers;

    /// <summary>Golpes que ya ha aguantado de pie en esta subida.</summary>
    public int GritUsed { get; set; }

    /// <summary>Lo ganado desde el último jefe: aún no está a salvo.</summary>
    public int Nuts { get; set; }

    public List<string> Treasures { get; set; } = new();

    /// <summary>Lo que ya se ha guardado al vencer a un jefe (para el resumen).</summary>
    public int SafeNuts { get; set; }

    public List<string> SafeTreasures { get; set; } = new();

    public int Xp { get; set; }
}

public sealed partial class AdventureData
{
    public TowerRun? Tower { get; set; }

    /// <summary>Día de juego de <see cref="TowerRunsToday"/>.</summary>
    public string? TowerDay { get; set; }

    public int TowerRunsToday { get; set; }

    /// <summary>Semana (lunes del día de juego) del récord semanal.</summary>
    public string? TowerWeek { get; set; }

    /// <summary>Piso más alto superado esta semana.</summary>
    public int TowerWeekBest { get; set; }

    /// <summary>Premios semanales recogidos esta semana (por piso).</summary>
    public HashSet<int> TowerWeekClaimed { get; set; } = new();

    /// <summary>Piso más alto superado nunca.</summary>
    public int TowerBest { get; set; }

    /// <summary>Jefes vencidos alguna vez (por su piso): abren el tramo siguiente para empezar por él.</summary>
    public HashSet<int> TowerBosses { get; set; } = new();
}

public enum FloorKind
{
    Normal,

    /// <summary>Un guardián y un cofre (los acabados en 5).</summary>
    Guard,

    /// <summary>Un jefe y el gran cofre (los acabados en 0).</summary>
    Boss,
}

/// <summary>Lo que ha pasado al acabar un combate de la torre, para enseñarlo.</summary>
public sealed record TowerFloorResult(int Floor, bool Won, FloorKind Kind)
{
    public int Nuts { get; init; }

    public int Xp { get; init; }

    public int LevelsUp { get; init; }

    public int Stamps { get; init; }

    public string? Treasure { get; init; }

    public GearItem? Gear { get; init; }

    public string? Seed { get; init; }

    /// <summary>Pieza para el tractor de la granja.</summary>
    public string? Piece { get; init; }

    /// <summary>Primera vez que vence a ese jefe.</summary>
    public bool First { get; init; }

    /// <summary>Había una pieza de equipo, pero la bolsa estaba llena.</summary>
    public bool BagFull { get; init; }

    /// <summary>Era el último piso.</summary>
    public bool Top { get; init; }
}

/// <summary>Resumen de una subida terminada.</summary>
public sealed record TowerSummary(int From, int Floor, int Nuts, List<string> Treasures, int Xp, bool Fell, int LostNuts, int LostTreasures);

public static class TowerCatalog
{
    public const int Floors = 100;

    /// <summary>Subidas al día.</summary>
    public const int RunsPerDay = 3;

    /// <summary>Energía que gasta cada piso.</summary>
    public const float FloorEnergy = 2;

    public const int StartPotions = 2;
    public const int StartEthers = 1;

    /// <summary>Vida y PM que recupera al pasar de piso; tras un cofre recupera más, y tras un jefe, todo.</summary>
    public const float RestHp = 0.12f;
    public const int RestMana = 20;
    public const float ChestRestHp = 0.35f;
    public const int ChestRestMana = 50;

    /// <summary>Premios de la semana: piso superado, nueces y sellos.</summary>
    public static readonly (int Floor, int Nuts, int Stamps)[] Weekly =
    {
        (10, 60, 1), (20, 90, 2), (30, 120, 2), (40, 150, 3), (50, 200, 3), (60, 220, 3), (70, 250, 4), (80, 280, 4), (90, 320, 5), (100, 500, 8),
    };

    /// <summary>Nivel de las criaturas de un piso: medio nivel por piso (el 100 es como el nivel 51).</summary>
    public static int LevelOf(int floor) => 1 + (floor / 2);

    public static FloorKind KindOf(int floor) => floor % 10 == 0 ? FloorKind.Boss : floor % 5 == 0 ? FloorKind.Guard : FloorKind.Normal;

    /// <summary>Sitio del mundo cuyos tesoros y equipo salen en un piso: el más difícil que no pase de su nivel.</summary>
    public static PlaceDef PlaceOf(int floor)
    {
        var level = LevelOf(floor);
        return AdventureCatalog.Places.Where(p => p.Level <= level).OrderByDescending(p => p.Level).FirstOrDefault() ?? AdventureCatalog.Places[0];
    }

    /// <summary>Nueces que da superar un piso.</summary>
    public static int NutsFor(int floor) => 6 + (int)(floor * 0.42f);

    /// <summary>Experiencia de rol que da un piso.</summary>
    public static int XpFor(int floor) => (int)((4 + (LevelOf(floor) * 0.6f)) * KindOf(floor) switch { FloorKind.Boss => 4, FloorKind.Guard => 2, _ => 1 });

    /// <summary>Lo que da un jefe la primera vez, además de su tesoro épico y su pieza épica.</summary>
    public static (int Nuts, int Stamps) FirstKill(int floor) => (50 + (floor * 4), floor >= 100 ? 10 : 2 + (floor / 20));

    /// <summary>Las criaturas de un piso (siempre las mismas para la misma subida).</summary>
    public static List<string> FoesOf(int seed, int floor)
    {
        if (TowerFoes.BossAt(floor) is { } boss)
            return new List<string> { boss.Id };
        var rng = new Random(unchecked((seed * 397) ^ (floor * 7919)));
        var pool = TowerFoes.ZoneOf(floor).Foes;
        if (KindOf(floor) == FloorKind.Guard)
            return new List<string> { pool[rng.Next(pool.Length)] };
        var roll = rng.NextDouble();

        // El primer piso de todos, una sola: para aprender.
        var count = floor == 1 || roll < 0.3 ? 1 : roll < 0.72 ? 2 : 3;
        return Enumerable.Range(0, count).Select(_ => pool[rng.Next(pool.Length)]).ToList();
    }

    /// <summary>La semana de un momento: el lunes de su día de juego (cambia a las 15:00 UTC del lunes).</summary>
    public static string WeekOf(DateTime utc)
    {
        var day = DateTime.ParseExact(DailyCatalog.GameDay(utc), "yyyy-MM-dd", CultureInfo.InvariantCulture);
        var monday = day.AddDays(-(((int)day.DayOfWeek + 6) % 7));
        return monday.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}

/// <summary>De la ficha de aventura a los números del combate, y al revés: la fuerza de cada criatura según su piso.</summary>
public static class TowerMath
{
    /// <summary>Daño de un ataque normal de alguien de ese nivel con equipo común.</summary>
    public static float Force(int level) => 9 + (2.1f * level);

    /// <summary>Estadísticas de referencia de un rol: nivel, y tres piezas comunes de su tipo (al 80 %).</summary>
    public static (float Main, float Def, float Hp) Ref(Role role, int level)
    {
        var (a, m, d, h, _) = AdventureCatalog.RoleStats(role, level);
        var gear = 0.8f * AdventureCatalog.GearBudget(level);
        return role switch
        {
            Role.Tank => (a + (gear * 1.9f), d + (gear * 4.2f), h + (gear * 14.4f)),
            Role.Healer => (m + (gear * 4.6f), d + (gear * 1.6f), h + (gear * 8.8f)),
            Role.Melee => (a + (gear * 3.5f), d + (gear * 1.6f), h + (gear * 7.2f)),
            Role.Ranged => (a + (gear * 3.3f), d + (gear * 1.4f), h + (gear * 6.4f)),
            _ => (m + (gear * 4.8f), d + (gear * 1.2f), h + (gear * 8f)),
        };
    }

    /// <summary>Ajuste de cada especialización (o rol sin ella): lo que pega y lo que le quitan. Sale de las simulaciones de equilibrio.</summary>
    public static (float Force, float Taken) Tune(Role role, string? spec) => spec switch
    {
        "paladin" => (1.08f, 2.4f),
        "warrior" => (1.1f, 2.6f),
        "whitemage" => (1.05f, 1.42f),
        "astrologian" => (1.05f, 1.08f),
        "monk" => (1f, 0.93f),
        "ninja" => (1.05f, 0.74f),
        "bard" => (1.05f, 0.67f),
        "machinist" => (1.03f, 0.66f),
        "blackmage" => (0.95f, 0.86f),
        "summoner" => (1f, 0.74f),
        _ => role switch
        {
            Role.Tank => (1f, 1.6f),
            Role.Healer => (1.05f, 1.1f),
            Role.Melee => (1.05f, 0.9f),
            Role.Ranged => (1.05f, 0.82f),
            _ => (1.05f, 0.8f),
        },
    };

    /// <summary>
    /// Las habilidades del árbol hacen al moogle bastante más fuerte que su nivel a secas: las criaturas también suben un poco más deprisa.
    /// Devuelve por cuánto se multiplican su vida y sus golpes.
    /// </summary>
    public static (float Hp, float Hit) Growth(int level)
    {
        var m = 1.25f + (0.72f * (1 - MathF.Exp(-level / 18f)));
        return (MathF.Pow(m, 0.6f), MathF.Pow(m, 1.4f));
    }

    public static Fighter Enemy(string id, int floor, int companions)
    {
        var level = TowerCatalog.LevelOf(floor);
        var kind = TowerCatalog.KindOf(floor);
        var grow = Growth(level);
        var force = Force(level) * grow.Hp;
        var hit = Ref(Role.Melee, level).Hp * 0.085f * grow.Hit;
        if (kind == FloorKind.Boss && TowerFoes.Boss(id) is { } b)
        {
            var hp = (int)(force * 24);
            return new Fighter { Kind = id, Boss = true, MaxHp = hp, Hp = hp, Force = hit * 1.3f, Crit = 0.04f, Weak = b.Weak, Resist = b.Resist };
        }

        var f = TowerFoes.Foe(id);
        var elite = kind == FloorKind.Guard;
        var many = companions switch { 1 => (Hp: 1.35f, Atk: 1.15f), 2 => (Hp: 0.82f, Atk: 0.72f), _ => (Hp: 0.6f, Atk: 0.54f) };
        var life = (int)(force * 4.4f * f.Hp * (elite ? 2.3f : many.Hp));
        return new Fighter
        {
            Kind = id,
            Elite = elite,
            MaxHp = life,
            Hp = life,
            Force = hit * f.Atk * (elite ? 1.3f : many.Atk),
            Armor = f.Armor,
            Ward = f.Ward,
            Crit = 0.04f,
            Dodge = 0.02f,
            Weak = f.Weak,
            Resist = f.Resist,
            Moves = f.Moves,
        };
    }
}

public sealed partial class AdventureSim
{
    private void EnsureTowerDay()
    {
        var day = DailyCatalog.GameDay(sim.Now);
        if (Data.TowerDay != day)
        {
            Data.TowerDay = day;
            Data.TowerRunsToday = 0;
        }

        var week = TowerCatalog.WeekOf(sim.Now);
        if (Data.TowerWeek != week)
        {
            Data.TowerWeek = week;
            Data.TowerWeekBest = 0;
            Data.TowerWeekClaimed ??= new();
            Data.TowerWeekClaimed.Clear();
        }
    }

    public int TowerRunsLeft
    {
        get
        {
            EnsureTowerDay();
            return Math.Max(0, TowerCatalog.RunsPerDay - Data.TowerRunsToday);
        }
    }

    public int TowerWeekBest
    {
        get
        {
            EnsureTowerDay();
            return Data.TowerWeekBest;
        }
    }

    /// <summary>Le devuelve las subidas de hoy. Siempre se puede.</summary>
    public bool TowerRefill()
    {
        EnsureTowerDay();
        Data.TowerRunsToday = 0;
        sim.Touch();
        return true;
    }

    /// <summary>El combate de ahora (no se guarda: si se cierra el juego a medias, el piso empieza de nuevo).</summary>
    public TowerBattle? Battle { get; private set; }

    /// <summary>Cómo acabó el último combate de esta subida.</summary>
    public TowerFloorResult? TowerFloor { get; private set; }

    /// <summary>Resultado de la última subida, para enseñarlo.</summary>
    public TowerSummary? TowerLast { get; private set; }

    /// <summary>Por qué no puede subir ahora (null si puede). Lo mismo que para salir de aventura, pero con menos energía.</summary>
    public string? TowerCantClimb()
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
        if (Data.Injury >= InjuryBlock)
            return "adv.why_injured";
        if (pet.Energy < TowerCatalog.FloorEnergy + 5)
            return "adv.why_tired";
        return null;
    }

    /// <summary>Se puede empezar por ese tramo (0 a 9): el primero, siempre; los demás, tras vencer al jefe de abajo.</summary>
    public bool TowerOpen(int zone) => zone == 0 || (Data.TowerBosses?.Contains(zone * 10) ?? false);

    public bool TowerBeaten(int floor) => Data.TowerBosses?.Contains(floor) ?? false;

    /// <summary>Pociones con las que empieza: dos, y una más por cada rango de «Mochila llena».</summary>
    public int TowerPotions => TowerCatalog.StartPotions + Rank(Data.Role, "trv_food");

    /// <summary>Energía que le cuesta un piso (menos con las habilidades de cansancio).</summary>
    public float TowerEnergy => TowerCatalog.FloorEnergy * (1 - Math.Min(0.5f, Effect(Data.Role, SkillEffect.Stamina) / 100));

    /// <summary>Vida que recupera al pasar un piso normal (más con las habilidades de heridas).</summary>
    public float TowerRest => TowerCatalog.RestHp + (Math.Min(80, Effect(Data.Role, SkillEffect.Mend)) / 100 * 0.12f);

    /// <summary>Empieza una subida por un tramo abierto (gasta una de las del día).</summary>
    public bool TowerStart(int zone = 0)
    {
        zone = Math.Clamp(zone, 0, TowerFoes.Zones.Length - 1);
        if (Data.Tower != null || TowerRunsLeft <= 0 || TowerCantClimb() != null || !TowerOpen(zone))
            return false;
        Data.TowerRunsToday++;
        var floor = (zone * 10) + 1;
        Data.Tower = new TowerRun { Floor = floor, Start = floor, Seed = rng.Next(1, int.MaxValue), Potions = TowerPotions };
        Battle = null;
        TowerFloor = null;
        TowerLast = null;
        sim.Touch();
        return true;
    }

    /// <summary>El moogle listo para pelear en un piso, con las estadísticas de su ficha.</summary>
    public Fighter TowerFighter(int floor)
    {
        var role = Data.Role;
        var spec = Spec(role);
        var s = Stats();
        var level = TowerCatalog.LevelOf(floor);
        var own = TowerMath.Ref(role, level);
        var tune = TowerMath.Tune(role, spec);
        var main = Math.Max(s.Atk, s.Mag);

        // La forma adulta, las habilidades de «ganar» y las heridas cuentan igual que en las aventuras.
        var force = TowerMath.Force(level) * main / own.Main * tune.Force;
        force *= (1 + FormBonus(role)) * (1 + (Effect(role, SkillEffect.Win) * 0.011f)) * (1 - (0.05f * Data.Injury));

        // Cuanta más defensa frente a la normal de un aventurero, menos le quitan.
        var plain = TowerMath.Ref(Role.Melee, level).Def;
        var armor = Math.Clamp(2 * plain / (plain + s.Def), 0.45f, 1.6f) * tune.Taken;
        var luck = s.Luck / Math.Max(1, 2 + (0.6f * level));
        return new Fighter
        {
            MaxHp = Math.Max(10, s.Hp),
            Hp = Math.Max(10, s.Hp),
            Force = Math.Max(3, force),
            Armor = armor,
            Ward = armor,
            Crit = Math.Clamp(0.05f + (0.07f * luck), 0.05f, 0.3f),
            Dodge = Math.Clamp(0.02f + (0.03f * luck), 0.02f, 0.14f),
        };
    }

    /// <summary>Entra a pelear en el piso que toca. Devuelve el combate (o null si no puede).</summary>
    public TowerBattle? TowerFight()
    {
        if (Data.Tower is not { } run || TowerCantClimb() != null)
            return null;
        if (Battle is { Over: false })
            return Battle;

        var floor = run.Floor;
        var ids = TowerCatalog.FoesOf(run.Seed, floor);
        sim.Pet.Energy = Math.Max(0, sim.Pet.Energy - TowerEnergy);
        sim.Pet.Hunger = Math.Max(0, sim.Pet.Hunger - 0.7f);
        var me = TowerFighter(floor);
        me.Hp = Math.Clamp((int)MathF.Ceiling(me.MaxHp * run.Hp), 1, me.MaxHp);
        Data.BestiarySeen ??= new();
        foreach (var id in ids.Where(i => TowerFoes.Boss(i) == null))
            Data.BestiarySeen.Add(id);
        TowerFloor = null;
        Battle = new TowerBattle(
            rng,
            floor,
            me,
            ids.Select(i => TowerMath.Enemy(i, floor, ids.Count)).ToList(),
            Known(Data.Role),
            CombatSkills.LimitOf(Data.Role, Spec(Data.Role)),
            run.Mana,
            run.Gauge,
            TowerMath.Ref(Data.Role, TowerCatalog.LevelOf(floor)).Hp)
        {
            RescueChance = Math.Min(0.4f, Effect(Data.Role, SkillEffect.Rescue) / 100),
            SelfCure = Math.Min(0.6f, Effect(Data.Role, SkillEffect.Heal) / 100),
            Grit = Math.Max(0, (int)Effect(Data.Role, SkillEffect.Grit) - run.GritUsed),
            Potions = run.Potions,
            Ethers = run.Ethers,
        };
        sim.Touch();
        return Battle;
    }

    /// <summary>
    /// Cuando acaba el combate: si ha ganado, reparte el premio del piso y lo prepara para el siguiente; si ha caído, termina la subida.
    /// Hay que llamarlo nada más acabar, antes de enseñar nada, para que no se pierda si se cierra el juego.
    /// </summary>
    public TowerFloorResult? TowerSettle()
    {
        if (Data.Tower is not { } run || Battle is not { Over: true } b)
            return null;
        Battle = null;
        var floor = b.Floor;
        var kind = TowerCatalog.KindOf(floor);
        if (!b.Won)
        {
            TowerFloor = new TowerFloorResult(floor, false, kind);
            FinishTower(false);
            return TowerFloor;
        }

        // Lo que le queda pasa al piso siguiente.
        var chest = kind == FloorKind.Guard;
        run.GritUsed = Math.Max(run.GritUsed, (int)Effect(Data.Role, SkillEffect.Grit) - b.Grit);
        run.Hp = Math.Min(1, (b.Me.Hp / (float)b.Me.MaxHp) + (chest ? TowerCatalog.ChestRestHp : TowerRest));
        run.Mana = Math.Min(CombatSkills.MaxMana, b.Mana + (chest ? TowerCatalog.ChestRestMana : TowerCatalog.RestMana));
        run.Gauge = b.Gauge;
        run.Potions = b.Potions;
        run.Ethers = b.Ethers;

        Data.Bestiary ??= new();
        foreach (var f in b.Foes.Where(f => !f.Boss))
            Data.Bestiary[f.Kind] = Data.Bestiary.GetValueOrDefault(f.Kind) + 1;
        Data.WinsTotal++;
        Data.TowerBosses ??= new();
        var first = kind == FloorKind.Boss && !Data.TowerBosses.Contains(floor);
        var place = TowerCatalog.PlaceOf(floor);
        var luck = Stats().Luck;
        rareBoost = 1 + (Effect(Data.Role, SkillEffect.Rare) / 100);
        var nuts = TowerCatalog.NutsFor(floor) + b.Stolen;
        var stamps = 0;
        string? treasure = null;
        GearItem? gear = null;
        string? seed = null;
        switch (kind)
        {
            case FloorKind.Guard:
                treasure = RollTreasure(place, luck);
                if (rng.NextDouble() < 0.35)
                    gear = RollLoot(place, luck);
                else if (rng.NextDouble() < 0.4)
                    seed = RollSeed(place);
                break;
            case FloorKind.Boss when first:
                // El gran cofre del jefe, solo la primera vez.
                var prize = TowerCatalog.FirstKill(floor);
                nuts += prize.Nuts;
                stamps = prize.Stamps;
                treasure = AdventureCatalog.Treasures.First(t => t.Place == place.Id && t.Rarity == Rarity.Epic).Id;
                gear = TowerPrize(floor);
                break;
            case FloorKind.Boss:
                rareBoost *= 1.6f;
                treasure = RollTreasure(place, luck);
                if (rng.NextDouble() < 0.6)
                    gear = RollLoot(place, luck);
                seed = RollSeed(place);
                break;
            default:
                // De vez en cuando, algo por el suelo (más con las habilidades de encontrar cosas).
                if (rng.NextDouble() < 0.05 * (1 + (Effect(Data.Role, SkillEffect.Loot) / 100)))
                    treasure = RollTreasure(place, luck);
                break;
        }

        // Para el tractor de la granja, si ya está abierta.
        var piece = kind == FloorKind.Normal ? null : sim.Farm.TowerPiece(kind == FloorKind.Boss, first);

        // El equipo, las semillas y los sellos se guardan al momento; las nueces y los tesoros, al vencer al jefe o al retirarse.
        var full = gear != null && Data.Bag.Count >= AdventureCatalog.BagSize;
        if (full)
            gear = null;
        if (gear != null)
            Data.Bag.Add(gear);
        if (seed != null)
            sim.Garden.Data.Seeds[seed] = SeedCount(seed) + 1;
        if (stamps > 0)
            sim.AddStamps(stamps);
        run.Nuts += nuts;
        if (treasure != null)
            run.Treasures.Add(treasure);

        var before = Level(Data.Role);
        var xp = (int)(TowerCatalog.XpFor(floor) * (1 + FormBonus(Data.Role) + (Effect(Data.Role, SkillEffect.Xp) / 100)));
        Data.Xp[Data.Role] = Math.Min(AdventureCatalog.XpFor(AdventureCatalog.MaxLevel), Data.Xp.GetValueOrDefault(Data.Role) + xp);
        run.Xp += xp;

        EnsureTowerDay();
        Data.TowerWeekBest = Math.Max(Data.TowerWeekBest, floor);
        Data.TowerBest = Math.Max(Data.TowerBest, floor);
        var top = floor >= TowerCatalog.Floors;
        TowerFloor = new TowerFloorResult(floor, true, kind)
        {
            Nuts = nuts, Xp = xp, LevelsUp = Level(Data.Role) - before, Stamps = stamps, Treasure = treasure, Gear = gear, Seed = seed, Piece = piece, First = first, BagFull = full, Top = top,
        };
        if (kind == FloorKind.Boss)
        {
            Data.TowerBosses.Add(floor);
            BankTower(run);
            (run.Hp, run.Mana) = (1, CombatSkills.MaxMana);
            run.Potions = Math.Max(run.Potions, Math.Min(TowerPotions, run.Potions + 1));
            run.Ethers = Math.Max(run.Ethers, TowerCatalog.StartEthers);
        }

        run.Floor = floor + 1;
        if (top)
            FinishTower(true);
        sim.Touch();
        return TowerFloor;
    }

    /// <summary>La pieza épica del gran cofre: de su rol y su especialización, del nivel del piso (o del suyo, si es más alto).</summary>
    private GearItem TowerPrize(int floor)
    {
        var spec = Spec(Data.Role);
        var slot = (floor / 10 % 3) switch { 1 => GearSlot.Weapon, 2 => GearSlot.Body, _ => GearSlot.Head };
        var magic = Data.Role is Role.Healer or Role.Caster;
        var family = slot switch
        {
            GearSlot.Weapon => (AdventureCatalog.Bases.FirstOrDefault(b => b.Family == null && b.Spec != null && b.Spec == spec)
                ?? AdventureCatalog.Bases.First(b => b.Family == null && b.Role == Data.Role && b.Spec == null)).Id,
            GearSlot.Body => magic ? "robe" : Data.Role == Role.Tank ? "plate" : "leather",
            _ => magic ? "circlet" : Data.Role == Role.Tank ? "helm" : "hood",
        };
        var looks = AdventureCatalog.Bases.Where(x => x.FamilyId == family).ToArray();
        var level = Math.Clamp(Math.Max(TowerCatalog.LevelOf(floor) + 2, Level(Data.Role)), 1, AdventureCatalog.MaxLevel);
        return AdventureCatalog.MakeGear(rng, looks[rng.Next(looks.Length)], level, Rarity.Epic);
    }

    /// <summary>Se retira entre piso y piso con todo lo ganado.</summary>
    public void TowerLeave()
    {
        if (Battle is { Over: false })
            return;
        FinishTower(true);
    }

    /// <summary>Se rinde en mitad de un combate: cuenta como caer.</summary>
    public void TowerSurrender()
    {
        if (Data.Tower is not { } run || Battle == null)
            return;
        TowerFloor = new TowerFloorResult(run.Floor, false, TowerCatalog.KindOf(run.Floor));
        FinishTower(false);
    }

    /// <summary>Lo ganado queda a salvo.</summary>
    private void BankTower(TowerRun run)
    {
        if (run.Nuts > 0)
            sim.AddNuts(run.Nuts, quiet: true);
        foreach (var t in run.Treasures)
        {
            Data.Treasures[t] = TreasureCount(t) + 1;
            Data.TreasuresSeen.Add(t);
            Data.TreasuresFound++;
        }

        run.SafeNuts += run.Nuts;
        run.SafeTreasures.AddRange(run.Treasures);
        run.Nuts = 0;
        run.Treasures = new();
    }

    /// <summary>Termina la subida. Si cae, pierde la mitad de las nueces y los tesoros que llevaba desde el último jefe.</summary>
    private void FinishTower(bool retreat)
    {
        if (Data.Tower is not { } run)
            return;
        var (lostNuts, lostTreasures) = (0, 0);
        if (!retreat)
        {
            lostNuts = run.Nuts - (run.Nuts / 2);
            lostTreasures = run.Treasures.Count;
            run.Nuts /= 2;
            run.Treasures = new();
        }

        BankTower(run);
        TowerLast = new TowerSummary(run.Start, run.Floor - 1, run.SafeNuts, run.SafeTreasures.ToList(), run.Xp, !retreat, lostNuts, lostTreasures);
        Data.Tower = null;
        Battle = null;
        sim.Touch();
    }

    /// <summary>Premio semanal de un piso ya superado esta semana y sin recoger.</summary>
    public bool CanClaimTowerWeek(int floor) => TowerWeekBest >= floor && !(Data.TowerWeekClaimed?.Contains(floor) ?? false);

    public bool ClaimTowerWeek(int floor)
    {
        if (!CanClaimTowerWeek(floor) || TowerCatalog.Weekly.FirstOrDefault(w => w.Floor == floor) is not { Floor: > 0 } w)
            return false;
        Data.TowerWeekClaimed ??= new();
        Data.TowerWeekClaimed.Add(floor);
        sim.AddNuts(w.Nuts, quiet: true);
        sim.AddStamps(w.Stamps);
        sim.Touch();
        return true;
    }
}
