using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Game;
using PocketMog.Pet;

namespace PocketMog.UI.Games;

/// <summary>
/// Flota en la niebla: se colocan cuatro dirigibles y se busca la flota del rival entre las nubes, con chispas para usar poderes. Las reglas
/// están en <see cref="FleetMatch"/>.
/// </summary>
internal sealed class FleetGame : VersusGame
{
    private const int Size = FleetMatch.Size;

    private readonly FleetMatch match;
    private readonly float[][] pop = { new float[Size * Size], new float[Size * Size] };
    private Phase phase = Phase.Place;
    private FleetPower power = FleetPower.Cannon;
    private FleetMove shot;
    private float flight;
    private float wait;
    private float think;
    private Airship? moving;
    private Vector2 grab;
    private int shots;
    private int hits;

    public FleetGame(GameHost host)
        : base(host) => match = new FleetMatch(host.Rng.Next());

    private enum Phase
    {
        Place,
        Aim,

        /// <summary>El proyectil va por el aire.</summary>
        Shot,
        Rest,
    }

    /// <summary>Lo que hay en juego, para las pruebas.</summary>
    public (bool Placing, bool MyTurn, FleetMatch Match) Look => (phase == Phase.Place, phase == Phase.Aim && match.Turn == Me && wait <= 0, match);

    public override string Hint => phase switch
    {
        Phase.Place => T("fleet.hint_place"),
        Phase.Aim when wait > 0 => string.Empty,
        Phase.Aim when match.Turn == Foe => T("hang2.rival_turn", Rival.MogName),
        Phase.Aim => T("fleet.hint" + (int)power),
        _ => string.Empty,
    };

    // ---------------- Partida ----------------

    public override void Update(float dt, in GameInput input)
    {
        Common(dt);
        Mouse = input.Mouse;
        if (phase == Phase.Place)
        {
            Placing(input);
            return;
        }

        if (wait > 0)
        {
            wait -= dt;
            if (wait <= 0 && phase == Phase.Rest)
                Next();
            return;
        }

        if (phase == Phase.Shot)
        {
            flight += dt / 0.6f;
            if (flight >= 1)
                Land();
            return;
        }

        if (match.Turn == Foe)
        {
            think -= dt;
            if (think <= 0)
                Fire(FleetBrain.Think(match, H.Level, H.Rng));
            return;
        }

        MyTurn(input);
    }

    private void Common(float dt)
    {
        Tick(dt);
        foreach (var side in pop)
        {
            for (var i = 0; i < side.Length; i++)
                side[i] = Math.Max(0, side[i] - (dt * 1.8f));
        }
    }

    private void Placing(in GameInput input)
    {
        if (moving != null)
        {
            if (input.RightClick)
                Spin(moving);
            if (input.Held)
                return;

            // Se suelta donde esté, si cabe.
            var (x, y) = Spot();
            if (match.Fits(Me, x, y, moving.Length, moving.Down, moving))
            {
                (moving.X, moving.Y) = (x, y);
                H.Sound(SoundCue.Click);
            }

            moving = null;
            return;
        }

        var cell = CellUnder(Me, Mouse);
        if (input.RightClick && cell >= 0 && match.ShipAt(Me, cell) is { } turned)
        {
            Spin(turned);
            return;
        }

        if (!input.Click)
            return;
        if (cell >= 0 && match.ShipAt(Me, cell) is { } ship)
        {
            moving = ship;
            grab = Mouse - CellAt(Me, (ship.Y * Size) + ship.X);
        }
        else if (In(Mouse, MixAt, ButtonHalf))
        {
            match.Shuffle(Me);
            H.Sound(SoundCue.Click);
        }
        else if (In(Mouse, ReadyAt, ButtonHalf))
        {
            phase = Phase.Aim;
            wait = 1.1f;
            think = H.Dice(1.2f, 2);
            Banner(match.Turn == Me ? T("cards.you_start") : T("cards.rival_starts", Rival.MogName), Vg.Col(255, 226, 130), 1.3f);
            H.Sound(SoundCue.Coin);
        }
    }

    /// <summary>Casilla donde caería el que se lleva con el ratón.</summary>
    private (int X, int Y) Spot()
    {
        var p = (Mouse - grab - Corner(Me)) / Cell;
        return ((int)MathF.Floor(p.X), (int)MathF.Floor(p.Y));
    }

