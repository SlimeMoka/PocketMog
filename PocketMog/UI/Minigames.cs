using System;
using System.Linq;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.Pet;

namespace PocketMog.UI;

public enum MinigameKind
{
    None,
    Catch,
    Cups,
    Simon,
    Flight,
    Fish,
    Memory,
    Whack,
}

public enum GameDifficulty
{
    Easy,
    Normal,
    Hard,
}

/// <summary>
/// Minijuegos que se juegan en la escena de la ventana grande, cada uno con tres dificultades.
/// <list type="bullet">
/// <item>Atrapa nueces: mueve al moogle con el ratón; las doradas valen 5 y las bombas quitan.</item>
/// <item>Trile de pompones: el pompón se esconde bajo un vaso, se mezclan y hay que adivinar dónde está.</item>
/// <item>Melodía kupo: repite la melodía de los pompones, que cada vez es más larga.</item>
/// <item>Vuelo kupo: haz aletear al moogle (clic o espacio) entre columnas de nubes.</item>
/// </list>
/// </summary>
public sealed partial class Minigames
{
    private readonly Plugin plugin;
    private readonly Random rng = new();
    private readonly List<Faller> fallers = new();
    private readonly List<int> melody = new();
    private readonly List<Pillar> pillars = new();

    // Atrapa nueces.
    private float catchX = 0.5f;
    private float catchTime;
    private float spawnTimer;
    private int score;
    private float dizzy;

    // Trile.
    private int[] cupSlot = { 0, 1, 2 };
    private int pomCup;
    private int round;
    private int streak;
    private CupPhase cupPhase;
    private float phaseTime;
    private int swapsLeft;
    private (int A, int B) swap;
    private (int A, int B) swap2 = (-1, -1);
    private int picked = -1;

    // Melodía.
    private SimonPhase simonPhase;
    private int simonStep;
    private float simonTime;
    private int litPad = -1;
    private float litTime;

    // Vuelo.
    private float flyY = 0.45f;
    private float flyVel;
    private bool flyStarted;
    private bool flyDead;
    private float pillarTimer;
    private float flyTime;

    public Minigames(Plugin plugin) => this.plugin = plugin;

    private enum CupPhase
    {
        Show,
        Shuffle,
        Pick,
        Reveal,
    }

    private enum SimonPhase
    {
        Listen,
        Play,
        Good,
        Over,
        Won,
    }

    public MinigameKind Active { get; private set; }

    public GameDifficulty Difficulty { get; private set; }

    /// <summary>Mensaje del final de la partida (premio).</summary>
    public string? Result { get; private set; }

    private bool Hard => Difficulty == GameDifficulty.Hard;

    private float RewardMult => Difficulty switch
    {
        GameDifficulty.Easy => 0.75f,
        GameDifficulty.Hard => 1.6f,
        _ => 1f,
    };

    private int CupCount => Difficulty switch
    {
        GameDifficulty.Easy => 3,
        GameDifficulty.Normal => 4,
        _ => 5,
    };

    private int PadCount => Hard ? 6 : 4;

    private float CatchSeconds => Difficulty == GameDifficulty.Easy ? 45 : 40;

    public static string Key(MinigameKind kind, GameDifficulty diff) => $"{kind.ToString().ToLowerInvariant()}_{diff.ToString().ToLowerInvariant()}";

    public void Start(MinigameKind kind, GameDifficulty difficulty = GameDifficulty.Normal)
    {
        Active = kind;
        Difficulty = difficulty;
        Result = null;
        fallers.Clear();
        melody.Clear();
        pillars.Clear();
        score = 0;
        catchTime = 0;
        catchX = 0.5f;
        dizzy = 0;
        streak = 0;
        round = 0;
        flyY = 0.45f;
        flyVel = 0;
        flyStarted = false;
        flyDead = false;
        flyTime = 0;
        pillarTimer = 0;
        switch (kind)
        {
            case MinigameKind.Cups:
                NextCupRound();
                break;
            case MinigameKind.Simon:
                melody.Add(rng.Next(PadCount));
                StartListen();
                break;
            default:
                StartMore(kind);
                break;
        }
    }

    public void Stop() => Active = MinigameKind.None;

