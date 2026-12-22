using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;

namespace PocketMog.UI;

/// <summary>
/// Un gesto del moogle escrito por pasos (ver <see cref="EmoteMoves"/>). Cada paso dice cuánto dura y a qué postura llega;
/// lo que no nombra se queda como estaba. Hay valores que además oscilan (para saludar, temblar, marcar el ritmo...).
/// </summary>
public sealed class EmoteScript
{
    private enum Ch
    {
        X, Y, Dip, Lean, Flip, Spin, Sq, Hx, Hy, Ht, Lx, Ly, Sit, Wing, Sway, Blush, Brow, Chew,
        HlX, HlY, HlK, HrX, HrY, HrK, FlX, FlY, FrX, FrY, Count,
    }

    private const int N = (int)Ch.Count;

    private static readonly Dictionary<string, Ch> Names = new()
    {
        ["x"] = Ch.X, ["y"] = Ch.Y, ["dip"] = Ch.Dip, ["lean"] = Ch.Lean, ["flip"] = Ch.Flip, ["spin"] = Ch.Spin, ["sq"] = Ch.Sq,
        ["hx"] = Ch.Hx, ["hy"] = Ch.Hy, ["ht"] = Ch.Ht, ["lx"] = Ch.Lx, ["ly"] = Ch.Ly, ["sit"] = Ch.Sit, ["wing"] = Ch.Wing,
        ["sway"] = Ch.Sway, ["blush"] = Ch.Blush, ["b"] = Ch.Brow, ["chew"] = Ch.Chew,
    };

    /// <summary>Valor de un canal: base más un vaivén.</summary>
    private struct Val
    {
        public float Base;
        public float Amp;
        public float Freq;
        public float Phase;

        public readonly float At(float t) => Amp == 0 ? Base : Base + (Amp * MathF.Sin(((t * Freq) + Phase) * MathF.Tau));
    }

    private sealed class Step
    {
        public float Start;
        public float Length;
        public char Ease;
        public float Hop;
        public int Sways;
        public Val[] From = null!;
        public Val[] To = null!;
        public Eyes Eyes;
        public Mouth Mouth;
        public int Wink;
        public string? PropL;
        public string? PropR;
        public string? Fx;
        public string? Mark;
        public float FxStart;
        public float MarkStart;
    }

    private readonly List<Step> steps = new();
    private float loopStart = -1;
    private float loopEnd;

    /// <summary>Se repite hasta que se le pare.</summary>
    public bool Loops => loopStart >= 0;

    /// <summary>Lo que dura (o la primera vuelta, si se repite).</summary>
    public float Length { get; private set; }

    public static EmoteScript Parse(string text)
    {
        var parts = text.Split('|');
        var script = new EmoteScript();
        var now = Rest();
        var words = new Step { Eyes = Eyes.Open, Mouth = Mouth.Smile };
        var t = 0f;
        for (var i = 0; i < parts.Length; i++)
        {
            var s = parts[i].Trim();
            if (!s.StartsWith('['))
            {
                script.Add(s, ref now, ref words, ref t);
                continue;
            }

            // Tramo que se repite unas veces, o para siempre.
            var from = i;
            while (!parts[i].Contains(']'))
                i++;
            var tail = parts[i][(parts[i].IndexOf(']') + 1)..].Trim();
            var forever = tail == "*";
            var times = forever ? 2 : int.Parse(tail, CultureInfo.InvariantCulture);
            for (var n = 0; n < times; n++)
            {
                // La segunda vuelta ya enlaza con el final de la primera: esa es la que se repite.
                if (forever && n == 1)
                    script.loopStart = t;
                for (var j = from; j <= i; j++)
                    script.Add(parts[j].Replace("[", string.Empty).Split(']')[0].Trim(), ref now, ref words, ref t);
            }

            if (forever)
            {
                script.loopEnd = t;
                break;
            }
        }

        script.Length = t;
        return script;
    }

    private static Val[] Rest()
    {
        var v = new Val[N];
        v[(int)Ch.Blush].Base = 0.6f;
        v[(int)Ch.Wing] = new Val { Amp = 0.12f, Freq = 0.5f };
        v[(int)Ch.Sway] = new Val { Amp = 0.22f, Freq = 0.26f };
        v[(int)Ch.Y] = new Val { Amp = 0.7f, Freq = 0.4f };
        return v;
    }

