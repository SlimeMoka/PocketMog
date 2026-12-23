using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>La pelea con los piratas: garfios y cuerdas, el duelo en el barril y las marcas que dicen dónde y cuándo golpear.</summary>
public sealed partial class SeaView
{
    /// <summary>Lo que gira el sable del capitán para apuntar arriba, en medio y abajo.</summary>
    private static readonly float[] SwordTurn = { 0.12f, -0.72f, -1.3f };

    private static void Stars(Vg v, Vector2 at, float wide, float t)
    {
        for (var i = 0; i < 5; i++)
        {
            var (sn, cs) = MathF.SinCos((t * 4) + (i * MathF.Tau / 5));
            v.Star(at.X + (cs * wide), at.Y + (sn * wide * 0.28f), 4.8f, Vg.Col(255, 230, 110), t * 2);
        }
    }

    private static void RaidScene(Vg v, SeaTrip trip, Vector2 mouse, float t)
    {
        Span<Vector2> line = stackalloc Vector2[13];
        foreach (var g in trip.Hooks)
        {
            var bend = MathF.Sin(t * 46) * g.Shake * 2.4f;
            for (var i = 0; i < line.Length; i++)
            {
                var k = i / (line.Length - 1f);
                line[i] = trip.RopeAt(g.Side, k) + new Vector2(0, MathF.Sin(k * MathF.PI * 2) * bend);
            }

            BoatPainter.Rope(v, line);

            // Los tajos que lleva se ven en la cuerda.
            var cut = trip.RopeAt(g.Side, 0.9f);
            for (var i = 0; i < SeaTrip.RopeCuts - g.Cuts; i++)
            {
                v.Line(cut.X - 4 + (i * 5), cut.Y - 5, cut.X - 1 + (i * 5), cut.Y + 4, Craft.L, 2.6f);
                v.Line(cut.X - 4 + (i * 5), cut.Y - 5, cut.X - 6 + (i * 5), cut.Y - 9, Vg.Col(222, 184, 124), 1.5f);
            }

            var pull = Vector2.Normalize(trip.RopeAt(g.Side, 0.92f) - trip.RopeEnd(g.Side));
            BoatPainter.Hook(v.At(trip.RopeEnd(g.Side), MathF.Atan2(pull.X, -pull.Y)));
            if (g.Mate >= 0)
                BoatPainter.Mate(v.At(trip.MateAt(g)), t + g.Side, false);
        }

        if (trip.Act == RaidAct.Duel)
        {
            BoatPainter.Barrel(v.At(trip.Barrel, MathF.Sin(t * 1.4f) * 0.04f), t);
            var dizzy = trip.Duel == DuelMood.Dizzy;
            var wind = trip.Duel == DuelMood.Wind;
            var at = trip.Captain - new Vector2(trip.Lunge * 15, dizzy ? 0 : MathF.Abs(MathF.Sin(t * 4)) * 1.6f);
            var sword = wind ? SwordTurn[trip.Guard] + (MathF.Sin(t * 34) * 0.04f) : trip.Lunge > 0 ? SwordTurn[trip.Guard] - (trip.Lunge * 0.3f) : dizzy ? -1.7f : -0.3f + (MathF.Sin(t * 3) * 0.12f);
            BoatPainter.Captain(v.At(at, (dizzy ? MathF.Sin(t * 5) * 0.14f : trip.Lunge * -0.16f) + (trip.CaptainFlash * 0.2f), 1.12f), t, 1 - (trip.Morale / (float)trip.MaxMorale), sword, dizzy);
            if (trip.CaptainFlash > 0)
                v.Soft(at.X, at.Y - 24, 28, 32, Vg.Col(255, 255, 255), 0.65f * trip.CaptainFlash);
            if (dizzy)
                Stars(v, at - new Vector2(0, 58), 21, t);
        }
        else if (trip.Act == RaidAct.Rout)
        {
            // El capitán vuela por los aires; el barril y el sombrero se quedan flotando.
            BoatPainter.Barrel(v.At(trip.Barrel, MathF.Sin(t * 2.4f) * 0.1f), t);
            var k = trip.RoutK;
            if (k < 1)
            {
                var p = trip.RoutAt;
                for (var i = 1; i < 7; i++)
                    v.Soft(p.X - (i * 9), p.Y + (i * 3 * (1 - (2 * k))), 8 - i, 8 - i, Vg.Col(255, 255, 255), 0.55f - (i * 0.07f));
                BoatPainter.Captain(v.At(p, k * 11, 1.12f).At(new Vector2(0, 22)), t, 1, -1.9f, true, false);
            }

            var fall = Math.Clamp(trip.ActClock / 1.7f, 0, 1);
            var hat = Vector2.Lerp(trip.Barrel - new Vector2(0, 60), new Vector2(trip.Barrel.X + 34, SeaTrip.Water + 6), fall) - new Vector2(0, MathF.Sin(fall * MathF.PI) * 46);
            BoatPainter.CaptainHat(v.At(hat, fall < 1 ? fall * 6.2f : MathF.Sin(t * 2) * 0.1f).At(new Vector2(0, 40)), t);
        }
    }

