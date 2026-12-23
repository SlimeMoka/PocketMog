using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Interface;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Las historias de los vecinos, paso a paso: lo que se cuenta, lo que se decide, los rompecabezas y las pistas de los casos.</summary>
public sealed partial class MainWindow
{
    private static readonly uint StoryColor = Vg.Col(190, 160, 255);
    private static readonly uint CaseColor = Vg.Col(130, 206, 230);

    private StoryPuzzle? puzzle;
    private string puzzleTale = string.Empty;

    private static string TaleName(string tale) => Loc.T("town.tale." + tale);

    private static TalkLine[] TaleLines(string tale, string key) => TownTalk.Book(tale).Story.GetValueOrDefault(key) ?? Array.Empty<TalkLine>();

    private string StoryLine(string tale)
    {
        var steps = TaleCatalog.Chapter(tale, Town.StoryOf(tale).Chapter).Steps.Length;
        return Loc.T("town.opt.story_on", TaleName(tale), Town.StoryOf(tale).Step + 1, steps);
    }

    /// <summary>Lo que pide el paso en marcha.</summary>
    private string StoryGoalText(string tale)
    {
        var owner = TownText.Name(TaleCatalog.Owner(tale));
        var step = Town.StepOf(tale);
        var (got, need) = Town.StoryProgress(tale);
        switch (step.Goal)
        {
            case StoryGoal.Order:
                return Loc.T("town.need.order", owner);
            case StoryGoal.Riddle:
                return Loc.T("town.need.riddle", owner);
        }

        if (got >= need && step.Goal != StoryGoal.Give)
            return Loc.T("town.goal.back", owner);
        return step.Goal switch
        {
            StoryGoal.Talk => Loc.T("town.need.talk", TownText.Name(step.Who!)),
            StoryGoal.Look => Loc.T(step.When == "night" ? "town.need.look_night" : "town.need.look", TownText.Place(string.Empty, step.What)),
            StoryGoal.Give => Loc.T(got >= need ? "town.need.give_ok" : "town.need.give", owner, Loc.T("town.count." + step.What, need), got, need),
            _ => Loc.T("town.need." + step.What, got, need),
        };
    }

    private void BeginStory(string tale)
    {
        var nb = TaleCatalog.Owner(tale);
        var s = Town.StoryOf(tale);

        // Primero se acuerda de lo que decidisteis la última vez.
        if (s.Picks.TryGetValue(s.Chapter - 1, out var pick) && Echo(tale, s.Chapter - 1, pick) is { } echo)
            Speak(nb, Fill(echo));
        Speak(nb, TaleLines(tale, $"{s.Chapter} inicio"));
        Town.AcceptStory(tale);
        Village.Toast(StoryGoalText(tale), StoryColor, FontAwesomeIcon.BookOpen);
        Village.Talk.Then(() => TalkMenu(nb));
    }

    private static string? Echo(string tale, int chapter, int pick) => TownTalk.Book(tale).Of($"historia {chapter} eco").ElementAtOrDefault(pick);

    private void WaitStory(string tale)
    {
        if (Town.StoryDone(tale))
        {
            StoryTurn(tale);
            return;
        }

        var nb = TaleCatalog.Owner(tale);
        var s = Town.StoryOf(tale);
        var own = $"historia {s.Chapter} espera";
        var legacy = s.Step == TaleCatalog.Chapter(tale, s.Chapter).Legacy && TownTalk.Book(tale).Of(own).Count > 0;
        Speak(nb, Fill(legacy ? TownTalk.Pick(tale, own) : TownTalk.Pick(nb, "recado_espera")));
        Speak(nb, StoryGoalText(tale), true);
        Village.Talk.Then(() => TalkMenu(nb));
    }

    /// <summary>El paso está hecho: sigue la historia, o empieza el rompecabezas o la pregunta que toque.</summary>
    private void StoryTurn(string tale)
    {
        switch (Town.StepOf(tale).Goal)
        {
            case StoryGoal.Order:
                OpenPuzzle(tale);
                break;
            case StoryGoal.Riddle:
                AskRiddle(tale, true);
                break;
            default:
                StoryForward(tale);
                break;
        }
    }

    private void StoryForward(string tale)
    {
        var nb = TaleCatalog.Owner(tale);
        if (!Town.StoryNext(tale))
        {
            EndChapter(tale);
            return;
        }

        var s = Town.StoryOf(tale);
        Speak(nb, TaleLines(tale, $"{s.Chapter} paso {s.Step + 1}"));
        Village.Toast(StoryGoalText(tale), StoryColor, FontAwesomeIcon.BookOpen);
        Service.Sounds.Play(SoundCue.Coin);
        if (Town.StepOf(tale).Goal is StoryGoal.Order or StoryGoal.Riddle)
            Village.Talk.Then(() => StoryTurn(tale));
        else
            Village.Talk.Then(() => TalkMenu(nb));
    }

