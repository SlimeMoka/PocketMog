using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using Dalamud.Bindings.ImGui;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.Pet;

namespace PocketMog.UI.Games;

/// <summary>
/// Ahorcado por turnos contra un bot, a tres palabras. Acertar deja seguir; fallar cose otro trozo del muñeco y pasa el turno. Cada
/// letra descubierta es un punto, la dorada vale tres y resolver la palabra entera da mucho más, pero equivocarse cuesta dos fallos.
/// </summary>
internal sealed class HangmanGame : SoloGame
{
    private const int MaxMistakes = 7, Words = 3;

    /// <summary>Temas de las palabras. Cada uno tiene su lista en los textos (hang2.words.*).</summary>
    public static readonly string[] Themes = { "beasts", "food", "places", "gear", "jobs", "nature", "home", "magic" };

    private const string Latin = "ABCDEFGHIJKLMNOPQRSTUVWXYZ", Spanish = "ABCDEFGHIJKLMNÑOPQRSTUVWXYZ";

    /// <summary>De la letra más corriente a la más rara: por ahí empieza el rival.</summary>
    private const string Common = "EAOSRNIDLCTUMPBGVYQHFZJXÑKW";

    private readonly HashSet<char> used = new();
    private readonly List<string> played = new();
    private string word = "KUPO";

    /// <summary>La misma palabra con sus tildes, para enseñarla al terminar.</summary>
    private string spelled = "KUPO";

    /// <summary>Las teclas: con la Ñ solo si las palabras son en castellano.</summary>
    private string keys = Latin;
    private string theme = "beasts";
    private bool[] open = Array.Empty<bool>();
    private int golden;
    private int round;
    private int mistakes;
    private int mine;
    private int his;
    private bool myTurn = true;
    private int streak;
    private float think;
    private float wait;
    private bool over;
    private bool solving;
    private readonly List<char> typed = new();
    private bool lens = true;
    private bool shield = true;
    private bool twice = true;
    private bool shieldOn;
    private bool twiceOn;
    private Vector2 mouse;
    private float clock;
    private float mood;
    private bool moodMine;
    private bool moodGood;
    private readonly float[] pop = new float[20];
    private char flashKey;
    private float flash;
    private int found;
    private int solved;

    public HangmanGame(GameHost host)
        : base(host)
    {
        Rival = Buddy.Bot(host.Rng);
        NewWord();
    }

    public Buddy Rival { get; }

    /// <summary>Lo que hay en juego, para las pruebas.</summary>
    public (string Word, bool MyTurn, int Mistakes, bool Waiting, string Used) Look => (word, myTurn, mistakes, wait > 0, string.Concat(used));

    public override bool OwnHint => true;

    public override string Hint => wait > 0 ? string.Empty
        : !myTurn ? T("hang2.rival_turn", Rival.MogName)
        : solving ? T("hang2.solving")
        : shieldOn ? T("hang2.shield_on") : twiceOn ? T("hang2.twice_on") : T("hang2.hint");

    // ---------------- Reglas ----------------

    private void NewWord()
    {
        theme = Themes[H.Rng.Next(Themes.Length)];
        keys = Loc.Current == Language.Spanish ? Spanish : Latin;
        var words = Loc.T("hang2.words." + theme).Split(',').Select(Letters).Where(w => w.Length is >= 4 and <= 14 && Clean(w).All(keys.Contains) && !played.Contains(Clean(w))).ToList();
        spelled = words.Count == 0 ? "KUPO" : words[H.Rng.Next(words.Count)];
        word = Clean(spelled);
        played.Add(word);
        open = new bool[word.Length];
        golden = H.Rng.Next(word.Length);
        used.Clear();
        typed.Clear();
        Array.Clear(pop);
        solving = shieldOn = twiceOn = over = false;
        mistakes = 0;
        streak = 0;
        myTurn = round % 2 == 0;
        think = H.Dice(1.2f, 2);
    }

    /// <summary>Solo las letras, en mayúsculas y con sus tildes.</summary>
    private static string Letters(string s) => string.Concat(s.Normalize(NormalizationForm.FormC).ToUpperInvariant().Where(char.IsLetter));