    /// <summary>Lo gira donde está; si no cabe, busca el hueco más cercano.</summary>
    private void Spin(Airship s)
    {
        var best = (X: -1, Y: 0, Far: 99);
        for (var c = 0; c < Size * Size; c++)
        {
            var (x, y) = (c % Size, c / Size);
            var far = Math.Abs(x - s.X) + Math.Abs(y - s.Y);
            if (far < best.Far && match.Fits(Me, x, y, s.Length, !s.Down, s))
                best = (x, y, far);
        }

        if (best.X < 0)
            return;
        (s.X, s.Y, s.Down) = (best.X, best.Y, !s.Down);
        grab = new Vector2(0, 0);
        H.Sound(SoundCue.Click);
    }

    private void MyTurn(in GameInput input)
    {
        if (input.RightClick)
            power = FleetPower.Cannon;
        if (!input.Click)
            return;
        for (var i = 0; i < 5; i++)
        {
            if (!In(Mouse, PowerAt(i), PowerHalf))
                continue;
            var p = (FleetPower)i;
            if (match.Sides[Me].Sparks < FleetMatch.Price(p) || (p == FleetPower.Shield && match.Sides[Me].Shield))
                return;
            H.Sound(SoundCue.Click);
            power = p;

            // El escudo no necesita apuntar.
            if (p == FleetPower.Shield)
                Fire(new FleetMove(p, 0));
            return;
        }

        var cell = CellUnder(power == FleetPower.Breeze ? Me : Foe, Mouse);
        if (cell >= 0)
            Fire(new FleetMove(power, cell));
    }

    private void Fire(FleetMove m)
    {
        if (!match.Can(m))
            return;
        shot = m;
        power = FleetPower.Cannon;
        if (m.Power is FleetPower.Cannon or FleetPower.Salvo)
        {
            (phase, flight) = (Phase.Shot, 0);
            if (match.Turn == Me)
                shots++;
            H.Sound(SoundCue.Play);
            return;
        }

        Land();
    }

    private void Land()
    {
        var side = match.Turn;
        var foe = 1 - side;
        var news = match.Play(shot);
        phase = Phase.Rest;
        wait = 0.75f;
        var good = 0;
        foreach (var e in news)
        {
            var at = CellAt(foe, e.Cell);
            pop[foe][e.Cell] = 1;
            switch (e.Kind)
            {
                case FleetNews.Miss:
                    Fx.Burst(BitShape.Smoke, at, 6, 40, Vg.Col(250, 250, 255), 6, -10, 0.6f);
                    break;
                case FleetNews.Hit or FleetNews.Sunk:
                    good++;
                    Fx.Burst(BitShape.Star, at, 12, 130, Vg.Col(255, 176, 80), 4, 160, 0.7f);
                    Fx.Burst(BitShape.Smoke, at, 6, 50, Vg.Col(90, 80, 100), 6, -20, 0.8f);
                    Fx.Ring(at, 24, Vg.Col(255, 230, 150));
                    if (e.Kind == FleetNews.Hit)
                        break;
                    Fx.Shake(0.3f, 5);
                    Banner(side == Me ? T("fleet.sunk_you") : T("fleet.sunk_rival", Rival.MogName), side == Me ? Vg.Col(196, 246, 170) : Vg.Col(255, 186, 170), 1.5f);
                    foreach (var c in match.ShipAt(foe, e.Cell)!.Cells())
                        Fx.Burst(BitShape.Star, CellAt(foe, c), 7, 120, Vg.Col(255, 200, 100), 3.4f, 160, 0.9f);
                    wait = 1.6f;
                    break;
                case FleetNews.Blocked:
                    Fx.Ring(at, 34, Vg.Col(150, 214, 255), 0.7f);
                    Fx.Say(at, T("fleet.blocked"), Vg.Col(170, 214, 255), 1.15f, 1.3f);
                    H.Sound(SoundCue.Pet);
                    break;
                case FleetNews.Seen:
                    Fx.Ring(at, 18, Vg.Col(255, 226, 120), 0.6f);
                    break;
                case FleetNews.Moved:
                    Fx.Say(new Vector2(Corner(side).X + (Cell * 4), Corner(side).Y + (Cell * 4)), T("fleet.moved"), Vg.Col(196, 246, 220), 1.15f, 1.5f);
                    for (var i = 0; i < 8; i++)
                        Fx.Add(BitShape.Feather, Corner(side) + new Vector2(H.Dice(0, Cell * 8), H.Dice(0, Cell * 8)), new Vector2(90, H.Dice(-20, 20)), 1, Vg.Col(255, 255, 255), 4, 0);
                    H.Sound(SoundCue.Clean);
                    break;
                case FleetNews.Shielded:
                    Fx.Say(new Vector2(Corner(side).X + (Cell * 4), Corner(side).Y + (Cell * 4)), T("fleet.shielded"), Vg.Col(170, 214, 255), 1.15f, 1.5f);
                    H.Sound(SoundCue.Pet);
                    break;
            }
        }

        if (news.Any(n => n.Kind is FleetNews.Seen or FleetNews.Clear))
            H.Sound(news.Any(n => n.Kind == FleetNews.Seen) ? SoundCue.Coin : SoundCue.Clean);
        if (news.All(n => n.Kind == FleetNews.Miss))
            H.Sound(SoundCue.Sad);
        if (good == 0)
            return;
        if (side == Me)
        {
            hits += good;
            if (shot.Power == FleetPower.Salvo && good >= 3)
                Flag("fleet_salvo");
        }

        Mood(side, true, 1.1f);
        Mood(foe, false, 1.1f);
        H.Sound(side == Me ? SoundCue.Coin : SoundCue.Cranky);
    }