    /// <summary>Dibuja y juega en el rectángulo de la escena.</summary>
    public void Draw(Vector2 size, float dt)
    {
        var dl = ImGui.GetWindowDrawList();
        var min = ImGui.GetCursorScreenPos();
        var max = min + size;
        ImGui.InvisibleButton("##minigame", size);
        var hovered = ImGui.IsItemHovered();
        var clicked = ImGui.IsItemClicked(ImGuiMouseButton.Left);
        var service = plugin.Service;
        var t = (float)service.Now;

        dl.PushClipRect(min, max, true);
        ScenePainter.Background(dl, min, max, service.Sim.Profile.Background, t);
        switch (Active)
        {
            case MinigameKind.Catch:
                DrawCatch(dl, min, size, dt, hovered, t);
                break;
            case MinigameKind.Cups:
                DrawCups(dl, min, size, dt, clicked, t);
                break;
            case MinigameKind.Simon:
                DrawSimon(dl, min, size, dt, clicked, t);
                break;
            case MinigameKind.Flight:
                var flap = clicked || (ImGui.IsWindowFocused() && (ImGui.IsKeyPressed(ImGuiKey.Space, false) || ImGui.IsKeyPressed(ImGuiKey.UpArrow, false)));
                DrawFlight(dl, min, size, dt, flap, t);
                break;
            case MinigameKind.Fish:
                DrawFish(dl, min, size, dt, clicked || (ImGui.IsWindowFocused() && ImGui.IsKeyPressed(ImGuiKey.Space, false)), t);
                break;
            case MinigameKind.Memory:
                DrawMemory(dl, min, size, dt, clicked, t);
                break;
            case MinigameKind.Whack:
                DrawWhack(dl, min, size, dt, clicked, t);
                break;
        }

        // Dificultad en la esquina.
        var diff = Loc.T("diff." + Difficulty.ToString().ToLowerInvariant());
        var ds = ImGui.CalcTextSize(diff);
        var dcol = Difficulty switch
        {
            GameDifficulty.Easy => Vg.Col(110, 200, 120),
            GameDifficulty.Hard => Vg.Col(230, 90, 80),
            _ => Vg.Col(240, 190, 80),
        };
        // El recuadro se mide con el texto, para que no se salga con la letra grande.
        var pad = new Vector2(7, 4) * Dalamud.Interface.Utility.ImGuiHelpers.GlobalScale;
        var boxMin = new Vector2(max.X - 6 - ds.X - (pad.X * 2), min.Y + 6);
        dl.AddRectFilled(boxMin, new Vector2(max.X - 6, boxMin.Y + ds.Y + (pad.Y * 2)), Vg.WithAlpha(dcol, 0.85f), 6);
        dl.AddText(boxMin + pad, Vg.Col(255, 255, 255), diff);
        dl.PopClipRect();
    }

    /// <summary>Premia, guarda el récord de esa dificultad y cuenta las partidas difíciles.</summary>
    private void Finish(int points, float baseReward, float happy, string resultKey)
    {
        var sim = plugin.Service.Sim;
        var key = Key(Active, Difficulty);
        sim.Profile.GameBest.TryGetValue(key, out var best);
        var record = points > best;
        if (record)
            sim.Profile.GameBest[key] = points;
        // Las primeras partidas del día pagan entero; después, menos (para que no sean lo único que da nueces).
        var rate = sim.MinigamePayRate;
        var reward = (int)MathF.Round(baseReward * RewardMult * rate);
        sim.OnMinigame(reward, happy, Hard);
        Result = Loc.T(resultKey, points, reward) + (record && points > 0 ? "  " + Loc.T("game.record") : string.Empty)
            + (rate < 1 ? "\n" + Loc.T(rate < 0.5f ? "game.pay_quarter" : "game.pay_half") : string.Empty);
        plugin.Service.Sounds.Play(record && points > 0 ? SoundCue.Win : SoundCue.Celebrate);
    }

    // ---------------- Atrapa nueces ----------------