    /// <summary>Lo que hay que leer de un vistazo: el aro que se cierra, el sitio que hay que defender, la cuerda que se corta.</summary>
    private static void RaidMarks(Vg v, SeaTrip trip, Vector2 mouse, float t)
    {
        foreach (var g in trip.Hooks)
        {
            var p = trip.RopeAt(g.Side, 0.9f);
            var near = Vector2.Distance(p, mouse) < 26;
            v.Circle(p.X, p.Y, near ? 18 : 15 + (MathF.Sin(t * 7) * 1.6f), Vg.Col(255, 226, 110, near ? 70 : 30), near ? Vg.Col(255, 236, 140) : Vg.Col(255, 214, 110, 210), near ? 2.8f : 1.9f);
            for (var i = 0; i < SeaTrip.RopeCuts; i++)
            {
                var q = p + new Vector2((i * 8) - 8, -24);
                v.Circle(q.X, q.Y, 2.8f, i < g.Cuts ? Vg.Col(255, 226, 120) : Vg.Col(70, 66, 86), Craft.L, 1);
            }

            if (g.Mate >= 0)
            {
                var m = trip.MateAt(g);
                var over = Vector2.Distance(m, mouse) < 25;
                v.Circle(m.X, m.Y - 2, over ? 24 : 22 + MathF.Sin(t * 6), Vg.Col(255, 255, 255, over ? 50 : 0), over ? Vg.Col(255, 226, 110) : Vg.Mix(Vg.Col(255, 255, 255, 130), Vg.Col(255, 90, 80, 240), Math.Clamp((g.Mate - 0.5f) * 2, 0, 1)), over ? 2.6f : 1.6f);
            }
        }

        if (trip.Volley > 0)
        {
            // Dónde va a caer la andanada: toda la barca en rojo, con el tiempo que falta.
            var k = Math.Clamp(1 - (trip.Volley / SeaTrip.VolleyWarn), 0, 1);
            var c = trip.Boat - new Vector2(0, 20);
            v.Ellipse(c.X, c.Y, 84, 56, Vg.Col(255, 70, 60, (int)(26 + (22 * MathF.Sin(t * 14)))), Vg.Col(255, 96, 80, 220), 2);
            v.Arc(c.X, c.Y, 90, 62, -MathF.PI / 2, (-MathF.PI / 2) + (MathF.Tau * (1 - k)), Vg.Col(255, 226, 110), 3.2f);
        }

        if (trip.Act == RaidAct.Duel && trip.Duel != DuelMood.Coming && trip.Duel != DuelMood.Dizzy)
        {
            for (var i = 0; i < 3; i++)
            {
                var p = trip.GuardAt(i);
                var hot = trip.Duel == DuelMood.Wind && trip.Guard == i;
                var near = Vector2.Distance(p, mouse) < 25;
                if (!hot)
                {
                    v.Circle(p.X, p.Y, 11, Vg.Col(16, 24, 48, near ? 120 : 70), Vg.Col(255, 255, 255, near ? 200 : 95), 1.5f);
                    continue;
                }

                // El aro se cierra: se golpea cuando toca el círculo, y se pone verde al valer.
                var go = trip.WindLeft <= SeaTrip.ParryFrom;
                var best = trip.WindLeft <= SeaTrip.ParryBest;
                var col = best ? Vg.Col(255, 236, 130) : go ? Vg.Col(140, 240, 150) : Vg.Col(255, 104, 88);
                var ring = 13 + (Math.Clamp(trip.WindLeft / trip.WindTime, 0, 1) * 25);
                v.Soft(p.X, p.Y, 27, 27, col, 0.55f);
                v.Circle(p.X, p.Y, 13, Vg.WithAlpha(col, 0.5f), Craft.White, 2.4f);
                v.Circle(p.X, p.Y, ring, 0, Vg.Col(20, 20, 40, 170), 4.6f);
                v.Circle(p.X, p.Y, ring, 0, col, 2.8f);
                foreach (var s in new[] { -1f, 1f })
                {
                    // Dos espadas cruzadas.
                    v.Line(p.X - (s * 6), p.Y + 6, p.X + (s * 6), p.Y - 6, Craft.L, 4);
                    v.Line(p.X - (s * 6), p.Y + 6, p.X + (s * 6), p.Y - 6, Craft.White, 2);
                    v.Line(p.X - (s * 5.6f), p.Y + 1.4f, p.X - (s * 1.4f), p.Y + 5.6f, Craft.Gold, 1.8f);
                }
            }
        }
        else if (trip.Act == RaidAct.Duel && trip.Duel == DuelMood.Dizzy)
        {
            var c = trip.Captain - new Vector2(0, 26);
            var beat = 1 + (0.07f * MathF.Sin(t * 13));
            v.Circle(c.X, c.Y, 37 * beat, 0, Vg.Col(20, 20, 40, 160), 4.6f);
            v.Circle(c.X, c.Y, 37 * beat, 0, Vg.Col(255, 230, 110), 2.8f);
            v.Arc(c.X, c.Y, 43, 43, -MathF.PI / 2, (-MathF.PI / 2) + (MathF.Tau * Math.Clamp(trip.DizzyLeft / 2.6f, 0, 1)), Vg.Col(255, 255, 255, 200), 2);
        }
    }

