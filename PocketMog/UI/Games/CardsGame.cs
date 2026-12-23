using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Game;
using PocketMog.Pet;

namespace PocketMog.UI.Games;

/// <summary>
/// Tríada kupo: duelo de cartas con las criaturas de las aventuras, al mejor de tres rondas. Primero se elige la mano sin pasarse de
/// estrellas y luego se ponen cartas por turnos en una mesa de tres por tres. Las reglas están en <see cref="CardMatch"/>.
/// </summary>
internal sealed class CardsGame : VersusGame
{
    private const float CardW = 60, CardH = 78, Rounds = 3;

    private readonly bool[] picked = new bool[CardDeck.Offer];
    private readonly int[] wins = new int[2];
    private readonly List<Turning> turning = new();
    private readonly float[] landed = new float[9];
    private CardDef[] offer = Array.Empty<CardDef>();
    private CardMatch match = new();
    private Phase phase = Phase.Draft;
    private int round;
    private int first;
    private int held = -1;
    private bool drag;
    private bool boost;
    private float wait;
    private bool scored;
    private float think;
    private int captures;
    private int bestTurn;
    private int hover = -1;

    public CardsGame(GameHost host)
        : base(host)
    {
        first = host.Rng.Next(2);
        Draft();
    }

    private enum Phase
    {
        /// <summary>Se eligen las cinco cartas.</summary>
        Draft,
        Play,

        /// <summary>Se ve cómo ha quedado la ronda.</summary>
        Close,
    }

    /// <summary>Carta que se está dando la vuelta: cuándo empieza y de quién era.</summary>
    private record struct Turning(int Cell, float Delay, float Age, int From, FlipKind Kind);

    /// <summary>Lo que hay en juego, para las pruebas.</summary>
    public (bool Draft, bool MyTurn, CardMatch Match) Look => (phase == Phase.Draft, phase == Phase.Play && match.Turn == Me && wait <= 0, match);

    public override string Hint => phase switch
    {
        Phase.Draft => T("cards.hint_draft", CardDeck.Hand, CardDeck.Budget),
        Phase.Play when match.Turn == Foe => T("hang2.rival_turn", Rival.MogName),
        Phase.Play when held < 0 => T("cards.hint_pick"),
        Phase.Play => T("cards.hint_put"),
        _ => string.Empty,
    };

    // ---------------- Partida ----------------

    private void Draft()
    {
        phase = Phase.Draft;
        scored = false;
        offer = CardDeck.Deal(H.Rng);
        Array.Clear(picked);
        turning.Clear();
        Array.Clear(landed);
        held = -1;
        boost = false;
    }

    private int Count => picked.Count(p => p);

    private int Stars => offer.Where((_, i) => picked[i]).Sum(c => c.Stars);

    private bool Ready => Count == CardDeck.Hand && Stars <= CardDeck.Budget;

    private void Begin()
    {
        var tiles = new CardSign?[9];
        foreach (var cell in Enumerable.Range(0, 9).OrderBy(_ => H.Rng.Next()).Take(H.By(1, 2, 3)))
            tiles[cell] = (CardSign)H.Rng.Next(4);
        match = new CardMatch { Same = !H.Easy, Plus = H.Hard, Tiles = tiles, Turn = (first + round) % 2 };
        var mine = offer.Where((_, i) => picked[i]).ToArray();
        var his = CardBrain.Choose(CardDeck.Deal(H.Rng), H.Level, H.Rng);
        for (var i = 0; i < CardDeck.Hand; i++)
            (match.Hands[Me][i], match.Hands[Foe][i]) = (mine[i], his[i]);
        phase = Phase.Play;
        wait = 0.7f;
        think = H.Dice(1.2f, 1.9f);
        Banner(match.Turn == Me ? T("cards.you_start") : T("cards.rival_starts", Rival.MogName), Vg.Col(255, 226, 130), 1.3f);
        H.Sound(SoundCue.Coin);
    }