    private void DrawCatch(ImDrawListPtr dl, Vector2 min, Vector2 size, float dt, bool hovered, float t)
    {
        var scale = size.Y / 330f;
        var floorY = min.Y + (size.Y * 0.92f);
        var ended = catchTime >= CatchSeconds;
        var (speedMul, bombs) = Difficulty switch
        {
            GameDifficulty.Easy => (0.8f, 0.06),
            GameDifficulty.Hard => (1.35f, 0.2),
            _ => (1f, 0.12),
        };
        var reach = Hard ? 0.07f : 0.08f;

        if (!ended)
        {
            catchTime += dt;
            dizzy = Math.Max(0, dizzy - dt);
            if (hovered && dizzy <= 0)
            {
                var target = Math.Clamp((ImGui.GetMousePos().X - min.X) / size.X, 0.06f, 0.94f);
                catchX += (target - catchX) * Math.Min(1, dt * 12);
            }

            spawnTimer -= dt;
            if (spawnTimer <= 0)
            {
                var hurry = 1 + (catchTime / CatchSeconds);
                spawnTimer = (0.75f / hurry / MathF.Sqrt(speedMul)) + (float)(rng.NextDouble() * 0.3);
                var roll = rng.NextDouble();
                var kind = roll < bombs ? FallKind.Bomb : roll < bombs + 0.1 ? FallKind.Golden : FallKind.Nut;
                fallers.Add(new Faller(kind, 0.05f + ((float)rng.NextDouble() * 0.9f), -0.05f, (0.25f + (float)(rng.NextDouble() * 0.15)) * hurry * speedMul));
            }

            for (var i = fallers.Count - 1; i >= 0; i--)
            {
                var f = fallers[i];
                f.Y += f.Speed * dt;
                fallers[i] = f;
                var caught = f.Y > 0.78f && f.Y < 0.92f && MathF.Abs(f.X - catchX) < reach;
                if (caught)
                {
                    fallers.RemoveAt(i);
                    switch (f.Kind)
                    {
                        case FallKind.Bomb:
                            score = Math.Max(0, score - 3);
                            dizzy = Hard ? 1.3f : 1f;
                            plugin.Service.Sounds.Play(SoundCue.Lose);
                            break;
                        case FallKind.Golden:
                            score += 5;
                            plugin.Service.Sounds.Play(SoundCue.Coin);
                            break;
                        default:
                            score += 1;
                            plugin.Service.Sounds.Play(SoundCue.Click);
                            break;
                    }
                }
                else if (f.Y > 1.05f)
                {
                    fallers.RemoveAt(i);
                }
            }

            if (catchTime >= CatchSeconds)
            {
                var sim = plugin.Service.Sim;
                if (score > sim.Profile.CatchBest)
                    sim.Profile.CatchBest = score;
                Finish(score, score, 10 + Math.Min(15, score / 3f), "game.catch_result");
            }
        }

        foreach (var f in fallers)
        {
            var vg = new Vg(dl, min + new Vector2(f.X * size.X, f.Y * size.Y), scale * 1.1f);
            switch (f.Kind)
            {
                case FallKind.Bomb:
                    vg.Circle(0, 0, 11, Vg.Col(60, 55, 70), MogPainter.Line);
                    vg.Line(4, -9, 8, -15, Vg.Col(140, 100, 60), 2);
                    vg.Star(9, -16, 3 + MathF.Sin(t * 20), Vg.Col(255, 180, 60), t * 5);
                    break;
                case FallKind.Golden:
                    ItemPainter.Food(vg, "kupo_nut", t);
                    vg.Circle(0, 0, 13, Vg.Col(255, 220, 80, 90));
                    vg.Star(8, -10, 4, Vg.Col(255, 240, 150), t * 3);
                    break;
                default:
                    ItemPainter.Food(vg, "kupo_nut", t);
                    break;
            }
        }

        var pose = MogPose.Neutral;
        pose.Eyes = dizzy > 0 ? Eyes.Dizzy : Eyes.Happy;
        pose.Mouth = Mouth.Open;
        pose.ArmL = pose.ArmR = 10;
        pose.Wing = MathF.Sin(t * 16) * 0.5f;
        pose.Tilt = dizzy > 0 ? MathF.Sin(t * 20) * 0.15f : 0;
        MogPainter.Draw(new Vg(dl, new Vector2(min.X + (catchX * size.X), floorY), scale * 0.9f), PlayLook(), pose, t);

        Hud(dl, min, $"{Loc.T("game.score")}: {score}    {Loc.T("game.time")}: {Math.Max(0, (int)Math.Ceiling(CatchSeconds - catchTime))}", 1 - (catchTime / CatchSeconds));
        if (ended && Result != null)
            Banner(dl, min, size, Result);
    }

    // ---------------- Trile ----------------

    private void NextCupRound()
    {
        round++;
        cupSlot = new int[CupCount];
        for (var i = 0; i < cupSlot.Length; i++)
            cupSlot[i] = i;
        pomCup = rng.Next(cupSlot.Length);
        picked = -1;
        cupPhase = CupPhase.Show;
        phaseTime = 0;
        swapsLeft = Difficulty switch
        {
            GameDifficulty.Easy => 3 + round,
            GameDifficulty.Normal => 4 + (round * 2),
            _ => 6 + (round * 2),
        };
    }

    private float SwapDuration => Difficulty switch
    {
        GameDifficulty.Easy => Math.Max(0.3f, 0.55f - (round * 0.04f)),
        GameDifficulty.Normal => Math.Max(0.2f, 0.42f - (round * 0.04f)),
        _ => Math.Max(0.18f, 0.32f - (round * 0.03f)),
    };

