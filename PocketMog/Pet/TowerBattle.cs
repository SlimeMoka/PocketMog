using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

/// <summary>Un estado puesto en alguien.</summary>
public sealed class Mark
{
    public Ailment Kind;
    public int Turns;
    public float Value;

    /// <summary>Recién puesto: no se gasta hasta el turno siguiente.</summary>
    public bool Fresh;
}

/// <summary>Alguien que pelea: el moogle o una criatura.</summary>
public sealed class Fighter
{
    /// <summary>Criatura o jefe (en el moogle, vacío).</summary>
    public string Kind = string.Empty;

    public bool Boss;

    /// <summary>Guardián de un piso con cofre: más grande y más fuerte.</summary>
    public bool Elite;

    public int MaxHp;
    public int Hp;

    /// <summary>Lo que hace un golpe suyo normal, ya con su nivel.</summary>
    public float Force;

    /// <summary>Daño que recibe de golpes y de hechizos (1 = normal).</summary>
    public float Armor = 1;
    public float Ward = 1;

    public float Crit;
    public float Dodge;

    public Element[] Weak = Array.Empty<Element>();
    public Element[] Resist = Array.Empty<Element>();
    public string[] Moves = Array.Empty<string>();

    public List<Mark> Marks { get; } = new();

    /// <summary>Lo que va a hacer en su próximo turno (las criaturas lo enseñan si lo están preparando).</summary>
    public string? Next;

    /// <summary>Ya ha gastado el turno de prepararse.</summary>
    public bool Charged;

    /// <summary>Un jefe con la mitad de la vida: cambia de táctica.</summary>
    public bool Raging;

    public int Step;

    public bool Alive => Hp > 0;

    public bool Has(Ailment a) => Marks.Any(m => m.Kind == a);

    public float Sum(Ailment a) => Marks.Where(m => m.Kind == a).Sum(m => m.Value);
}

public enum BeatKind
{
    /// <summary>Alguien usa una habilidad o un movimiento (Id).</summary>
    Act,
    Hit,
    Miss,
    Heal,

    /// <summary>Le entra un estado.</summary>
    Mark,

    /// <summary>El jefe es inmune o la criatura lo resiste.</summary>
    Shrug,

    /// <summary>El escudo se lleva el golpe.</summary>
    Block,

    /// <summary>Daño de veneno o quemadura.</summary>
    Tick,
    Down,

    /// <summary>Prepara un golpe enorme.</summary>
    Windup,

    /// <summary>Pierde el turno.</summary>
    Skip,

    /// <summary>El jefe se enfada.</summary>
    Rage,

    /// <summary>Aguanta de pie con 1 de vida.</summary>
    Endure,
    Mana,
    Steal,
    Win,
    Lose,
}

/// <summary>Una cosa que pasa en el combate, para enseñarla. Quién: -1 es el moogle; 0, 1 y 2, las criaturas.</summary>
public readonly record struct Beat(BeatKind Kind, int Who, string Id = "", int Amount = 0, int Target = -1, bool Crit = false, int Match = 0, int HpAfter = 0, Ailment Mark = default, int Hit = 0);

public enum Command
{
    Attack,
    Skill,
    Defend,
    Potion,
    Ether,
}

/// <summary>
/// Un combate por turnos: el moogle contra una, dos o tres criaturas. Solo reglas, sin dibujos: cada orden devuelve la lista de lo que pasa.
/// </summary>
public sealed class TowerBattle
{
    /// <summary>PM que recupera cada turno, y los que da el ataque normal.</summary>
    public const int ManaTurn = 7;
    public const int ManaAttack = 8;
    public const int ManaDefend = 14;

    /// <summary>Turno a partir del cual las criaturas pegan cada vez más: así ningún combate es eterno.</summary>
    public const int Patience = 20;

    public const float PotionHeal = 0.4f;
    public const int EtherMana = 60;

    private readonly Random rng;
    private readonly float ownHpRef;
    private bool defending;

