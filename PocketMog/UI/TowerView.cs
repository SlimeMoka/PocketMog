using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.Pet;
using PocketMog.UI.Games;

namespace PocketMog.UI;

internal enum TowerStage
{
    /// <summary>Al pie de la torre, sin subir.</summary>
    Outside,

    /// <summary>En la puerta del piso, con las criaturas esperando.</summary>
    Room,
    Fight,

    /// <summary>Piso superado: cofre y a celebrarlo.</summary>
    Won,
}

/// <summary>Lo que hace falta saber para pintar la escena de la torre.</summary>
internal readonly record struct TowerShot(TowerStage Stage, int Floor, MogLook Look, Role Role, string? Spec, string? Weapon, Rarity WeaponRarity, IReadOnlyList<string> Foes, int Cleared, TowerFloorResult? Result);

/// <summary>
/// La escena de la torre. Los combates los decide <see cref="TowerBattle"/> de golpe; aquí se van enseñando, uno a uno,
/// los pasos que devuelve: quién ataca, con qué efecto, cuánto quita y quién cae.
/// </summary>
internal sealed class TowerView
{
    private readonly GameFx fx = new(new Random());
    private readonly Queue<Beat> queue = new();
    private readonly List<Cast> casts = new();
    private readonly List<Blow> blows = new();
    private readonly Actor me = new();
    private List<Actor> foes = new();
    private TowerBattle? battle;
    private float wait;
    private float time;
    private float lunge;
    private float lungeTo;
    private float dim;
    private float dimTo;
    private float fade;
    private float wonClock;
    private int acting = -9;
    private SkillArt actArt;
    private bool actCloses;
    private uint actColor;
    private float actClock;
    private Banner? banner;
    private float bannerClock;

    private sealed class Actor
    {
        public float Hp;
        public float ShownHp;
        public float LateHp;
        public int MaxHp = 1;
        public float Hurt;
        public float Flash;
        public uint FlashColor;
        public float Gone;
        public bool Down;
        public float Lunge;
        public bool Raging;
        public float Charge;
        public float Enter;
        public List<(Ailment Kind, int Turns)> Marks = new();
    }

    private sealed class Cast
    {
        public SkillArt Art;
        public uint Color;
        public int From;
        public int[] To = Array.Empty<int>();
        public float Clock;
        public float Length;
        public bool Limit;
    }

    private record struct Blow(Vector2 At, uint Color, float Clock, bool Crit, bool Magic);

    private sealed record Banner(string Text, CombatSkill? Skill, SkillArt Art, bool Foe, bool Limit);

    /// <summary>Todavía está enseñando lo que ha pasado.</summary>
    public bool Busy => queue.Count > 0 || wait > 0;

    /// <summary>Criatura elegida como blanco.</summary>
    public int Target { get; set; }

    /// <summary>Criatura bajo el ratón (-1: ninguna).</summary>
    public int Hover { get; private set; } = -1;

    public TowerBattle? Battle => battle;

    public void Reset()
    {
        battle = null;
        queue.Clear();
        casts.Clear();
        blows.Clear();
        fx.Clear();
        (wait, lunge, lungeTo, dim, dimTo, wonClock) = (0, 0, 0, 0, 0, 0);
        acting = -9;
        banner = null;
    }

    public void Begin(TowerBattle b)
    {
        Reset();
        battle = b;
        fade = 1;
        Target = 0;
        foes = b.Foes.Select((f, i) => new Actor { Hp = f.Hp, ShownHp = f.Hp, LateHp = f.Hp, MaxHp = f.MaxHp, Enter = 1 + (i * 0.25f) }).ToList();
        (me.Hp, me.ShownHp, me.LateHp, me.MaxHp) = (b.Me.Hp, b.Me.Hp, b.Me.Hp, b.Me.MaxHp);
        (me.Down, me.Gone, me.Hurt) = (false, 0, 0);
        me.Marks.Clear();
        wait = 0.7f;
    }

    public void Play(List<Beat> beats)
    {
        foreach (var b in beats)
            queue.Enqueue(b);
    }

    public (float Hp, int Max) Life(int who)
    {
        var a = who < 0 ? me : foes[who];
        return (a.ShownHp, a.MaxHp);
    }

    public IReadOnlyList<(Ailment Kind, int Turns)> Marks(int who) => (who < 0 ? me : foes[who]).Marks;

    private Actor Of(int who) => who < 0 ? me : foes[who];

    // ---------------- Avanzar ----------------