    private void DrawCups(ImDrawListPtr dl, Vector2 min, Vector2 size, float dt, bool clicked, float t)
    {
        var scale = size.Y / 330f;
        var floorY = min.Y + (size.Y * 0.72f);
        var n = cupSlot.Length;
        var spacing = n <= 3 ? 0.25f : 0.62f / (n - 1);
        var cupScale = scale * (n <= 3 ? 1.3f : n == 4 ? 1.15f : 1f);
        phaseTime += dt;

        Vector2 SlotPos(float slot) => new(min.X + (size.X * (0.56f + ((slot - ((n - 1) / 2f)) * spacing))), floorY);

        // Posición animada de cada vaso.
        Span<Vector2> pos = stackalloc Vector2[n];
        Span<float> lift = stackalloc float[n];
        var swapProgress = cupPhase == CupPhase.Shuffle ? Math.Clamp(phaseTime / SwapDuration, 0, 1) : 0;
        for (var c = 0; c < n; c++)
        {
            var slot = (float)cupSlot[c];
            var arc = 0f;
            if (cupPhase == CupPhase.Shuffle)
            {
                foreach (var (sa, sb, dir) in new[] { (swap.A, swap.B, 1f), (swap2.A, swap2.B, -1f) })
                {
                    if (sa < 0 || (c != sa && c != sb))
                        continue;
                    var other = cupSlot[c == sa ? sb : sa];
                    slot += (other - slot) * swapProgress;
                    arc = MathF.Sin(swapProgress * MathF.PI) * 26 * (c == sa ? 1 : -1) * dir;
                }
            }

            pos[c] = SlotPos(slot) + new Vector2(0, arc * scale);
        }

        switch (cupPhase)
        {
            case CupPhase.Show:
                lift[pomCup] = Math.Clamp(MathF.Sin(Math.Min(phaseTime, 1.6f) / 1.6f * MathF.PI), 0, 1) * 40;
                if (phaseTime > 1.8f)
                {
                    cupPhase = CupPhase.Shuffle;
                    phaseTime = 0;
                    PickSwaps();
                }

                break;
            case CupPhase.Shuffle:
                if (phaseTime >= SwapDuration)
                {
                    (cupSlot[swap.A], cupSlot[swap.B]) = (cupSlot[swap.B], cupSlot[swap.A]);
                    if (swap2.A >= 0)
                        (cupSlot[swap2.A], cupSlot[swap2.B]) = (cupSlot[swap2.B], cupSlot[swap2.A]);
                    swapsLeft--;
                    phaseTime = 0;
                    if (swapsLeft <= 0)
                        cupPhase = CupPhase.Pick;
                    else
                        PickSwaps();
                }

                break;
            case CupPhase.Pick:
                if (clicked)
                {
                    var mouse = ImGui.GetMousePos();
                    for (var c = 0; c < n; c++)
                    {
                        if (Vector2.Distance(mouse, pos[c] - new Vector2(0, 25 * cupScale / 1.3f)) >= 32 * cupScale / 1.3f)
                            continue;
                        picked = c;
                        cupPhase = CupPhase.Reveal;
                        phaseTime = 0;
                        var win = c == pomCup;
                        plugin.Service.Sounds.Play(win ? SoundCue.Win : SoundCue.Lose);
                        if (win)
                        {
                            streak++;
                            var sim = plugin.Service.Sim;
                            sim.Profile.CupsWins++;
                            sim.Profile.CupsBestStreak = Math.Max(sim.Profile.CupsBestStreak, streak);
                        }

                        break;
                    }
                }

                break;
            case CupPhase.Reveal:
                lift[picked] = Math.Min(1, phaseTime * 3) * 40;
                if (picked != pomCup)
                    lift[pomCup] = Math.Min(1, Math.Max(0, (phaseTime - 0.5f) * 3)) * 40;
                if (phaseTime > 1.8f)
                {
                    if (picked == pomCup && round < 5)
                        NextCupRound();
                    else if (Result == null)
                        Finish(streak, streak * 10, 8 + (streak * 3), "game.cups_result");
                }

                break;
        }

        // Pompón (bajo su vaso) y vasos.
        var look = plugin.Service.Look();
        var pomPos = pos[pomCup] - new Vector2(0, 12 * scale);
        MogPainter.DrawPom(new Vg(dl, pomPos, cupScale * 1.05f), look.PomShape, MogPainter.PomColor(look.Pom, t), Vector2.Zero, 9, MogPainter.Line, t);
        for (var c = 0; c < n; c++)
        {
            var vg = new Vg(dl, pos[c] - new Vector2(0, lift[c] * scale), cupScale);
            var hover = cupPhase == CupPhase.Pick && Vector2.Distance(ImGui.GetMousePos(), pos[c] - new Vector2(0, 25 * cupScale / 1.3f)) < 32 * cupScale / 1.3f;
            var col = hover ? Vg.Col(240, 130, 110) : Vg.Col(210, 90, 80);
            vg.Poly(new Vector2[] { new(-22, 0), new(22, 0), new(15, -40), new(-15, -40) }, col, MogPainter.Line, 2);
            vg.Ellipse(0, -40, 15, 4, Vg.Darken(col, 0.2f), MogPainter.Line, 1.6f);
            vg.Line(-17, -10, 17, -10, Vg.Col(255, 230, 150), 2.4f);
        }

        // El moogle mira desde un lado.
        var pose = MogPose.Neutral;
        pose.Eyes = cupPhase == CupPhase.Reveal ? (picked == pomCup ? Eyes.Happy : Eyes.Sad) : Eyes.Wide;
        pose.Mouth = cupPhase == CupPhase.Reveal && picked != pomCup ? Mouth.Frown : Mouth.Open;
        pose.LookX = cupPhase == CupPhase.Shuffle ? MathF.Sin(t * 8) : 0;
        MogPainter.Draw(new Vg(dl, new Vector2(min.X + (size.X * 0.08f), min.Y + (size.Y * 0.98f)), scale * 0.5f), PlayLook(), pose, t);

        Hud(dl, min, $"{Loc.T("game.round")}: {round}/5    {Loc.T("game.streak")}: {streak}    " + Loc.T("game.left", Math.Max(0, 5 - round)), 1 - (Math.Max(0, round - 1) / 5f));
        if (cupPhase == CupPhase.Pick)
            Banner(dl, min, size, Loc.T("game.cups_pick"), top: true);
        if (Result != null)
            Banner(dl, min, size, Result);
    }