    public TowerBattle(Random rng, int floor, Fighter me, List<Fighter> foes, List<(CombatSkill Skill, float Boost)> skills, CombatSkill limit, int mana, float gauge, float hpRef)
    {
        this.rng = rng;
        Floor = floor;
        Me = me;
        Foes = foes;
        Skills = skills;
        LimitSkill = limit;
        Mana = mana;
        Gauge = gauge;
        ownHpRef = hpRef;
        foreach (var f in foes)
            Plan(f);
    }

    public int Floor { get; }

    public Fighter Me { get; }

    public List<Fighter> Foes { get; }

    public List<(CombatSkill Skill, float Boost)> Skills { get; }

    public CombatSkill LimitSkill { get; }

    public int Mana { get; private set; }

    /// <summary>Medidor del Límite, de 0 a 1.</summary>
    public float Gauge { get; private set; }

    public int Potions { get; set; }

    public int Ethers { get; set; }

    /// <summary>Nueces robadas a las criaturas.</summary>
    public int Stolen { get; private set; }

    public int Turn { get; private set; } = 1;

    public bool Won { get; private set; }

    public bool Lost { get; private set; }

    public bool Over => Won || Lost;

    /// <summary>Habilidades que se salvan del árbol: probabilidad de aguantar en pie, de curarse solo... (0 a 1).</summary>
    public float RescueChance { get; init; }

    public float SelfCure { get; init; }

    /// <summary>Golpes que aguanta en pie esta subida (se gastan).</summary>
    public int Grit { get; set; }

    /// <summary>Turnos que le faltan a cada habilidad.</summary>
    public Dictionary<string, int> Waits { get; } = new();

    public Fighter At(int who) => who < 0 ? Me : Foes[who];

    /// <summary>Por qué no se puede usar (null = sí).</summary>
    public string? Cant(CombatSkill s)
    {
        if (Over)
            return "battle.over";
        if (s.Limit)
            return Gauge >= 1 ? null : "battle.no_limit";
        if (Waits.GetValueOrDefault(s.Id) > 0)
            return Waits[s.Id] > 50 ? "battle.once" : "battle.wait";
        return Mana < s.Cost ? "battle.no_mana" : null;
    }

    /// <summary>La primera criatura en pie (o la pedida, si lo está).</summary>
    public int Aim(int wanted) => wanted >= 0 && wanted < Foes.Count && Foes[wanted].Alive ? wanted : Foes.FindIndex(f => f.Alive);

    /// <summary>Da una orden y juega el turno entero (salvo las rápidas, que no lo gastan).</summary>
    public List<Beat> Do(Command command, CombatSkill? skill = null, int target = 0)
    {
        var log = new List<Beat>();
        if (Over || (command == Command.Skill && (skill == null || Cant(skill) != null)))
            return log;
        if ((command == Command.Potion && Potions <= 0) || (command == Command.Ether && Ethers <= 0))
            return log;
        target = Aim(target);
        defending = false;
        var quick = false;
        switch (command)
        {
            case Command.Attack:
                log.Add(new Beat(BeatKind.Act, -1, "attack", Target: target));
                Strike(log, -1, target, 1, Element.None, Physical, 0);
                AddMana(ManaAttack);
                break;
            case Command.Defend:
                log.Add(new Beat(BeatKind.Act, -1, "defend"));
                defending = true;
                AddMana(ManaDefend);
                Fill(0.06f);
                break;
            case Command.Potion:
                Potions--;
                log.Add(new Beat(BeatKind.Act, -1, "potion"));
                Cure(log, -1, PotionHeal);
                quick = true;
                break;
            case Command.Ether:
                Ethers--;
                log.Add(new Beat(BeatKind.Act, -1, "ether"));
                AddMana(EtherMana);
                log.Add(new Beat(BeatKind.Mana, -1, Amount: EtherMana));
                quick = true;
                break;
            default:
                quick = Use(log, skill!, target);
                break;
        }

        if (CheckEnd(log) || quick)
            return log;

        // El ayudante pega después de él.
        if (Me.Marks.FirstOrDefault(m => m.Kind == Ailment.Ally) is { } ally && Aim(target) is var t and >= 0)
        {
            log.Add(new Beat(BeatKind.Act, -1, "ally", Target: t));
            Strike(log, -1, t, ally.Value, Element.None, Magical, 0, quiet: true);
            if (CheckEnd(log))
                return log;
        }

        EndTurn(log, -1);
        for (var i = 0; i < Foes.Count && !CheckEnd(log); i++)
        {
            if (Foes[i].Alive)
                FoeTurn(log, i);
        }

        if (CheckEnd(log))
            return log;
        Turn++;
        AddMana(ManaTurn);
        foreach (var k in Waits.Keys.ToList())
            Waits[k]--;

        // Con la vida baja, a veces se cura solo.
        if (Me.Hp < Me.MaxHp * 0.4f && rng.NextDouble() < SelfCure * 0.5f)
        {
            log.Add(new Beat(BeatKind.Act, -1, "selfcure"));
            Cure(log, -1, 0.1f);
        }

        // Aturdido: pierde su turno y vuelven a pegar las criaturas.
        if (Me.Has(Ailment.Stun))
        {
            Me.Marks.RemoveAll(m => m.Kind == Ailment.Stun);
            log.Add(new Beat(BeatKind.Skip, -1));
            for (var i = 0; i < Foes.Count && !CheckEnd(log); i++)
            {
                if (Foes[i].Alive)
                    FoeTurn(log, i);
            }

            if (!CheckEnd(log))
                EndTurn(log, -1);
            CheckEnd(log);
        }

        return log;
    }

