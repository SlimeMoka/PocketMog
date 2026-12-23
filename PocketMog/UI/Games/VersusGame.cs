using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Game;
using PocketMog.Pet;

namespace PocketMog.UI.Games;

/// <summary>
/// Lo común de los juegos por turnos contra un rival. Las reglas de cada uno viven en su propia clase (la «partida»), que solo entiende
/// de bandos y jugadas: así da igual que las del otro lado las decida un bot u otra persona.
/// </summary>
internal abstract class VersusGame : SoloGame
{
    /// <summary>Los dos bandos de una partida.</summary>
    public const int Me = 0, Foe = 1;

    private readonly float[] mood = new float[2];
    private readonly bool[] glad = new bool[2];

    protected VersusGame(GameHost host)
        : base(host) => Rival = Buddy.Bot(host.Rng);

    public Buddy Rival { get; }

    protected Vector2 Mouse { get; set; }

    protected float Clock { get; private set; }

    /// <summary>Letrero grande del centro y lo que le queda.</summary>
    private (string Text, uint Col, float Left, float Y) banner = (string.Empty, 0, 0, 150);

    protected static uint SideColor(int side) => side == Me ? Vg.Col(232, 92, 92) : Vg.Col(86, 142, 226);

    protected void Tick(float dt)
    {
        Clock += dt;
        mood[0] = Math.Max(0, mood[0] - dt);
        mood[1] = Math.Max(0, mood[1] - dt);
        banner.Left = Math.Max(0, banner.Left - dt);
    }

    public override void After(float dt) => Tick(dt);

    protected void Mood(int side, bool good, float time = 1.2f) => (glad[side], mood[side]) = (good, time);

    protected void Banner(string text, uint col, float time = 1.6f, float y = 150) => banner = (text, col, time, y);

    protected void DrawBanner(Vg v)
    {
        if (banner.Left > 0)
            GameFx.DrawBanner(v, new Vector2(W / 2, banner.Y), banner.Text, Vg.WithAlpha(banner.Col, Math.Min(1, banner.Left * 4)));
    }

    /// <summary>El final: quién gana, los puntos y lo que da.</summary>
    protected void Finish(int mine, int his, float win, string score)
    {
        var won = mine > his;
        var draw = mine == his;
        Outcome = new GameOutcome(won ? 1 : 0, won ? win : MathF.Round(win * (draw ? 0.66f : 0.35f)), won ? 12 : draw ? 8 : 5, T(won ? "versus.won" : draw ? "versus.draw" : "versus.lost", Rival.MogName), score) { Won = won };
        if (won)
            Fx.Party(W);
        H.Sound(won ? SoundCue.Win : draw ? SoundCue.Celebrate : SoundCue.Lose);
    }

    protected void Flag(string id)
    {
        if (!Flags.Contains(id))
            Flags.Add(id);
    }

    /// <summary>Uno de los dos moogles: celebra, se chafa, piensa cuando le toca o espera.</summary>
    protected MogPose Pose(int side, bool turn, float t)
    {
        MogPose p;
        if (Outcome is { } end)
            p = end.Won == (side == Me) || end.Nuts > 20 && !end.Won ? GameArt.Cheer(t, side * 2) : GameArt.Glum(t);
        else if (mood[side] > 0)
            p = glad[side] ? GameArt.Cheer(t, side) : GameArt.Glum(t);
        else
            p = GameArt.Idle(t, side * 2);
        if (Outcome == null && mood[side] <= 0 && turn)
        {
            // Al que le toca se rasca la barbilla.
            p.ReachR = 1;
            p.HandR = new Vector2(11, -42 + MathF.Sin(t * 5));
            p.HeadTilt = 0.08f;
        }

        p.LookX = side == Me ? 0.7f : -0.7f;
        return p;
    }

    protected MogLook Looks(int side) => side == Me ? H.Look : Rival.Profile.Look;

    /// <summary>Flechita que salta sobre quien juega ahora.</summary>
    protected static void TurnArrow(Vg v, float x, float y, float t)
    {
        y += MathF.Sin(t * 5) * 3;
        v.Tri(x - 7, y, x + 7, y, x, y + 9, Vg.Col(255, 220, 100), MogPainter.Line, 1.5f);
    }