    /// <summary>Mayúsculas sin tildes ni espacios. La Ñ se queda: es otra letra, no una N con tilde.</summary>
    public static string Clean(string s) => string.Concat(Letters(s).Select(ch => ch == 'Ñ' ? ch : ch.ToString().Normalize(NormalizationForm.FormD)[0]));

    private int Hidden => open.Count(x => !x);

    public override void Update(float dt, in GameInput input)
    {
        clock += dt;
        Common2(dt);
        mouse = input.Mouse;
        if (wait > 0)
        {
            wait -= dt;
            if (wait > 0)
                return;
            if (over)
            {
                round++;
                if (round >= Words)
                    End();
                else
                    NewWord();
            }

            return;
        }

        if (!myTurn)
        {
            think -= dt;
            if (think <= 0)
                BotTurn();
            return;
        }

        if (!input.Click)
            return;
        for (var i = 0; i < keys.Length; i++)
        {
            if (!InKey(i, mouse))
                continue;
            var c = keys[i];
            if (solving)
                Type(c);
            else if (!used.Contains(c))
                Guess(c, true);
            return;
        }

        for (var i = 0; i < 4; i++)
        {
            if (InTool(i, mouse))
                Tool(i);
        }
    }

    private void Common2(float dt)
    {
        mood = Math.Max(0, mood - dt);
        flash = Math.Max(0, flash - dt);
        for (var i = 0; i < pop.Length; i++)
            pop[i] = Math.Max(0, pop[i] - (dt * 2.2f));
    }

    private void Guess(char c, bool me)
    {
        used.Add(c);
        (flashKey, flash) = (c, 0.8f);
        var hits = 0;
        var points = 0;
        for (var i = 0; i < word.Length; i++)
        {
            if (word[i] != c || open[i])
                continue;
            open[i] = true;
            pop[i] = 1;
            hits++;
            points += i == golden ? 3 : 1;
            Fx.Burst(BitShape.Star, TileAt(i), i == golden ? 10 : 4, 90, i == golden ? Vg.Col(255, 214, 90) : Vg.Col(255, 250, 220), 3, 130, 0.6f);
        }

        if (hits == 0)
        {
            Miss(me, 1);
            return;
        }

        streak++;
        if (streak >= 2)
            points++;
        if (me && twiceOn)
        {
            points *= 2;
            twiceOn = false;
        }

        Gain(me, points);
        if (me)
            found += hits;
        Mood(me, true, 0.9f);
        H.Note(Math.Min(7, streak + 1));
        if (Hidden == 0)
        {
            Close(true, me);
            return;
        }

        think = H.Dice(1.1f, 1.9f);
    }

    private void Gain(bool me, int points)
    {
        if (me)
            mine += points;
        else
            his += points;
        Fx.Say(new Vector2(me ? 40 : W - 40, 158), "+" + points, me ? Vg.Col(196, 246, 170) : Vg.Col(255, 206, 170), 1.3f);
    }

    private void Miss(bool me, int cost)
    {
        if (me && shieldOn)
        {
            // El escudo para el fallo y se sigue jugando.
            shieldOn = false;
            Fx.Say(new Vector2(W / 2, 170), T("hang2.blocked"), Vg.Col(170, 214, 255));
            H.Sound(SoundCue.Pet);
            return;
        }

        streak = 0;
        mistakes = Math.Min(MaxMistakes, mistakes + cost);
        twiceOn = false;
        Mood(me, false, 1.1f);
        Fx.Shake(0.2f, 3);
        H.Sound(SoundCue.Sad);
        if (mistakes >= MaxMistakes)
        {
            Close(false, me);
            return;
        }

        myTurn = !me;
        think = H.Dice(1.3f, 2.1f);
        wait = 0.5f;
    }

    private void Mood(bool me, bool good, float time) => (moodMine, moodGood, mood) = (me, good, time);