    /// <summary>El final del capítulo, con lo que hay que decidir.</summary>
    private void EndChapter(string tale)
    {
        var nb = TaleCatalog.Owner(tale);
        var key = $"{Town.StoryOf(tale).Chapter} fin";
        Speak(nb, TaleLines(tale, key));
        if (!TownTalk.Book(tale).Picks.TryGetValue(key, out var picks))
        {
            Town.FinishStory(tale);
            Village.Talk.Then(() => TalkMenu(nb));
            return;
        }

        Village.Talk.Choices(picks.Select((c, i) => new TalkOption(FontAwesomeIcon.CodeBranch, Fill(c.Text), () =>
        {
            Speak(nb, c.Reply);
            Town.FinishStory(tale, i);
            Village.Talk.Then(() => TalkMenu(nb));
        })));
    }

    /// <summary>Una pregunta de la historia: la primera respuesta es la buena y salen barajadas. Fallar no cuesta nada.</summary>
    private void AskRiddle(string tale, bool first)
    {
        var nb = TaleCatalog.Owner(tale);
        var key = $"{Town.StoryOf(tale).Chapter} acertijo";
        var lines = TaleLines(tale, key);
        Speak(nb, first ? lines : lines.TakeLast(1));
        if (!TownTalk.Book(tale).Picks.TryGetValue(key, out var picks))
        {
            Village.Talk.Then(() => StoryForward(tale));
            return;
        }

        var options = picks.Select((c, i) => (Choice: c, Right: i == 0)).OrderBy(_ => townRng.Next()).Select(x => new TalkOption(FontAwesomeIcon.Question, Fill(x.Choice.Text), () =>
        {
            Speak(nb, x.Choice.Reply);
            Service.Sounds.Play(x.Right ? SoundCue.Celebrate : SoundCue.Click);
            Village.Talk.Then(x.Right ? () => StoryForward(tale) : () => AskRiddle(tale, false));
        }));
        Village.Talk.Choices(options.Append(new TalkOption(FontAwesomeIcon.Clock, Loc.T("town.think"), () => TalkMenu(nb))));
    }

    // ---------------- Rompecabezas ----------------

    private void OpenPuzzle(string tale)
    {
        Village.Talk.Close();
        puzzleTale = tale;
        var kind = Town.StepOf(tale).What;
        var chapter = Town.StoryOf(tale).Chapter;
        var lines = kind == "lines" ? TownTalk.Book(tale).Of($"historia {chapter} orden").Select(l => Fill(l)).ToArray() : Array.Empty<string>();
        puzzle = new StoryPuzzle(plugin, kind, TaleName(tale), lines, kind == "tune" ? TaleCatalog.Tune(tale) : Array.Empty<int>(), townRng);
    }

    private void EndPuzzle()
    {
        var solved = puzzle!.Solved;
        var tale = puzzleTale;
        var nb = TaleCatalog.Owner(tale);
        puzzle = null;
        Village.Talk.Begin(nb);
        if (!solved)
        {
            TalkMenu(nb);
            return;
        }

        Speak(nb, Loc.T("town.puzzle.done." + townRng.Next(4), Sim.Pet.Name));
        Village.Talk.Then(() => StoryForward(tale));
    }

    // ---------------- Lo que se encuentra fuera ----------------

    /// <summary>Un vecino que sabe algo de una historia ajena: lo cuenta al hablar con él.</summary>
    private void TellTale(string tale, string nb)
    {
        var s = Town.StoryOf(tale);
        Speak(nb, TaleLines(tale, $"{s.Chapter} habla {s.Step + 1}"));
        Town.Heard(tale, nb);
        Village.Toast(StoryGoalText(tale), StoryColor, FontAwesomeIcon.BookOpen);
        Village.Talk.Then(() => TalkMenu(nb));
    }

    /// <summary>Es de noche en los fondos. Con la luz fija de día o de atardecer no hay noche que esperar: se puede siempre.</summary>
    private bool Dark => Config.DayCycle is DayCycle.AlwaysDay or DayCycle.AlwaysDusk || ScenePainter.Hour is < 6 or >= 20;

    /// <summary>Mira un sitio de una historia.</summary>
    private void LookAtPlace(string tale)
    {
        var s = Town.StoryOf(tale);
        if (!s.Active || Town.StepOf(tale) is not { Goal: StoryGoal.Look } step || s.Spots.Count == 0)
            return;
        if (step.When == "night" && !Dark)
        {
            Thought(Loc.T("town.look_later"));
            return;
        }

        Village.Talk.Begin(null);
        Speak(TaleCatalog.Owner(tale), TaleLines(tale, $"{s.Chapter} mira {s.Step + 1}"));
        Town.PickStory(tale, s.Spots[0]);
        Village.Toast(StoryGoalText(tale), StoryColor, FontAwesomeIcon.BookOpen);
        Service.Sounds.Play(SoundCue.Celebrate);
    }