    /// <summary>Elige el siguiente cambio de vasos; en difícil a veces se cambian dos parejas a la vez.</summary>
    private void PickSwaps()
    {
        var n = cupSlot.Length;
        var a = rng.Next(n);
        var b = (a + 1 + rng.Next(n - 1)) % n;
        swap = (a, b);
        swap2 = (-1, -1);
        var doubleChance = Difficulty switch
        {
            GameDifficulty.Hard => 0.5,
            GameDifficulty.Normal => 0.2,
            _ => 0,
        };
        if (n >= 4 && rng.NextDouble() < doubleChance)
        {
            Span<int> rest = stackalloc int[n];
            var count = 0;
            for (var i = 0; i < n; i++)
            {
                if (i != a && i != b)
                    rest[count++] = i;
            }

            var c = rest[rng.Next(count)];
            int d;
            do
                d = rest[rng.Next(count)];
            while (d == c);
            swap2 = (c, d);
        }
    }

    // ---------------- Melodía kupo ----------------

    private (float Note, float Gap) SimonSpeed => Difficulty switch
    {
        GameDifficulty.Easy => (0.6f, 0.25f),
        GameDifficulty.Normal => (0.4f, 0.14f),
        _ => (0.32f, 0.1f),
    };

    /// <summary>Rondas para ganar la melodía (la última ronda tiene tantas notas como rondas).</summary>
    public static int SimonGoal(GameDifficulty d) => d switch
    {
        GameDifficulty.Easy => 8,
        GameDifficulty.Normal => 12,
        _ => 15,
    };

    private void StartListen()
    {
        simonPhase = SimonPhase.Listen;
        simonStep = 0;
        simonTime = -0.6f;
        litPad = -1;
    }

    private Vector2 PadPos(int i, Vector2 min, Vector2 size)
    {
        var n = PadCount;
        var a = (-MathF.PI / 2) + (i * MathF.Tau / n);
        var r = size.Y * 0.27f;
        return min + new Vector2(size.X * 0.5f, size.Y * 0.48f) + (new Vector2(MathF.Cos(a) * 1.2f, MathF.Sin(a)) * r);
    }

    private static uint PadColor(int i) => Vg.Hsv((i * 0.16f) + 0.98f, 0.65f, 0.95f);

