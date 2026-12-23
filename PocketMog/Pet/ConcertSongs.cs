using System.Collections.Generic;
using System.Linq;

namespace PocketMog.Pet;

/// <summary>Una canción del Teatro del Pompón: cada carácter es media pulsación (0 a 5, la nota; punto, silencio).</summary>
public sealed record SongDef(string Id, int Hearts, float Bpm, string Notes)
{
    /// <summary>Lo que dura cada carácter, en segundos.</summary>
    public float Step => 30 / Bpm;

    public IEnumerable<(float At, int Pitch)> Beats => Notes.Where(c => c != ' ').Select((c, i) => (i * Step, c)).Where(x => x.c != '.').Select(x => (x.Item1, x.c - '0'));

    public string NameKey => "town.song." + Id;
}

public static class ConcertSongs
{
    /// <summary>De más tranquila a más rápida. Las de abajo se abren con el cariño de Momimo.</summary>
    public static readonly SongDef[] All =
    {
        new("lullaby", 0, 84, "0.2.4.2. 1.3.2... 0.2.4.5. 4.2.1... 3.3.4.2. 1.1.2.0. 0.2.4.2. 1.0.0..."),
        new("stroll", 0, 104, "0.0.4.4. 3.2.1... 2.23.21. 0.1.2... 4.4.5.4. 3.1.3... 2.24.23. 1.1.0... 0.24.42. 1.3.0..."),
        new("harvest", 2, 116, "2.2.3.4. 4.3.2.1. 0.12.12. 3.2.0... 5.54.3.4. 2.23.2.1. 0.0.24.2. 1.3.2... 45454.2. 3.1.0..."),
        new("storm", 4, 126, "0.1.0.3. 0.1.5.4. 3.23.1.0. 2.1.0... 5.4.5.3. 4.3.4.2. 3213.1.0 2.4.5... 0.1.0.3. 5.4.3.1. 0.0.2.0."),
        new("pompom", 6, 138, "0.24.24. 5.4.2... 1.35.35. 4.3.1... 24.24.5. 13.13.4. 5432.0.2 4.5.4... 0123.5.4 2.0.2.4. 5.5.4.0."),
    };

    public static SongDef Get(string id) => All.First(s => s.Id == id);
}