    private const int Physical = 0;
    private const int Magical = 1;

    private bool Use(List<Beat> log, CombatSkill s, int target)
    {
        var boost = Skills.Where(k => k.Skill.Id == s.Id).Select(k => k.Boost).DefaultIfEmpty(1).First();
        if (s.Limit)
            Gauge = 0;
        else
            Mana -= s.Cost;
        if (s.Wait > 0)
            Waits[s.Id] = s.Wait + (s.Quick ? 0 : 1);
        log.Add(new Beat(BeatKind.Act, -1, s.Id, Target: s.Hurts ? target : -1));

        var dealt = 0;
        if (s.Hurts)
        {
            var kind = s.Magic ? Magical : Physical;
            if (s.Reach == Reach.All)
            {
                for (var h = 0; h < s.Hits; h++)
                {
                    for (var i = 0; i < Foes.Count; i++)
                    {
                        if (Foes[i].Alive)
                            dealt += Strike(log, -1, i, s.Power * boost, s.Element, kind, h, s);
                    }
                }
            }
            else
            {
                for (var h = 0; h < s.Hits; h++)
                {
                    var at = target;
                    if (s.Reach == Reach.Scatter)
                    {
                        var alive = Enumerable.Range(0, Foes.Count).Where(i => Foes[i].Alive).ToList();
                        at = alive.Count == 0 ? -1 : alive[rng.Next(alive.Count)];
                    }

                    if (at < 0 || !Foes[at].Alive)
                        break;
                    dealt += Strike(log, -1, at, s.Power * boost, s.Element, kind, h, s);
                }
            }

            foreach (var a in s.Affixes.Where(a => a.Bad))
            {
                for (var i = 0; i < Foes.Count; i++)
                {
                    if (Foes[i].Alive && (s.Reach == Reach.All || i == target))
                        Put(log, i, a, boost, Me.Force);
                }
            }

            if (s.Steal)
            {
                var nuts = 1 + (Floor / 12) + rng.Next(3);
                Stolen += nuts;
                log.Add(new Beat(BeatKind.Steal, -1, Amount: nuts));
            }
        }

        if (s.Cleanse)
            Me.Marks.RemoveAll(m => m.Kind <= Ailment.Frail);
        if (s.Heal > 0)
            Cure(log, -1, s.Heal * boost);
        if (s.Drain > 0 && dealt > 0)
            CureBy(log, -1, dealt * s.Drain * DrainScale);
        if (s.Mana > 0)
        {
            AddMana(s.Mana);
            log.Add(new Beat(BeatKind.Mana, -1, Amount: s.Mana));
        }

        var good = s.Affixes.Where(a => !a.Bad).ToList();
        if (s.OneOf && good.Count > 0)
            good = new List<Affix> { good[rng.Next(good.Count)] };
        foreach (var a in good)
            Put(log, -1, a, boost, Me.Force);
        return s.Quick;
    }