    private void Next()
    {
        if (match.Over)
        {
            var (mine, his) = (match.Sides[Foe].Sunk, match.Sides[Me].Sunk);
            Finish(mine, his, 40, T("fleet.score", mine, his));
            Outcome!.Facts.Add(T("fleet.facts", hits, shots));
            if (mine > his && his == 0)
                Flag("fleet_intact");
            return;
        }

        phase = Phase.Aim;
        wait = 0.1f;
        think = H.Dice(0.9f, 1.7f);
    }

    public override void After(float dt) => Common(dt);

    public override void Hud(List<HudPart> parts)
    {
        foreach (var side in new[] { Me, Foe })
        {
            var look = Looks(side);
            var on = phase != Phase.Place && match.Turn == side;
            parts.Add(new HudPart(v => TennisGame.Head(v, look), $"{FleetMatch.Fleet.Length - match.Sides[side].Sunk}", on ? Vg.Col(255, 232, 150) : 0, Wide: 2.1f));
            parts.Add(new HudPart(v => Spark(v), $"{match.Sides[side].Sparks}", on ? Vg.Col(255, 232, 150) : 0, Wide: 1.1f));
        }
    }

    private static void Spark(Vg v) => v.Fan(new Vector2(0, 0), new Vector2[] { new(3, -11), new(-7, 2), new(-1.4f, 2), new(-3, 11), new(7, -2.4f), new(1.4f, -2.4f) }, Vg.Col(255, 220, 90), MogPainter.Line, 1.5f);

    // ---------------- Medidas ----------------

    private float Room => H.Low - H.Top;

    /// <summary>Alto de la cubierta donde están los capitanes; en ventanas muy pequeñas se quita para que quepan los mapas.</summary>
    private float Deck => (Room - 84) / Size >= 17 ? 64 : phase == Phase.Place ? 26 : 0;

    private float Cell => Math.Max(10, Math.Min((W - 84) / (Size * 2), (Room - 13 - Label - Deck) / Size));

    private Vector2 Corner(int side) => new(side == Me ? (W / 2) - 30 - (Cell * Size) : (W / 2) + 30, H.Top + Label + 9);

    /// <summary>Alto del rótulo de cada cielo: en ventanas pequeñas la letra ocupa más.</summary>
    private float Label => Math.Max(12, H.Top * 0.36f);

    private float Foot => Corner(Me).Y + (Cell * Size);

    private Vector2 CellAt(int side, int c) => Corner(side) + (new Vector2((c % Size) + 0.5f, (c / Size) + 0.5f) * Cell);

    private int CellUnder(int side, Vector2 m)
    {
        var p = (m - Corner(side)) / Cell;
        return p.X is >= 0 and < Size && p.Y is >= 0 and < Size ? ((int)p.Y * Size) + (int)p.X : -1;
    }

    private Vector2 PowerAt(int i) => new(W / 2, Corner(Me).Y + ((i + 0.5f) * Cell * Size / 5));

    private Vector2 PowerHalf => new(19, Math.Min(17, (Cell * Size / 10) - 1));

    private static Vector2 ButtonHalf => new(46, 11);

    private Vector2 MixAt => new(Corner(Me).X + (Cell * 4) - 49, Math.Min(H.Low - 13, Foot + 20));

    private Vector2 ReadyAt => MixAt + new Vector2(98, 0);

    // ---------------- Dibujo ----------------

