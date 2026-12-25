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

public enum MinigameKind
{
    None,
    Catch,
    Cups,
    Simon,
    Flight,
    Cake,
    Memory,
    Whack,
    Herd,
    Truffle,
    Race,
    Surf,
    Kites,
    Climb,
    Stars,
    Tennis,
    Hangman,
    Cards,
    Snow,
    Fleet,
}

public enum GameDifficulty
{
    Easy,
    Normal,
    Hard,
}

public sealed class Minigames
{
    private readonly Plugin plugin;
    private readonly Random rng = new();
    private readonly GameFx fx;
    private readonly List<HudPart> parts = new();
    private SoloGame? game;
    private GameHost host = null!;
    private float countdown;
    private float go;
    private float endAge;
    private int best;
    private int reward;
    private int stars;
    private bool record;
    private string? note;

    public Minigames(Plugin plugin)
    {
        this.plugin = plugin;
        fx = new GameFx(rng);
    }

    public static readonly MinigameKind[] Solo =
    {
        MinigameKind.Catch, MinigameKind.Cups, MinigameKind.Simon, MinigameKind.Flight, MinigameKind.Cake, MinigameKind.Memory, MinigameKind.Whack,
    };

    public static readonly MinigameKind[] Farm = { MinigameKind.Herd, MinigameKind.Truffle, MinigameKind.Race };

    public static readonly MinigameKind[] Outdoor = { MinigameKind.Surf, MinigameKind.Kites, MinigameKind.Climb, MinigameKind.Stars };

    public static readonly MinigameKind[] Versus = { MinigameKind.Tennis, MinigameKind.Hangman, MinigameKind.Cards, MinigameKind.Snow, MinigameKind.Fleet };

    public static bool IsVersus(MinigameKind kind) => kind >= MinigameKind.Tennis;

    public MinigameKind Active { get; private set; }

    public GameDifficulty Difficulty { get; private set; }

    public string? Result { get; private set; }

    private float RewardMult => Difficulty switch
    {
        GameDifficulty.Easy => 0.75f,
        GameDifficulty.Hard => 1.6f,
        _ => 1f,
    };

    public static string Key(MinigameKind kind, GameDifficulty diff) => $"{kind.ToString().ToLowerInvariant()}_{diff.ToString().ToLowerInvariant()}";

    public static int SimonGoal(GameDifficulty d) => d switch
    {
        GameDifficulty.Easy => 8,
        GameDifficulty.Normal => 12,
        _ => 15,
    };

    public static int FlightGoalFor(GameDifficulty d) => d switch
    {
        GameDifficulty.Easy => 20,
        GameDifficulty.Normal => 25,
        _ => 30,
    };

    public void Start(MinigameKind kind, GameDifficulty difficulty = GameDifficulty.Normal)
    {
        Active = kind;
        Difficulty = difficulty;
        Result = null;
        fx.Clear();
        endAge = 0;
        go = 0;
        plugin.Service.Sim.Profile.GameBest.TryGetValue(Key(kind, difficulty), out best);
        host = new GameHost
        {
            Rng = rng,
            Fx = fx,
            Level = difficulty,
            Look = PlayLook(),
            Name = plugin.Service.Sim.Pet.Name,
            Tractor = Ride(),
            Sky = plugin.Service.Sim.Town.Data.Sky,
            Sound = plugin.Service.Sounds.Play,
            Note = plugin.Service.Sounds.PlayNote,
            Voice = v => plugin.Service.Sounds.PlayFarm(v),
        };
        game = Create(kind, host);
        countdown = game is { CountsDown: true } ? 3 : 0;
        if (game == null)
            Active = MinigameKind.None;
    }

    internal static SoloGame? Create(MinigameKind kind, GameHost host) => kind switch
    {
        MinigameKind.Catch => new CatchGame(host),
        MinigameKind.Cups => new CupsGame(host),
        MinigameKind.Simon => new SimonGame(host),
        MinigameKind.Flight => new FlightGame(host),
        MinigameKind.Cake => new CakeGame(host),
        MinigameKind.Memory => new MemoryGame(host),
        MinigameKind.Whack => new WhackGame(host),
        MinigameKind.Herd => new HerdGame(host),
        MinigameKind.Truffle => new TruffleGame(host),
        MinigameKind.Race => new RaceGame(host),
        MinigameKind.Surf => new SurfGame(host),
        MinigameKind.Kites => new KitesGame(host),
        MinigameKind.Climb => new ClimbGame(host),
        MinigameKind.Stars => new StarsGame(host),
        MinigameKind.Tennis => new TennisGame(host),
        MinigameKind.Hangman => new HangmanGame(host),
        MinigameKind.Cards => new CardsGame(host),
        MinigameKind.Snow => new SnowGame(host),
        MinigameKind.Fleet => new FleetGame(host),
        _ => null,
    };

    public void Stop()
    {
        Active = MinigameKind.None;
        game = null;
        Result = null;
        fx.Clear();
    }