    /// <summary>El daño y la vida del moogle no van a la misma escala: un ataque normal suyo quita más o menos lo que un cuarto de criatura.</summary>
    private float DrainScale => ownHpRef * 0.085f / Math.Max(1, Me.Force);

    /// <summary>Un golpe de uno a otro. Devuelve el daño que ha hecho.</summary>
    private int Strike(List<Beat> log, int from, int to, float power, Element element, int kind, int hit, CombatSkill? s = null, bool quiet = false)
    {
        var a = At(from);
        var b = At(to);
        if (!b.Alive)
            return 0;

        // Falla por la ceguera o porque el otro esquiva.
        var miss = a.Sum(Ailment.Blind);
        var dodge = b.Dodge + b.Sum(Ailment.Evade);
        if (rng.NextDouble() < miss || rng.NextDouble() < Math.Min(0.6, dodge))
        {
            log.Add(new Beat(BeatKind.Miss, from, Target: to, Hit: hit, HpAfter: b.Hp));
            return 0;
        }

        var match = element == Element.None ? 0 : b.Weak.Contains(element) ? 1 : b.Resist.Contains(element) ? -1 : 0;
        var crit = !quiet && ((s?.SureCrit ?? false) || rng.NextDouble() < Math.Min(0.75, a.Crit + a.Sum(Ailment.Keen)));
        var k = s?.Wild == true ? 0.55f + ((float)rng.NextDouble() * 1.05f) : 0.93f + ((float)rng.NextDouble() * 0.14f);
        var dmg = a.Force * power * k;
        dmg *= 1 + a.Sum(Ailment.Might) - a.Sum(Ailment.Weak);
        dmg *= kind == Magical ? b.Ward : b.Armor;
        dmg *= match > 0 ? 1.3f : match < 0 ? 0.75f : 1;
        dmg *= crit ? 1.5f : 1;
        if (s?.Finisher == true && b.Hp < b.MaxHp * 0.35f)
            dmg *= 1.8f;
        dmg *= 1 + b.Sum(Ailment.Frail);
        dmg *= 1 - Math.Min(0.7f, b.Sum(Ailment.Guard));
        if (to < 0 && defending)
            dmg *= 0.45f;

        // Si se alarga demasiado, las criaturas pierden la paciencia y pegan cada vez más fuerte.
        if (from >= 0 && Turn > Patience)
            dmg *= 1 + (0.06f * (Turn - Patience));
        var n = Math.Max(1, (int)MathF.Round(dmg));

        // El escudo se lleva lo que pueda.
        foreach (var m in b.Marks.Where(m => m.Kind == Ailment.Barrier).ToList())
        {
            var eat = Math.Min(n, (int)m.Value);
            m.Value -= eat;
            n -= eat;
            if (eat > 0)
                log.Add(new Beat(BeatKind.Block, from, Target: to, Amount: eat, Hit: hit, HpAfter: b.Hp));
            if (m.Value < 1)
                b.Marks.Remove(m);
        }

        if (n > 0)
            Hurt(log, from, to, n, crit, match, hit, BeatKind.Hit);
        if (from < 0)
            Fill(0.05f * power);
        else
            Fill(0.45f * n / Math.Max(1, Me.MaxHp));

        // Devuelve el golpe.
        if (to < 0 && b.Alive && b.Sum(Ailment.Counter) is > 0 and var back && a.Alive && hit == 0)
        {
            var r = Math.Max(1, (int)(b.Force * back));
            Hurt(log, to, from, r, false, 0, hit, BeatKind.Hit);
        }

        return n;
    }