    private void DrawSimon(ImDrawListPtr dl, Vector2 min, Vector2 size, float dt, bool clicked, float t)
    {
        var scale = size.Y / 330f;
        var padR = (Hard ? 24 : 28) * scale;
        var (note, gap) = SimonSpeed;
        simonTime += dt;
        litTime = Math.Max(0, litTime - dt);
        var sounds = plugin.Service.Sounds;

        switch (simonPhase)
        {
            case SimonPhase.Listen:
                if (simonTime >= 0)
                {
                    var stepTime = note + gap;
                    var idx = (int)(simonTime / stepTime);
                    if (idx >= melody.Count)
                    {
                        simonPhase = SimonPhase.Play;
                        simonStep = 0;
                        litPad = -1;
                    }
                    else
                    {
                        var on = simonTime - (idx * stepTime) < note;
                        var pad = on ? melody[idx] : -1;
                        if (pad >= 0 && (pad != litPad || idx != simonStep))
                            sounds.PlayNote(pad);
                        litPad = pad;
                        simonStep = idx;
                    }
                }

                break;
            case SimonPhase.Play:
                if (clicked)
                {
                    var mouse = ImGui.GetMousePos();
                    for (var i = 0; i < PadCount; i++)
                    {
                        if (Vector2.Distance(mouse, PadPos(i, min, size)) > padR * 1.15f)
                            continue;
                        litPad = i;
                        litTime = 0.25f;
                        if (melody[simonStep] == i)
                        {
                            sounds.PlayNote(i);
                            simonStep++;
                            if (simonStep >= melody.Count && melody.Count >= SimonGoal(Difficulty))
                            {
                                simonPhase = SimonPhase.Won;
                                var goal = melody.Count;
                                Finish(goal, (goal * 3) + 10, 24, "game.simon_win");
                            }
                            else if (simonStep >= melody.Count)
                            {
                                simonPhase = SimonPhase.Good;
                                simonTime = 0;
                            }
                        }
                        else
                        {
                            sounds.Play(SoundCue.Lose);
                            simonPhase = SimonPhase.Over;
                            var done = melody.Count - 1;
                            Finish(done, done * 3, 6 + Math.Min(18, done * 2), "game.simon_result");
                        }

                        break;
                    }
                }

                if (litTime <= 0)
                    litPad = -1;
                break;
            case SimonPhase.Good:
                if (simonTime > 0.7f)
                {
                    melody.Add(rng.Next(PadCount));
                    StartListen();
                }

                break;
        }

        // Pompones que suenan.
        for (var i = 0; i < PadCount; i++)
        {
            var p = PadPos(i, min, size);
            var lit = litPad == i;
            var col = PadColor(i);
            var hover = simonPhase == SimonPhase.Play && Vector2.Distance(ImGui.GetMousePos(), p) < padR * 1.15f;
            if (lit)
                dl.AddCircleFilled(p, padR * 1.6f, Vg.WithAlpha(col, 0.35f), 32);
            var vg = new Vg(dl, p, padR / 9f * (lit ? 1.12f : 1f));
            MogPainter.DrawPom(vg, PomShape.Round, lit ? Vg.Lighten(col, 0.35f) : hover ? col : Vg.Darken(col, 0.25f), Vector2.Zero, 9, MogPainter.Line, t);
        }

        // El moogle dirige en el centro.
        var pose = MogPose.Neutral;
        pose.Eyes = simonPhase == SimonPhase.Over ? Eyes.Sad : simonPhase == SimonPhase.Listen ? Eyes.Closed : Eyes.Happy;
        if (simonPhase == SimonPhase.Won)
        {
            pose.Jump = MathF.Abs(MathF.Sin(t * 6)) * 10;
            pose.ArmL = pose.ArmR = 25;
        }

        pose.Mouth = simonPhase == SimonPhase.Listen && litPad >= 0 ? Mouth.Open : Mouth.Smile;
        pose.ArmL = litPad >= 0 ? 20 : 0;
        pose.ArmR = litPad >= 0 ? -10 : 0;
        pose.Sway = MathF.Sin(t * 3) * 0.3f;
        MogPainter.Draw(new Vg(dl, min + new Vector2(size.X * 0.5f, size.Y * 0.6f), scale * 0.5f), PlayLook(), pose, t);

        var goalRounds = SimonGoal(Difficulty);
        var cleared = simonPhase is SimonPhase.Good or SimonPhase.Won ? melody.Count : melody.Count - 1;
        var left = goalRounds - cleared;
        Hud(dl, min, Loc.T("game.simon_round", melody.Count, goalRounds) + "    " + (left > 0 ? Loc.T("game.simon_left", left) : Loc.T("game.simon_done")), 1 - ((float)cleared / goalRounds));
        RoundDots(dl, min + new Vector2(10, 38), goalRounds, cleared, simonPhase is SimonPhase.Listen or SimonPhase.Play ? melody.Count - 1 : -1, t);
        if (simonPhase == SimonPhase.Listen)
            Banner(dl, min, size, Loc.T("game.simon_listen"), top: true, y: size.Y - 30);
        else if (simonPhase == SimonPhase.Play)
            Banner(dl, min, size, Loc.T("game.simon_play", melody.Count - simonStep), top: true, y: size.Y - 30);
        else if (simonPhase == SimonPhase.Good)
            Banner(dl, min, size, Loc.T("game.simon_good", left), top: true, y: size.Y - 30);
        if (Result != null)
            Banner(dl, min, size, Result);
    }

    // ---------------- Vuelo kupo ----------------

    private (float Gap, float Speed, float Every, float Move) FlightTuning => Difficulty switch
    {
        GameDifficulty.Easy => (0.42f, 0.25f, 2.1f, 0f),
        GameDifficulty.Normal => (0.34f, 0.32f, 1.8f, 0f),
        _ => (0.28f, 0.38f, 1.6f, 0.08f),
    };

    /// <summary>Nubes que hay que pasar para terminar el vuelo.</summary>
    public static int FlightGoalFor(GameDifficulty d) => d switch
    {
        GameDifficulty.Easy => 20,
        GameDifficulty.Normal => 25,
        _ => 30,
    };