    private void FixThing(string nb)
    {
        if (Town.ErrandOf(nb) is not { Kind: ErrandKind.Repair, State: ErrandState.Active } e)
            return;
        var have = Town.Data.Pocket.GetValueOrDefault(e.Item);
        if (have < e.Need)
        {
            Thought(Loc.T("town.fix_need", ErrandCount(e), have));
            return;
        }

        ReadSign("town.fix_ask." + e.Item, new TalkOption(FontAwesomeIcon.Hammer, Loc.T("town.fix_do", ErrandCount(e)), () =>
        {
            if (!Town.Fix(e))
                return;
            Village.Talk.Say(Sim.Pet.Name, MoogleColor, Loc.T("town.fix_done." + townRng.Next(3)), true);
            Village.Toast(Loc.T("town.found_all", TownText.Name(nb)), Vg.Col(140, 220, 130), FontAwesomeIcon.Hammer);
            Service.Sounds.Play(SoundCue.Celebrate);
        }));
    }

    // ---------------- Casos ----------------

    private static string CaseName(TownCase c) => Loc.T("case.title." + c.Theme);

    private static string ClueText(CaseClue c) => c.Kind == "rumor" ? Loc.T("case.rumor", TownText.Name(c.Witness!), TownText.Name(c.Says)) : Loc.T($"case.clue.{c.Kind}.{c.Says}");

    private void BeginCase(string nb)
    {
        var c = Town.Data.Case!;
        Speak(nb, TaleLines(nb, $"caso {c.Theme} inicio"));
        Village.Talk.Choices(new[]
        {
            new TalkOption(FontAwesomeIcon.Search, Loc.T("case.take"), () =>
            {
                Town.AcceptCase();
                Speak(nb, Loc.T("case.go", Sim.Pet.Name));
                Village.Toast(Loc.T("case.opened", CaseName(c)), CaseColor, FontAwesomeIcon.Search);
                Village.Talk.Then(() => TalkMenu(nb));
            }),
            new TalkOption(FontAwesomeIcon.Clock, Loc.T("town.later"), () => TalkMenu(nb)),
        });
    }

    /// <summary>Se le cuenta al dueño del caso cómo va, y se acusa a alguien si ya se sabe.</summary>
    private void TalkCase(string nb)
    {
        var c = Town.Data.Case!;
        var found = c.Clues.Count(x => x.Found);
        Speak(nb, Loc.T(found == 0 ? "case.none_yet" : found < c.Clues.Count ? "case.some" : "case.all", found, c.Clues.Count));
        var options = new List<TalkOption>();
        if (found >= 2)
            options.Add(new TalkOption(FontAwesomeIcon.HandPointRight, Loc.T("case.accuse"), () => PickCulprit(nb)));
        options.Add(new TalkOption(FontAwesomeIcon.Clock, Loc.T("case.wait"), () => TalkMenu(nb)));
        Village.Talk.Choices(options);
    }

    private void PickCulprit(string nb)
    {
        var c = Town.Data.Case!;
        Speak(nb, Loc.T("case.who"));
        Village.Talk.Choices(Town.Suspects.Where(x => !c.Crossed.Contains(x)).Select(x => new TalkOption(FontAwesomeIcon.User, TownText.Name(x), () => Accuse(nb, x)))
            .Append(new TalkOption(FontAwesomeIcon.Undo, Loc.T("case.wait"), () => TalkMenu(nb))));
    }

    private void Accuse(string nb, string who)
    {
        var theme = Town.Data.Case!.Theme;
        Speak(nb, Loc.T("case.it_was", TownText.Name(who)), true);
        if (!Town.Accuse(who))
        {
            Speak(who, Fill(TownTalk.Pick(who, "niega")));
            Speak(nb, Loc.T("case.wrong"));
            Service.Sounds.Play(SoundCue.Click);
            Village.Talk.Then(() => TalkMenu(nb));
            return;
        }

        Speak(who, Fill(TownTalk.Pick(who, "confiesa")));
        Speak(who, Loc.T("case.why." + theme));
        Speak(nb, TaleLines(nb, $"caso {theme} fin"));
        Service.Sounds.Play(SoundCue.Celebrate);
        Village.Talk.Then(() => TalkMenu(nb));
    }

    /// <summary>Un testigo cuenta lo que vio.</summary>
    private void AskWitness(string nb, CaseClue clue)
    {
        Speak(nb, Loc.T("case.ask"), true);
        Speak(nb, Fill(TownTalk.Pick(nb, "testigo")));
        Speak(nb, clue.Kind == "rumor" ? Loc.T("case.heard", TownText.Name(clue.Says)) : Loc.T("case.saw." + clue.Says));
        Discover(clue);
        Village.Talk.Then(() => TalkMenu(nb));
    }

    private void SeeClue(int index)
    {
        if (Town.Data.Case is not { Active: true } c || index >= c.Clues.Count || c.Clues[index].Found)
            return;
        var clue = c.Clues[index];
        if (clue.Night && !Dark)
        {
            Thought(Loc.T("town.look_later"));
            return;
        }

        Thought(Loc.T("case.see." + clue.Says));
        Discover(clue);
    }

    private void Discover(CaseClue clue)
    {
        Town.FindClue(clue);
        Village.Toast(Town.CaseReady ? Loc.T("case.ready", TownText.Name(Town.CaseVictim!)) : Loc.T("case.noted"), CaseColor, FontAwesomeIcon.Search);
        Service.Sounds.Play(SoundCue.Coin);
    }
}