    private void Close(bool complete, bool me)
    {
        over = true;
        wait = 2.2f;
        if (!complete)
        {
            for (var i = 0; i < open.Length; i++)
                open[i] = true;
            Fx.Say(new Vector2(W / 2, 208), T("hang2.lost_word"), Vg.Col(255, 186, 170), 1.2f, 1.8f);
            return;
        }

        Fx.Say(new Vector2(W / 2, 208), me ? T("hang2.done_you") : T("hang2.done_rival", Rival.MogName), me ? Vg.Col(255, 232, 140) : Vg.Col(255, 206, 180), 1.2f, 1.8f);
        if (me)
            Fx.Party(W, 26);
        H.Sound(me ? SoundCue.Celebrate : SoundCue.Coin);
    }

    /// <summary>Resolver: se van escribiendo las letras que faltan, por orden.</summary>
    private void Type(char c)
    {
        typed.Add(c);
        H.Sound(SoundCue.Click);
        if (typed.Count < Hidden)
            return;
        var right = true;
        var k = 0;
        for (var i = 0; i < word.Length; i++)
        {
            if (!open[i])
                right &= typed[k++] == word[i];
        }

        solving = false;
        typed.Clear();
        if (right)
            Solve(true);
        else
            Miss(true, 2);
    }

    private void Solve(bool me)
    {
        var left = Hidden;
        for (var i = 0; i < open.Length; i++)
        {
            if (open[i])
                continue;
            open[i] = true;
            pop[i] = 1;
        }

        Gain(me, ((left * 2) + 3) * (me && twiceOn ? 2 : 1));
        twiceOn = me ? false : twiceOn;
        Mood(me, true, 1.6f);
        if (me)
        {
            solved++;
            if (!Flags.Contains("hangman_solve"))
                Flags.Add("hangman_solve");
        }

        Close(true, me);
    }

    private void Tool(int i)
    {
        switch (i)
        {
            case 0:
                solving = !solving;
                typed.Clear();
                H.Sound(SoundCue.Click);
                break;
            case 1 when lens && Hidden > 1:
            {
                // La lupa destapa una letra (y todas las iguales), sin puntos.
                lens = false;
                var free = Enumerable.Range(0, word.Length).Where(x => !open[x]).ToList();
                var c = word[free[H.Rng.Next(free.Count)]];
                used.Add(c);
                (flashKey, flash) = (c, 0.8f);
                for (var j = 0; j < word.Length; j++)
                {
                    if (word[j] != c)
                        continue;
                    open[j] = true;
                    pop[j] = 1;
                    Fx.Ring(TileAt(j), 22, Vg.Col(190, 232, 255));
                }

                solving = false;
                typed.Clear();
                H.Sound(SoundCue.Pet);
                if (Hidden == 0)
                    Close(true, true);
                break;
            }

            case 2 when shield:
                shield = false;
                shieldOn = true;
                H.Sound(SoundCue.Pet);
                break;
            case 3 when twice:
                twice = false;
                twiceOn = true;
                H.Sound(SoundCue.Pet);
                break;
        }
    }

    private void BotTurn()
    {
        // Con pocas huecos se atreve a resolver.
        if (Hidden <= H.By(1, 2, 3) && H.Chance(H.By(0.25, 0.35, 0.5)))
        {
            Solve(false);
            return;
        }

        var inside = word.Where((c, i) => !open[i]).Distinct().ToList();
        var outside = Common.Where(c => keys.Contains(c) && !used.Contains(c) && !word.Contains(c)).ToList();
        var knows = H.Chance(H.By(0.32, 0.44, 0.55) + ((word.Length - Hidden) * 0.03));
        if (outside.Count == 0 || knows)
            Guess(inside.OrderBy(c => Common.IndexOf(c)).ElementAt(H.Rng.Next(Math.Min(2, inside.Count))), false);
        else
            Guess(outside[H.Rng.Next(Math.Min(4, outside.Count))], false);
    }

    private void End()
    {
        var won = mine > his;
        var draw = mine == his;
        Outcome = new GameOutcome(won ? 1 : 0, won ? 36 : draw ? 24 : 12, won ? 12 : draw ? 8 : 5, T(won ? "versus.won" : draw ? "versus.draw" : "versus.lost", Rival.MogName), T("hang2.score", mine, his)) { Won = won };
        Outcome.Facts.Add(T("hang2.facts", found, solved));
        if (won)
            Fx.Party(W);
        H.Sound(won ? SoundCue.Win : draw ? SoundCue.Celebrate : SoundCue.Lose);
    }