    public override void Draw(Vg v, float t)
    {
        Heaven(v, t);
        for (var side = 0; side < 2; side++)
        {
            Map(v, side, t);
            if (Deck < 60 || (phase == Phase.Place && side == Me))
                continue;
            var turn = phase == Phase.Place ? side == Foe : match.Turn == side && phase == Phase.Aim;
            var at = new Vector2(Corner(side).X + (Cell * 4), Math.Min(H.Low + 8, Foot + 64));
            GameArt.Mog(v, at.X, at.Y, 0.52f, Looks(side), Pose(side, turn, t), t, flip: false);
            if (turn && phase != Phase.Place && Outcome == null)
                TurnArrow(v, at.X + 34, at.Y - 40, t);
        }

        if (phase == Phase.Place)
        {
            Button(v, MixAt, ButtonHalf, T("fleet.mix"), Vg.Col(170, 196, 236), true);
            Button(v, ReadyAt, ButtonHalf, T("cards.ready"), Vg.Col(255, 208, 104), true);
        }
        else
        {
            Powers(v, t);
        }

        if (phase == Phase.Shot)
            Shell(v, t);
    }

    public override void DrawFront(Vg v, float t)
    {
        DrawBanner(v);
        Rules(v, "duo.Fleet.desc");
    }

    /// <summary>Los proyectiles: suben en arco desde la cubierta de quien dispara.</summary>
    private void Shell(Vg v, float t)
    {
        var side = match.Turn;
        var from = new Vector2(Corner(side).X + (Cell * 4), Foot + 18);
        foreach (var c in match.Area(shot.Power, shot.Cell))
        {
            var to = CellAt(1 - side, c);
            for (var i = 5; i >= 0; i--)
            {
                var k = Math.Clamp(flight - (i * 0.035f), 0, 1);
                var p = Vector2.Lerp(from, to, k) - new Vector2(0, MathF.Sin(k * MathF.PI) * 70);
                if (i > 0)
                {
                    v.Circle(p.X, p.Y, 4.4f - (i * 0.6f), Vg.Col(255, 230, 190, 120 - (i * 18)));
                    continue;
                }

                MogPainter.DrawPom(v, PomShape.Round, SideColor(side), p, 5.4f, MogPainter.Line, t * 8);
            }
        }
    }

    private void Powers(Vg v, float t)
    {
        var mine = phase == Phase.Aim && match.Turn == Me && wait <= 0 && Outcome == null;
        var half = PowerHalf;
        for (var i = 0; i < 5; i++)
        {
            var p = (FleetPower)i;
            var at = PowerAt(i);
            var can = match.Sides[Me].Sparks >= FleetMatch.Price(p) && !(p == FleetPower.Shield && match.Sides[Me].Shield);
            var on = mine && power == p;
            var hot = In(Mouse, at, half);
            Craft.Round(v, at.X - half.X, at.Y - half.Y, at.X + half.X, at.Y + half.Y, 6, on ? Vg.Col(255, 214, 100) : can ? Vg.Col(150, 104, 74) : Vg.Col(96, 84, 92), MogPainter.Line, 1.6f);
            Craft.Round(v, at.X - half.X + 1.8f, at.Y - half.Y + 1.8f, at.X + half.X - 1.8f, at.Y + half.Y - 2.6f, 5, !can ? Vg.Col(150, 140, 146) : hot && mine ? Vg.Col(255, 252, 240) : Vg.Col(250, 232, 200));
            var k = Math.Min(1, half.Y / 16);
            var paid = p != FleetPower.Cannon;
            Tool(v.At(at + new Vector2(paid ? -6 : 0, 0), 0, k), p, t);
            if (paid)
            {
                Spark(v.At(at + new Vector2(8, -5 * k), 0, 0.46f * k));
                Digit(v, FleetMatch.Price(p).ToString(), at.X + 8, at.Y + (6.6f * k), 11.5f, can ? Vg.Col(255, 246, 210) : Vg.Col(220, 210, 210), Vg.Col(74, 44, 48));
            }

            if (!hot)
                continue;
            ImGui.SetTooltip(T("fleet.power" + i) + "\n" + T("fleet.tip" + i));
            if (mine && can)
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }
    }