    public void Update(float dt, float speed, ISoundOut sounds)
    {
        time += dt;
        var step = dt * speed;
        fade = Math.Max(0, fade - (dt * 2.4f));
        fx.Update(dt);
        actClock += step;
        bannerClock += step;
        lunge += (lungeTo - lunge) * (1 - MathF.Exp(-step * 13));
        dim += (dimTo - dim) * (1 - MathF.Exp(-dt * 8));
        foreach (var a in foes.Append(me))
        {
            a.Hurt = Math.Max(0, a.Hurt - (step * 3));
            a.Flash = Math.Max(0, a.Flash - (step * 2.2f));
            a.Enter = Math.Max(0, a.Enter - (dt * 2.4f));
            a.Lunge = Math.Max(0, a.Lunge - step);
            a.ShownHp += (a.Hp - a.ShownHp) * (1 - MathF.Exp(-step * 14));
            if (MathF.Abs(a.Hp - a.ShownHp) < 0.6f)
                a.ShownHp = a.Hp;
            a.LateHp += (a.Hp - a.LateHp) * (1 - MathF.Exp(-step * 3.4f));
            if (a.Down)
                a.Gone = Math.Min(1, a.Gone + (step * 1.7f));
        }

        for (var i = casts.Count - 1; i >= 0; i--)
        {
            casts[i].Clock += step;
            if (casts[i].Clock > casts[i].Length)
                casts.RemoveAt(i);
        }

        for (var i = blows.Count - 1; i >= 0; i--)
        {
            blows[i] = blows[i] with { Clock = blows[i].Clock + (step * 2.8f) };
            if (blows[i].Clock >= 1)
                blows.RemoveAt(i);
        }

        if (wait > 0)
        {
            wait -= step;
            if (wait > 0)
                return;
        }

        while (queue.Count > 0 && wait <= 0)
            wait += Next(queue.Dequeue(), sounds);
        if (queue.Count == 0 && wait <= 0 && battle != null)
            Settle();
    }

    /// <summary>Al terminar de enseñarlo, lo que se ve es exactamente lo que hay.</summary>
    private void Settle()
    {
        wait = 0;
        lungeTo = 0;
        dimTo = 0;
        acting = -9;
        for (var i = -1; i < battle!.Foes.Count; i++)
        {
            var (f, a) = (battle.At(i), Of(i));
            a.Hp = f.Hp;
            a.Raging = f.Raging;
            a.Charge = f is { Charged: true, Alive: true } ? 1 : 0;
            a.Marks.Clear();
            a.Marks.AddRange(f.Marks.Where(m => m.Kind != Ailment.Stun || i >= 0).Select(m => (m.Kind, m.Turns)));
            if (!f.Alive && i >= 0)
                a.Down = true;
        }

        if (Target < 0 || Target >= foes.Count || !battle.Foes[Target].Alive)
            Target = Math.Max(0, battle.Aim(Target));
    }