    public void Draw(Vector2 size, float dt)
    {
        if (game == null)
            return;
        var dl = ImGui.GetWindowDrawList();
        var min = ImGui.GetCursorScreenPos();
        var max = min + size;
        ImGui.InvisibleButton("##minigame", size, ImGuiButtonFlags.MouseButtonLeft | ImGuiButtonFlags.MouseButtonRight);
        var hovered = ImGui.IsItemHovered();
        var focused = ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows) && !ImGui.GetIO().WantTextInput;
        var s = size.Y / 330f;
        var t = (float)plugin.Service.Now;
        dt = Math.Min(dt, 0.05f);
        host.Width = size.X / s;
        GameHud.Fit(size);
        host.Top = ((ImGui.GetFontSize() * 1.55f) + (10 * UiKit.S)) * GameHud.Zoom / s;
        host.Low = 330 - ((ImGui.GetTextLineHeight() + (12 * UiKit.S)) * GameHud.Zoom / s);
        host.Look = PlayLook();
        var input = new GameInput(
            (ImGui.GetMousePos() - min) / s,
            hovered || ImGui.IsItemActive(),
            ImGui.IsItemClicked(ImGuiMouseButton.Left),
            ImGui.IsItemActive() && ImGui.IsMouseDown(ImGuiMouseButton.Left),
            ImGui.IsItemClicked(ImGuiMouseButton.Right),
            focused && (ImGui.IsKeyPressed(ImGuiKey.Space, false) || ImGui.IsKeyPressed(ImGuiKey.UpArrow, false)),
            focused && (ImGui.IsKeyDown(ImGuiKey.Space) || ImGui.IsKeyDown(ImGuiKey.UpArrow)));

        Step(input, dt);

        dl.PushClipRect(min, max, true);
        var v = new Vg(dl, min + (fx.Offset * s), s);
        game.Draw(v, t);
        fx.Draw(v);
        game.DrawFront(v, t);
        fx.DrawWords(v, min, max);

        parts.Clear();
        game.Hud(parts);
        GameHud.Bar(dl, min, max, parts, game.Left, Difficulty, t);
        if (Result == null)
        {
            var hint = countdown > 0 ? Loc.T("game2.ready") : game.Hint;
            if (hint.Length > 0 && (countdown > 0 || !game.OwnHint))
                GameHud.Hint(dl, min, max, hint);
        }

        if (countdown > 0)
            GameHud.Count(dl, min, max, countdown);
        else if (go > 0)
            GameHud.Go(dl, min, max, go);
        if (game.Outcome is { } end && Result != null)
            GameHud.Card(dl, min, max, Math.Max(0, endAge - 0.7f), end, IsVersus(Active) ? -1 : stars, reward, record, note, t);
        dl.PopClipRect();
    }

    private void Step(in GameInput input, float dt)
    {
        go = Math.Max(0, go - dt);
        if (countdown > 0)
        {
            var before = MathF.Ceiling(countdown);
            countdown -= dt;
            if (countdown <= 0)
            {
                go = 0.7f;
                plugin.Service.Sounds.Play(SoundCue.Coin);
            }
            else if (MathF.Ceiling(countdown) < before)
            {
                plugin.Service.Sounds.Play(SoundCue.Click);
            }
        }
        else if (game!.Outcome == null)
        {
            game.Update(dt, input);
        }
        else
        {
            if (Result == null)
                Finish(game.Outcome);
            var before = endAge;
            endAge += dt;
            game.After(dt);

            for (var i = 0; i < stars; i++)
            {
                var at = 1.1f + (i * 0.35f);
                if (before < at && endAge >= at)
                    plugin.Service.Sounds.PlayNote(i * 2);
            }
        }

        fx.Update(dt);
    }

    private void Finish(GameOutcome end)
    {
        var sim = plugin.Service.Sim;
        var profile = sim.Profile;
        var key = Key(Active, Difficulty);
        if (IsVersus(Active))
        {
            record = false;
            stars = 0;
            if (end.Won)
            {
                best++;
                profile.GameBest[key] = best;
                profile.BotWins++;
                switch (Active)
                {
                    case MinigameKind.Tennis: profile.TennisWins++; break;
                    case MinigameKind.Hangman: profile.HangmanWins++; break;
                    case MinigameKind.Cards: profile.CardWins++; break;
                    case MinigameKind.Snow: profile.SnowWins++; break;
                    case MinigameKind.Fleet: profile.FleetWins++; break;
                }
            }
        }
        else
        {
            record = end.Points > best;
            stars = GameStars.For(Active, Difficulty, end.Points);
            if (record)
                profile.GameBest[key] = best = end.Points;
        }

        if (game is CupsGame cups)
        {
            profile.CupsWins += cups.Right;
            profile.CupsBestStreak = Math.Max(profile.CupsBestStreak, cups.BestStreak);
        }
        else if (game is CatchGame)
        {
            profile.CatchBest = Math.Max(profile.CatchBest, end.Points);
        }

        if (Farm.Contains(Active))
            sim.Farm.Played(Active.ToString().ToLowerInvariant());
        if (Outdoor.Contains(Active))
        {
            sim.Town.OutdoorPlayed(Active.ToString().ToLowerInvariant(), stars);
            foreach (var figure in (game as StarsGame)?.Found ?? new List<string>())
                sim.Town.FoundSky(figure);
        }

        foreach (var flag in game!.Flags)
            profile.Flags.Add(flag);

        var rate = sim.MinigamePayRate;
        reward = (int)MathF.Round(end.Nuts * RewardMult * rate);
        sim.OnMinigame(reward, end.Happy, Difficulty == GameDifficulty.Hard);
        note = rate < 1 ? Loc.T(rate < 0.5f ? "game.pay_quarter" : "game.pay_half") : null;
        Result = end.Title;
        if (end.Won)
            fx.Party(host.Width, record || stars == 3 ? 110 : 50);
        plugin.Service.Sounds.Play(!end.Won ? SoundCue.Lose : record ? SoundCue.Win : SoundCue.Celebrate);
    }

    private TractorLook Ride()
    {
        var k = TractorLook.Of(plugin.Service.Sim.Farm);
        return k with { Engine = Math.Max(1, k.Engine), Wheels = Math.Max(1, k.Wheels) };
    }

    private MogLook PlayLook()
    {
        var look = plugin.Service.Look();
        return (look.Stage == Stage.Egg ? look with { Stage = Stage.Baby } : look) with { Busy = true };
    }
}