    internal static void Tool(Vg v, FleetPower p, float t)
    {
        switch (p)
        {
            case FleetPower.Cannon:
                var m = v.At(new Vector2(-1, 1), -0.5f);
                Craft.Round(m, -10, -5, 11, 5, 4, Vg.Col(96, 104, 130), MogPainter.Line, 1.5f);
                m.Line(-6, -2.6f, 7, -2.6f, Vg.Col(190, 200, 222), 1.6f);
                Craft.Round(m, 8, -6, 13, 6, 1.6f, Craft.Gold, MogPainter.Line, 1.4f);
                v.Circle(-2, 7, 5, Vg.Col(170, 112, 72), MogPainter.Line, 1.5f);
                v.Circle(-2, 7, 1.6f, Craft.Gold);
                break;
            case FleetPower.Scope:
                var s = v.At(Vector2.Zero, -0.6f);
                Craft.Round(s, -10, -3, 0, 3, 1.2f, Vg.Col(184, 122, 78), MogPainter.Line, 1.4f);
                Craft.Round(s, -1, -4.4f, 9, 4.4f, 1.4f, Craft.Gold, MogPainter.Line, 1.4f);
                s.Ellipse(9.4f, 0, 1.8f, 4.4f, Vg.Col(180, 226, 255), MogPainter.Line, 1.2f);
                break;
            case FleetPower.Salvo:
                foreach (var (x, y) in stackalloc[] { (0f, 0f), (-6.4f, 0f), (6.4f, 0f), (0f, -6.4f), (0f, 6.4f) })
                    MogPainter.DrawPom(v, PomShape.Round, Vg.Col(236, 96, 92), new Vector2(x, y), 3.4f, MogPainter.Line, t);
                break;
            case FleetPower.Shield:
                GameArt.Shield(v.At(Vector2.Zero, 0, 0.76f));
                break;
            default:
                for (var i = 0; i < 3; i++)
                {
                    var y = -6 + (i * 6);
                    v.Curve(-9, y + 1, 0, y - 4, 7 - (i % 2 * 3), y, Vg.Col(60, 110, 120), 3.6f);
                    v.Curve(-9, y + 1, 0, y - 4, 7 - (i % 2 * 3), y, Vg.Col(140, 220, 210), 2);
                }

                break;
        }
    }

    /// <summary>Un cielo: marco de latón, cuadrícula, islas, dirigibles y niebla.</summary>
    private void Map(Vg v, int side, float t)
    {
        var (c, wide) = (Corner(side), Cell * Size);
        var mine = side == Me;
        Craft.Round(v, c.X - 6, c.Y - 6, c.X + wide + 6, c.Y + wide + 7, 7, Vg.Col(24, 20, 50, 110));
        Craft.Round(v, c.X - 6, c.Y - 7, c.X + wide + 6, c.Y + wide + 5, 7, Vg.Col(150, 96, 66), MogPainter.Line, 2);
        Craft.Round(v, c.X - 3, c.Y - 4, c.X + wide + 3, c.Y + wide + 2.4f, 4, Craft.Gold, Vg.Col(120, 74, 48), 1.2f);
        GameArt.Grad(v, c.X, c.Y, c.X + wide, c.Y + wide, mine ? Vg.Col(124, 190, 240) : Vg.Col(108, 150, 222), mine ? Vg.Col(178, 224, 250) : Vg.Col(160, 190, 240));
        Center(v, mine ? T("fleet.my_sky") : T("fleet.his_sky", Rival.MogName), c.X + (wide / 2), c.Y - 8 - Label, 12, wide, SideInk(side), one: true, edge: Vg.Col(50, 34, 70, 220));
        for (var i = 1; i < Size; i++)
        {
            v.Line(c.X + (i * Cell), c.Y, c.X + (i * Cell), c.Y + wide, Vg.Col(255, 255, 255, 84), 1);
            v.Line(c.X, c.Y + (i * Cell), c.X + wide, c.Y + (i * Cell), Vg.Col(255, 255, 255, 84), 1);
        }

        foreach (var i in match.Islands)
            Island(v.At(CellAt(side, i), 0, Cell / 26), t + i);
        var s = match.Sides[side];
        var end = Outcome != null;
        foreach (var ship in s.Ships)
        {
            if (!mine && !ship.Sunk && !end)
                continue;
            if (ship == moving)
                continue;
            Craftship(v, side, ship, t);
        }

        // Lo que se ha visto con el catalejo: solo la silueta de esa parte.
        for (var i = 0; i < s.Marks.Length; i++)
        {
            var at = CellAt(side, i);
            var k = Cell / 26;
            var m = v.At(at, 0, k * (1 + (pop[side][i] * 0.16f)));
            switch (s.Marks[i])
            {
                case FleetMark.Fog when !mine && !end && !match.Islands.Contains(i):
                    Fog(m, i, t);
                    break;
                case FleetMark.Miss:
                    m.Circle(0, 0, 5.4f, 0, Vg.Col(255, 255, 255, 220), 2);
                    m.Circle(0, 0, 1.8f, Vg.Col(255, 255, 255, 230));
                    break;
                case FleetMark.Clear when !match.Islands.Contains(i):
                    m.Circle(0, 0, 2, Vg.Col(255, 255, 255, 150));
                    break;
                case FleetMark.Seen when !mine:
                    m.Ellipse(0, 0, 9.4f, 8, Vg.Col(255, 214, 110, 150 + (int)(50 * MathF.Sin(t * 5))), Vg.Col(150, 90, 50), 1.6f);
                    Digit(m, "?", 0, 0, 13, Vg.Col(255, 250, 230), Vg.Col(120, 70, 50));
                    break;
                case FleetMark.Seen:
                    m.Circle(0, 0, 10 + MathF.Sin(t * 5), 0, Vg.Col(255, 226, 110), 2);
                    break;
                case FleetMark.Hit:
                    if (!mine)
                        m.Ellipse(0, 0, 10, 8.4f, Vg.Col(120, 84, 96, 200), Vg.Col(60, 36, 52), 1.5f);
                    Craft.Flame(m, 0, 7, 11, 16, t, i);
                    m.Circle(3 + (MathF.Sin((t * 2) + i) * 2), -10 - ((t * 7 % 8) * 0.8f), 3.4f, Vg.Col(80, 72, 90, 110));
                    break;
            }
        }

        if (mine && s.Shield)
        {
            var glow = 0.5f + (0.5f * MathF.Sin(t * 3));
            Craft.Round(v, c.X, c.Y, c.X + wide, c.Y + wide, 5, Vg.Col(150, 214, 255, 34 + (int)(20 * glow)), Vg.Col(190, 234, 255, 210), 2.4f);
        }

        if (moving != null && mine)
            Carrying(v, t);
        if (Outcome != null || phase != Phase.Aim || match.Turn != Me || wait > 0)
            return;
        Aim(v, side, t);
    }

