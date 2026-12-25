using System;
using System.Collections.Generic;
using System.Linq;
using PocketMog.Localization;
using PocketMog.Pet;

namespace PocketMog.Game;

public readonly record struct GameContext(bool LoggedIn, bool InDuty, bool InCombat, bool Afk, Activity Activity = Activity.None);

public sealed class MogSpeech
{
    private readonly Random rng = new();
    private readonly Queue<string> recent = new();
    private double nextAuto = 20;

    public string? Text { get; private set; }

    public double ShownUntil { get; private set; }

    public event Action<string>? Spoke;

    public bool Speaking(double now) => Text != null && now < ShownUntil;

    public double LastSaid { get; private set; } = -999;

    public bool Muted { get; set; }

    public string? PlayerName { get; set; }

    public bool AwayOnly { get; set; }

    public bool Say(string category, PetData pet, double now)
    {
        if (Muted || pet.Stage == Stage.Egg || !pet.Created)
            return false;
        if (AwayOnly && !category.StartsWith("adv_", StringComparison.Ordinal))
            return false;

        if (pet.Stage == Stage.Baby && !category.StartsWith("sleeptalk", StringComparison.Ordinal) && !category.StartsWith("warn_", StringComparison.Ordinal))
            category = "baby";

        var list = Loc.Phrases(category);
        if (PlayerName == null)
            list = list.Where(p => !p.Contains("{player}", StringComparison.Ordinal)).ToList();
        if (list.Count == 0)
            return false;

        string text = list[rng.Next(list.Count)];
        for (var tries = 0; tries < 4 && recent.Contains(text) && list.Count > 1; tries++)
            text = list[rng.Next(list.Count)];
        recent.Enqueue(text);
        while (recent.Count > 12)
            recent.Dequeue();

        Text = text.Replace("{name}", pet.Name, StringComparison.Ordinal).Replace("{player}", PlayerName ?? string.Empty, StringComparison.Ordinal);
        ShownUntil = now + Math.Clamp(2.5 + (Text.Length * 0.06), 3, 8);
        nextAuto = Math.Max(nextAuto, now + 90);
        LastSaid = now;
        Spoke?.Invoke(Text);
        return true;
    }

    public void SayText(string text, PetData pet, double now, double seconds)
    {
        if (Muted || pet.Stage == Stage.Egg || !pet.Created)
            return;
        Text = text;
        ShownUntil = now + seconds;
        nextAuto = Math.Max(nextAuto, now + 90);
        LastSaid = now;
        Spoke?.Invoke(Text);
    }

    public void React(PetEvent e, PetData pet, double now)
    {
        var (category, chance) = e.Kind switch
        {
            PetEventKind.Ate => ("r_eat", 0.6),
            PetEventKind.Favorite => ("r_favorite", 1.0),
            PetEventKind.Full => ("r_full", 1.0),
            PetEventKind.TummyAche => ("r_tummy", 1.0),
            PetEventKind.Played => ("r_play", 0.6),
            PetEventKind.Refused => ("r_tired", 1.0),
            PetEventKind.Cleaned => ("r_clean", 0.7),
            PetEventKind.Petted => (PlayerName != null && rng.Next(3) == 0 ? "r_pet_player" : "r_pet", 0.5),
            PetEventKind.FellAsleep => ("r_sleep", 0.8),
            PetEventKind.WokeUp => (PlayerName != null && rng.Next(3) == 0 ? "r_wake_player" : "r_wake", 0.8),
            PetEventKind.Cranky => ("r_cranky", 1.0),
            PetEventKind.Cured => ("r_medicine", 1.0),
            PetEventKind.Hatched => ("r_hatch", 1.0),
            PetEventKind.Grew => ("r_grow", 1.0),
            PetEventKind.Evolved => ("r_evolve", 1.0),
            PetEventKind.Bought => ("r_bought", 0.5),
            PetEventKind.Pooped => ("r_poop", 0.7),
            PetEventKind.GotSick => ("r_sick", 1.0),
            PetEventKind.Found => ("r_found", 1.0),
            _ => (string.Empty, 0.0),
        };
        var important = e.Kind is PetEventKind.Hatched or PetEventKind.Grew or PetEventKind.Evolved or PetEventKind.Found;
        if (!important && now - LastSaid < 45)
            return;
        if (category.Length > 0 && rng.NextDouble() < (important ? chance : chance * 0.5) && (!pet.Sleeping || e.Kind == PetEventKind.FellAsleep))
            Say(category, pet, now);
    }