    private void Add(string text, ref Val[] now, ref Step words, ref float t)
    {
        var step = new Step
        {
            Start = t, Ease = 's', From = now, Eyes = words.Eyes, Mouth = words.Mouth, PropL = words.PropL, PropR = words.PropR,
            Fx = words.Fx, Mark = words.Mark, FxStart = words.FxStart, MarkStart = words.MarkStart,
        };
        var to = (Val[])now.Clone();
        var from = (Val[])now.Clone();

        // Las volteretas completas no se deshacen.
        var whole = MathF.Round(from[(int)Ch.Flip].Base);
        from[(int)Ch.Flip].Base -= whole;
        to[(int)Ch.Flip].Base -= whole;

        foreach (var token in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var eq = token.IndexOf('=');
            if (eq < 0 || eq == token.Length - 1)
            {
                switch (token)
                {
                    case "rest":
                        to = Rest();
                        (step.Eyes, step.Mouth) = (Eyes.Open, Mouth.Smile);
                        step.PropL = step.PropR = step.Mark = step.Fx = null;
                        break;
                    case "off":
                        to[(int)Ch.HlK] = to[(int)Ch.HrK] = default;
                        break;
                    default:
                        var last = token[^1];
                        if (!char.IsDigit(last))
                            step.Ease = last;
                        step.Length = Num(char.IsDigit(last) ? token : token[..^1]);
                        break;
                }

                continue;
            }

            var key = token[..eq];
            var val = token[(eq + 1)..];
            switch (key)
            {
                case "e":
                    step.Eyes = Enum.Parse<Eyes>(val, true);
                    break;
                case "m":
                    step.Mouth = Enum.Parse<Mouth>(val, true);
                    break;
                case "wink":
                    step.Wink = val == "L" ? -1 : 1;
                    break;
                case "pL":
                    step.PropL = val == "-" ? null : val;
                    break;
                case "pR":
                    step.PropR = val == "-" ? null : val;
                    break;
                case "fx":
                    step.Fx = val == "-" ? null : val;
                    step.FxStart = t;
                    break;
                case "mk":
                    step.Mark = val == "-" ? null : val;
                    step.MarkStart = t;
                    break;
                case "hop":
                    step.Hop = Num(val);
                    break;
                case "L":
                    Hand(val, Ch.HlX, 1);
                    break;
                case "R":
                    Hand(val, Ch.HrX, 1);
                    break;
                case "B":
                    // Las dos manos en espejo.
                    Hand(val, Ch.HlX, -1);
                    Hand(val, Ch.HrX, 1);
                    break;
                case "l":
                    Pair(val, Ch.FlX, 1);
                    break;
                case "r":
                    Pair(val, Ch.FrX, 1);
                    break;
                default:
                    to[(int)Names[key]] = Read(val);
                    break;
            }
        }

        // Una vuelta entera se baila con todo el cuerpo, de lado a lado: girar solo la cara parecería que se rompe el cuello.
        var turns = (int)MathF.Round(MathF.Abs(to[(int)Ch.Spin].Base));
        if (turns > 0)
        {
            to[(int)Ch.Spin].Base = 0;
            step.Sways = Math.Clamp((int)(step.Length / 0.34f), 1, turns);
        }

        step.From = from;
        step.To = to;
        steps.Add(step);
        now = to;
        words = step;
        t += step.Length;
        return;

        void Hand(string val, Ch x, float flip)
        {
            var k = (int)x + 2;
            if (val == "off")
            {
                to[k] = default;
                return;
            }

            Pair(val, x, flip);
            to[k] = new Val { Base = 1 };
            if (from[k].Base < 0.01f)
            {
                // Sale de su sitio: no arrastra la posición vieja.
                from[(int)x] = to[(int)x];
                from[(int)x + 1] = to[(int)x + 1];
            }
        }

        void Pair(string val, Ch x, float flip)
        {
            // x,y~ampX,ampY@frecuencia+fase
            var (body, freq, phase) = Tail(val);
            var tilde = body.IndexOf('~');
            var at = (tilde < 0 ? body : body[..tilde]).Split(',');
            var amp = tilde < 0 ? null : body[(tilde + 1)..].Split(',');
            for (var i = 0; i < 2; i++)
            {
                var f = i == 0 ? flip : 1;
                to[(int)x + i] = new Val { Base = i < at.Length ? Num(at[i]) * f : 0, Amp = amp == null ? 0 : Num(amp[i]) * f, Freq = freq, Phase = phase };
            }
        }
    }

    private static Val Read(string val)
    {
        var (body, freq, phase) = Tail(val);
        var tilde = body.IndexOf('~');
        return tilde < 0
            ? new Val { Base = Num(body) }
            : new Val { Base = Num(body[..tilde]), Amp = Num(body[(tilde + 1)..]), Freq = freq, Phase = phase };
    }