    /// <summary>Enseña un paso y devuelve lo que tarda.</summary>
    private float Next(Beat b, ISoundOut sounds)
    {
        var who = Of(b.Who);
        switch (b.Kind)
        {
            case BeatKind.Act:
                return Act(b, sounds);

            case BeatKind.Hit:
            {
                var at = Center(b.Target);
                var a = Of(b.Target);
                a.Hp = b.HpAfter;
                a.Hurt = b.Crit ? 1.3f : 1;
                blows.Add(new Blow(at, actColor, 0, b.Crit, !actCloses));
                fx.Burst(actCloses ? BitShape.Star : BitShape.Drop, at, b.Crit ? 16 : 8, 150, actColor, 3.4f);
                fx.Shake(b.Crit ? 0.3f : 0.14f, b.Target < 0 ? 5 : b.Crit ? 5 : 2.4f);
                var word = Vg.Col(255, 250, 240);
                if (b.Target < 0)
                    word = Vg.Col(255, 150, 130);
                else if (b.Crit)
                    word = Vg.Col(255, 224, 96);
                else if (b.Match > 0)
                    word = Vg.Col(255, 178, 90);
                else if (b.Match < 0)
                    word = Vg.Col(190, 196, 214);
                var up = at - new Vector2(((b.Hit % 3) - 1) * 16, 36 + (b.Hit % 3 * 7));
                if (b.Crit)
                    fx.Say(up - new Vector2(0, 20), Loc.T("battle.crit"), word, 1.35f, 0.9f);
                else if (b.Match != 0 && b.Hit == 0)
                    fx.Say(up - new Vector2(0, 20), Loc.T(b.Match > 0 ? "battle.weak" : "battle.resist"), word, 1.2f, 0.9f);
                fx.Say(up, $"{b.Amount}", word, b.Crit ? 2.2f : 1.75f);
                sounds.Hit(b.Crit);
                return Gap(b, 0.3f);
            }

            case BeatKind.Block:
                Of(b.Target).Flash = 1;
                Of(b.Target).FlashColor = Vg.Col(130, 220, 246);
                fx.Say(Center(b.Target) - new Vector2(0, 50), Loc.T("battle.block", b.Amount), Vg.Col(160, 228, 250), 1.05f);
                return Gap(b, 0.24f);

            case BeatKind.Miss:
                fx.Say(Center(b.Target) - new Vector2(0, 40), Loc.T("battle.miss"), Vg.Col(222, 226, 240), 1.45f);
                Of(b.Target).Lunge = b.Target < 0 ? 0 : 0.2f;
                return Gap(b, 0.3f);

            case BeatKind.Heal:
                who.Hp = b.HpAfter;
                who.Flash = 1;
                who.FlashColor = Vg.Col(130, 240, 150);
                if (b.Amount > 0)
                    fx.Say(Center(b.Who) - new Vector2(0, 46), $"+{b.Amount}", Vg.Col(150, 246, 150), 1.75f);
                fx.Burst(BitShape.Heart, Center(b.Who), 5, 70, Vg.Col(255, 160, 180), 4, -20, 0.9f);
                return 0.32f;

            case BeatKind.Mana:
                fx.Say(Center(b.Who) - new Vector2(0, 62), Loc.T("battle.mana_up", b.Amount), Vg.Col(140, 184, 255), 1.4f);
                return 0.25f;

            case BeatKind.Mark:
            {
                who.Marks.RemoveAll(m => m.Kind == b.Mark);
                who.Marks.Add((b.Mark, b.Amount));
                who.Flash = 0.8f;
                who.FlashColor = AbilityPainter.Tint(b.Mark);
                fx.Say(Center(b.Who) - new Vector2(0, 60), Loc.T("ail." + b.Mark.ToString().ToLowerInvariant()), Vg.Lighten(AbilityPainter.Tint(b.Mark), 0.35f), 1.25f);
                return 0.24f;
            }

            case BeatKind.Shrug:
                fx.Say(Center(b.Who) - new Vector2(0, 60), Loc.T("battle.shrug"), Vg.Col(200, 200, 214), 0.95f);
                return 0.15f;

            case BeatKind.Tick:
                Of(b.Target).Hp = b.HpAfter;
                Of(b.Target).Hurt = 0.6f;
                fx.Say(Center(b.Target) - new Vector2(0, 40), $"{b.Amount}", Vg.Col(206, 140, 240), 1.5f);
                fx.Burst(BitShape.Smoke, Center(b.Target), 4, 60, Vg.Col(170, 110, 210), 6, -10, 0.6f);
                return 0.28f;

            case BeatKind.Down:
                who.Down = true;
                who.Hp = 0;
                fx.Burst(BitShape.Star, Center(b.Who), 14, 150, Vg.Col(255, 236, 160), 4);
                fx.Burst(BitShape.Smoke, Center(b.Who), 8, 90, Vg.Col(220, 214, 230), 10, -10, 0.8f);
                sounds.Down(b.Who < 0);
                return b.Who < 0 ? 0.9f : 0.34f;

            case BeatKind.Windup:
                who.Charge = 1;
                banner = new Banner(Loc.T("battle.windup", Loc.T("move." + b.Id)), null, TowerFoes.Move(b.Id).Art, true, true);
                bannerClock = 0;
                fx.Ring(Center(b.Who), 60, Vg.Col(255, 210, 110), 0.7f);
                fx.Say(Center(b.Who) - new Vector2(0, 74), "!", Vg.Col(255, 110, 90), 2.2f, 1.2f);
                sounds.Warn();
                return 0.85f;

            case BeatKind.Skip:
                fx.Say(Center(b.Who) - new Vector2(0, 58), Loc.T("battle.skip"), Vg.Col(255, 236, 130), 1.1f);
                who.Flash = 1;
                who.FlashColor = Vg.Col(255, 230, 120);
                return 0.5f;

            case BeatKind.Rage:
                who.Raging = true;
                fx.Ring(Center(b.Who), 90, Vg.Col(255, 80, 70), 0.9f);
                fx.Burst(BitShape.Star, Center(b.Who), 22, 210, Vg.Col(255, 110, 80), 5);
                fx.Shake(0.7f, 7);
                fx.Say(Center(b.Who) - new Vector2(0, 80), Loc.T("battle.rage"), Vg.Col(255, 120, 100), 1.5f, 1.5f);
                sounds.Warn();
                return 1;

            case BeatKind.Endure:
                who.Hp = b.HpAfter;
                who.Flash = 1.4f;
                who.FlashColor = Vg.Col(255, 206, 110);
                fx.Say(Center(b.Who) - new Vector2(0, 58), Loc.T("battle.endure"), Vg.Col(255, 216, 120), 1.3f, 1.3f);
                return 0.6f;

            case BeatKind.Steal:
                fx.Say(Center(b.Who) - new Vector2(0, 58), Loc.T("battle.steal", b.Amount), Vg.Col(255, 214, 110), 1.15f);
                return 0.3f;

            case BeatKind.Win:
                fx.Party(520, 50);
                sounds.Win();
                return 0.7f;

            default:
                return 0.8f;
        }
    }

    /// <summary>Los golpes a varios a la vez salen juntos; los seguidos, muy rápidos.</summary>
    private float Gap(Beat b, float normal)
    {
        if (!queue.TryPeek(out var n) || n.Kind is not (BeatKind.Hit or BeatKind.Miss or BeatKind.Block) || n.Who != b.Who)
            return normal;
        return n.Target != b.Target && n.Hit == b.Hit ? 0.04f : 0.15f;
    }

