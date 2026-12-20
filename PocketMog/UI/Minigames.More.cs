using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>
/// Más minijuegos:
/// <list type="bullet">
/// <item>Pesca kupo: cuando pica, para la aguja dentro de la zona verde (la dorada vale más).</item>
/// <item>Parejas kupo: levanta cartas de comida y encuentra las parejas antes de que acabe el tiempo.</item>
/// <item>Escondite kupo: los moogles asoman entre los arbustos; tócalos antes de que se escondan y no toques las bombas.</item>
/// </list>
/// </summary>
public sealed partial class Minigames
{
    // ---------------- Pesca ----------------
    private const int FishCasts = 10;

    private FishPhase fishPhase;
    private int fishCast;
    private float fishTimer;
    private float fishNeedle;
    private float fishDir = 1;
    private float fishZone;
    private float fishZoneBase;
    private int fishLastPoints;
    private float fishHue;

    // ---------------- Parejas ----------------
    private int[] memCards = Array.Empty<int>();
    private bool[] memMatched = Array.Empty<bool>();
    private string[] memFoods = Array.Empty<string>();
    private int memOpenA = -1;
    private int memOpenB = -1;
    private float memWait;
    private float memTime;
    private int memMistakes;
    private int memPairs;
    private bool memOver;
    private float memMood;

    // ---------------- Escondite ----------------
    private Mole[] moles = Array.Empty<Mole>();
    private float whackTime;
    private float whackSpawn;
    private float whackStun;
    private bool whackOver;

    private enum FishPhase
    {
        Wait,
        Bite,
        Show,
        Over,
    }

    private enum MoleKind
    {
        Mog,
        Gold,
        Bomb,
    }

    // ---------------- Comunes ----------------

    private void StartMore(MinigameKind kind)
    {
        switch (kind)
        {
            case MinigameKind.Fish:
                fishCast = 0;
                NextCast();
                break;
            case MinigameKind.Memory:
                DealCards();
                break;
            case MinigameKind.Whack:
                moles = new Mole[WhackHoles];
                whackTime = 0;
                whackSpawn = 0.6f;
                whackStun = 0;
                whackOver = false;
                break;
        }
    }

    // ================= Pesca kupo =================

    private (float Zone, float Speed, float Drift, bool EarlyMiss) FishTuning => Difficulty switch
    {
        GameDifficulty.Easy => (0.24f, 0.75f, 0f, false),
        GameDifficulty.Normal => (0.16f, 1.1f, 0f, true),
        _ => (0.11f, 1.45f, 0.12f, true),
    };

    private void NextCast()
    {
        fishPhase = FishPhase.Wait;
        fishTimer = 0.8f + ((float)rng.NextDouble() * 1.8f);
        fishNeedle = (float)rng.NextDouble();
        fishDir = rng.Next(2) == 0 ? -1 : 1;
        var (zone, _, _, _) = FishTuning;
        fishZoneBase = (zone / 2) + 0.05f + ((float)rng.NextDouble() * (0.9f - zone));
        fishZone = fishZoneBase;
        fishHue = (float)rng.NextDouble();
    }

