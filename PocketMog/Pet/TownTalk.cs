using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using PocketMog.Localization;

namespace PocketMog.Pet;

public readonly record struct TalkLine(char Who, string Text, string? By = null);

public sealed record TalkChoice(string Text, TalkLine[] Reply);

public sealed record TalkScene(string Id, int Hearts, string? When, TalkLine[] Lines, TalkChoice[] Choices);

public sealed class TalkBook
{
    public Dictionary<string, List<string>> Lines { get; } = new();

    public List<TalkScene> Scenes { get; } = new();

    public Dictionary<string, TalkLine[]> Story { get; } = new();

    public Dictionary<string, TalkChoice[]> Picks { get; } = new();

    public IReadOnlyList<string> Of(string section) => Lines.TryGetValue(section, out var l) ? l : Array.Empty<string>();
}

public static class TownTalk
{
    private static readonly Dictionary<string, TalkBook> Books = new();

    public static TalkBook Book(string neighbor) => Book(Loc.Current, neighbor);

    public static TalkBook Book(Language language, string neighbor)
    {
        var name = $"PocketMog.talk.{Loc.Codes[(int)language]}.{neighbor}.txt";
        if (Books.TryGetValue(name, out var book))
            return book;
        try
        {
            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
            using var reader = stream == null ? null : new StreamReader(stream);
            book = reader == null ? new TalkBook() : Parse(reader.ReadToEnd());
        }
        catch (Exception)
        {
            book = new TalkBook();
        }

        return Books[name] = book;
    }

    public static TalkBook Parse(string text)
    {
        var book = new TalkBook();
        var head = string.Empty;
        var lines = new List<TalkLine>();
        var choices = new List<(string Text, List<TalkLine> Reply)>();
        var loose = new List<string>();

        void Close()
        {
            if (head.StartsWith("charla ", StringComparison.Ordinal))
            {
                var p = head.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                var hearts = 0;
                string? when = null;
                foreach (var x in p.Skip(2))
                {
                    if (x.StartsWith("amistad=", StringComparison.Ordinal))
                        _ = int.TryParse(x[8..], NumberStyles.Integer, CultureInfo.InvariantCulture, out hearts);
                    else if (x.StartsWith("cuando=", StringComparison.Ordinal))
                        when = x[7..];
                }

                hearts = hearts switch { 0 => 0, >= 5 => TownCatalog.MaxHearts, _ => (hearts * 2) - 1 };
                book.Scenes.Add(new TalkScene(p[1], hearts, when, lines.ToArray(), choices.Select(c => new TalkChoice(c.Text, c.Reply.ToArray())).ToArray()));
            }
            else if (head.StartsWith("historia ", StringComparison.Ordinal) || head.StartsWith("caso ", StringComparison.Ordinal))
            {
                var key = head.StartsWith("caso ", StringComparison.Ordinal) ? head : head[9..].Trim();
                if (choices.Count > 0)
                    book.Picks[key] = choices.Select(c => new TalkChoice(c.Text, c.Reply.ToArray())).ToArray();
                if (loose.Count > 0)
                    book.Lines["historia " + key] = new List<string>(loose);
                else
                    book.Story[key] = lines.ToArray();
            }
            else if (head.Length > 0)
            {
                book.Lines[head] = new List<string>(loose);
            }

            lines.Clear();
            choices.Clear();
            loose.Clear();
        }

        foreach (var raw in text.Split('\n'))
        {
            var s = raw.Trim();
            if (s.Length < 2)
                continue;
            if (s.StartsWith("@ ", StringComparison.Ordinal))
            {
                Close();
                head = s[2..].Trim();
            }
            else if (s.StartsWith("- ", StringComparison.Ordinal))
            {
                loose.Add(s[2..].Trim());
            }
            else if (s.StartsWith("? ", StringComparison.Ordinal))
            {
                choices.Add((s[2..].Trim(), new List<TalkLine>()));
            }
            else if (Speaker(s) is { } cut)
            {
                var line = new TalkLine(s[0] == 'M' && cut == 1 ? 'M' : 'N', s[(cut + 1)..].Trim(), cut > 1 ? s[..cut] : null);
                if (choices.Count > 0)
                    choices[^1].Reply.Add(line);
                else
                    lines.Add(line);
            }
        }

        Close();
        return book;
    }

    private static int? Speaker(string s)
    {
        var cut = s.IndexOf(':');
        return cut == 1 && s[0] is 'N' or 'M' ? cut : cut is > 1 and < 12 && OrderCatalog.Neighbors.Any(n => n.Id == s[..cut]) ? cut : null;
    }

    private static readonly Random Rng = new();
    private static readonly Dictionary<string, List<int>> Recent = new();

    public static string Pick(string neighbor, params string[] sections)
    {
        var book = Book(neighbor);
        var section = sections[Rng.Next(sections.Length)];
        var list = book.Of(section);
        if (list.Count == 0)
            return "Kupo.";
        var key = neighbor + ":" + section;
        if (!Recent.TryGetValue(key, out var recent))
            Recent[key] = recent = new List<int>();
        var free = Enumerable.Range(0, list.Count).Where(i => !recent.Contains(i)).ToList();
        var k = free[Rng.Next(free.Count)];
        recent.Add(k);
        if (recent.Count > Math.Max(1, (list.Count * 2) / 3) || recent.Count >= list.Count)
            recent.RemoveAt(0);
        return list[k];
    }

    public static bool Fits(TalkScene s, int hearts, bool night, bool rain, Season season, ICollection<string>? works = null)
        => hearts >= s.Hearts && s.When switch
        {
            null => true,
            "dia" => !night,
            "noche" => night,
            "lluvia" => rain,
            "primavera" => season == Season.Spring,
            "verano" => season == Season.Summer,
            "otono" => season == Season.Autumn,
            "invierno" => season == Season.Winter,

            "termas" => works != null && works.Contains(RestCatalog.Spring),
            "playa" => works != null && works.Contains("bridge"),
            "colina" => works != null && works.Contains("stairs"),
            _ => true,
        };

    public static TalkScene? Scene(string neighbor, ICollection<string> heard, int hearts, bool night, bool rain, Season season, ICollection<string>? works = null)
    {
        var fit = Book(neighbor).Scenes.Where(s => Fits(s, hearts, night, rain, season, works)).ToList();
        if (fit.Count == 0)
            return null;
        var fresh = fit.Where(s => !heard.Contains(neighbor + ":" + s.Id)).ToList();
        if (fresh.Count > 0)
        {
            var rare = fresh.Where(s => s.When != null).ToList();
            if (rare.Count > 0 && Rng.NextDouble() < 0.5)
                return rare[Rng.Next(rare.Count)];
            var ordered = fresh.OrderByDescending(s => s.Hearts + (Rng.NextDouble() * 2.5)).ToList();
            return ordered[0];
        }

        var key = neighbor + ":scene";
        if (!Recent.TryGetValue(key, out var recent))
            Recent[key] = recent = new List<int>();
        var all = Book(neighbor).Scenes;
        var pool = fit.Where(s => !recent.Contains(all.IndexOf(s))).ToList();
        if (pool.Count == 0)
        {
            recent.Clear();
            pool = fit;
        }

        var pick = pool[Rng.Next(pool.Count)];
        recent.Add(all.IndexOf(pick));
        return pick;
    }
}