    private static (string Body, float Freq, float Phase) Tail(string val)
    {
        var at = val.IndexOf('@');
        if (at < 0)
            return (val, 1, 0);
        var tail = val[(at + 1)..].Split('+');
        return (val[..at], Num(tail[0]), tail.Length > 1 ? Num(tail[1]) : 0);
    }

    private static float Num(string s) => float.Parse(s, CultureInfo.InvariantCulture);

    /// <summary>Postura a los <paramref name="time"/> segundos de empezar.</summary>
    /// <summary>Hace el gesto con la otra mano (del revés).</summary>
    private bool mirror;

    /// <summary>El mismo gesto del revés.</summary>
    public EmoteScript Flipped()
    {
        var m = new EmoteScript { mirror = true, Length = Length, loopStart = loopStart, loopEnd = loopEnd };
        m.steps.AddRange(steps);
        return m;
    }

    public MogPose At(float time) => mirror ? PoseAt(time).Mirrored() : PoseAt(time);

    private MogPose PoseAt(float time)
    {
        var t = time;
        if (Loops && t >= loopEnd)
            t = loopStart + ((t - loopStart) % (loopEnd - loopStart));
        var back = time - t;
        var s = steps[^1];
        foreach (var it in steps)
        {
            if (t < it.Start + it.Length)
            {
                s = it;
                break;
            }
        }

        var k = s.Length <= 0 ? 1 : Math.Clamp((t - s.Start) / s.Length, 0, 1);
        var e = s.Ease switch
        {
            '!' => 1 - MathF.Pow(1 - k, 3),
            '<' => k * k * k,
            '=' => k,
            'o' => 1 + (2.2f * MathF.Pow(k - 1, 3)) + (1.2f * MathF.Pow(k - 1, 2)),
            _ => k * k * (3 - (2 * k)),
        };
        float V(Ch c)
        {
            var a = s.From[(int)c].At(time);
            var b = s.To[(int)c].At(time);
            return a + ((b - a) * e);
        }

        Vector2 P(Ch x) => new(V(x), V(x + 1));
        float Since(float start) => start < loopStart || !Loops ? time - start : time - back - start;
        var pose = new MogPose
        {
            X = V(Ch.X), Jump = V(Ch.Y) + (s.Hop * 4 * k * (1 - k)), Dip = V(Ch.Dip), Tilt = V(Ch.Lean), Flip = V(Ch.Flip), Spin = V(Ch.Spin),
            Squash = V(Ch.Sq) + (s.Hop > 0 ? 0.05f * (MathF.Exp(-k * 14) + MathF.Exp((k - 1) * 14)) : 0),
            HeadX = V(Ch.Hx), HeadY = V(Ch.Hy), HeadTilt = V(Ch.Ht), LookX = V(Ch.Lx), LookY = V(Ch.Ly), Sit = V(Ch.Sit),
            Wing = V(Ch.Wing), Sway = V(Ch.Sway), Blush = V(Ch.Blush), Brow = V(Ch.Brow), Chew = MathF.Abs(V(Ch.Chew)),
            HandL = P(Ch.HlX), ReachL = V(Ch.HlK), HandR = P(Ch.HrX), ReachR = V(Ch.HrK), FootL = P(Ch.FlX), FootR = P(Ch.FrX),
            Free = true, PropL = s.PropL, PropR = s.PropR, Fx = s.Fx, Mark = s.Mark, FxTime = Since(s.FxStart), MarkTime = Since(s.MarkStart),
            Time = time, Eyes = s.Eyes, Mouth = s.Mouth, Wink = s.Wink,
        };
        return s.Sways > 0 ? Swaying(pose, s, k) : pose;
    }

    /// <summary>Se mece entero a un lado y a otro, con un saltito en cada uno y el pie contrario en el aire.</summary>
    private static MogPose Swaying(MogPose p, Step s, float k)
    {
        // Entra y sale despacio, para enlazar con lo que venga antes y después.
        var ease = k * k * (3 - (2 * k));
        var side = MathF.Sin(ease * s.Sways * MathF.Tau);
        var room = Math.Clamp(s.Length / 0.5f, 0.6f, 1);
        p.Tilt += side * 0.2f * room;
        p.X += side * 4.5f * room;
        p.HeadTilt -= side * 0.07f * room;
        p.LookX += side * 0.5f;
        if (s.Hop <= 0 && p.Sit <= 0)
            p.Jump += MathF.Abs(side) * 6 * room;
        p.FootL += new Vector2(-3, -5) * Math.Max(0, side) * room;
        p.FootR += new Vector2(3, -5) * Math.Max(0, -side) * room;
        return p;
    }
}