    private float Act(Beat b, ISoundOut sounds)
    {
        acting = b.Who;
        actClock = 0;
        casts.Clear();
        if (b.Who >= 0)
        {
            // Una criatura.
            var move = TowerFoes.Move(b.Id);
            var self = move.Power <= 0;
            var a = foes[b.Who];
            var heavy = move.Windup;
            a.Charge = 0;
            actArt = move.Art;
            actCloses = TowerFx.Close(move.Art);
            actColor = FoeColor(move.Art);
            lungeTo = 0;
            dimTo = heavy ? 0.5f : 0;
            var len = b.Id == "hit" ? 0.42f : heavy ? 0.95f : 0.62f;
            if (!self && actCloses)
                a.Lunge = len;
            if (b.Id != "hit")
            {
                banner = new Banner(Loc.T("move." + b.Id), null, move.Art, true, heavy);
                bannerClock = 0;
            }

            casts.Add(new Cast { Art = move.Art, Color = actColor, From = b.Who, To = self ? Array.Empty<int>() : new[] { -1 }, Length = len / 0.9f, Limit = heavy });
            return len;
        }

        // El moogle.
        dimTo = 0;
        var skill = CombatSkills.Get(b.Id);
        var (art, col, length, targets) = (SkillArt.Slash, Vg.Col(255, 226, 150), 0.5f, b.Target >= 0 ? new[] { b.Target } : Array.Empty<int>());
        if (skill != null)
        {
            (art, col) = (skill.Art, AbilityPainter.Tint(skill));
            length = skill.Limit ? 1.35f : skill.Hurts ? 0.8f : 0.72f;
            if (!skill.Hurts)
                targets = Array.Empty<int>();
            else if (skill.Reach is Reach.All or Reach.Scatter)
                targets = Enumerable.Range(0, foes.Count).Where(i => !foes[i].Down).ToArray();
            dimTo = skill.Limit ? 0.72f : 0;
            banner = new Banner(Loc.T(CombatSkills.NameKey(skill)), skill, art, false, skill.Limit);
            bannerClock = 0;
            sounds.Cast(skill.Limit);
        }
        else
        {
            switch (b.Id)
            {
                case "attack":
                    (art, col) = AttackLook;
                    break;
                case "defend":
                    (art, col, length) = (SkillArt.Guard, Vg.Col(120, 176, 250), 0.45f);
                    break;
                case "potion":
                case "selfcure":
                    (art, col, length) = (SkillArt.Heal, Vg.Col(150, 240, 150), 0.6f);
                    break;
                case "ether":
                    (art, col, length) = (SkillArt.Focus, Vg.Col(120, 160, 255), 0.6f);
                    break;
                case "ally":
                    (art, col, length) = role == Role.Ranged ? (SkillArt.Bullet, Vg.Col(255, 220, 120), 0.45f) : (SkillArt.Beast, Vg.Col(150, 206, 255), 0.45f);
                    break;
            }
        }

        actArt = art;
        actColor = col;
        actCloses = targets.Length > 0 && TowerFx.Close(art) && b.Id != "ally" && (skill == null || !skill.Magic);
        lungeTo = actCloses ? 1 : 0;
        casts.Add(new Cast { Art = art, Color = col, From = -1, To = targets, Length = length / 0.9f, Limit = skill?.Limit == true });
        return length;
    }

    private Role role;
    private string? spec;

    /// <summary>El ataque normal, según la clase.</summary>
    private (SkillArt Art, uint Color) AttackLook => role switch
    {
        Role.Healer => (SkillArt.Star, Vg.Col(255, 240, 170)),
        Role.Melee => spec == "monk" ? (SkillArt.Fists, Vg.Col(255, 200, 130)) : (SkillArt.Slash, Vg.Col(255, 206, 170)),
        Role.Ranged => spec == "machinist" ? (SkillArt.Bullet, Vg.Col(255, 220, 120)) : (SkillArt.Arrow, Vg.Col(236, 104, 96)),
        Role.Caster => (SkillArt.Star, Vg.Col(200, 150, 255)),
        _ => (SkillArt.Slash, Vg.Col(190, 220, 255)),
    };

    private static uint FoeColor(SkillArt a) => a switch
    {
        SkillArt.Fire or SkillArt.Flare => Vg.Col(248, 120, 60),
        SkillArt.Ice => Vg.Col(130, 206, 250),
        SkillArt.Bolt => Vg.Col(252, 214, 84),
        SkillArt.Wind => Vg.Col(140, 220, 190),
        SkillArt.Shadow or SkillArt.Comet => Vg.Col(176, 110, 240),
        SkillArt.Star => Vg.Col(255, 226, 140),
        SkillArt.Heal => Vg.Col(140, 230, 140),
        SkillArt.Guard => Vg.Col(120, 176, 250),
        SkillArt.Stone => Vg.Col(206, 176, 130),
        SkillArt.Smoke => Vg.Col(170, 130, 200),
        _ => Vg.Col(255, 140, 110),
    };

    // ---------------- Sitios ----------------

    private float width = 480;

    private Vector2 MeFeet => new(width * 0.2f, 276);

    private int count = 1;
    private bool big;

    private Vector2 FoeFeet(int i)
    {
        if (big)
            return new Vector2(width * 0.72f, 292);
        return count switch
        {
            1 => new Vector2(width * 0.71f, 280),
            2 => i == 0 ? new Vector2(width * 0.6f, 262) : new Vector2(width * 0.83f, 290),
            _ => i switch { 0 => new Vector2(width * 0.55f, 252), 1 => new Vector2(width * 0.87f, 258), _ => new Vector2(width * 0.71f, 296) },
        };
    }

    private Vector2 Center(int who) => who < 0 ? MeFeet - new Vector2(0, 46) : FoeFeet(who) - new Vector2(0, big ? 74 : 38);

    // ---------------- Pintar ----------------