    public override void Update(float dt, in GameInput input)
    {
        Tick(dt);
        Mouse = input.Mouse;
        Turn(dt);
        if (phase == Phase.Draft)
        {
            hover = Array.FindIndex(Enumerable.Range(0, CardDeck.Offer).ToArray(), i => In(Mouse, OfferAt(i).At, OfferAt(i).Half));
            if (!input.Click)
                return;
            if (hover >= 0)
            {
                if (!picked[hover] && Count >= CardDeck.Hand)
                    return;
                picked[hover] = !picked[hover];
                H.Sound(SoundCue.Click);
            }
            else if (In(Mouse, ReadyAt, ButtonHalf) && Ready)
            {
                Begin();
            }
            else if (In(Mouse, AutoAt, ButtonHalf))
            {
                // Una mano al azar de las que aprovechan bien las estrellas.
                var good = CardDeck.Hands(offer).Take(8).ToArray();
                var pick = good[H.Rng.Next(good.Length)];
                for (var i = 0; i < offer.Length; i++)
                    picked[i] = pick.Contains(offer[i]);
                H.Sound(SoundCue.Click);
            }

            return;
        }

        if (wait > 0)
        {
            wait -= dt;
            if (wait <= 0 && phase == Phase.Close)
                NextRound();
            return;
        }

        if (match.Turn == Foe)
        {
            think -= dt;
            if (think <= 0)
                Put(CardBrain.Pick(match, H.Level, H.Rng));
            return;
        }

        MyTurn(input);
    }

    private void MyTurn(in GameInput input)
    {
        hover = Enumerable.Range(0, CardDeck.Hand).Where(i => match.Hands[Me][i] != null && In(Mouse, HandAt(Me, i).At, HandAt(Me, i).Half)).DefaultIfEmpty(-1).First();
        var cell = CellUnder(Mouse);
        if (input.RightClick)
            (held, drag) = (-1, false);
        if (input.Click)
        {
            if (hover >= 0)
            {
                (held, drag) = (held == hover ? -1 : hover, held != hover);
                H.Sound(SoundCue.Click);
                return;
            }

            if (match.Boost[Me] && In(Mouse, BoostAt, new Vector2(15, 15)))
            {
                boost = !boost;
                H.Sound(SoundCue.Click);
                return;
            }

            if (held >= 0 && cell >= 0)
                Put(new CardMove(held, cell, boost));
            return;
        }

        // Soltarla encima de una casilla también vale.
        if (!drag || input.Held)
            return;
        drag = false;
        if (held >= 0 && cell >= 0)
            Put(new CardMove(held, cell, boost));
    }

    private int CellUnder(Vector2 m)
    {
        for (var c = 0; c < 9; c++)
        {
            if (In(m, CellAt(c), new Vector2(CardW, CardH) * BoardK * 0.52f) && match.Board[c] == null)
                return c;
        }

        return -1;
    }

    private void Put(CardMove move)
    {
        if (!match.Can(move))
            return;
        var side = match.Turn;
        var flips = match.Play(move);
        landed[move.Cell] = 0.35f;
        (held, drag, boost) = (-1, false, false);
        var at = CellAt(move.Cell);
        Fx.Burst(BitShape.Smoke, at + new Vector2(0, 26), 6, 40, Vg.Col(255, 240, 220), 4, -10, 0.45f);
        H.Sound(SoundCue.Click);
        var last = 0f;
        foreach (var f in flips)
        {
            var delay = 0.3f + (f.Wave * 0.55f) + (f.Kind is FlipKind.Beat ? 0.1f : 0);
            turning.Add(new Turning(f.Cell, delay, 0, 1 - side, f.Kind));
            last = Math.Max(last, delay);
        }

        // Los letreros de las jugadas buenas.
        var special = flips.Any(f => f.Kind == FlipKind.Plus) ? "cards.plus" : flips.Any(f => f.Kind == FlipKind.Same) ? "cards.same" : null;
        var combo = flips.Count(f => f.Kind == FlipKind.Combo);
        if (special != null)
            Banner(combo > 0 ? T(special) + " " + T("cards.combo") : T(special), Vg.Col(255, 220, 110), 1.3f + last);
        if (side == Me)
        {
            captures += flips.Count;
            bestTurn = Math.Max(bestTurn, flips.Count);
            if (combo > 0)
                Flag("cards_combo");
        }

        if (flips.Count > 0)
            Mood(side, true, 0.9f + last);
        if (flips.Count > 1)
            Mood(1 - side, false, 0.9f + last);
        wait = 0.55f + last + (flips.Count > 0 ? 0.35f : 0);
        think = H.Dice(0.9f, 1.7f);
        if (!match.Over)
            return;
        phase = Phase.Close;
        wait += 2.4f;
    }