    public override void After(float dt)
    {
        clock += dt;
        Common2(dt);
    }

    public override void Hud(List<HudPart> parts)
    {
        parts.Add(new HudPart(v => TennisGame.Head(v, H.Look), mine.ToString(), myTurn ? Vg.Col(255, 232, 150) : 0, Wide: 2.1f));
        parts.Add(new HudPart(v => TennisGame.Head(v, Rival.Profile.Look), his.ToString(), !myTurn ? Vg.Col(255, 232, 150) : 0, Wide: 2.1f));
        parts.Add(new HudPart(v => Page(v), $"{Math.Min(round + 1, Words)}/{Words}"));
    }

    private static void Page(Vg v)
    {
        v.Rect(-8, -11, 8, 11, Vg.Col(255, 250, 236), MogPainter.Line, 1.5f);
        v.Text(-4.6f, -8, "A", Vg.Col(200, 84, 100), 15);
    }

    // ---------------- Medidas ----------------

    /// <summary>Cuántas teclas tiene la fila de arriba; la de abajo lleva el resto (una más, si hay Ñ).</summary>
    private const int TopKeys = 13;

    private float KeyW => Math.Min(31, (W - 20) / (keys.Length - TopKeys));

    private Vector2 KeyAt(int i)
    {
        var (row, column, count) = i < TopKeys ? (0, i, TopKeys) : (1, i - TopKeys, keys.Length - TopKeys);
        return new Vector2((W / 2) + ((column - ((count - 1) / 2f)) * KeyW), 270 + (row * 27));
    }

    private bool InKey(int i, Vector2 m)
    {
        var d = m - KeyAt(i);
        return MathF.Abs(d.X) <= KeyW / 2 && MathF.Abs(d.Y) <= 13;
    }

    public Vector2 KeyFor(char c) => KeyAt(keys.IndexOf(c));

    private float TileW => Math.Min(26, (W - 128) / word.Length);

    private Vector2 TileAt(int i) => new((W / 2) + ((i - ((word.Length - 1) / 2f)) * TileW), 222);

    private (float L, float R) Board => (76, W - 76);

    private Vector2 ToolAt(int i) => i == 0 ? new Vector2(Board.R - 48, 71) : new Vector2(Board.R - 48 + ((i - 2) * 29), 116);

    private bool InTool(int i, Vector2 m)
    {
        var d = m - ToolAt(i);
        return i == 0 ? MathF.Abs(d.X) < 41 && MathF.Abs(d.Y) < 13 : d.Length() < 14;
    }

    // ---------------- Dibujo ----------------

    public override void Draw(Vg v, float t)
    {
        Classroom(v, t);
        var (l, r) = Board;
        Craft.Wood(v, l - 6, 39, r + 6, 202, Vg.Col(180, 118, 78), 2.4f, false, 2);
        v.Rect(l, 45, r, 196, Vg.Col(52, 96, 84), Vg.Col(30, 58, 56), 2);
        GameArt.Grad(v, l + 2, 47, r - 2, 194, Vg.Col(84, 138, 118, 80), Vg.Col(30, 66, 62, 80));
        for (var i = 0; i < 5; i++)
            v.Curve(l + 20 + (i * 44), 182 - (i * 9), l + 50 + (i * 44), 170 - (i * 14), l + 84 + (i * 40), 180 - (i * 20), Vg.Col(255, 255, 255, 14), 10);
        GameProps.Doll(v.At(new Vector2(l + 34, 64), 0, 0.8f), mistakes, t);

        // Tizas en la repisa.
        Craft.Wood(v, l - 10, 200, r + 10, 206, Vg.Col(150, 94, 64), 1.6f, false, 1.4f);
        for (var i = 0; i < 4; i++)
            Craft.Round(v, r - 70 + (i * 15), 196, r - 58 + (i * 15), 200.4f, 1.6f, Vg.Hsv(i * 0.22f, 0.25f, 1), Vg.Col(110, 90, 90), 0.9f);

        Tiles(v, t);
        Players(v, t);
        Keys(v, t);
        Tools(v, t);
        Board2(v);
    }

