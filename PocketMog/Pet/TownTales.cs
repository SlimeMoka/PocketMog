using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

/// <summary>Lo que se pide en un paso de una historia.</summary>
public enum StoryGoal
{
    /// <summary>Buscar cosas por el pueblo.</summary>
    Find,

    /// <summary>Hablar con varios vecinos, los que sean.</summary>
    Meet,

    /// <summary>Hacer algo del juego unas cuantas veces (cosechar, cocinar, ganar combates...).</summary>
    Count,

    /// <summary>Ir a hablar con alguien en concreto.</summary>
    Talk,

    /// <summary>Ir a mirar un sitio, a veces solo de noche.</summary>
    Look,

    /// <summary>Traer cosas del bolsillo.</summary>
    Give,

    /// <summary>Poner algo en orden: frases, un dibujo a trozos o una melodía.</summary>
    Order,

    /// <summary>Contestar bien a una pregunta.</summary>
    Riddle,
}

/// <summary>
/// Un paso de un capítulo. <paramref name="What"/>: qué se busca, cuenta o trae, adónde se va o cómo es el rompecabezas;
/// <paramref name="Who"/>: con quién se habla; <paramref name="When"/>: «night» si solo se puede de noche.
/// </summary>
public sealed record StepDef(StoryGoal Goal, string What, int Need = 1, string? Who = null, string? When = null);

/// <summary>
/// Un capítulo: sus pasos y lo que trae cada respuesta de la decisión del final («nuts:20», «shards:2», «bond:pukla», «shell:4»).
/// </summary>
public sealed record ChapterDef(StepDef[] Steps, string[] Picks)
{
    /// <summary>El paso que ya tenía el capítulo cuando era de un solo encargo: ahí siguen las partidas que lo llevaban a medias.</summary>
    public int Legacy => Math.Max(0, Array.FindIndex(Steps, s => s.Goal is StoryGoal.Find or StoryGoal.Meet or StoryGoal.Count));
}

/// <summary>Una historia entre dos vecinos. La cuenta <paramref name="Owner"/>.</summary>
public sealed record DuoDef(string Id, string Owner, string Other)
{
    public bool Has(string neighbor) => neighbor == Owner || neighbor == Other;

    public string Achievement => Id;
}

/// <summary>Las historias del pueblo: cuatro capítulos con cada vecino y una más por cada pareja.</summary>
public static class TaleCatalog
{
    /// <summary>Corazones que hacen falta con los dos para que cuenten su historia.</summary>
    public const int DuoHearts = 3;

    public const int DuoNuts = 120;
    public const int DuoStamps = 3;

    public static readonly DuoDef[] Duos =
    {
        new("duo_oven", "pukla", "mogferro"),
        new("duo_race", "pomkin", "mogtaro"),
        new("duo_drawer", "kupalo", "relikupo"),
        new("duo_anthem", "moppo", "momimo"),
    };

    public static DuoDef? Duo(string id) => Array.Find(Duos, d => d.Id == id);

    /// <summary>Quién cuenta una historia.</summary>
    public static string Owner(string tale) => Duo(tale)?.Owner ?? tale;

    public static int ChaptersOf(string tale) => Duo(tale) == null ? TownCatalog.Chapters : 1;

    private static StepDef Find(string what, int n) => new(StoryGoal.Find, what, n);

    private static StepDef Meet(string what, int n) => new(StoryGoal.Meet, what, n);

    private static StepDef Count(string what, int n) => new(StoryGoal.Count, what, n);

    private static StepDef Talk(string who) => new(StoryGoal.Talk, "talk", 1, who);

    private static StepDef Look(string where, bool night = false) => new(StoryGoal.Look, where, 1, null, night ? "night" : null);

    private static StepDef Give(string what, int n) => new(StoryGoal.Give, what, n);

    private static StepDef Order(string kind) => new(StoryGoal.Order, kind);

    private static StepDef Riddle() => new(StoryGoal.Riddle, "riddle");

    private static ChapterDef Ch(string a, string b, params StepDef[] steps) => new(steps, new[] { a, b });