    public void Draw(ImDrawListPtr dl, Vector2 min, Vector2 size, in TowerShot shot, float t, bool pick)
    {
        var k = size.Y / TowerScenes.H;
        width = size.X / k;
        role = shot.Role;
        spec = shot.Spec;
        count = shot.Foes.Count;
        big = count > 0 && TowerFoes.Boss(shot.Foes[0]) != null;
        var v = new Vg(dl, min + (fx.Offset * k), k);
        Hover = -1;
        dl.PushClipRect(min, min + size, true);
        if (shot.Stage == TowerStage.Outside)
        {
            TowerScenes.Outside(v, width, t, shot.Cleared, ScenePainter.Hour);
            var idle = GameArt.Idle(t, 1);
            idle.LookX = 0.8f;
            idle.LookY = -0.7f;
            idle.HeadTilt = -0.06f;
            Moogle(v, new Vector2(width * 0.2f, 292), shot, idle, 1.3f, t, 0);
            Title(dl, min, size, Loc.T("tower.name"), Loc.T("tower.name_sub", shot.Cleared * 10, TowerCatalog.Floors));
            dl.PopClipRect();
            return;
        }

        var zone = TowerFoes.ZoneOf(shot.Floor);
        TowerScenes.Draw(v, zone.Id, width, t, big);
        if (dim > 0.01f)
            dl.AddRectFilled(min, min + size, Vg.Col(14, 8, 30, (int)(200 * dim)));

        if (shot.Stage == TowerStage.Won)
        {
            wonClock += ImGui.GetIO().DeltaTime;
            Won(v, shot, t);
        }
        else
        {
            Fight(v, shot, t, pick, min, k);
        }

        foreach (var c in casts)
        {
            Span<Vector2> to = stackalloc Vector2[c.To.Length];
            for (var i = 0; i < to.Length; i++)
                to[i] = Center(c.To[i]);
            var from = c.From < 0 ? MeAt : FoeFeet(c.From);
            TowerFx.Cast(v, c.Art, c.Color, from, to, Math.Min(1, c.Clock / c.Length), t, c.Limit);
        }

        foreach (var b in blows)
            TowerFx.Hit(v, b.At, b.Color, b.Clock, b.Crit, b.Magic);
        fx.Draw(v);
        fx.DrawWords(v, min, min + size);

        Title(dl, min, size, Loc.T("tower.floor", shot.Floor), Loc.T("tower.zone." + zone.Id));
        if (banner != null && bannerClock < 1.15f && shot.Stage == TowerStage.Fight)
            DrawBanner(dl, min, size, t);
        if (fade > 0)
            dl.AddRectFilled(min, min + size, Vg.Col(16, 10, 24, (int)(255 * Math.Min(1, fade * 1.3f))));
        dl.PopClipRect();
    }

    private Vector2 MeAt
    {
        get
        {
            var to = casts.Count > 0 && casts[^1].From < 0 && casts[^1].To.Length > 0 ? casts[^1].To[0] : Target;
            lastAim = to >= 0 && to < count ? FoeFeet(to) - new Vector2(big ? 96 : 66, 0) : lastAim;
            return Vector2.Lerp(MeFeet, lunge > 0.01f ? lastAim : MeFeet, lunge);
        }
    }

    private Vector2 lastAim = new(200, 276);

    private void Moogle(Vg v, Vector2 feet, in TowerShot shot, MogPose pose, float scale, float t, float swing)
    {
        var m = GameArt.Mog(v, feet.X, feet.Y, scale, shot.Look, pose, t);
        AdventureView.HeldItem(v.At(feet, 0, scale), shot.Role, shot.Spec, pose, shot.Look, shot.Weapon, shot.WeaponRarity, t, swing);
        _ = m;
    }

    private void Fight(Vg v, in TowerShot shot, float t, bool pick, Vector2 min, float k)
    {
        // De atrás adelante, para que las de delante tapen a las otras; el moogle, a su altura.
        var order = Enumerable.Range(0, count).OrderBy(i => FoeFeet(i).Y).ToList();
        var mouse = (ImGui.GetMousePos() - min) / k;
        if (pick)
        {
            var best = 60f;
            foreach (var i in order.Where(i => battle == null || i >= foes.Count || !foes[i].Down))
            {
                var d = Vector2.Distance(mouse, Center(i)) / (big ? 1.6f : 1);
                if (d < best)
                    (best, Hover) = (d, i);
            }
        }

        // Al acercarse a un jefe se pone delante: son tan grandes que lo taparían.
        bool Behind(int i) => FoeFeet(i).Y <= MeAt.Y || (big && lunge > 0.2f);
        foreach (var i in order.Where(Behind))
            Foe(v, shot, i, t);
        Hero(v, shot, t);
        foreach (var i in order.Where(i => !Behind(i)))
            Foe(v, shot, i, t);
    }