    private int FlightGoal => FlightGoalFor(Difficulty);

    private void DrawFlight(ImDrawListPtr dl, Vector2 min, Vector2 size, float dt, bool flap, float t)
    {
        var scale = size.Y / 330f;
        var (gapH, speed, every, move) = FlightTuning;
        var mogX = size.X * 0.25f;
        var radius = 15 * scale;
        var pillarW = 34 * scale;

        if (!flyDead)
        {
            if (flap)
            {
                flyStarted = true;
                flyVel = -0.62f;
                plugin.Service.Sounds.Play(SoundCue.Click);
            }

            if (flyStarted)
            {
                flyTime += dt;
                flyVel = Math.Min(flyVel + (1.7f * dt), 1.2f);
                flyY += flyVel * dt;
                pillarTimer -= dt;
                if (pillarTimer <= 0)
                {
                    pillarTimer = every;
                    var center = 0.2f + (gapH / 2) + ((float)rng.NextDouble() * (0.6f - gapH));
                    pillars.Add(new Pillar { X = size.X + pillarW, Gap = center, Phase = (float)rng.NextDouble() * MathF.Tau });
                }

                for (var i = pillars.Count - 1; i >= 0; i--)
                {
                    var p = pillars[i];
                    p.X -= speed * size.X * dt;
                    if (!p.Passed && p.X + pillarW < mogX)
                    {
                        p.Passed = true;
                        score++;
                        plugin.Service.Sounds.Play(SoundCue.Coin);
                    }

                    pillars[i] = p;
                    if (p.X < -pillarW * 2)
                        pillars.RemoveAt(i);
                }

                // Choques con el suelo, el techo y las nubes.
                var crash = flyY > 0.9f || flyY < 0.02f;
                foreach (var p in pillars)
                {
                    var gc = GapCenter(p, move);
                    if (MathF.Abs(p.X - mogX) < (pillarW / 2) + (radius * 0.8f) && MathF.Abs((flyY * size.Y) - (gc * size.Y)) > (gapH * size.Y / 2) - (radius * 0.8f))
                        crash = true;
                }

                if (crash)
                {
                    flyDead = true;
                    plugin.Service.Sounds.Play(SoundCue.Lose);
                    Finish(score, score * 2, 6 + Math.Min(18, score * 1.5f), "game.flight_result");
                }
                else if (score >= FlightGoal)
                {
                    // Ha llegado a la meta: termina la partida (mismo premio por nube que antes).
                    flyDead = true;
                    Finish(score, score * 2, 6 + Math.Min(18, score * 1.5f), "game.flight_win");
                }
            }
            else
            {
                flyY = 0.45f + (MathF.Sin(t * 3) * 0.02f);
            }
        }

        // Columnas de nubes.
        foreach (var p in pillars)
        {
            var gc = GapCenter(p, move) * size.Y;
            var half = gapH * size.Y / 2;
            CloudColumn(dl, min, p.X, 0, gc - half, pillarW, scale);
            CloudColumn(dl, min, p.X, gc + half, size.Y, pillarW, scale);
        }

        var pose = MogPose.Neutral;
        pose.Eyes = flyDead ? Eyes.Dizzy : flyVel < 0 ? Eyes.Happy : Eyes.Wide;
        pose.Mouth = Mouth.Open;
        pose.Wing = flyVel < -0.2f ? 1f : MathF.Sin(t * 14) * 0.4f;
        pose.ArmL = pose.ArmR = flyVel < 0 ? 25 : 5;
        pose.Tilt = Math.Clamp(flyVel * 0.35f, -0.3f, 0.5f);
        MogPainter.Draw(new Vg(dl, min + new Vector2(mogX, (flyY * size.Y) + (radius * 1.4f)), scale * 0.42f), PlayLook(), pose, t);

        var goal = FlightGoal;
        Hud(dl, min, Loc.T("game.flight_hud", score, goal) + "    " + Loc.T("game.left", Math.Max(0, goal - score)), 1 - ((float)score / goal));
        if (!flyStarted && !flyDead)
            Banner(dl, min, size, Loc.T("game.flight_start"), top: true, y: size.Y - 30);
        if (Result != null)
            Banner(dl, min, size, Result);
    }

    private float GapCenter(Pillar p, float move) => move <= 0 ? p.Gap : Math.Clamp(p.Gap + (MathF.Sin((flyTime * 1.8f) + p.Phase) * move), 0.18f, 0.82f);