    private void Turn(float dt)
    {
        for (var i = 0; i < landed.Length; i++)
            landed[i] = Math.Max(0, landed[i] - dt);
        for (var i = turning.Count - 1; i >= 0; i--)
        {
            var f = turning[i];
            if (f.Delay > 0)
            {
                f.Delay -= dt;
                if (f.Delay <= 0)
                {
                    var side = 1 - f.From;
                    Fx.Burst(BitShape.Star, CellAt(f.Cell), f.Kind == FlipKind.Beat ? 5 : 10, 110, Vg.Lighten(SideColor(side), 0.4f), 3.4f, 120, 0.6f);
                    H.Note(Math.Clamp(turning.Count + (side == Me ? 3 : 0), 0, 7));
                }

                turning[i] = f;
                continue;
            }

            f.Age += dt;
            turning[i] = f;
            if (f.Age > 0.4f)
                turning.RemoveAt(i);
        }

        // Al acabar la última vuelta se dice quién se lleva la ronda.
        if (phase != Phase.Close || turning.Count > 0 || wait > 2.4f || scored)
            return;
        scored = true;
        var (mine, his) = (match.Score(Me), match.Score(Foe));
        if (mine == his)
        {
            Banner(T("cards.round_draw", mine, his), Vg.Col(255, 240, 200), 2.2f);
            H.Sound(SoundCue.Pet);
            return;
        }

        var won = mine > his ? Me : Foe;
        wins[won]++;
        if (won == Me && mine >= 9)
            Flag("cards_sweep");
        Mood(won, true, 2.2f);
        Mood(1 - won, false, 2.2f);
        Banner(won == Me ? T("cards.round_you", mine, his) : T("cards.round_rival", Rival.MogName, his, mine), won == Me ? Vg.Col(196, 246, 170) : Vg.Col(255, 186, 170), 2.2f);
        H.Sound(won == Me ? SoundCue.Celebrate : SoundCue.Sad);
    }

    private void NextRound()
    {
        round++;
        if (round < Rounds && wins.Max() < 2)
        {
            Draft();
            return;
        }

        Finish(wins[Me], wins[Foe], 40, T("cards.score", wins[Me], wins[Foe]));
        Outcome!.Facts.Add(T("cards.facts", captures, bestTurn));
    }

    public override void After(float dt)
    {
        base.After(dt);
        Turn(dt);
    }

    public override void Hud(List<HudPart> parts)
    {
        var turn = phase == Phase.Play ? match.Turn : -1;
        var live = phase != Phase.Draft;
        foreach (var side in new[] { Me, Foe })
        {
            var look = Looks(side);
            parts.Add(new HudPart(v => TennisGame.Head(v, look), live ? match.Score(side).ToString() : string.Empty, turn == side ? Vg.Col(255, 232, 150) : 0, Wide: 2.1f));
            var n = wins[side];
            parts.Add(new HudPart(v =>
            {
                for (var i = 0; i < 2; i++)
                    GardenPainter.FatStar(v, -5 + (i * 11), 0, 5.4f, i < n ? Vg.Col(255, 216, 90) : Vg.Col(104, 90, 96));
            }, string.Empty));
        }

        parts.Add(new HudPart(v => Back(v.At(Vector2.Zero, 0.12f, 0.3f), Vg.Col(150, 110, 190)), $"{Math.Min(round + 1, (int)Rounds)}/{(int)Rounds}"));
    }

    // ---------------- Medidas ----------------

    private float Tall => H.Low - H.Top - 12;

    private float Mid => (H.Top + H.Low) / 2;

    private float BoardK => Math.Min(1.06f, Math.Min(Tall / (3 * (CardH + 5)), (W - 230) / (3 * (CardW + 5))));

    private float HandK => Math.Min(0.96f, Math.Min(Tall / (3 * (CardH + 4)), ((W - (3 * (CardW + 5) * BoardK)) / 2 - 14) / (2 * (CardW + 4))));

    private Vector2 CellAt(int c) => new((W / 2) + (((c % 3) - 1) * (CardW + 5) * BoardK), Mid + (((c / 3) - 1) * (CardH + 5) * BoardK));

    private (Vector2 At, Vector2 Half) HandAt(int side, int i)
    {
        var k = HandK;
        var x = 7 + ((i % 2) + 0.5f) * (CardW + 4) * k;
        var y = Mid + (((i / 2) - 1) * (CardH + 4) * k);
        return (new Vector2(side == Me ? x : W - x, y), new Vector2(CardW, CardH) * k / 2);
    }

    private Vector2 MogAt(int side)
    {
        var x = 7 + (1.5f * (CardW + 4) * HandK);
        return new Vector2(side == Me ? x : W - x, Mid + (1.46f * (CardH + 4) * HandK));
    }

    private Vector2 BoostAt => new((W / 2) - (((1.5f * (CardW + 5)) + 14) * BoardK), Mid + (((1.5f * (CardH + 5)) - 5) * BoardK));

    private float OfferK => Math.Min(1.12f, Math.Min((Tall - 48 - Label) / (2 * (CardH + 7)), (W - 130) / (4 * (CardW + 7))));