    private void Hero(Vg v, in TowerShot shot, float t)
    {
        var pose = GameArt.Idle(t);
        pose.LookX = 1;
        pose.Brow = 0.5f;
        pose.ArmR = 3 + (MathF.Sin(t * 2.2f) * 1.4f);
        var swing = 0f;
        var at = MeAt;
        if (battle != null)
        {
            if (acting == -1 && casts.Count > 0)
            {
                var c = casts[^1];
                var n = Math.Min(1, c.Clock / c.Length);
                pose.Wing = MathF.Sin(t * 16) * 0.4f;
                pose.Mouth = Mouth.Open;
                if (c.To.Length == 0 || !actCloses)
                {
                    // Lo lanza con el brazo en alto.
                    swing = MathF.Sin(n * MathF.PI) * 0.5f;
                    pose.ArmR = 6 + (MathF.Sin(n * MathF.PI) * 15);
                    pose.ArmL = MathF.Sin(n * MathF.PI) * 9;
                    pose.Jump = MathF.Sin(n * MathF.PI) * (c.Limit ? 26 : 7);
                    pose.Eyes = c.To.Length == 0 ? Eyes.Happy : Eyes.Open;
                }
                else
                {
                    swing = Math.Clamp((n - 0.35f) / 0.6f, 0, 1);
                    pose.ArmR = 5 + (MathF.Sin(swing * MathF.PI) * 14);
                    pose.Tilt = MathF.Sin(swing * MathF.PI) * 0.18f;
                    pose.Jump = MathF.Sin(Math.Clamp(n * 1.5f, 0, 1) * MathF.PI) * 22;
                }

                if (c.Limit)
                    TowerScenes.Glow(v, at.X, at.Y - 46, 92, Vg.Col(255, 224, 120), 2);
            }

            if (me.Hurt > 0)
            {
                at.X -= MathF.Sin(me.Hurt * MathF.PI) * 9;
                pose.Eyes = Eyes.Tight;
                pose.Mouth = Mouth.Frown;
                pose.Tilt = -0.12f * me.Hurt;
            }
            else if (me.Marks.Any(m => m.Kind == Ailment.Stun))
            {
                pose = GameArt.Dizzy(t);
            }
            else if (me.Hp < me.MaxHp * 0.25f && acting != -1)
            {
                pose.Eyes = Eyes.Half;
                pose.Mouth = Mouth.Frown;
                pose.Dip = 2;
            }

            if (me.Down)
            {
                pose = GameArt.Dizzy(t);
                pose.Eyes = Eyes.Dizzy;
                pose.Dip = 6 * me.Gone;
                pose.Sit = me.Gone;
                pose.Squash = 0.1f * me.Gone;
            }

            Under(v, -1, at, me, 40, t);
        }

        if (me.Marks.Any(m => m.Kind == Ailment.Might))
            for (var i = -1; i <= 1; i += 2)
                Craft.Flame(v, at.X + (i * 30), at.Y + 2, 6, 24, t, i);
        Moogle(v, at, shot, pose, 1.3f, t, swing);
        if (battle == null)
            return;
        if (me.Marks.Any(m => m.Kind == Ailment.Ally) && !me.Down)
        {
            // El ayudante flota a su lado.
            var p = MeFeet + new Vector2(-46, -58 + (MathF.Sin(t * 2.6f) * 4));
            if (shot.Role == Role.Ranged)
                AbilityPainter.Turret(v.At(p + new Vector2(0, 38)), t);
            else
                AbilityPainter.Beast(v.At(p), Vg.Col(110, 176, 240), t);
        }

        if (me.Marks.Any(m => m.Kind == Ailment.Barrier))
        {
            v.Ellipse(at.X, at.Y - 44, 50, 58, Vg.Col(140, 226, 250, 40), Vg.Col(190, 240, 255, 150), 2);
            v.Arc(at.X, at.Y - 44, 43, 50, 3.6f, 4.6f, Vg.Col(255, 255, 255, 170), 3);
        }

        Flash(v, at - new Vector2(0, 46), me);
    }

    private static void Flash(Vg v, Vector2 at, Actor a)
    {
        if (a.Flash > 0)
            TowerScenes.Glow(v, at.X, at.Y, 70, a.FlashColor, 1.8f * a.Flash);
    }

    private void Foe(Vg v, in TowerShot shot, int i, float t)
    {
        var feet = FoeFeet(i);
        var a = battle != null && i < foes.Count ? foes[i] : null;
        var kind = shot.Foes[i];
        var elite = !big && TowerCatalog.KindOf(shot.Floor) == FloorKind.Guard && i == 0;
        var scale = big ? 1.42f : elite ? 1.62f : count == 3 ? 1.12f : 1.25f;
        if (a != null)
        {
            if (a.Gone >= 1)
                return;
            feet.X += a.Enter * a.Enter * 180;
            var l = a.Lunge > 0 ? MathF.Sin(Math.Clamp(actClock / 0.5f, 0, 1) * MathF.PI) : 0;
            feet.X -= l * Math.Min(150, feet.X - MeFeet.X - 70);
            feet.X += MathF.Sin(a.Hurt * MathF.PI) * 8;
            if (acting == i && casts.Count > 0 && casts[^1].To.Length == 0)
                feet.Y -= MathF.Abs(MathF.Sin(actClock * 12)) * 7;
            Under(v, i, feet, a, big ? 62 : 32 * scale, t);
        }

        var fadeOut = 1 - (a?.Gone ?? 0);
        var hurt = a is { Hurt: > 0.25f };
        if (elite)
            TowerScenes.Glow(v, feet.X, feet.Y - 40, 74 + (MathF.Sin(t * 3) * 3), Vg.Col(255, 206, 96), 0.9f * fadeOut);
        if (big)
            TowerBosses.Draw(v.At(feet, 0, scale), kind, t, fadeOut, hurt, a?.Charge ?? 0, a?.Raging ?? false);
        else
        {
            if (a is { Charge: > 0 })
                TowerScenes.Glow(v, feet.X, feet.Y - 34, 62 + (MathF.Sin(t * 14) * 3), Vg.Col(255, 220, 120), 1.6f);
            AdventurePainter.Enemy(v.At(feet, 0, scale), kind, t + (i * 0.7f), fadeOut, hurt);
        }

        if (a == null)
            return;
        Flash(v, Center(i), a);
        if (a.Marks.Any(m => m.Kind == Ailment.Stun))
        {
            for (var j = 0; j < 3; j++)
            {
                var (s, c) = MathF.SinCos((t * 4) + (j * MathF.Tau / 3));
                AbilityPainter.Star(v.At(new Vector2(feet.X + (c * 26), feet.Y - (big ? 150 : 74 * scale) + (s * 7))), 5, Vg.Col(255, 232, 120));
            }
        }

        if (a.Charge > 0 && !a.Down)
        {
            // Aviso de golpe enorme.
            var p = new Vector2(feet.X, feet.Y - (big ? 176 : 86 * scale) - (MathF.Abs(MathF.Sin(t * 5)) * 5));
            v.Tri(p.X - 13, p.Y + 10, p.X + 13, p.Y + 10, p.X, p.Y - 14, Vg.Col(255, 206, 70), MogPainter.Line, 2);
            v.Line(p.X, p.Y - 5, p.X, p.Y + 3, MogPainter.Line, 3);
            v.Circle(p.X, p.Y + 6.6f, 1.7f, MogPainter.Line);
        }
    }