    private static uint SideInk(int side) => side == Me ? Vg.Col(255, 206, 196) : Vg.Col(200, 224, 255);

    /// <summary>El que se está colocando: sombra verde o roja donde caería.</summary>
    private void Carrying(Vg v, float t)
    {
        var s = moving!;
        var (x, y) = Spot();
        var ok = match.Fits(Me, x, y, s.Length, s.Down, s);
        foreach (var i in new Airship { X = x, Y = y, Down = s.Down, Length = s.Length }.Cells().Where((_, i) => (s.Down ? x : x + i) is >= 0 and < Size && (s.Down ? y + i : y) is >= 0 and < Size))
        {
            if (i < 0 || i >= Size * Size)
                continue;
            var at = CellAt(Me, i);
            v.Rect(at.X - (Cell / 2) + 1, at.Y - (Cell / 2) + 1, at.X + (Cell / 2) - 1, at.Y + (Cell / 2) - 1, ok ? Vg.Col(140, 230, 130, 150) : Vg.Col(240, 110, 100, 150));
        }

        var mid = Mouse - grab + (new Vector2(s.Down ? 0 : s.Length - 1, s.Down ? s.Length - 1 : 0) * Cell / 2);
        Ship(v.At(mid, s.Down ? MathF.PI / 2 : 0, Cell / 26), s.Length, 0, false, t);
    }

    /// <summary>La mira sobre la casilla (o el cuadro) que tocaría.</summary>
    private void Aim(Vg v, int side, float t)
    {
        if (side != (power == FleetPower.Breeze ? Me : Foe))
            return;
        var cell = CellUnder(side, Mouse);
        if (cell < 0)
            return;
        var ok = match.Can(new FleetMove(power, cell));
        var col = ok ? Vg.Col(255, 232, 120) : Vg.Col(240, 120, 110);
        var area = power == FleetPower.Breeze ? match.ShipAt(Me, cell)?.Cells() ?? new[] { cell } : match.Area(power, cell);
        foreach (var i in area)
        {
            var at = CellAt(side, i);
            var r = (Cell / 2) - 1;
            v.Rect(at.X - r, at.Y - r, at.X + r, at.Y + r, Vg.WithAlpha(col, 0.34f), col, 1.8f);
        }

        if (!ok)
            return;
        ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        if (power != FleetPower.Cannon)
            return;
        var m = v.At(CellAt(side, cell), t * 1.2f, Cell / 26);
        m.Circle(0, 0, 8.4f, 0, Vg.Col(226, 70, 76), 2);
        for (var i = 0; i < 4; i++)
        {
            var (s, c) = MathF.SinCos(i * MathF.PI / 2);
            m.Line(c * 5, s * 5, c * 12, s * 12, Vg.Col(226, 70, 76), 2.2f);
        }
    }

    private void Craftship(Vg v, int side, Airship s, float t)
    {
        var mid = (CellAt(side, (s.Y * Size) + s.X) + CellAt(side, s.Cells().Last())) / 2;
        mid += new Vector2(MathF.Sin(t + s.X), MathF.Cos((t * 1.2f) + s.Y)) * 0.8f;
        Ship(v.At(mid, s.Down ? MathF.PI / 2 : 0, Cell / 26), s.Length, s.Hits, s.Sunk, t);
    }