    private (Vector2 At, Vector2 Half) OfferAt(int i)
    {
        var k = OfferK;
        var y = Mid - 14 + (Label / 2) + (((i / 4) - 0.5f) * (CardH + 7) * k);
        return (new Vector2((W / 2) + (((i % 4) - 1.5f) * (CardW + 7) * k), y), new Vector2(CardW, CardH) * k / 2);
    }

    private static Vector2 ButtonHalf => new(52, 11);

    private float ButtonY => Math.Min(H.Low - 14, Mid - 14 + (Label / 2) + ((CardH + 7) * OfferK) + 15);

    /// <summary>Alto del rótulo de arriba: en ventanas pequeñas la letra ocupa más.</summary>
    private float Label => Math.Max(15, H.Top * 0.38f);

    private Vector2 ReadyAt => new((W / 2) + 58, ButtonY);

    private Vector2 AutoAt => new((W / 2) - 58, ButtonY);

    // ---------------- Dibujo ----------------

    public override void Draw(Vg v, float t)
    {
        Parlour(v, t);
        if (phase == Phase.Draft)
        {
            DraftTable(v, t);
            return;
        }

        Tray(v, t);
        foreach (var side in stackalloc[] { Me, Foe })
        {
            var turn = phase == Phase.Play && match.Turn == side && wait <= 0;
            var at = MogAt(side);
            GameArt.Mog(v, at.X, at.Y, 0.6f * HandK, Looks(side), Pose(side, turn, t), t);
            if (turn)
                TurnArrow(v, at.X, at.Y - (92 * HandK), t);
            for (var i = 0; i < CardDeck.Hand; i++)
            {
                var (p, half) = HandAt(side, i);
                if (match.Hands[side][i] is not { } card)
                {
                    Craft.Round(v, p.X - half.X + 2, p.Y - half.Y + 2, p.X + half.X - 2, p.Y + half.Y - 2, 5, Vg.Col(40, 22, 40, 60));
                    continue;
                }

                if (side == Me && i == held && drag)
                    continue;
                var up = side == Me && turn && (i == hover || i == held);
                var m = v.At(p + new Vector2(0, up ? -4 : 0), side == Me && i == held ? MathF.Sin(t * 5) * 0.03f : 0, HandK * (up ? 1.05f : 1));
                if (side == Me && i == held)
                    Craft.Round(m, -CardW / 2 - 4, -CardH / 2 - 4, CardW / 2 + 4, CardH / 2 + 4, 8, Vg.Col(255, 222, 110, 190));
                Card(m, card, side, 0, t + i);
                if (up)
                    Tell(card);
            }
        }

        Token(v, t);
        if (held < 0 || !drag || match.Hands[Me][held] is not { } mine)
            return;
        Card(v.At(Mouse, MathF.Sin(t * 6) * 0.04f, BoardK), mine, Me, boost ? 1 : 0, t);
    }

    public override void DrawFront(Vg v, float t)
    {
        DrawBanner(v);
        Rules(v, "duo.Cards.desc");
    }

    /// <summary>El nombre y los datos de la carta que hay bajo el ratón.</summary>
    private static void Tell(CardDef card) => ImGui.SetTooltip($"{SkillText.Foe(card.Id)}\n{T("cards.stars", card.Stars)} · {T("cards.sign." + card.Sign.ToString().ToLowerInvariant())}");