    /// <summary>El aro de la bala: se cierra sobre ella y brilla en oro en el momento justo.</summary>
    private static void BallRing(Vg v, Raider r, float t)
    {
        var best = r.K >= SeaTrip.PerfectAt;
        var ring = 18 + (Math.Max(0, SeaTrip.PerfectAt - r.K) * 46);
        if (best)
            v.Soft(r.At.X, r.At.Y, 30, 30, Vg.Col(255, 222, 100), 0.6f + (0.2f * MathF.Sin(t * 24)));
        v.Circle(r.At.X, r.At.Y, ring, 0, best ? Vg.Col(255, 232, 120) : Vg.Col(255, 206, 110, (int)(60 + (170 * Math.Clamp(r.K / SeaTrip.PerfectAt, 0, 1)))), best ? 3.4f : 1.7f);
    }

    /// <summary>Lo nuevo que vuela: garfios, bombas, tablas, metralla, nueces y piratas al agua. Falso si no es nada de eso.</summary>
    private static bool RaidExtra(Vg v, Raider r, Vector2 mouse, float t)
    {
        var near = !r.Back && Vector2.Distance(r.At, mouse) < 28;
        switch (r.Kind)
        {
            case "hook":
            {
                Span<Vector2> line = stackalloc Vector2[11];
                for (var i = 0; i < line.Length; i++)
                {
                    var k = i / (line.Length - 1f);
                    line[i] = Vector2.Lerp(r.From, r.At, k) + new Vector2(0, (MathF.Sin(k * MathF.PI) * 12) + (MathF.Sin((k * 9) - (t * 12)) * 2 * MathF.Sin(k * MathF.PI)));
                }

                if (!r.Back)
                {
                    BoatPainter.Rope(v, line);
                    v.Circle(r.At.X, r.At.Y, near ? 22 : 19 + MathF.Sin(t * 6), Vg.Col(255, 255, 255, near ? 60 : 24), near ? Vg.Col(255, 226, 110) : Vg.Col(255, 255, 255, 140), near ? 2.6f : 1.5f);
                }

                BoatPainter.Hook(v.At(r.At, -1.9f + (r.Spin * (r.Back ? 1 : 0.12f)), 1.05f));
                return true;
            }

            case "bomb":
                // Aspas rojas: esta se deja caer.
                BoatPainter.Bomb(v.At(r.At, MathF.Sin(r.Spin * 0.4f) * 0.2f), t, r.Spin);
                v.Circle(r.At.X, r.At.Y, 22, 0, Vg.Col(255, 80, 70, near ? 255 : 190), near ? 3 : 2);
                foreach (var s in new[] { -1f, 1f })
                    v.Line(r.At.X + (s * 17), r.At.Y - 26, r.At.X + (s * 17) + 7, r.At.Y - 19, Vg.Col(255, 96, 84), 2.6f);
                foreach (var s in new[] { -1f, 1f })
                    v.Line(r.At.X + (s * 17) + 7, r.At.Y - 26, r.At.X + (s * 17), r.At.Y - 19, Vg.Col(255, 96, 84), 2.6f);
                return true;
            case "plank":
                v.Soft(r.At.X, r.At.Y, 30, 24, Vg.Col(150, 240, 160), 0.5f);
                v.Circle(r.At.X, r.At.Y, near ? 23 : 20 + MathF.Sin(t * 6), Vg.Col(170, 240, 180, near ? 70 : 34), near ? Vg.Col(255, 236, 140) : Vg.Col(160, 240, 170, 220), 2);
                BoatPainter.Plank(v.At(r.At, MathF.Sin(r.Spin * 0.35f) * 0.4f), t);
                return true;
            case "shell":
                for (var i = 1; i < 5; i++)
                {
                    var k = Math.Max(0, r.K - (i * 0.05f));
                    var q = Vector2.Lerp(r.From, r.To, k) - new Vector2(0, MathF.Sin(MathF.Min(1, k) * MathF.PI) * r.Arc);
                    v.Soft(q.X, q.Y, 8 - i, 8 - i, Vg.Col(255, 150, 90), 0.6f - (i * 0.12f));
                }

                GardenPainter.Berry(v, r.At.X, r.At.Y, 6.4f, Vg.Col(76, 66, 82));
                return true;
            case "kupo":
                for (var i = 1; i < 5; i++)
                {
                    var k = Math.Max(0, r.K - (i * 0.04f));
                    var q = Vector2.Lerp(r.From, r.To, k) - new Vector2(0, MathF.Sin(MathF.Min(1, k) * MathF.PI) * r.Arc);
                    v.Soft(q.X, q.Y, 9 - i, 9 - i, Vg.Col(255, 226, 120), 0.7f - (i * 0.13f));
                }

                ItemPainter.Icon(v.At(r.At, r.Spin, 0.42f), "nut", t);
                return true;
            case "fall":
                BoatPainter.Mate(v.At(r.At, r.K * 7), t, true);
                return true;
            default:
                return false;
        }
    }
}