    /// <summary>Dirigible visto desde arriba, con la proa a la derecha. Cada casilla mide 26.</summary>
    internal static void Ship(Vg v, int length, int hits, bool sunk, float t)
    {
        var half = (length * 13f) - 2;
        var col = length switch { 4 => Vg.Col(232, 98, 96), 3 => Vg.Col(250, 186, 84), _ => Vg.Col(128, 200, 140) };
        if (sunk)
            col = Vg.Mix(col, Vg.Col(86, 76, 98), 0.74f);
        var ink = MogPainter.Line;
        var light = sunk ? Vg.Col(150, 142, 160) : Vg.Col(255, 248, 232);
        v.At(new Vector2(3, 5)).Ellipse(0, 0, half, 9.4f, Vg.Col(40, 60, 110, 70));

        // Timones y hélices.
        foreach (var s in stackalloc[] { -1, 1 })
        {
            v.Fan(new Vector2(-half + 5, s * 7), new Vector2[] { new(-half + 11, s * 4), new(-half - 1, s * 11.6f), new(-half - 2.4f, s * 8), new(-half + 2, s * 2) }, Vg.Darken(col, 0.2f), ink, 1.3f);
            var hub = new Vector2(length == 2 ? -1 : -half * 0.32f, s * 10.4f);
            v.Line(hub.X, s * 6, hub.X, hub.Y, ink, 2.6f);
            var spin = sunk ? 0.4f : t * 14;
            v.Line(hub.X - (MathF.Cos(spin) * 5), hub.Y, hub.X + (MathF.Cos(spin) * 5), hub.Y, Vg.Col(240, 226, 206), 2);
            v.Circle(hub.X, hub.Y, 1.7f, Craft.Gold, ink, 1);
        }

        v.Ellipse(0, 0, half, 9.2f, Vg.Darken(col, 0.18f), ink, 1.8f);
        v.Ellipse(0.4f, -0.8f, half - 1.4f, 7.6f, col);

        // Gajos de la lona, más claros en el centro.
        for (var i = -length; i <= length; i++)
        {
            var x = i * half / (length + 0.6f);
            var h = 8.6f * MathF.Sqrt(Math.Max(0, 1 - (x * x / (half * half))));
            if (i % 2 == 0)
                v.Fan(new Vector2(x, 0), new Vector2[] { new(x - 3.2f, -h * 0.94f), new(x + 3.2f, -h * 0.94f), new(x + 3.2f, h * 0.94f), new(x - 3.2f, h * 0.94f) }, Vg.WithAlpha(light, 0.62f));
        }

        v.Line(-half + 4, 0, half - 4, 0, Vg.Darken(col, 0.4f), 1.2f);
        v.Ellipse(half - 4.4f, 0, 4, 5, Craft.Gold, ink, 1.3f);
        v.Curve(-half * 0.7f, -5, 0, -8, half * 0.7f, -5, Vg.Col(255, 255, 255, 150), 1.5f);
        MogPainter.DrawPom(v, PomShape.Round, sunk ? Vg.Col(120, 104, 124) : Vg.Col(236, 84, 100), Vector2.Zero, 4.4f, ink, t);
        for (var i = 0; i < length; i++)
        {
            if (!sunk || (hits >> i & 1) == 0)
                continue;
            var x = ((i - ((length - 1) / 2f)) * 26);
            v.Line(x - 4.4f, -4.4f, x + 4.4f, 4.4f, Vg.Col(60, 30, 44), 3.4f);
            v.Line(x + 4.4f, -4.4f, x - 4.4f, 4.4f, Vg.Col(60, 30, 44), 3.4f);
        }
    }

    internal static void Fog(Vg v, int i, float t)
    {
        var a = MathF.Sin((t * 0.8f) + (i * 1.3f)) * 1.4f;
        var shade = (i / Size) + (i % Size);
        var col = shade % 2 == 0 ? Vg.Col(232, 236, 252) : Vg.Col(218, 224, 246);
        v.Circle(-5 + a, 3, 9.4f, Vg.Darken(col, 0.08f));
        v.Circle(6 + a, 4, 8.6f, Vg.Darken(col, 0.08f));
        v.Circle(1 + a, -3, 9.6f, col);
        v.Circle(-3 + a, -4.6f, 5.4f, Vg.Lighten(col, 0.6f));
    }