    /// <summary>El tema y los fallos, escritos con tiza en el hueco del centro.</summary>
    private void Board2(Vg v)
    {
        var (l, r) = Board;
        var (x0, x1) = (l + 112, r - 98);
        if (x1 - x0 < 50)
            (x0, x1) = (l + 108, r - 94);
        var chalk = Vg.Col(246, 250, 240);
        Center(v, T("hang2.theme"), (x0 + x1) / 2, 58, 11.5f, x1 - x0, Vg.Col(190, 224, 206));
        Center(v, T("hang2.theme." + theme), (x0 + x1) / 2, 75, 15, x1 - x0, Vg.Col(255, 236, 160));
        Center(v, T("hang2.mistakes", mistakes, MaxMistakes), (x0 + x1) / 2, 118, 13, x1 - x0, mistakes >= 5 ? Vg.Col(255, 170, 150) : chalk);
        var wrong = string.Join(" ", used.Where(c => !word.Contains(c)).OrderBy(c => keys.IndexOf(c)));
        if (wrong.Length > 0)
            Center(v, wrong, (x0 + x1) / 2, 139, 13, x1 - x0, Vg.Col(255, 196, 186));

        // Lo que toca hacer ahora, debajo de todo y a lo ancho: abajo están las teclas.
        if (Hint is { Length: > 0 } hint)
            Center(v, hint, (l + 96 + r) / 2, hint.Length > 44 ? 164 : 172, 11.5f, r - l - 112, Vg.Col(200, 232, 255));
    }

    /// <summary>Texto centrado que se parte en líneas si no cabe (medidas de la escena).</summary>
    private static void Center(Vg v, string text, float x, float y, float size, float wide, uint col)
    {
        var px = size * v.Scale;
        var line = string.Empty;
        foreach (var word in text.Split(' ').Append(null))
        {
            var next = word == null ? line : line.Length == 0 ? word : line + " " + word;
            if (word != null && UiKit.Measure(next, px).X <= wide * v.Scale)
            {
                line = next;
                continue;
            }

            var w = UiKit.Measure(line, px).X;
            var at = v.P(x, y);
            UiKit.Write(v.Dl, line, px, new Vector2(at.X - (w / 2), at.Y), col);
            y += size * 1.15f;
            line = word ?? string.Empty;
        }
    }

    private void Tiles(Vg v, float t)
    {
        var w = TileW;
        var k = 0;
        for (var i = 0; i < word.Length; i++)
        {
            var at = TileAt(i);
            var up = MathF.Sin(pop[i] * MathF.PI);
            var gold = i == golden;
            var m = v.At(at + new Vector2(0, -up * 8), MathF.Sin(pop[i] * 9) * 0.1f, 1 + (up * 0.2f));
            var face = open[i] ? (gold ? Vg.Col(255, 226, 120) : Vg.Col(255, 250, 236)) : gold ? Vg.Col(222, 170, 70) : Vg.Col(196, 142, 100);
            Craft.Round(m, (-w / 2) + 1, -13, (w / 2) - 1, 15, 4, Vg.Darken(face, 0.26f), MogPainter.Line, 1.6f);
            Craft.Round(m, (-w / 2) + 2, -12, (w / 2) - 2, 11.6f, 3, face);
            if (open[i])
            {
                Letter(m, over ? spelled[i] : word[i], 0, -0.4f, Math.Min(20, w * 0.95f), over && mistakes >= MaxMistakes ? Vg.Col(196, 80, 80) : Vg.Col(84, 52, 56));
                continue;
            }

            if (solving)
            {
                if (k < typed.Count)
                    Letter(m, typed[k], 0, -0.4f, Math.Min(20, w * 0.95f), Vg.Col(255, 250, 230));
                else if (k == typed.Count && MathF.Sin(t * 8) > 0)
                    m.Line(-w * 0.22f, 7, w * 0.22f, 7, Vg.Col(255, 250, 230), 2.4f);
                k++;
            }
            else if (gold)
            {
                GardenPainter.FatStar(m, 0, 0, Math.Min(6, w * 0.3f), Vg.Col(255, 240, 170));
            }
        }
    }