    private static void CloudColumn(ImDrawListPtr dl, Vector2 min, float x, float y0, float y1, float w, float scale)
    {
        if (y1 - y0 < 2)
            return;
        var a = min + new Vector2(x - (w / 2), y0);
        var b = min + new Vector2(x + (w / 2), y1);
        dl.AddRectFilled(a, b, Vg.Col(250, 250, 255, 235), 10 * scale);
        dl.AddRect(a, b, Vg.Col(170, 180, 210), 10 * scale, ImDrawFlags.None, 1.5f);
        var edge = y0 <= 0 ? y1 : y0;
        for (var i = -1; i <= 1; i++)
            dl.AddCircleFilled(min + new Vector2(x + (i * w * 0.32f), edge), w * 0.3f, Vg.Col(255, 255, 255), 16);
    }

    // ---------------- Comunes ----------------

    private MogLook PlayLook()
    {
        var look = plugin.Service.Look();
        return look.Stage == Stage.Egg ? look with { Stage = Stage.Baby } : look;
    }

    /// <summary>Fila de puntitos: rondas superadas (llenos), la actual (parpadea) y las que faltan (vacíos).</summary>
    private static void RoundDots(ImDrawListPtr dl, Vector2 at, int total, int done, int current, float t)
    {
        var r = 5f;
        var step = 14f;
        dl.AddRectFilled(at - new Vector2(4, 4), at + new Vector2((total * step) + 2, (r * 2) + 4), Vg.Col(0, 0, 0, 110), 6);
        for (var i = 0; i < total; i++)
        {
            var c = at + new Vector2((i * step) + r, r);
            if (i < done)
            {
                dl.AddCircleFilled(c, r, Vg.Col(255, 205, 80), 12);
            }
            else if (i == current)
            {
                dl.AddCircleFilled(c, r, Vg.Col(140, 200, 255, (int)(150 + (100 * MathF.Sin(t * 6)))), 12);
            }
            else
            {
                dl.AddCircle(c, r - 0.5f, Vg.Col(255, 255, 255, 120), 12, 1.3f);
            }
        }
    }

    /// <summary>Marcador de arriba. <paramref name="left"/>: lo que queda de partida (de 1 a 0), se ve como una barra debajo.</summary>
    private static void Hud(ImDrawListPtr dl, Vector2 min, string hud, float left = -1)
    {
        var w = 16 + ImGui.CalcTextSize(hud).X;
        var bottom = left >= 0 ? 38 : 30;
        dl.AddRectFilled(min + new Vector2(6, 6), min + new Vector2(Math.Max(w, 140), bottom), Vg.Col(0, 0, 0, 130), 6);
        dl.AddText(min + new Vector2(11, 10), Vg.Col(255, 255, 255), hud);
        if (left < 0)
            return;
        // Barra de lo que queda: verde, y roja al final.
        var k = Math.Clamp(left, 0, 1);
        var b0 = min + new Vector2(11, 30);
        var bw = Math.Max(w, 140) - 16;
        dl.AddRectFilled(b0, b0 + new Vector2(bw, 4), Vg.Col(255, 255, 255, 45), 2);
        dl.AddRectFilled(b0, b0 + new Vector2(bw * k, 4), k < 0.25f ? Vg.Col(240, 110, 90) : Vg.Col(140, 220, 120), 2);
    }

    /// <summary>Cartel centrado en la escena; el texto se parte en líneas para que quepa (cada línea centrada).</summary>
    private static void Banner(ImDrawListPtr dl, Vector2 min, Vector2 size, string text, bool top = false, float y = 50)
    {
        var lines = UiKit.WrapToWidth(text, size.X - 48);
        var lineH = ImGui.GetTextLineHeight();
        var ts = new Vector2(lines.Max(l => ImGui.CalcTextSize(l).X), lines.Count * lineH);
        var c = min + new Vector2(size.X / 2, top ? Math.Max(y, (ts.Y / 2) + 14) : size.Y / 2);
        var pad = new Vector2(14, 10);
        dl.AddRectFilled(c - (ts / 2) - pad, c + (ts / 2) + pad, Vg.Col(255, 250, 235, 240), 10);
        dl.AddRect(c - (ts / 2) - pad, c + (ts / 2) + pad, Vg.Col(120, 95, 70), 10, ImDrawFlags.None, 2);
        var ly = c.Y - (ts.Y / 2);
        foreach (var line in lines)
        {
            dl.AddText(new Vector2(c.X - (ImGui.CalcTextSize(line).X / 2), ly), Vg.Col(60, 45, 35), line);
            ly += lineH;
        }
    }

    private enum FallKind
    {
        Nut,
        Golden,
        Bomb,
    }

    private struct Faller
    {
        public FallKind Kind;
        public float X;
        public float Y;
        public float Speed;

        public Faller(FallKind kind, float x, float y, float speed)
        {
            Kind = kind;
            X = x;
            Y = y;
            Speed = speed;
        }
    }

    private struct Pillar
    {
        public float X;
        public float Gap;
        public float Phase;
        public bool Passed;
    }
}