    private void DraftTable(Vg v, float t)
    {
        var top = OfferAt(0).At.Y - (CardH * OfferK / 2) - 8 - Label;
        var over = Stars > CardDeck.Budget;
        Center(v, T("cards.draft", Count, CardDeck.Hand, Stars, CardDeck.Budget), W / 2, top, 14, W - 130, over ? Vg.Col(255, 160, 140) : Vg.Col(255, 240, 206), edge: Vg.Col(60, 30, 44, 220));
        foreach (var side in stackalloc[] { Me, Foe })
        {
            var x = side == Me ? 34 : W - 34;
            GameArt.Mog(v, x, H.Low - 6, 0.62f, Looks(side), Pose(side, true, t), t);
        }

        for (var i = 0; i < offer.Length; i++)
        {
            var (at, _) = OfferAt(i);
            var hot = i == hover;
            var m = v.At(at + new Vector2(0, picked[i] ? -4 : hot ? -2 : 0), picked[i] ? MathF.Sin((t * 4) + i) * 0.02f : 0, OfferK * (hot ? 1.04f : 1));
            if (picked[i])
                Craft.Round(m, -CardW / 2 - 4, -CardH / 2 - 4, CardW / 2 + 4, CardH / 2 + 4, 8, Vg.Col(255, 222, 110));
            Card(m, offer[i], picked[i] ? Me : -1, 0, t + i);
            if (!picked[i] && Count >= CardDeck.Hand)
                Craft.Round(m, -CardW / 2, -CardH / 2, CardW / 2, CardH / 2, 5, Vg.Col(40, 24, 44, 110));
            if (picked[i])
            {
                m.Circle((CardW / 2) - 3, (CardH / 2) - 3, 8, Vg.Col(106, 178, 96), MogPainter.Line, 1.6f);
                m.Line((CardW / 2) - 7, (CardH / 2) - 3, (CardW / 2) - 4, CardH / 2, Vg.Col(255, 255, 255), 2.2f);
                m.Line((CardW / 2) - 4, CardH / 2, (CardW / 2) + 1, (CardH / 2) - 7, Vg.Col(255, 255, 255), 2.2f);
            }

            if (!hot)
                continue;
            Tell(offer[i]);
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }

        Button(v, AutoAt, ButtonHalf, T("cards.auto"), Vg.Col(170, 196, 236), true);
        Button(v, ReadyAt, ButtonHalf, T("cards.ready"), Vg.Col(255, 208, 104), Ready);
    }

