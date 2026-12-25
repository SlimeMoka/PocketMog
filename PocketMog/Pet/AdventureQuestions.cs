using System.Linq;

namespace PocketMog.Pet;

public enum ChoiceKind
{
    Safe,

    Risky,

    Explore,

    Rest,
}

public sealed record QuestionDef(string Id, ChoiceKind[] Options, string? Place = null);

public sealed class AdvQuestion
{
    public double At { get; set; }

    public double Deadline { get; set; }

    public string Id { get; set; } = string.Empty;
}

public static class QuestionCatalog
{
    public const double Window = 0.25;

    public static readonly QuestionDef[] All =
    {
        new("path", new[] { ChoiceKind.Safe, ChoiceKind.Risky }),
        new("chest", new[] { ChoiceKind.Risky, ChoiceKind.Safe }),
        new("nap", new[] { ChoiceKind.Rest, ChoiceKind.Safe }),
        new("noise", new[] { ChoiceKind.Explore, ChoiceKind.Safe }),
        new("traveler", new[] { ChoiceKind.Explore, ChoiceKind.Safe }),
        new("river", new[] { ChoiceKind.Risky, ChoiceKind.Safe }),
        new("hole", new[] { ChoiceKind.Explore, ChoiceKind.Safe }),
        new("berries", new[] { ChoiceKind.Rest, ChoiceKind.Risky, ChoiceKind.Safe }),
        new("sleeping", new[] { ChoiceKind.Risky, ChoiceKind.Explore, ChoiceKind.Safe }),
        new("map", new[] { ChoiceKind.Explore, ChoiceKind.Safe }),
        new("night", new[] { ChoiceKind.Rest, ChoiceKind.Explore }),
        new("bridge", new[] { ChoiceKind.Risky, ChoiceKind.Safe }),
        new("fountain", new[] { ChoiceKind.Rest, ChoiceKind.Risky, ChoiceKind.Safe }),
        new("statue", new[] { ChoiceKind.Risky, ChoiceKind.Safe }),
        new("merchant", new[] { ChoiceKind.Explore, ChoiceKind.Safe }),
        new("feathers", new[] { ChoiceKind.Explore, ChoiceKind.Safe }),
        new("fog", new[] { ChoiceKind.Risky, ChoiceKind.Rest }),
        new("kitten", new[] { ChoiceKind.Explore, ChoiceKind.Safe }),
        new("sing", new[] { ChoiceKind.Risky, ChoiceKind.Safe }),
        new("tree", new[] { ChoiceKind.Explore, ChoiceKind.Safe }),
        new("door", new[] { ChoiceKind.Explore, ChoiceKind.Risky, ChoiceKind.Safe }),
        new("ring", new[] { ChoiceKind.Risky, ChoiceKind.Safe }),
        new("picnic", new[] { ChoiceKind.Rest, ChoiceKind.Safe }),
        new("tracks", new[] { ChoiceKind.Risky, ChoiceKind.Safe }),
        new("well", new[] { ChoiceKind.Explore, ChoiceKind.Safe }),
        new("kite", new[] { ChoiceKind.Explore, ChoiceKind.Safe }),
        new("rain", new[] { ChoiceKind.Rest, ChoiceKind.Explore }),
        new("bell", new[] { ChoiceKind.Risky, ChoiceKind.Safe }),
        new("moogle", new[] { ChoiceKind.Explore, ChoiceKind.Safe }),
        new("stew", new[] { ChoiceKind.Rest, ChoiceKind.Safe }),
        new("eyes", new[] { ChoiceKind.Risky, ChoiceKind.Explore, ChoiceKind.Safe }),
        new("tower", new[] { ChoiceKind.Explore, ChoiceKind.Safe }),
        new("riddle", new[] { ChoiceKind.Risky, ChoiceKind.Safe }),
        new("star", new[] { ChoiceKind.Rest, ChoiceKind.Safe }),

        new("flowers", new[] { ChoiceKind.Rest, ChoiceKind.Safe }, "meadow"),
        new("bunny", new[] { ChoiceKind.Explore, ChoiceKind.Safe }, "meadow"),
        new("hive", new[] { ChoiceKind.Risky, ChoiceKind.Safe }, "meadow"),
        new("trunk", new[] { ChoiceKind.Explore, ChoiceKind.Safe }, "forest"),
        new("den", new[] { ChoiceKind.Risky, ChoiceKind.Safe }, "forest"),
        new("spring", new[] { ChoiceKind.Rest, ChoiceKind.Explore }, "forest"),
        new("bottle", new[] { ChoiceKind.Explore, ChoiceKind.Safe }, "coast"),
        new("tide", new[] { ChoiceKind.Risky, ChoiceKind.Safe }, "coast"),
        new("shell", new[] { ChoiceKind.Rest, ChoiceKind.Explore }, "coast"),
        new("crystal", new[] { ChoiceKind.Risky, ChoiceKind.Safe }, "cave"),
        new("dark", new[] { ChoiceKind.Safe, ChoiceKind.Risky }, "cave"),
        new("echo", new[] { ChoiceKind.Risky, ChoiceKind.Explore }, "cave"),
        new("lever", new[] { ChoiceKind.Risky, ChoiceKind.Safe }, "ruins"),
        new("mural", new[] { ChoiceKind.Rest, ChoiceKind.Explore }, "ruins"),
        new("altar", new[] { ChoiceKind.Risky, ChoiceKind.Safe }, "ruins"),
        new("slope", new[] { ChoiceKind.Risky, ChoiceKind.Safe }, "mountain"),
        new("hut", new[] { ChoiceKind.Rest, ChoiceKind.Safe }, "mountain"),
        new("yeti", new[] { ChoiceKind.Risky, ChoiceKind.Safe }, "mountain"),
    };

    public static QuestionDef? Get(string id) => All.FirstOrDefault(q => q.Id == id);
}