    private static void Island(Vg v, float t)
    {
        var y = MathF.Sin(t * 1.1f) * 0.8f;
        v.Ellipse(2, 9, 9, 3, Vg.Col(40, 60, 110, 60));
        v.Fan(new Vector2(0, y + 3), new Vector2[] { new(-10, y), new(10, y), new(5, y + 7), new(1, y + 11), new(-4, y + 7) }, Vg.Col(164, 122, 96), Vg.Col(92, 62, 60), 1.4f);
        v.Ellipse(0, y - 0.6f, 10.6f, 4.2f, Vg.Col(132, 196, 110), Vg.Col(66, 116, 72), 1.4f);
        v.Rect(-1, y - 7, 1, y - 1, Vg.Col(140, 96, 72));
        v.Circle(0, y - 8.6f, 4.8f, Vg.Col(108, 176, 100), Vg.Col(60, 108, 72), 1.2f);
        v.Circle(-1.4f, y - 10, 2, Vg.Col(160, 214, 134));
    }

    /// <summary>Cielo del atardecer sobre un mar de nubes, con islas a lo lejos y la cubierta de madera de cada capitán.</summary>
    private void Heaven(Vg v, float t)
    {
        var w = W;
        var sp = GameArt.Spare;
        GameArt.Grad(v, -sp, -sp, w + sp, 190, Vg.Col(92, 104, 190), Vg.Col(246, 172, 170));
        GameArt.Grad(v, -sp, 190, w + sp, 344, Vg.Col(246, 172, 170), Vg.Col(255, 226, 186));
        v.Circle(w / 2, 196, 60, Vg.Col(255, 240, 190, 50));
        v.Circle(w / 2, 196, 38, Vg.Col(255, 246, 206));
        for (var i = 0; i < 18; i++)
            v.Star((i * 71.3f) % w, 6 + (i * 31 % 60), 1 + (0.7f * MathF.Sin((t * 2) + i)), Vg.Col(255, 250, 220, 190));
        for (var i = 0; i < 4; i++)
        {
            var x = (((i * 157f) + (t * (3 + i))) % (w + 160)) - 80;
            GameArt.Cloud(v, x, 40 + (i * 37), 0.7f + (i % 2 * 0.3f), Vg.Col(255, 240, 240), Vg.Col(222, 176, 206), 0);
        }

        // Mar de nubes en tres capas.
        for (var k = 0; k < 3; k++)
        {
            var col = Vg.Mix(Vg.Col(222, 176, 214), Vg.Col(255, 250, 246), k / 2f);
            for (var i = 0; i < (w / 34) + 3; i++)
            {
                var x = (i * 34f) - 34 + ((t * (3 + (k * 3))) % 34);
                v.Circle(x, 262 + (k * 22), 24 + (i * 7 % 9), col);
            }

            v.Rect(-sp, 270 + (k * 22), w + sp, 344, col);
        }

        GameArt.Grad(v, -sp, 296, w + sp, 344, Vg.Col(240, 190, 214, 0), Vg.Col(236, 180, 208, 190));
        if (Deck < 60)
            return;
        for (var side = 0; side < 2; side++)
        {
            // Proa de madera con barandilla, faroles y banderín.
            var (x, half, y) = (Corner(side).X + (Cell * 4), Cell * 4, Foot + 42);
            var wood = Vg.Col(188, 124, 82);
            v.Fan(new Vector2(x, y + 20), new Vector2[] { new(x - half, y), new(x + half, y), new(x + (half * 0.8f), y + 34), new(x + (half * 0.5f), y + 62), new(x - (half * 0.5f), y + 62), new(x - (half * 0.8f), y + 34) }, wood, MogPainter.Line, 2);
            for (var i = 1; i < 4; i++)
                v.Line(x - half + (i * 5.6f), y + (i * 10), x + half - (i * 5.6f), y + (i * 10), Vg.Darken(wood, 0.3f), 1.3f);
            v.Rect(x - half - 3, y - 4, x + half + 3, y + 3, Vg.Lighten(wood, 0.2f), MogPainter.Line, 1.6f);
            v.Line(x - half + 2, y + 7, x + half - 2, y + 7, SideColor(side), 3);
            foreach (var s in stackalloc[] { -1, 1 })
            {
                var p = new Vector2(x + (s * (half - 6)), y - 4);
                v.Line(p.X, p.Y, p.X, p.Y - 15, Vg.Col(120, 76, 56), 3);
                v.Circle(p.X, p.Y - 19, 11, Vg.Col(255, 224, 130, 60));
                v.Circle(p.X, p.Y - 19, 5, Vg.Col(255, 226, 136), MogPainter.Line, 1.4f);
            }
        }
    }
}