    /// <summary>Bajo los pies: anillo del blanco elegido, barra de vida y estados.</summary>
    private void Under(Vg v, int who, Vector2 feet, Actor a, float half, float t)
    {
        if (a.Down)
            return;
        if (who >= 0 && (who == Target || who == Hover))
        {
            var glow = 0.6f + (0.4f * MathF.Sin(t * 5));
            var col = who == Target ? Vg.Col(255, 214, 96) : Vg.Col(255, 255, 255, 170);
            v.Ellipse(feet.X, feet.Y + 1, half + 10, (half + 10) * 0.24f, Vg.WithAlpha(col, 0.18f * glow), col, 2.4f);
            if (who == Target)
            {
                var p = new Vector2(feet.X - half - 20 - (MathF.Sin(t * 5) * 3), feet.Y - (big ? 74 : 34));
                v.Poly(new Vector2[] { p + new Vector2(-14, -8), p + new Vector2(2, 0), p + new Vector2(-14, 8), p + new Vector2(-9, 0) }, col, MogPainter.Line, 1.8f);
            }
        }

        var w = Math.Max(30, half);
        var y = feet.Y + 11;
        Craft.Round(v, feet.X - w - 2, y - 2, feet.X + w + 2, y + 8, 5, Vg.Col(40, 26, 36, 235), big && who >= 0 ? Vg.Col(240, 196, 100) : Vg.Col(255, 246, 226, 160), 1.3f);
        var max = Math.Max(1, a.MaxHp);
        var late = Math.Clamp(a.LateHp / max, 0, 1);
        var now = Math.Clamp(a.ShownHp / max, 0, 1);
        if (late > now)
            Craft.Round(v, feet.X - w, y, feet.X - w + (w * 2 * late), y + 6, 3, Vg.Col(255, 240, 190));
        if (now > 0.01f)
        {
            var col = who < 0 ? (now < 0.25f ? Vg.Col(238, 92, 82) : now < 0.5f ? Vg.Col(240, 176, 70) : Vg.Col(112, 206, 104)) : Vg.Col(232, 88, 92);
            Craft.Round(v, feet.X - w, y, feet.X - w + Math.Max(4, w * 2 * now), y + 6, 3, col);
            Craft.Round(v, feet.X - w + 1.5f, y + 1, feet.X - w + Math.Max(3, (w * 2 * now) - 1.5f), y + 2.6f, 1, Vg.Col(255, 255, 255, 110));
        }

        var n = a.Marks.Count;
        for (var i = 0; i < n; i++)
        {
            var p = v.P(feet.X + ((i - ((n - 1) / 2f)) * 17), y + 18);
            AbilityPainter.Status(v.Dl, p, 16 * v.Scale, a.Marks[i].Kind, t);
        }
    }

    private void Won(Vg v, in TowerShot shot, float t)
    {
        var chest = shot.Result is { Kind: not FloorKind.Normal };
        var at = new Vector2(width * (chest ? 0.3f : 0.46f), 280);
        var pose = GameArt.Cheer(t);
        if (chest)
            pose.LookX = 1;
        if (chest)
        {
            var open = Math.Clamp((wonClock - 0.5f) * 1.8f, 0, 1);
            var boss = shot.Result!.Kind == FloorKind.Boss;
            var c = new Vector2(width * 0.62f, 284);
            var drop = MathF.Max(0, 1 - (wonClock * 3));
            c.Y -= drop * drop * 200;
            if (open > 0)
            {
                // Rayos de luz que salen del cofre.
                for (var i = 0; i < 9; i++)
                {
                    var r = v.At(c - new Vector2(0, 40), ((i - 4) * 0.3f) + (MathF.Sin(t + i) * 0.06f));
                    r.Tri(-3, 0, 3, 0, 0, 0, 0);
                    r.Poly(new Vector2[] { new(-4, 0), new(4, 0), new(11, -190 * open), new(-11, -190 * open) }, Vg.Col(255, 240, 170, (int)(48 * open)));
                }

                TowerScenes.Glow(v, c.X, c.Y - 40, 120 * open, boss ? Vg.Col(255, 200, 110) : Vg.Col(255, 240, 160), 2);
            }

            AdventurePainter.Chest(v.At(c, 0, boss ? 2.5f : 1.8f), open);
            for (var i = 0; i < (boss ? 12 : 7) && open > 0; i++)
            {
                var up = ((t * 0.4f) + (i / (boss ? 12f : 7f))) % 1;
                var p = new Vector2(c.X + (MathF.Sin(i * 2.2f) * (24 + (up * 46))), c.Y - 46 - (up * 130));
                if (i % 3 == 0)
                    AbilityPainter.Coin(v.At(p, 0, 0.62f), t + i);
                else
                    AbilityPainter.Star(v.At(p, t + i), 6 * MathF.Sin(up * MathF.PI), i % 2 == 0 ? Vg.Col(255, 226, 120) : Vg.Col(200, 170, 255));
            }
        }

        Moogle(v, at, shot, pose, 1.3f, t, 0);
    }