    private void DrawFish(ImDrawListPtr dl, Vector2 min, Vector2 size, float dt, bool action, float t)
    {
        var scale = size.Y / 330f;
        var (zoneW, speed, drift, earlyMiss) = FishTuning;
        speed *= 1 + (fishCast * 0.03f);
        var sounds = plugin.Service.Sounds;

        switch (fishPhase)
        {
            case FishPhase.Wait:
                fishTimer -= dt;
                if (action && earlyMiss)
                {
                    // Demasiado pronto: el pez se asusta.
                    fishLastPoints = -1;
                    fishPhase = FishPhase.Show;
                    fishTimer = 1.1f;
                    sounds.Play(SoundCue.Lose);
                }
                else if (fishTimer <= 0)
                {
                    fishPhase = FishPhase.Bite;
                    fishTimer = 3.2f;
                    sounds.Play(SoundCue.Click);
                }

                break;
            case FishPhase.Bite:
                fishTimer -= dt;
                fishNeedle += fishDir * speed * dt;
                if (fishNeedle > 1)
                {
                    fishNeedle = 2 - fishNeedle;
                    fishDir = -1;
                }
                else if (fishNeedle < 0)
                {
                    fishNeedle = -fishNeedle;
                    fishDir = 1;
                }

                if (drift > 0)
                    fishZone = Math.Clamp(fishZoneBase + (MathF.Sin(t * 2.3f) * drift), zoneW / 2, 1 - (zoneW / 2));
                if (action || fishTimer <= 0)
                {
                    var off = MathF.Abs(fishNeedle - fishZone);
                    fishLastPoints = !action ? 0 : off < zoneW * 0.18f ? 3 : off < zoneW / 2 ? 1 : 0;
                    score += fishLastPoints;
                    fishPhase = FishPhase.Show;
                    fishTimer = 1.1f;
                    sounds.Play(fishLastPoints == 3 ? SoundCue.Win : fishLastPoints == 1 ? SoundCue.Coin : SoundCue.Lose);
                }

                break;
            case FishPhase.Show:
                fishTimer -= dt;
                if (fishTimer <= 0)
                {
                    fishCast++;
                    if (fishCast >= FishCasts)
                    {
                        fishPhase = FishPhase.Over;
                        Finish(score, score * 1.6f, 8 + Math.Min(16, score / 2f), "game.fish_result");
                    }
                    else
                    {
                        NextCast();
                    }
                }

                break;
        }

        // Agua en la parte de abajo.
        var waterTop = min.Y + (size.Y * 0.66f);
        dl.AddRectFilledMultiColor(new Vector2(min.X, waterTop), min + size, Vg.Col(90, 170, 220, 220), Vg.Col(90, 170, 220, 220), Vg.Col(30, 80, 150, 240), Vg.Col(30, 80, 150, 240));
        for (var i = 0; i < 6; i++)
        {
            var wx = min.X + (((i * 0.19f) + (t * 0.03f)) % 1f * size.X);
            var wy = waterTop + ((12 + (i % 3 * 18)) * scale);
            dl.AddBezierCubic(new Vector2(wx, wy), new Vector2(wx + (8 * scale), wy - (4 * scale)), new Vector2(wx + (16 * scale), wy - (4 * scale)), new Vector2(wx + (24 * scale), wy), Vg.Col(255, 255, 255, 90), 1.5f);
        }

        // Moogle en la orilla con su caña.
        var shore = new Vector2(min.X + (size.X * 0.2f), waterTop + (6 * scale));
        dl.AddRectFilled(new Vector2(min.X, waterTop - (4 * scale)), new Vector2(min.X + (size.X * 0.32f), min.Y + size.Y), Vg.Col(120, 170, 90));
        var pose = MogPose.Neutral;
        pose.ArmR = 18;
        pose.Eyes = fishPhase == FishPhase.Bite ? Eyes.Wide : fishPhase == FishPhase.Show ? (fishLastPoints > 0 ? Eyes.Happy : Eyes.Sad) : Eyes.Open;
        pose.Mouth = fishPhase == FishPhase.Bite ? Mouth.Open : Mouth.Smile;
        pose.Jump = fishPhase == FishPhase.Show && fishLastPoints == 3 ? MathF.Abs(MathF.Sin(t * 8)) * 8 : 0;
        MogPainter.Draw(new Vg(dl, shore, scale * 0.75f), PlayLook(), pose, t);
        var rodBase = shore + (new Vector2(22, -40) * scale);
        var rodTip = rodBase + (new Vector2(70, -60) * scale);
        dl.AddLine(rodBase, rodTip, Vg.Col(140, 95, 55), 3 * scale);
        var bob = new Vector2(min.X + (size.X * 0.62f), waterTop + (26 * scale));
        bob.Y += fishPhase == FishPhase.Bite ? 6 * scale * MathF.Abs(MathF.Sin(t * 18)) : 2 * scale * MathF.Sin(t * 3);
        dl.AddLine(rodTip, bob, Vg.Col(240, 240, 240, 200), 1);
        dl.AddCircleFilled(bob, 5 * scale, Vg.Col(230, 60, 50), 12);
        dl.AddCircleFilled(bob - new Vector2(0, 2 * scale), 3 * scale, Vg.Col(255, 255, 255), 10);
        if (fishPhase == FishPhase.Bite)
            dl.AddCircle(bob, (10 + (MathF.Sin(t * 10) * 3)) * scale, Vg.Col(255, 255, 255, 140), 16, 1.5f);

        // Pez que salta al pescarlo.
        if (fishPhase == FishPhase.Show && fishLastPoints > 0)
        {
            var k = 1 - (fishTimer / 1.1f);
            var fp = Vector2.Lerp(bob, shore + (new Vector2(30, -60) * scale), k) - new Vector2(0, MathF.Sin(k * MathF.PI) * 50 * scale);
            var fv = new Vg(dl, fp, scale * (fishLastPoints == 3 ? 1.3f : 1f));
            var col = fishLastPoints == 3 ? Vg.Col(255, 205, 70) : Vg.Hsv(fishHue, 0.55f, 0.9f);
            fv.Rotation = (k - 0.5f) * 1.2f;
            fv.Ellipse(0, 0, 12, 6, col, MogPainter.Line, 1.2f);
            fv.Tri(10, 0, 18, -6, 18, 6, col);
            fv.Circle(-6, -1, 1.4f, MogPainter.Line);
        }

        // Medidor.
        var barMin = min + new Vector2(size.X * 0.2f, size.Y * 0.16f);
        var barSize = new Vector2(size.X * 0.6f, 20 * scale);
        dl.AddRectFilled(barMin - new Vector2(3), barMin + barSize + new Vector2(3), Vg.Col(0, 0, 0, 140), 8);
        dl.AddRectFilled(barMin, barMin + barSize, Vg.Col(60, 70, 90), 6);
        if (fishPhase is FishPhase.Bite or FishPhase.Show)
        {
            var zx = barMin.X + ((fishZone - (zoneW / 2)) * barSize.X);
            dl.AddRectFilled(new Vector2(zx, barMin.Y), new Vector2(zx + (zoneW * barSize.X), barMin.Y + barSize.Y), Vg.Col(90, 200, 110), 4);
            var gx = barMin.X + ((fishZone - (zoneW * 0.18f)) * barSize.X);
            dl.AddRectFilled(new Vector2(gx, barMin.Y), new Vector2(gx + (zoneW * 0.36f * barSize.X), barMin.Y + barSize.Y), Vg.Col(255, 210, 70), 3);
            var nx = barMin.X + (fishNeedle * barSize.X);
            dl.AddRectFilled(new Vector2(nx - (2 * scale), barMin.Y - (6 * scale)), new Vector2(nx + (2 * scale), barMin.Y + barSize.Y + (6 * scale)), Vg.Col(255, 255, 255), 2);
        }

        Hud(dl, min, Loc.T("game.fish_cast", Math.Min(fishCast + 1, FishCasts), FishCasts) + "    " + $"{Loc.T("game.score")}: {score}    " + Loc.T("game.left", Math.Max(0, FishCasts - fishCast)), 1 - ((float)fishCast / FishCasts));
        RoundDots(dl, min + new Vector2(10, 38), FishCasts, fishCast, fishPhase == FishPhase.Over ? -1 : fishCast, t);
        var text = fishPhase switch
        {
            FishPhase.Wait => Loc.T("game.fish_wait"),
            FishPhase.Bite => Loc.T("game.fish_bite"),
            FishPhase.Show => fishLastPoints switch
            {
                3 => Loc.T("game.fish_perfect"),
                1 => Loc.T("game.fish_good"),
                -1 => Loc.T("game.fish_early"),
                _ => Loc.T("game.fish_miss"),
            },
            _ => null,
        };
        if (text != null)
            Banner(dl, min, size, text, top: true, y: size.Y * 0.32f);
        if (Result != null)
            Banner(dl, min, size, Result);
    }