    private void Hurt(List<Beat> log, int from, int to, int n, bool crit, int match, int hit, BeatKind kind)
    {
        var b = At(to);
        var after = b.Hp - n;
        if (after <= 0 && to < 0)
        {
            // Una habilidad, su aguante o la suerte pueden dejarlo en pie.
            if (b.Marks.FirstOrDefault(m => m.Kind == Ailment.Endure) is { } e)
            {
                b.Marks.Remove(e);
                after = Math.Max(1, b.MaxHp / 6);
            }
            else if (Grit > 0)
            {
                Grit--;
                after = Math.Max(1, b.MaxHp / 10);
            }
            else if (rng.NextDouble() < RescueChance)
            {
                after = Math.Max(1, b.MaxHp / 10);
            }

            if (after > 0)
            {
                b.Hp = after;
                log.Add(new Beat(kind, from, Target: to, Amount: n, Crit: crit, Match: match, Hit: hit, HpAfter: after));
                log.Add(new Beat(BeatKind.Endure, to, HpAfter: after));
                return;
            }
        }

        b.Hp = Math.Max(0, after);
        log.Add(new Beat(kind, from, Target: to, Amount: n, Crit: crit, Match: match, Hit: hit, HpAfter: b.Hp));
        if (b.Hp == 0)
            log.Add(new Beat(BeatKind.Down, to));
    }

    private void Cure(List<Beat> log, int who, float part) => CureBy(log, who, At(who).MaxHp * part);

    private void CureBy(List<Beat> log, int who, float n)
    {
        var f = At(who);
        var add = Math.Min(f.MaxHp - f.Hp, Math.Max(1, (int)MathF.Round(n)));
        f.Hp += add;
        log.Add(new Beat(BeatKind.Heal, who, Amount: add, HpAfter: f.Hp));
    }

    private void Put(List<Beat> log, int who, Affix a, float boost, float force)
    {
        var f = At(who);
        var chance = a.Chance;

        // A los jefes casi nunca se les aturde, y los guardianes lo llevan mejor que el resto.
        if (a.Kind == Ailment.Stun)
            chance *= f.Boss ? 0.35f : f.Elite ? 0.6f : 1;
        if (a.Bad && rng.NextDouble() >= chance)
        {
            if (a.Kind == Ailment.Stun && who >= 0)
                return;
            log.Add(new Beat(BeatKind.Shrug, who, Mark: a.Kind));
            return;
        }

        var value = a.Kind switch
        {
            Ailment.Poison or Ailment.Burn => a.Value * force * (who < 0 ? 1 : boost),
            Ailment.Barrier => a.Value * f.MaxHp * boost,
            Ailment.Stun or Ailment.Endure => 1,
            _ => a.Value * (a.Bad ? 1 : 1 + ((boost - 1) * 0.6f)),
        };
        if (f.Marks.FirstOrDefault(m => m.Kind == a.Kind) is { } old)
        {
            old.Turns = Math.Max(old.Turns, a.Turns);
            old.Value = Math.Max(old.Value, value);
            old.Fresh = true;
        }
        else
        {
            f.Marks.Add(new Mark { Kind = a.Kind, Turns = a.Turns, Value = value, Fresh = true });
        }

        log.Add(new Beat(BeatKind.Mark, who, Mark: a.Kind, Amount: a.Turns));
    }

    /// <summary>Al acabar su turno: veneno, regeneración y un turno menos en cada estado.</summary>
    private void EndTurn(List<Beat> log, int who)
    {
        var f = At(who);
        if (!f.Alive)
            return;
        var regen = f.Sum(Ailment.Regen);
        if (regen > 0 && f.Hp < f.MaxHp)
            Cure(log, who, regen);
        foreach (var kind in new[] { Ailment.Poison, Ailment.Burn })
        {
            if (f.Alive && f.Sum(kind) is > 0 and var v)
                Hurt(log, who, who, Math.Max(1, (int)v), false, 0, 0, BeatKind.Tick);
        }

        foreach (var m in f.Marks.ToList())
        {
            // Lo que se pone uno mismo cuenta desde el turno en que lo usa; lo que le ponen, desde el suyo siguiente.
            if (m.Fresh && who >= 0)
            {
                m.Fresh = false;
                if (m.Kind > Ailment.Frail)
                    continue;
            }

            m.Fresh = false;
            if (m.Kind != Ailment.Stun && --m.Turns <= 0)
                f.Marks.Remove(m);
        }
    }