    private static readonly Dictionary<string, ChapterDef[]> Tales = new()
    {
        ["pukla"] = new[]
        {
            Ch("bond:pukla", "flower:4", Find("page", 4), Order("lines")),
            Ch("nuts:20", "bond:relikupo", Count("harvest", 12), Talk("relikupo")),
            Ch("bond:pukla", "nuts:20", Count("cook", 3), Riddle()),
            Ch("bond:mogferro", "bond:kupalo", Meet("banquet", 5), Give("flower", 4)),
        },
        ["mogtaro"] = new[]
        {
            Ch("bond:mogtaro", "feather:4", Find("map", 4), Order("map")),
            Ch("nuts:20", "bond:pukla", Count("wins", 8), Talk("pukla")),
            Ch("bond:mogtaro", "stone:5", Count("trips", 2), Look("woods")),
            Ch("bond:mogtaro", "nuts:30", Count("treasures", 4), Give("branch", 4)),
        },
        ["kupalo"] = new[]
        {
            Ch("bond:kupalo", "nuts:15", Meet("survey", 4), Riddle()),
            Ch("feather:4", "bond:kupalo", Count("bugs", 6), Look("lake", true)),
            Ch("bond:momimo", "nuts:20", Count("quiz", 5), Talk("momimo")),
            Ch("bond:relikupo", "bond:kupalo", Count("donate", 10), Talk("relikupo")),
        },
        ["momimo"] = new[]
        {
            Ch("bond:momimo", "nuts:15", Find("note", 5), Order("tune")),
            Ch("bond:mogferro", "bond:momimo", Count("games", 3), Talk("mogferro")),
            Ch("nuts:20", "bond:momimo", Count("concerts", 2), Look("theatre", true)),
            Ch("bond:momimo", "nuts:30", Meet("audience", 6), Give("flower", 4)),
        },
        ["pomkin"] = new[]
        {
            Ch("bond:mogferro", "nuts:15", Count("parcels", 2), Talk("mogferro")),
            Ch("bond:pomkin", "feather:4", Find("letter", 5), Riddle()),
            Ch("bond:moppo", "bond:pomkin", Count("parcels", 5), Talk("moppo")),
            Ch("bond:pomkin", "nuts:30", Talk("mogtaro"), Count("adventures", 1)),
        },
        ["moppo"] = new[]
        {
            Ch("bond:momimo", "nuts:15", Find("leaf", 8), Talk("momimo")),
            Ch("bond:moppo", "stone:5", Count("works", 1), Look("hall", true)),
            Ch("bond:moppo", "nuts:20", Count("orders", 3), Riddle()),
            Ch("bond:moppo", "bond:pukla", Count("works", 2), Meet("vote", 4)),
        },
        ["mogferro"] = new[]
        {
            Ch("bond:mogferro", "shards:2", Find("ore", 5), Riddle()),
            Ch("bond:momimo", "nuts:20", Count("temper", 1), Talk("momimo")),
            Ch("bond:mogferro", "shards:3", Count("wins", 12), Give("stone", 4)),
            Ch("bond:relikupo", "shards:4", Talk("relikupo"), Count("fuse", 1)),
        },
        ["relikupo"] = new[]
        {
            Ch("bond:moppo", "stone:4", Count("donate", 3), Talk("moppo")),
            Ch("bond:relikupo", "nuts:20", Find("fossil", 5), Order("fossil")),
            Ch("bond:pukla", "shell:4", Count("donate", 12), Talk("pukla")),
            Ch("bond:relikupo", "nuts:30", Count("sets", 1), Order("lines")),
        },

        ["duo_oven"] = new[] { Ch("bond:pukla", "bond:mogferro", Talk("mogferro"), Look("kitchen", true), Give("stone", 3), Talk("mogferro"), Riddle()) },
        ["duo_race"] = new[] { Ch("bond:pomkin", "bond:mogtaro", Talk("mogtaro"), Find("flag", 5), Riddle(), Talk("mogtaro")) },
        ["duo_drawer"] = new[] { Ch("bond:kupalo", "bond:relikupo", Talk("relikupo"), Look("museum", true), Order("lines"), Talk("relikupo")) },
        ["duo_anthem"] = new[] { Ch("bond:moppo", "bond:momimo", Find("verse", 5), Order("lines"), Talk("momimo"), Order("tune"), Meet("choir", 4)) },
    };

    public static IEnumerable<string> All => Tales.Keys;

    public static ChapterDef Chapter(string tale, int chapter) => Tales[tale][Math.Clamp(chapter, 1, Tales[tale].Length) - 1];

    /// <summary>Notas (0 a 7) de la melodía de cada historia que tiene una.</summary>
    public static int[] Tune(string tale) => tale == "momimo" ? new[] { 0, 2, 4, 7, 5 } : new[] { 4, 4, 2, 5, 0, 7 };
}
