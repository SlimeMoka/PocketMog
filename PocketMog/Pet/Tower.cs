using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace PocketMog.Pet;

/// <summary>Una subida a la torre en curso: el piso al que va y lo que lleva ganado (se pierde la mitad si cae).</summary>
public sealed class TowerRun
{
    /// <summary>Piso que le toca pelear ahora (empieza en el 1).</summary>
    public int Floor { get; set; } = 1;

    public int Nuts { get; set; }

    public List<string> Treasures { get; set; } = new();

    /// <summary>Lo que pasó en el último piso, para enseñarlo ("win", "lose").</summary>
    public string? Last { get; set; }

    public string? LastEnemy { get; set; }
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
}

public static class TowerCatalog
{
    /// <summary>Subidas al día.</summary>
    public const int RunsPerDay = 3;

    /// <summary>Energía que gasta cada piso.</summary>
    public const float FloorEnergy = 3;

    /// <summary>Premios de la semana: piso superado, nueces y sellos.</summary>
    public static readonly (int Floor, int Nuts, int Stamps)[] Weekly = { (5, 80, 2), (10, 180, 4), (20, 400, 8), (30, 800, 12) };

    /// <summary>Nivel de los enemigos de un piso: sube 1,6 niveles por piso (el 30 es como el nivel 49).</summary>
    public static int LevelOf(int floor) => 1 + (int)Math.Round(floor * 1.6);

    /// <summary>Sitio del que salen los enemigos y los tesoros de un piso: el más difícil que no pase de su nivel.</summary>
    public static PlaceDef PlaceOf(int floor)
    {
        var level = LevelOf(floor);
        return AdventureCatalog.Places.Where(p => p.Level <= level).OrderByDescending(p => p.Level).FirstOrDefault() ?? AdventureCatalog.Places[0];
    }

    /// <summary>Nueces que da superar un piso.</summary>
    public static int NutsFor(int floor) => 4 + (floor * 3);

    /// <summary>Cada 5 pisos hay un cofre con un tesoro.</summary>
    public static bool Chest(int floor) => floor % 5 == 0;

    /// <summary>La semana de un momento: el lunes de su día de juego (cambia a las 15:00 UTC del lunes).</summary>
    public static string WeekOf(DateTime utc)
    {
        var day = DateTime.ParseExact(DailyCatalog.GameDay(utc), "yyyy-MM-dd", CultureInfo.InvariantCulture);
        var monday = day.AddDays(-(((int)day.DayOfWeek + 6) % 7));
        return monday.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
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

    /// <summary>Empieza una subida (gasta una de las del día).</summary>
    public bool TowerStart()
    {
        if (Data.Tower != null || TowerRunsLeft <= 0 || TowerCantClimb() != null)
            return false;
        Data.TowerRunsToday++;
        Data.Tower = new TowerRun();
        sim.Touch();
        return true;
    }

    /// <summary>Probabilidad de ganar el piso que toca.</summary>
    public float TowerChance(int floor)
    {
        var place = TowerCatalog.PlaceOf(floor);
        return WinChance(new PlaceDef("tower", TowerCatalog.LevelOf(floor), place.Enemies));
    }

    /// <summary>
    /// Pelea el piso que toca: si gana, suma su premio (y el cofre cada 5 pisos) y pasa al siguiente;
    /// si pierde, la subida se acaba y solo conserva la mitad de las nueces (los tesoros, no).
    /// Devuelve true si ha ganado.
    /// </summary>
    public bool TowerFight()
    {
        if (Data.Tower is not { } run || TowerCantClimb() != null)
            return false;

        var floor = run.Floor;
        var place = TowerCatalog.PlaceOf(floor);
        var enemy = place.Enemies[rng.Next(place.Enemies.Length)];
        var won = rng.NextDouble() < TowerChance(floor);
        sim.Pet.Energy = Math.Max(0, sim.Pet.Energy - TowerCatalog.FloorEnergy);
        sim.Pet.Hunger = Math.Max(0, sim.Pet.Hunger - 1);
        run.LastEnemy = enemy;
        Data.BestiarySeen ??= new();
        Data.BestiarySeen.Add(enemy);
        if (!won)
        {
            run.Last = "lose";
            FinishTower(false);
            return false;
        }

        Data.Bestiary ??= new();
        Data.Bestiary[enemy] = Data.Bestiary.GetValueOrDefault(enemy) + 1;
        Data.WinsTotal++;
        run.Last = "win";
        run.Nuts += TowerCatalog.NutsFor(floor);
        if (TowerCatalog.Chest(floor))
        {
            rareBoost = 1 + (Effect(Data.Role, SkillEffect.Rare) / 100);
            run.Treasures.Add(RollTreasure(place, Stats().Luck));
        }

        Data.TowerWeekBest = Math.Max(Data.TowerWeekBest, floor);
        Data.TowerBest = Math.Max(Data.TowerBest, floor);
        run.Floor++;
        sim.Touch();
        return true;
    }

    /// <summary>Se retira con todo lo ganado.</summary>
    public void TowerLeave() => FinishTower(true);

    /// <summary>Lo que se lleva al terminar: todo si se retira, la mitad de las nueces si cae.</summary>
    public (int Nuts, List<string> Treasures) TowerLoot(bool retreat) =>
        Data.Tower is not { } run ? (0, new()) : retreat ? (run.Nuts, run.Treasures) : (run.Nuts / 2, new());

    /// <summary>Resultado de la última subida, para enseñarlo.</summary>
    public (int Floor, int Nuts, List<string> Treasures, bool Fell)? TowerLast { get; private set; }

    private void FinishTower(bool retreat)
    {
        if (Data.Tower is not { } run)
            return;
        var (nuts, treasures) = TowerLoot(retreat);
        if (nuts > 0)
            sim.AddNuts(nuts, quiet: true);
        foreach (var t in treasures)
        {
            Data.Treasures[t] = TreasureCount(t) + 1;
            Data.TreasuresSeen.Add(t);
            Data.TreasuresFound++;
        }

        TowerLast = (run.Floor - 1, nuts, treasures.ToList(), !retreat);
        Data.Tower = null;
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