    // ================= Parejas kupo =================

    private (int Cols, int Rows, float Seconds, float FlipBack) MemTuning => Difficulty switch
    {
        GameDifficulty.Easy => (4, 3, 100f, 1.1f),
        GameDifficulty.Normal => (4, 4, 90f, 0.85f),
        _ => (5, 4, 80f, 0.6f),
    };

    private void DealCards()
    {
        var (cols, rows, _, _) = MemTuning;
        var pairs = cols * rows / 2;
        memFoods = Catalog.Foods.Where(f => !f.Medicine).Select(f => f.Id).OrderBy(_ => rng.Next()).Take(pairs).ToArray();
        memCards = Enumerable.Range(0, pairs * 2).Select(i => i % pairs).OrderBy(_ => rng.Next()).ToArray();
        memMatched = new bool[memCards.Length];
        memOpenA = memOpenB = -1;
        memWait = 0;
        memTime = 0;
        memMistakes = 0;
        memPairs = 0;
        memOver = false;
        memMood = 0;
    }

    private int MemScore(bool complete, float secondsLeft)
        => Math.Max(0, (memPairs * 10) + (complete ? (int)secondsLeft : 0) - (memMistakes * 2));

    private void DrawMemory(ImDrawListPtr dl, Vector2 min, Vector2 size, float dt, bool clicked, float t)
    {
        var scale = size.Y / 330f;
        var (cols, rows, seconds, flipBack) = MemTuning;
        var sounds = plugin.Service.Sounds;
        memMood = Math.Max(-1, Math.Min(1, memMood)) * MathF.Max(0, 1 - (dt * 0.8f));

        if (!memOver)
        {
            memTime += dt;
            if (memWait > 0)
            {
                memWait -= dt;
                if (memWait <= 0)
                    memOpenA = memOpenB = -1;
            }

            if (memTime >= seconds)
            {
                memOver = true;
                Finish(MemScore(false, 0), memPairs * 3, 6 + memPairs, "game.memory_timeout");
            }
        }

        // Tablero a la izquierda, moogle a la derecha.
        var area = new Vector2(size.X * 0.74f, size.Y * 0.8f);
        var origin = min + new Vector2(size.X * 0.03f, size.Y * 0.16f);
        var gap = 6 * scale;
        var card = MathF.Min((area.X - (gap * (cols - 1))) / cols, (area.Y - (gap * (rows - 1))) / rows);
        var cardSize = new Vector2(card * 0.82f, card);
        var gridW = (cardSize.X * cols) + (gap * (cols - 1));
        origin.X += (area.X - gridW) / 2;
        var mouse = ImGui.GetMousePos();

        for (var i = 0; i < memCards.Length; i++)
        {
            var c = i % cols;
            var r = i / cols;
            var p = origin + new Vector2(c * (cardSize.X + gap), r * (cardSize.Y + gap));
            var open = memMatched[i] || i == memOpenA || i == memOpenB || memOver;
            var hover = !open && !memOver && memWait <= 0 && mouse.X >= p.X && mouse.Y >= p.Y && mouse.X <= p.X + cardSize.X && mouse.Y <= p.Y + cardSize.Y;

            if (hover && clicked)
            {
                if (memOpenA < 0)
                {
                    memOpenA = i;
                    sounds.Play(SoundCue.Click);
                }
                else
                {
                    memOpenB = i;
                    if (memCards[memOpenA] == memCards[i])
                    {
                        memMatched[memOpenA] = memMatched[i] = true;
                        memOpenA = memOpenB = -1;
                        memPairs++;
                        memMood = 1;
                        sounds.Play(SoundCue.Coin);
                        if (memPairs * 2 == memCards.Length)
                        {
                            memOver = true;
                            var left = seconds - memTime;
                            Finish(MemScore(true, left), (memPairs * 4) + (left / 3), 10 + memPairs, "game.memory_result");
                        }
                    }
                    else
                    {
                        memMistakes++;
                        memWait = flipBack;
                        memMood = -1;
                        sounds.Play(SoundCue.Lose);
                    }
                }

                open = true;
            }

            var lift = hover ? 2 * scale : 0;
            var a = p - new Vector2(0, lift);
            var b = a + cardSize;
            if (open)
            {
                var matched = memMatched[i];
                dl.AddRectFilled(a, b, matched ? Vg.Col(235, 250, 230) : Vg.Col(255, 250, 238), 6 * scale);
                dl.AddRect(a, b, matched ? Vg.Col(110, 190, 110) : Vg.Col(160, 130, 90), 6 * scale, ImDrawFlags.None, 2);
                var vg = new Vg(dl, a + (cardSize / 2), card / 40f);
                ItemPainter.Food(vg, memFoods[memCards[i]], t);
            }
            else
            {
                dl.AddRectFilled(a, b, hover ? Vg.Col(150, 110, 200) : Vg.Col(120, 85, 170), 6 * scale);
                dl.AddRect(a, b, Vg.Col(70, 45, 110), 6 * scale, ImDrawFlags.None, 2);
                var center = a + (cardSize / 2);
                dl.AddCircleFilled(center, card * 0.16f, Vg.Col(230, 68, 60), 16);
                dl.AddCircleFilled(center - new Vector2(card * 0.05f), card * 0.05f, Vg.Col(255, 255, 255, 160), 8);
            }
        }

        var pose = MogPose.Neutral;
        pose.Eyes = memMood > 0.2f ? Eyes.Happy : memMood < -0.2f ? Eyes.Sad : Eyes.Open;
        pose.Mouth = memMood > 0.2f ? Mouth.Open : Mouth.Smile;
        pose.Jump = memMood > 0.2f ? memMood * 8 : 0;
        pose.Sway = MathF.Sin(t * 2) * 0.2f;
        MogPainter.Draw(new Vg(dl, min + new Vector2(size.X * 0.88f, size.Y * 0.9f), scale * 0.6f), PlayLook(), pose, t);

        var timeLeft = Math.Max(0, (int)Math.Ceiling(seconds - memTime));
        Hud(dl, min, Loc.T("game.memory_hud", memPairs, memCards.Length / 2) + $"    {Loc.T("game.time")}: {timeLeft}    " + Loc.T("game.memory_miss", memMistakes), 1 - (memTime / seconds));
        if (Result != null)
            Banner(dl, min, size, Result);
    }