    /// <summary>La bandeja de madera con sus nueve huecos y lo que hay encima.</summary>
    private void Tray(Vg v, float t)
    {
        var k = BoardK;
        var m = v.At(new Vector2(W / 2, Mid), 0, k);
        var (hw, hh) = (((CardW + 5) * 1.5f) + 5, ((CardH + 5) * 1.5f) + 5);
        Craft.Round(m, -hw + 3, -hh + 6, hw + 3, hh + 6, 9, Vg.Col(30, 14, 24, 90));
        Craft.Round(m, -hw, -hh, hw, hh, 9, Vg.Col(128, 78, 56), MogPainter.Line, 2.2f);
        Craft.Round(m, -hw + 2, -hh + 2, hw - 2, hh - 3, 8, Vg.Col(182, 120, 80));
        Craft.Round(m, -hw + 5, -hh + 5, hw - 5, hh - 5, 6, Vg.Col(92, 50, 62), Vg.Col(248, 206, 98), 1.4f);
        foreach (var (sx, sy) in stackalloc[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
            Craft.Knob(m, sx * (hw - 3), sy * (hh - 3), 3.4f, Craft.Gold);
        var under = held >= 0 && match.Turn == Me && wait <= 0 ? CellUnder(Mouse) : -1;
        HashSet<int>? falls = null;
        if (under >= 0 && !H.Hard)
            falls = match.Clone().Play(new CardMove(held, under, boost)).Select(f => f.Cell).ToHashSet();
        for (var c = 0; c < 9; c++)
        {
            var cell = v.At(CellAt(c), 0, k);
            Craft.Round(cell, -CardW / 2, -CardH / 2, CardW / 2, CardH / 2, 5, Vg.Col(66, 34, 48), Vg.Col(44, 20, 34), 1.4f);
            Craft.Round(cell, -CardW / 2 + 2, -CardH / 2 + 4, CardW / 2 - 2, CardH / 2 - 1, 4, Vg.Col(84, 46, 60));
            if (match.Tiles[c] is { } sign)
            {
                var col = SignColor(sign);
                cell.Circle(0, 0, 21 + MathF.Sin((t * 2) + c), Vg.WithAlpha(col, 0.28f), Vg.WithAlpha(col, 0.8f), 1.6f);
                Sign(cell.At(Vector2.Zero, 0, 1.7f), sign);
            }
            else
            {
                MogPainter.DrawPom(cell, PomShape.Round, Vg.Col(110, 64, 78), Vector2.Zero, 9, Vg.Col(60, 30, 44), 0);
            }

            if (c == under)
                Craft.Round(cell, -CardW / 2, -CardH / 2, CardW / 2, CardH / 2, 5, Vg.Col(255, 226, 130, 80), Vg.Col(255, 226, 130), 2.4f);
            if (match.Board[c] is not { } p)
                continue;

            // Al caer, la carta baja un poco; al cambiar de bando, gira sobre sí misma.
            var drop = landed[c] / 0.35f;
            var spin = 1f;
            var owner = p.Owner;
            var lift = drop * drop * 16;
            foreach (var f in turning)
            {
                if (f.Cell != c)
                    continue;
                if (f.Delay > 0)
                {
                    owner = f.From;
                    continue;
                }

                var a = Math.Min(1, f.Age / 0.4f);
                spin = Math.Max(0.06f, MathF.Abs(MathF.Cos(a * MathF.PI)));
                owner = a < 0.5f ? f.From : 1 - f.From;
                lift = MathF.Sin(a * MathF.PI) * 11;
            }

            if (lift > 0.5f)
                Craft.Round(cell, -CardW / 2 + 4, -CardH / 2 + 8, CardW / 2 + 2, CardH / 2 + 4, 5, Vg.Col(20, 10, 20, 90));
            var face = cell.At(new Vector2(0, -lift), 0, 1 + (lift * 0.006f));
            face.Stretch *= new Vector2(spin, 1);
            Card(face, p.Card, owner, p.Extra, t + c);
            if (falls != null && falls.Contains(c))
                Craft.Round(cell, -CardW / 2 - 1, -CardH / 2 - 1, CardW / 2 + 1, CardH / 2 + 1, 5, Vg.Col(255, 230, 120, (int)(60 + (40 * MathF.Sin(t * 8)))), Vg.Col(255, 226, 110), 2.6f);
        }
    }

    /// <summary>El pompón de cada uno: una vez por ronda sube en uno los cuatro lados de la carta que se pone.</summary>
    private void Token(Vg v, float t)
    {
        foreach (var side in stackalloc[] { Me, Foe })
        {
            var at = side == Me ? BoostAt : new Vector2(W - BoostAt.X, BoostAt.Y);
            var has = match.Boost[side];
            if (!has)
                continue;
            var hot = side == Me && match.Turn == Me && wait <= 0 && phase == Phase.Play && In(Mouse, at, new Vector2(15, 15));
            var on = side == Me && boost;
            var m = v.At(at, 0, hot ? 1.12f : 1);
            if (on)
                m.Circle(0, 0, 17 + MathF.Sin(t * 6), Vg.Col(255, 230, 130, 140));
            m.Circle(0, 1, 13, Vg.Col(120, 74, 60), MogPainter.Line, 1.6f);
            m.Circle(0, 0, 11.4f, Vg.Col(255, 244, 222));
            MogPainter.DrawPom(m, PomShape.Round, SideColor(side), new Vector2(0, -1.6f), 6.6f, MogPainter.Line, t);
            Digit(m, "+1", 6, 8, 10.5f, Vg.Col(255, 240, 180), Vg.Col(70, 36, 40));

            if (!hot)
                continue;
            ImGui.SetTooltip(T("cards.boost_tip"));
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }
    }

    internal static uint SignColor(CardSign s) => s switch
    {
        CardSign.Fire => Vg.Col(240, 116, 72),
        CardSign.Water => Vg.Col(84, 160, 232),
        CardSign.Wind => Vg.Col(108, 200, 142),
        _ => Vg.Col(206, 158, 84),
    };

    /// <summary>Dibujito del signo, de unas 14 unidades.</summary>
    internal static void Sign(Vg v, CardSign s)
    {
        var col = SignColor(s);
        var ink = Vg.Darken(col, 0.55f);
        switch (s)
        {
            case CardSign.Fire:
                v.Fan(new Vector2(0, 2), Craft.Soft(new(0, -8), new(3, -3), new(5.4f, 1), new(4, 6), new(0, 7), new(-4, 6), new(-5.4f, 1), new(-3, -1)), col, ink, 1.2f);
                v.Fan(new Vector2(0, 4), Craft.Soft(new(0, -1), new(2.4f, 3), new(0, 6), new(-2.4f, 3)), Vg.Col(255, 226, 120));
                break;
            case CardSign.Water:
                v.Fan(new Vector2(0, 2), Craft.Soft(new(0, -8), new(3.4f, -2), new(5.2f, 2.6f), new(3, 6.4f), new(-3, 6.4f), new(-5.2f, 2.6f), new(-3.4f, -2)), col, ink, 1.2f);
                v.Curve(-2.8f, 2, -2.6f, 4.4f, -0.4f, 5, Vg.Col(255, 255, 255, 220), 1.3f);
                break;
            case CardSign.Wind:
                foreach (var (y, w) in stackalloc[] { (-3.6f, 6f), (0.4f, 7.4f), (4.2f, 5f) })
                {
                    v.Curve(-w, y + 1, 0, y - 2.4f, w * 0.7f, y, ink, 3.2f);
                    v.Curve(-w, y + 1, 0, y - 2.4f, w * 0.7f, y, col, 1.9f);
                }

                break;
            default:
                v.Fan(new Vector2(0, 1), new Vector2[] { new(-7, 6), new(-3, -4), new(0, 0), new(2.6f, -6), new(7, 6) }, col, ink, 1.2f);
                v.Tri(0.8f, -1.8f, 2.6f, -6, 4.2f, -1.8f, Vg.Col(255, 250, 236));
                break;
        }
    }

    /// <summary>Una carta de 60 por 78 con el centro en el origen. <paramref name="side"/> -1: todavía de nadie.</summary>
    internal static void Card(Vg v, CardDef c, int side, int extra, float t)
    {
        var (hw, hh) = (CardW / 2, CardH / 2);
        var rim = side < 0 ? Vg.Col(188, 164, 132) : SideColor(side);
        var sign = SignColor(c.Sign);
        Craft.Round(v, -hw, -hh, hw, hh, 5.4f, Vg.Darken(rim, 0.22f), MogPainter.Line, 1.8f);
        Craft.Round(v, -hw + 1, -hh + 1, hw - 1, hh - 2.4f, 5, rim);
        v.Line(-hw + 6, -hh + 2.2f, hw - 6, -hh + 2.2f, Vg.Col(255, 255, 255, 110), 1.1f);

        // Ventana con el paisaje de su signo.
        var (x, y0, y1) = (hw - 5.4f, -hh + 5.4f, hh - 7);
        Craft.Round(v, -x, y0, x, y1, 3.4f, Vg.Mix(sign, Vg.Col(255, 250, 236), 0.62f), Vg.Darken(rim, 0.5f), 1.3f);
        GameArt.Grad(v, -x + 2, y0 + 2, x - 2, 14, Vg.Mix(sign, Vg.Col(255, 250, 236), 0.34f), Vg.Mix(sign, Vg.Col(255, 250, 236), 0.86f));
        for (var i = 0; i < 6; i++)
            v.Tri(0, -4, MathF.Cos(i * 1.047f) * 34 * 0.7f, -4 + (MathF.Sin(i * 1.047f) * 30 * 0.7f), MathF.Cos((i * 1.047f) + 0.36f) * 34 * 0.7f, -4 + (MathF.Sin((i * 1.047f) + 0.36f) * 30 * 0.7f), Vg.Col(255, 255, 255, 60));
        v.Ellipse(0, 21, x - 4, 6.6f, Vg.Mix(sign, Vg.Col(120, 100, 80), 0.4f));
        v.Ellipse(0, 20, x - 6, 5, Vg.Mix(sign, Vg.Col(255, 240, 200), 0.36f));
        AdventurePainter.Enemy(v.At(new Vector2(0, 21), 0, 0.5f), c.Id, t);

        // Estrellas abajo y signo en la esquina.
        for (var i = 0; i < c.Stars; i++)
            v.Star(((i - ((c.Stars - 1) / 2f)) * 7.4f), hh - 4.6f, 3.6f, Vg.Col(255, 226, 110));
        v.Circle(x - 5, y0 + 5.4f, 6.4f, Vg.Col(255, 250, 238), Vg.Darken(sign, 0.4f), 1.1f);
        Sign(v.At(new Vector2(x - 5, y0 + 5.2f), 0, 0.62f), c.Sign);

        for (var d = 0; d < 4; d++)
        {
            var at = d switch { 0 => new Vector2(0, -hh + 8), 1 => new Vector2(hw - 7.4f, 1), 2 => new Vector2(0, hh - 15.4f), _ => new Vector2(-hw + 7.4f, 1) };
            v.Circle(at.X, at.Y, 7.4f, Vg.Col(52, 28, 44, 225), Vg.Lighten(rim, 0.35f), 1.1f);
            var n = Math.Clamp(c.Side(d) + extra, 1, 10);
            Digit(v, n == 10 ? "A" : n.ToString(), at.X, at.Y - 0.3f, 13.5f, extra > 0 ? Vg.Col(176, 246, 150) : extra < 0 ? Vg.Col(255, 170, 150) : Vg.Col(255, 250, 236), Vg.Col(40, 20, 34));
        }
    }

    /// <summary>El dorso, con su pompón.</summary>
    internal static void Back(Vg v, uint col)
    {
        Craft.Round(v, -CardW / 2, -CardH / 2, CardW / 2, CardH / 2, 6, Vg.Darken(col, 0.3f), MogPainter.Line, 3);
        Craft.Round(v, -CardW / 2 + 5, -CardH / 2 + 5, CardW / 2 - 5, CardH / 2 - 6, 4, col, Craft.Gold, 2);
        MogPainter.DrawPom(v, PomShape.Round, Vg.Col(236, 84, 100), Vector2.Zero, 14, MogPainter.Line, 0);
    }

    /// <summary>Salón de la posada: cortinas, ventana con luna, faroles, cuadros de cartas y una mesa con tapete.</summary>
    private void Parlour(Vg v, float t)
    {
        var w = W;
        var sp = GameArt.Spare;
        GameArt.Grad(v, -sp, -sp, w + sp, 150, Vg.Col(92, 52, 84), Vg.Col(150, 84, 98));
        for (var x = -sp; x < w + sp; x += 26)
        {
            v.Rect(x, -sp, x + 13, 150, Vg.Col(255, 220, 200, 12));
            for (var y = 10; y < 140; y += 26)
                v.Star(x + 19, y + ((int)((x + sp) / 26) % 2 * 13), 2.2f, Vg.Col(255, 214, 150, 50));
        }

        // Ventana redonda con la luna y las estrellas, justo detrás de la mesa.
        v.Circle(w / 2, 60, 47, Vg.Col(124, 76, 58), MogPainter.Line, 2);
        v.Circle(w / 2, 60, 41, Vg.Col(44, 50, 106), Vg.Col(70, 40, 40), 1.5f);
        for (var i = 0; i < 9; i++)
            v.Star((w / 2) + MathF.Sin(i * 2.4f) * 32, 60 + (MathF.Cos(i * 3.7f) * 30), 1.4f + (0.7f * MathF.Sin((t * 2) + i)), Vg.Col(255, 246, 200));
        v.Circle((w / 2) + 15, 42, 11, Vg.Col(255, 240, 190));
        v.Circle((w / 2) + 11, 40, 9, Vg.Col(44, 50, 106));
        v.Line(w / 2, 19, w / 2, 101, Vg.Col(124, 76, 58), 3);

        foreach (var s in stackalloc[] { -1, 1 })
        {
            var x = (w / 2) + (s * w * 0.36f);
            for (var i = 0; i < 2; i++)
                Back(v.At(new Vector2(x + (s * ((i * 34) - 17)), 70 - (i * 4)), s * 0.05f, 0.5f), i == 0 ? Vg.Col(86, 142, 206) : Vg.Col(214, 128, 92));
            var lamp = new Vector2((w / 2) + (s * w * 0.21f), 36 + MathF.Sin(t + s));
            v.Line(lamp.X, -sp, lamp.X, lamp.Y - 9, Vg.Col(70, 40, 44), 1.8f);
            v.Circle(lamp.X, lamp.Y, 32, Vg.Col(255, 214, 130, 26));
            v.Circle(lamp.X, lamp.Y, 19, Vg.Col(255, 220, 140, 40));
            Craft.Round(v, lamp.X - 8, lamp.Y - 9, lamp.X + 8, lamp.Y + 10, 4, Vg.Col(255, 226, 140), MogPainter.Line, 1.6f);
            v.Rect(lamp.X - 9, lamp.Y - 11, lamp.X + 9, lamp.Y - 7, Vg.Col(146, 90, 60), MogPainter.Line, 1.3f);
            v.Rect(lamp.X - 9, lamp.Y + 8, lamp.X + 9, lamp.Y + 12, Vg.Col(146, 90, 60), MogPainter.Line, 1.3f);

            // Cortinón recogido a cada lado.
            var edge = s < 0 ? -sp : w + sp;
            for (var i = 0; i < 4; i++)
            {
                var a = edge - (s * i * 11);
                v.Fan(new Vector2(a - (s * 8), 70), new Vector2[] { new(a, -sp), new(a - (s * 17), -sp), new(a - (s * (14 - (i * 2.4f))), 90), new(a - (s * (4 - (i * 3f))), 160), new(a, 160) }, i % 2 == 0 ? Vg.Col(196, 66, 88) : Vg.Col(172, 52, 78), Vg.Col(104, 30, 54), 1.1f);
            }
        }

        // Mesa con tapete verde y ribete dorado.
        v.Rect(-sp, 128, w + sp, 344, Vg.Col(122, 74, 54), MogPainter.Line, 2);
        v.Rect(-sp, 128, w + sp, 135, Vg.Col(176, 116, 78));
        v.Rect(-sp, 139, w + sp, 344, Vg.Col(52, 112, 92));
        GameArt.Grad(v, -sp, 139, w + sp, 344, Vg.Col(74, 146, 114, 170), Vg.Col(34, 84, 76, 170));
        v.Line(-sp, 143, w + sp, 143, Craft.Gold, 1.6f);
        for (var i = 0; i < (w / 24) + 2; i++)
        {
            for (var j = 0; j < 8; j++)
                v.Star((i * 24) + (j % 2 * 12) - 6, 158 + (j * 24), 1.7f, Vg.Col(255, 255, 255, 16));
        }
    }
}