    public void Update(double now, PetSim sim, GameContext game, int intervalSeconds)
    {
        if (Text != null && now >= ShownUntil)
            Text = null;
        if (now < nextAuto)
            return;
        var interval = Math.Max(60, intervalSeconds);
        nextAuto = now + (interval * (0.6 + (rng.NextDouble() * 0.8)));

        var pet = sim.Pet;
        if (!pet.Created || pet.Stage == Stage.Egg)
            return;

        if (sim.Adventure.Data.Active is { } adv)
        {
            var spec = sim.Adventure.Spec(adv.Role);
            var roll = rng.Next(spec != null ? 10 : 8);
            var category = roll switch
            {
                < 5 => "adv_place_" + adv.Place,
                < 6 => "adv_walk",
                < 8 => "adv_role_" + adv.Role,
                _ => "adv_spec_" + spec,
            };
            if (!Say(category, pet, now))
                Say("adv_walk", pet, now);
            return;
        }

        if (pet.Sleeping)
        {
            if (rng.Next(3) == 0)
                Say(sim.Cuddles && sim.Garden.ButlerTarget < 0 && rng.Next(3) > 0 ? "sleeptalk_paissa" : "sleeptalk", pet, now);
            return;
        }

        var options = new List<(string Category, double Weight)>();
        void Add(string category, double weight, bool when = true)
        {
            if (when)
                options.Add((category, weight));
        }

        Add("starving", 7, pet.Hunger < 15);
        Add("hungry", 4, pet.Hunger is >= 15 and < 35);
        Add("sleepy", 4, pet.Energy < 25);
        Add("dirty", 3, pet.Hygiene < 30);
        Add("poop", 3, pet.Poops > 0);
        Add("sick", 6, pet.Sick);
        Add("sad", 5, pet.Happiness < 25);
        Add("bored", 2, pet.Happiness is >= 25 and < 50);
        Add("happy", 2.5, pet.Happiness >= 80);
        Add("love", 2, pet.Affection >= 75);
        Add("player", 2.5, PlayerName != null);
        Add("player_love", 2, PlayerName != null && pet.Affection >= 60);

        Add("idle", 3);
        Add(TimeOfDay(), 2);
        Add("p_" + pet.Personality.ToString().ToLowerInvariant(), 3);
        Add("teen", 1.5, pet.Stage == Stage.Teen);
        Add("child", 1.5, pet.Stage == Stage.Child);
        Add("f_" + pet.Form.ToString().ToLowerInvariant(), 2.5, pet.Stage == Stage.Adult);
        Add(sim.Profile.Background, 1.5);
        var season = Season();
        Add(season ?? string.Empty, 2, season != null);
        Add("weekend", 0.8, DateTime.Now.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday);

        Add("g_duty", 3, game.InDuty && !game.InCombat);
        Add("g_combat", 4, game.InCombat);
        Add("g_afk", 4, game.Afk);
        Add("g_title", 1, !game.LoggedIn);
        Add(ActionWatcher.Category(game.Activity), 3, game.Activity is not (Activity.None or Activity.Combat));

        double total = 0;
        foreach (var o in options)
            total += o.Weight;
        var pick = rng.NextDouble() * total;
        foreach (var (category, weight) in options)
        {
            pick -= weight;
            if (pick <= 0)
            {
                if (!Say(category, pet, now))
                    Say("idle", pet, now);
                return;
            }
        }
    }

    public void Clear() => Text = null;

    public void Expire(double now)
    {
        if (Text != null && now >= ShownUntil)
            Text = null;
    }

    private static string TimeOfDay()
    {
        var h = DateTime.Now.Hour;
        return h switch
        {
            >= 6 and < 12 => "morning",
            >= 12 and < 19 => "afternoon",
            >= 19 and < 23 => "evening",
            _ => "night",
        };
    }

    private static string? Season()
    {
        var d = DateTime.Now;
        return (d.Month, d.Day) switch
        {
            (12, >= 20 and <= 26) => "s_christmas",
            (12, 31) or (1, 1) => "s_newyear",
            (2, 14) => "s_valentine",
            (10, >= 25) => "s_halloween",
            (12, _) or (1, _) or (2, _) => "s_winter",
            (6, _) or (7, _) or (8, _) => "s_summer",
            _ => null,
        };
    }
}