    private static void Letter(Vg v, char c, float x, float y, float size, uint col)
    {
        var px = size * v.Scale;
        var text = c.ToString();
        var at = v.P(x, y) - (UiKit.Measure(text, px) / 2);
        UiKit.Write(v.Dl, text, px, at, col);
        UiKit.Write(v.Dl, text, px, at + new Vector2(0.6f, 0), col);
    }

    private void Keys(Vg v, float t)
    {
        var ready = myTurn && wait <= 0 && Outcome == null;
        for (var i = 0; i < keys.Length; i++)
        {
            var c = keys[i];
            var at = KeyAt(i);
            var was = used.Contains(c);
            var good = was && word.Contains(c);
            var over2 = ready && InKey(i, mouse) && (!was || solving);
            var col = was ? (good ? Vg.Col(140, 198, 122) : Vg.Col(150, 128, 122)) : solving ? Vg.Col(170, 200, 246) : Vg.Col(255, 240, 214);
            if (!ready && !was)
                col = Vg.Darken(col, 0.18f);
            var press = flash > 0 && flashKey == c ? MathF.Sin(flash * 4) * 2 : 0;
            var m = v.At(at + new Vector2(0, over2 ? -2 : press));
            var w = (KeyW / 2) - 1.4f;
            Craft.Round(m, -w, -11, w, 12, 4, Vg.Darken(col, 0.3f), MogPainter.Line, 1.5f);
            Craft.Round(m, -w + 1, -10.4f, w - 1, 8.6f, 3.4f, over2 ? Vg.Lighten(col, 0.4f) : col);
            Letter(m, c, 0, -1.4f, 16, was ? Vg.Col(70, 56, 56, good ? 255 : 130) : Vg.Col(92, 56, 58));
            if (was && !good)
                m.Line(-w * 0.6f, 5, w * 0.6f, -7, Vg.Col(120, 60, 60, 170), 1.8f);
        }
    }

    private void Tools(Vg v, float t)
    {
        var ready = myTurn && wait <= 0 && Outcome == null;
        var at = ToolAt(0);
        var hot = ready && InTool(0, mouse);
        var col = solving ? Vg.Col(120, 176, 246) : Vg.Col(255, 208, 104);
        if (!ready)
            col = Vg.Darken(col, 0.3f);
        Craft.Round(v, at.X - 40, at.Y - 12, at.X + 40, at.Y + 13, 7, Vg.Darken(col, 0.3f), MogPainter.Line, 1.6f);
        Craft.Round(v, at.X - 39, at.Y - 11, at.X + 39, at.Y + 9.4f, 6, hot ? Vg.Lighten(col, 0.35f) : col);
        Center(v, T(solving ? "hang2.cancel" : "hang2.solve"), at.X, at.Y - 8.6f, 13.5f, 90, Vg.Col(84, 48, 50));
        for (var i = 1; i < 4; i++)
        {
            at = ToolAt(i);
            var has = i switch { 1 => lens, 2 => shield, _ => twice };
            var on = (i == 2 && shieldOn) || (i == 3 && twiceOn);
            hot = ready && has && InTool(i, mouse);
            var m = v.At(at, 0, hot ? 1.12f : 1);
            if (on)
                m.Circle(0, 0, 17 + MathF.Sin(t * 6), Vg.Col(255, 230, 130, 110));
            m.Circle(0, 0.8f, 13, has || on ? Vg.Col(206, 178, 142) : Vg.Col(84, 100, 96), MogPainter.Line, 1.5f);
            m.Circle(0, 0, 11.4f, has || on ? Vg.Col(255, 246, 226) : Vg.Col(104, 122, 116));
            if (!has && !on)
                continue;
            switch (i)
            {
                case 1:
                    GameArt.Lens(m.At(new Vector2(-2, -2), 0, 0.56f));
                    break;
                case 2:
                    GameArt.Shield(m.At(Vector2.Zero, 0, 0.62f));
                    break;
                default:
                    Center(m, "x2", 0, -7.6f, 13.5f, 40, Vg.Col(206, 74, 90));
                    break;
            }
        }

        for (var i = 1; i < 4 && ready; i++)
        {
            if (InTool(i, mouse))
                ImGui.SetTooltip(T("hang2.tool" + i));
        }

        if (hot || (ready && InTool(0, mouse)))
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
    }