    // ================= Escondite kupo =================

    private int WhackHoles => Difficulty switch
    {
        GameDifficulty.Easy => 6,
        GameDifficulty.Normal => 8,
        _ => 9,
    };

    private const float WhackSeconds = 35;

    private (float Up, float Every, double Bomb, double Gold) WhackTuning => Difficulty switch
    {
        GameDifficulty.Easy => (1.35f, 0.85f, 0.08, 0.08),
        GameDifficulty.Normal => (1.0f, 0.62f, 0.16, 0.08),
        _ => (0.78f, 0.46f, 0.24, 0.07),
    };

    private Vector2 HolePos(int i, Vector2 min, Vector2 size)
    {
        var n = WhackHoles;
        var perRow = n == 9 ? 3 : n / 2;
        var rowsCount = (n + perRow - 1) / perRow;
        var r = i / perRow;
        var c = i % perRow;
        var y = rowsCount == 3 ? 0.46f + (r * 0.2f) : 0.55f + (r * 0.26f);
        var x = (c + 0.5f) / perRow;
        if (n == 9)
            x = 0.2f + (c * 0.3f);
        return min + new Vector2(size.X * (0.08f + (x * 0.84f)), size.Y * y);
    }

    private void DrawWhack(ImDrawListPtr dl, Vector2 min, Vector2 size, float dt, bool clicked, float t)
    {
        var scale = size.Y / 330f;
        var (upTime, every, bombChance, goldChance) = WhackTuning;
        var sounds = plugin.Service.Sounds;
        var mouse = ImGui.GetMousePos();
        var moleScale = scale * (WhackHoles == 9 ? 0.42f : 0.5f);

        if (!whackOver)
        {
            whackTime += dt;
            whackStun = Math.Max(0, whackStun - dt);
            var hurry = 1 + (whackTime / WhackSeconds * 0.6f);
            whackSpawn -= dt * hurry;
            if (whackSpawn <= 0)
            {
                whackSpawn = every * (0.7f + ((float)rng.NextDouble() * 0.6f));
                var free = Enumerable.Range(0, moles.Length).Where(i => moles[i].Life <= 0).ToList();
                if (free.Count > 0)
                {
                    var roll = rng.NextDouble();
                    var kind = roll < bombChance ? MoleKind.Bomb : roll < bombChance + goldChance ? MoleKind.Gold : MoleKind.Mog;
                    var life = upTime * (kind == MoleKind.Gold ? 0.6f : 1f) / MathF.Sqrt(hurry);
                    moles[free[rng.Next(free.Count)]] = new Mole { Kind = kind, Life = life, Total = life };
                }
            }

            for (var i = 0; i < moles.Length; i++)
            {
                if (moles[i].Life > 0)
                    moles[i].Life -= dt * (moles[i].Hit ? 3 : 1);
            }

            if (clicked && whackStun <= 0)
            {
                for (var i = 0; i < moles.Length; i++)
                {
                    ref var m = ref moles[i];
                    if (m.Life <= 0 || m.Hit || MoleUp(m) < 0.45f)
                        continue;
                    var head = HolePos(i, min, size) - new Vector2(0, MoleUp(m) * 46 * moleScale * 1.6f);
                    if (Vector2.Distance(mouse, head) > 34 * moleScale * 1.6f)
                        continue;
                    m.Hit = true;
                    m.Life = Math.Min(m.Life, 0.35f);
                    switch (m.Kind)
                    {
                        case MoleKind.Bomb:
                            score = Math.Max(0, score - 3);
                            whackStun = 0.7f;
                            sounds.Play(SoundCue.Lose);
                            break;
                        case MoleKind.Gold:
                            score += 3;
                            sounds.Play(SoundCue.Coin);
                            break;
                        default:
                            score += 1;
                            sounds.Play(SoundCue.Click);
                            break;
                    }

                    break;
                }
            }

            if (whackTime >= WhackSeconds)
            {
                whackOver = true;
                Finish(score, score * 1.2f, 8 + Math.Min(16, score / 3f), "game.whack_result");
            }
        }

        // Hoyos y arbustos: el moogle se dibuja entre el hoyo y el arbusto de delante.
        for (var i = 0; i < moles.Length; i++)
        {
            var hole = HolePos(i, min, size);
            var w = 46 * moleScale * 1.6f;
            new Vg(dl, hole, 1).Ellipse(0, 0, w, w * 0.32f, Vg.Col(60, 40, 30, 220));
            var m = moles[i];
            if (m.Life > 0)
            {
                var up = MoleUp(m);
                dl.PushClipRect(new Vector2(hole.X - (w * 1.5f), min.Y), new Vector2(hole.X + (w * 1.5f), hole.Y + (2 * scale)), true);
                var feet = hole + new Vector2(0, (1 - up) * 70 * moleScale * 1.6f);
                if (m.Kind == MoleKind.Bomb)
                {
                    var vg = new Vg(dl, feet - new Vector2(0, 30 * moleScale * 1.6f), moleScale * 2.2f);
                    vg.Circle(0, 0, 11, Vg.Col(60, 55, 70), MogPainter.Line);
                    vg.Circle(-4, -2, 2, Vg.Col(255, 90, 80));
                    vg.Circle(4, -2, 2, Vg.Col(255, 90, 80));
                    vg.Line(4, -9, 8, -15, Vg.Col(140, 100, 60), 2);
                    vg.Star(9, -16, 3 + MathF.Sin(t * 20), Vg.Col(255, 180, 60), t * 5);
                }
                else
                {
                    var pose = MogPose.Neutral;
                    pose.Eyes = m.Hit ? Eyes.Dizzy : Eyes.Happy;
                    pose.Mouth = m.Hit ? Mouth.Open : Mouth.Smile;
                    pose.ArmL = pose.ArmR = m.Hit ? 0 : 14;
                    var look = PlayLook() with { Stage = Stage.Child, Form = Form.None };
                    if (m.Kind == MoleKind.Gold)
                        look = look with { Fur = "fur_gold", Pom = "pom_rainbow" };
                    MogPainter.Draw(new Vg(dl, feet, moleScale), look, pose, t);
                    if (m.Kind == MoleKind.Gold)
                        new Vg(dl, feet - new Vector2(16 * moleScale * 1.6f, 50 * moleScale * 1.6f), moleScale * 1.6f).Star(0, 0, 5, Vg.Col(255, 240, 150), t * 4);
                }

                dl.PopClipRect();
            }

            // Arbusto delante.
            var bush = Vg.Col(80, 150, 80);
            var bushDark = Vg.Col(55, 115, 60);
            for (var k = -1; k <= 1; k++)
                dl.AddCircleFilled(hole + new Vector2(k * w * 0.55f, 4 * scale), w * 0.42f, k == 0 ? bush : bushDark, 20);
            dl.AddCircleFilled(hole + new Vector2(-w * 0.2f, -2 * scale), w * 0.12f, Vg.Col(255, 255, 255, 40), 12);
        }

        if (whackStun > 0)
            Banner(dl, min, size, Loc.T("game.whack_stun"), top: true, y: size.Y * 0.32f);
        Hud(dl, min, $"{Loc.T("game.score")}: {score}    {Loc.T("game.time")}: {Math.Max(0, (int)Math.Ceiling(WhackSeconds - whackTime))}", 1 - (whackTime / WhackSeconds));
        if (Result != null)
            Banner(dl, min, size, Result);
    }

    /// <summary>Cuánto asoma (0 escondido, 1 fuera): sube rápido, se queda y baja.</summary>
    private static float MoleUp(Mole m)
    {
        var k = 1 - (m.Life / m.Total);
        var up = k < 0.2f ? k / 0.2f : k > 0.8f ? (1 - k) / 0.2f : 1;
        return Math.Clamp(up, 0, 1);
    }

    private struct Mole
    {
        public MoleKind Kind;
        public float Life;
        public float Total;
        public bool Hit;
    }
}