    private void FoeTurn(List<Beat> log, int i)
    {
        var f = Foes[i];
        if (f.Has(Ailment.Stun))
        {
            f.Marks.RemoveAll(m => m.Kind == Ailment.Stun);
            log.Add(new Beat(BeatKind.Skip, i));
            EndTurn(log, i);
            return;
        }

        if (f.Boss && !f.Raging && f.Hp <= f.MaxHp / 2 && !f.Charged)
        {
            f.Raging = true;
            f.Step = 0;
            f.Force *= 1.1f;
            log.Add(new Beat(BeatKind.Rage, i));
            Plan(f);
        }

        var move = TowerFoes.Move(f.Next ?? "hit");
        if (move.Windup && !f.Charged)
        {
            f.Charged = true;
            log.Add(new Beat(BeatKind.Windup, i, move.Id));
            EndTurn(log, i);
            return;
        }

        f.Charged = false;
        log.Add(new Beat(BeatKind.Act, i, move.Id));
        var dealt = 0;
        for (var h = 0; h < move.Hits && move.Power > 0 && Me.Alive && f.Alive; h++)
            dealt += Strike(log, i, -1, move.Power, Element.None, Physical, h);
        if (move.Heal > 0)
            Cure(log, i, move.Heal);
        if (move.Drain > 0 && dealt > 0 && f.Alive)
            CureBy(log, i, f.MaxHp * 0.06f * move.Drain);
        if (move.Affix is { } a && Me.Alive && f.Alive)
            Put(log, a.Bad ? -1 : i, a, 1, f.Force);
        EndTurn(log, i);
        if (f.Alive)
            Plan(f);
    }

    /// <summary>Decide lo próximo que hará: los jefes siguen su orden; las criaturas mezclan golpes y movimientos especiales.</summary>
    private void Plan(Fighter f)
    {
        if (f.Boss && TowerFoes.Boss(f.Kind) is { } boss)
        {
            var list = f.Raging ? boss.Rage : boss.First;
            f.Next = list[f.Step++ % list.Length];
            return;
        }

        var roll = rng.NextDouble();
        var pick = roll < 0.5 || f.Moves.Length == 0 ? "hit" : f.Moves[rng.Next(f.Moves.Length)];

        // Curarse con la vida entera o cubrirse dos veces no tiene sentido.
        if ((pick == "sap" && f.Hp > f.MaxHp * 0.8f) || (pick is "shell" or "roar" && f.Marks.Any(m => m.Kind is Ailment.Guard or Ailment.Might)))
            pick = "hit";
        f.Next = pick;
    }

    private void AddMana(int n) => Mana = Math.Clamp(Mana + n, 0, CombatSkills.MaxMana);

    private void Fill(float k) => Gauge = Math.Min(1, Gauge + k);

    private bool CheckEnd(List<Beat> log)
    {
        if (Over)
            return true;
        if (!Me.Alive)
        {
            Lost = true;
            log.Add(new Beat(BeatKind.Lose, -1));
        }
        else if (Foes.All(f => !f.Alive))
        {
            Won = true;
            log.Add(new Beat(BeatKind.Win, -1));
        }

        return Over;
    }
}