    protected static bool In(Vector2 m, Vector2 at, Vector2 half) => MathF.Abs(m.X - at.X) <= half.X && MathF.Abs(m.Y - at.Y) <= half.Y;

    /// <summary>Botón dentro de la escena.</summary>
    protected void Button(Vg v, Vector2 at, Vector2 half, string text, uint col, bool can, float size = 13)
    {
        var hot = can && In(Mouse, at, half);
        if (!can)
            col = Vg.Mix(col, Vg.Col(110, 100, 104), 0.62f);
        Craft.Round(v, at.X - half.X, at.Y - half.Y, at.X + half.X, at.Y + half.Y + 1, 6, Vg.Darken(col, 0.34f), MogPainter.Line, 1.6f);
        Craft.Round(v, at.X - half.X + 1, at.Y - half.Y + 1, at.X + half.X - 1, at.Y + half.Y - 2, 5.4f, hot ? Vg.Lighten(col, 0.3f) : col);
        v.Line(at.X - half.X + 6, at.Y - half.Y + 2.6f, at.X + half.X - 6, at.Y - half.Y + 2.6f, Vg.Col(255, 255, 255, 90), 1.2f);
        Center(v, text, at.X, at.Y - (size * 0.6f), size, (half.X * 2) - 8, can ? Vg.Col(74, 42, 46) : Vg.Col(74, 62, 66), one: true);
        if (hot)
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
    }

    /// <summary>
    /// Texto centrado que se parte en líneas si no cabe (medidas de la escena). Con <paramref name="one"/> se queda en una línea y se encoge.
    /// Nunca baja de un tamaño que se pueda leer.
    /// </summary>
    protected static void Center(Vg v, string text, float x, float y, float size, float wide, uint col, bool one = false, uint edge = 0)
    {
        var px = Math.Max(size * v.Scale, ImGui.GetFontSize() * 0.74f);
        void Put(string line, float yy)
        {
            var w = UiKit.Measure(line, px).X;
            var at = v.P(x, yy);
            if (edge != 0)
                UiKit.WriteOutlined(v.Dl, line, px, new Vector2(at.X - (w / 2), at.Y), col, edge, Math.Max(1, px * 0.075f));
            else
                UiKit.Write(v.Dl, line, px, new Vector2(at.X - (w / 2), at.Y), col);
        }

        if (one)
        {
            var need = UiKit.Measure(text, px).X;
            if (need > wide * v.Scale)
                px *= wide * v.Scale / need;
            Put(text, y);
            return;
        }

        var line = string.Empty;
        foreach (var word in text.Split(' ').Append(null))
        {
            var next = word == null ? line : line.Length == 0 ? word : line + " " + word;
            if (word != null && (UiKit.Measure(next, px).X <= wide * v.Scale || line.Length == 0))
            {
                line = next;
                continue;
            }

            Put(line, y);
            y += px * 1.15f / v.Scale;
            line = word ?? string.Empty;
        }
    }

    /// <summary>Interrogación en la esquina: al pasar el ratón recuerda las reglas.</summary>
    protected void Rules(Vg v, string key)
    {
        var at = new Vector2(W - 13, H.Low + 9);
        var hot = In(Mouse, at, new Vector2(11, 11));
        v.Circle(at.X, at.Y + 0.8f, 9.6f, Vg.Col(94, 58, 52), MogPainter.Line, 1.4f);
        v.Circle(at.X, at.Y, 8.4f, hot ? Vg.Col(255, 250, 230) : Vg.Col(255, 220, 130));
        Digit(v, "?", at.X, at.Y, 13, Vg.Col(94, 50, 50), Vg.Col(255, 246, 220));
        if (hot)
            UiKit.WrapTip(T("versus.rules") + "\n" + T(key));
    }

    /// <summary>Un número o una letra, centrado y con borde.</summary>
    protected static void Digit(Vg v, string text, float x, float y, float size, uint col, uint edge)
    {
        var px = Math.Max(size * v.Scale, ImGui.GetFontSize() * 0.6f);
        UiKit.WriteOutlined(v.Dl, text, px, v.P(x, y) - (UiKit.Measure(text, px) / 2), col, edge, Math.Max(1, px * 0.09f));
    }
}