    private void Players(Vg v, float t)
    {
        foreach (var me in stackalloc[] { true, false })
        {
            var turn = me == myTurn && !over;
            var p = Outcome != null ? (mine == his || Outcome.Won == me ? GameArt.Cheer(t, me ? 0 : 2) : GameArt.Glum(t))
                : mood > 0 && moodMine == me ? (moodGood ? GameArt.Cheer(t) : GameArt.Glum(t))
                : GameArt.Idle(t, me ? 0 : 2);
            if (mood <= 0 && turn && Outcome == null)
            {
                // Al que le toca se rasca la barbilla.
                p.ReachR = 1;
                p.HandR = new Vector2(11, -42 + MathF.Sin(t * 5));
                p.HeadTilt = 0.08f;
                p.LookY = -0.6f;
            }

            p.LookX = me ? 0.7f : -0.7f;
            var x = me ? 38 : W - 38;
            v.Ellipse(x, 251, 30, 6, Vg.Col(60, 34, 34, 60));
            GameArt.Mog(v, x, 250, 0.62f, me ? H.Look : Rival.Profile.Look, p, t, shadow: false);
            if (!turn || Outcome != null)
                continue;
            var y = 160 + (MathF.Sin(t * 5) * 3);
            v.Tri(x - 7, y, x + 7, y, x, y + 9, Vg.Col(255, 220, 100), MogPainter.Line, 1.5f);
        }
    }

    /// <summary>Aula acogedora: pared de papel, banderines, estantes con libros, planta y suelo de madera.</summary>
    private void Classroom(Vg v, float t)
    {
        var w = W;
        var sp = GameArt.Spare;
        GameArt.Grad(v, -sp, -sp, w + sp, 236, Vg.Col(250, 230, 190), Vg.Col(255, 242, 214));
        for (var i = 0; i < (w / 30) + 1; i++)
        {
            for (var j = 0; j < 8; j++)
                v.Star((i * 30) + (j % 2 * 15), 12 + (j * 29), 2.4f, Vg.Col(240, 200, 140, 120), i + j);
        }

        GameArt.Garland(v, new Vector2(-sp, 30), new Vector2(w / 2, 26), 14, t, false);
        GameArt.Garland(v, new Vector2(w / 2, 26), new Vector2(w + sp, 30), 14, t, false);
        foreach (var s in stackalloc[] { -1, 1 })
        {
            var x = s < 0 ? 32 : w - 32;
            for (var row = 0; row < 2; row++)
            {
                var y = 96 + (row * 48);
                Craft.Wood(v, x - 36, y, x + 34, y + 6, Vg.Col(190, 128, 86), 1.5f, false, 1.4f);
                for (var i = 0; i < 6; i++)
                {
                    var h = 20 + ((i * 7 + (row * 5) + s) % 9);
                    var col = Vg.Hsv((i * 0.17f) + (row * 0.3f), 0.45f, 0.88f);
                    v.Rect(x - 32 + (i * 10), y - h, x - 24 + (i * 10), y, col, Vg.Darken(col, 0.5f), 1.2f);
                    v.Line(x - 30 + (i * 10), y - h + 4, x - 26 + (i * 10), y - h + 4, Vg.Col(255, 246, 214), 1.4f);
                }
            }
        }

        v.Rect(-sp, 232, w + sp, 238, Vg.Col(196, 134, 92), Vg.Col(130, 82, 62), 1.2f);
        GameArt.Planks(v, w, 238, 344, 5, Vg.Col(206, 150, 106));
    }
}