/// <summary>Lo que elegiría el moogle si peleara solo: el botón «Automático», y las pruebas de equilibrio.</summary>
public static class TowerAuto
{
    public static (Command Command, CombatSkill? Skill, int Target) Pick(TowerBattle b)
    {
        var me = b.Me;
        var hp = me.Hp / (float)me.MaxHp;
        var alive = Enumerable.Range(0, b.Foes.Count).Where(i => b.Foes[i].Alive).ToList();
        var danger = alive.Any(i => b.Foes[i].Charged);
        var target = alive.OrderBy(i => b.Foes[i].Hp * (b.Foes[i].Charged ? 0.6f : 1)).First();
        var big = alive.Any(i => b.Foes[i].Boss || b.Foes[i].Elite);
        var left = alive.Sum(i => b.Foes[i].Hp) / me.Force;

        if (hp < 0.32f && b.Potions > 0)
            return (Command.Potion, null, target);

        CombatSkill? best = null;
        var bestScore = 0f;
        var bestAt = target;
        foreach (var (s, boost) in b.Skills.Append((b.LimitSkill, 1f)))
        {
            if (b.Cant(s) != null)
                continue;
            foreach (var at in s.Hurts && s.Reach == Reach.One ? alive : new List<int> { target })
            {
                var score = Worth(b, s, boost, at, alive, hp, danger, big, left);
                if (score > bestScore)
                    (best, bestScore, bestAt) = (s, score, at);
            }
        }

        var basic = Math.Min(1.0f, b.Foes[target].Hp / me.Force) + 0.3f;
        if (best != null && bestScore > basic)
            return (Command.Skill, best, bestAt);
        if (b.Mana < 25 && b.Ethers > 0 && big)
            return (Command.Ether, null, target);
        if (danger && hp < 0.6f)
            return (Command.Defend, null, target);
        return (Command.Attack, null, target);
    }

    private static float Worth(TowerBattle b, CombatSkill s, float boost, int at, List<int> alive, float hp, bool danger, bool big, float left)
    {
        var me = b.Me;
        var score = 0f;
        if (s.Hurts)
        {
            float One(int i, float hits)
            {
                var f = b.Foes[i];
                var p = s.Power * boost * hits * (s.Magic ? f.Ward : f.Armor) * (f.Weak.Contains(s.Element) ? 1.3f : f.Resist.Contains(s.Element) ? 0.75f : 1) * (s.SureCrit ? 1.4f : 1);
                if (s.Finisher && f.Hp < f.MaxHp * 0.35f)
                    p *= 1.8f;
                var need = f.Hp / me.Force;
                return Math.Min(p, need) + (p >= need ? 0.5f : 0);
            }

            score += s.Reach switch
            {
                Reach.All => alive.Sum(i => One(i, s.Hits)),
                Reach.Scatter => Math.Min(s.Power * boost * s.Hits, left),
                _ => One(at, s.Hits),
            };
            score += s.Drain * score * (1 - hp) * 1.4f;
            score += s.Affixes.Count(a => a.Bad) * (big ? 0.25f : 0.1f);
        }

        if (s.Heal > 0)
            score += Math.Min(1 - hp, s.Heal * boost) * (hp < 0.35f ? 9 : hp < 0.6f ? 5.5f : 1.5f);
        if (s.Mana > 0)
            score += Math.Min(100 - b.Mana, s.Mana) / 40f;
        var longer = Math.Clamp(left / 5, 0, 1.6f);
        foreach (var a in s.Affixes.Where(a => !a.Bad && !me.Has(a.Kind)))
        {
            score += a.Kind switch
            {
                Ailment.Might => a.Value * a.Turns * 1.3f * longer,
                Ailment.Keen => a.Value * a.Turns * 0.7f * longer,
                Ailment.Ally => a.Value * a.Turns * 1.1f * longer,
                Ailment.Guard => a.Value * a.Turns * 1.1f * longer * (danger ? 2 : 1),
                Ailment.Evade => a.Value * a.Turns * 1.1f * longer * (danger ? 2 : 1),
                Ailment.Counter => a.Value * a.Turns * 0.6f * longer,
                Ailment.Regen => a.Value * a.Turns * (hp < 0.8f ? 6 : 1.5f) * longer,
                Ailment.Barrier => a.Value * 5 * longer * (danger ? 1.6f : 1),
                Ailment.Endure => hp < 0.4f ? 1.6f : 0,
                _ => 0,
            } * (s.OneOf ? 0.3f : 1);
        }

        if (s.Quick)
            score = score > 0.55f ? score + 1.2f : 0;
        if (s.Limit)
            return left > 1.6f ? score + 0.6f : 0;

        // Lo caro se guarda si el combate está casi hecho.
        return score - (s.Cost * (big ? 0.008f : 0.014f));
    }
}