    // ---------------- Letreros ----------------

    /// <summary>Lo que ocupa el letrero del piso, para poner al lado el del ataque.</summary>
    private float titleWidth;

    /// <summary>Lo que ocupa el botón de agrandar arriba a la derecha: ahí no se pone ningún letrero.</summary>
    public float Reserve { get; set; }

    private void Title(ImDrawListPtr dl, Vector2 min, Vector2 size, string title, string sub)
    {
        var s = UiKit.S;
        var px = ImGui.GetFontSize() * 1.25f;
        var (a, b) = (UiKit.Measure(title, px), ImGui.CalcTextSize(sub));
        var room = size.X - Reserve - (18 * s);
        if (a.X + (22 * s) > room)
        {
            px *= Math.Max(0.6f, (room - (22 * s)) / a.X);
            a = UiKit.Measure(title, px);
        }

        var w = MathF.Max(a.X, b.X) + (22 * s);
        var h = a.Y + b.Y + (11 * s);
        titleWidth = w + (9 * s);
        var p = min + new Vector2(9 * s, 9 * s);
        UiKit.Plate(dl, p, p + new Vector2(MathF.Min(w, size.X - (18 * s)), h), UiKit.BeamColor, 71, 0, 1.2f, 7);
        UiKit.WriteOutlined(dl, title, px, p + new Vector2(11 * s, 4 * s), Vg.Col(255, 226, 140), Vg.Col(40, 24, 30, 220), 1.2f * s);
        dl.AddText(p + new Vector2(11 * s, a.Y + (5 * s)), Vg.Col(246, 238, 222), sub);
    }

    private void DrawBanner(ImDrawListPtr dl, Vector2 min, Vector2 size, float t)
    {
        var b = banner!;
        var s = UiKit.S;
        var k = Math.Min(1, bannerClock * 8) * Math.Min(1, (1.15f - bannerClock) * 7);
        var px = ImGui.GetFontSize() * (b.Limit ? 1.55f : 1.25f);
        var ts = UiKit.Measure(b.Text, px);
        // A la derecha del letrero del piso, para no tapar a nadie.
        var max = size.X - titleWidth - Reserve - (20 * s);
        var icon = ts.Y + (12 * s);
        if (ts.X + icon + (30 * s) > max)
        {
            px *= Math.Max(0.55f, (max - icon - (30 * s)) / ts.X);
            ts = UiKit.Measure(b.Text, px);
        }

        var w = ts.X + icon + (30 * s);
        var h = Math.Max(icon + (4 * s), ts.Y + (12 * s));
        var p = min + new Vector2(titleWidth + ((size.X - titleWidth - Reserve - w) / 2), (11 * s) - ((1 - k) * 12 * s));
        var tint = b.Foe ? Vg.Col(150, 58, 62) : b.Limit ? Vg.Col(196, 138, 50) : Vg.Darken(b.Skill != null ? AbilityPainter.Tint(b.Skill) : Vg.Col(90, 110, 160), 0.42f);
        dl.AddRectFilled(p + new Vector2(0, 3 * s), p + new Vector2(w, h + (3 * s)), Vg.Col(16, 10, 22, (int)(110 * k)), h / 2);
        dl.AddRectFilled(p, p + new Vector2(w, h), Vg.WithAlpha(tint, 0.94f * k), h / 2);
        dl.AddRect(p, p + new Vector2(w, h), Vg.WithAlpha(b.Limit ? Vg.Col(255, 232, 150) : Vg.Col(240, 226, 200), k), h / 2, ImDrawFlags.None, (b.Limit ? 2.4f : 1.5f) * s);
        var ip = p + new Vector2(8 * s, (h - icon) / 2);
        if (k > 0.5f)
        {
            if (b.Skill != null)
                AbilityPainter.Icon(dl, ip, icon, b.Skill, t);
            else
            {
                AbilityPainter.Tile(dl, ip, icon, FoeColor(b.Art), Vg.Col(196, 120, 120));
                AbilityPainter.Glyph(new Vg(dl, ip + new Vector2(icon / 2), icon / 44), b.Art, FoeColor(b.Art), t);
            }
        }

        UiKit.WriteOutlined(dl, b.Text, px, p + new Vector2(icon + (17 * s), (h - ts.Y) / 2), Vg.Col(255, 250, 236, (int)(255 * k)), Vg.Col(40, 20, 26, (int)(210 * k)), 1.3f * s);
    }
}

/// <summary>Los sonidos de un combate.</summary>
internal interface ISoundOut
{
    void Hit(bool crit);

    void Cast(bool limit);

    void Down(bool own);

    void Warn();

    void Win();
}
