using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.Json;

namespace PocketMog.Localization;

public enum Language
{
    Spanish,
    English,
}

/// <summary>Textos y frases de un idioma (Localization/lang/{código}.json, incrustado en la DLL).</summary>
public sealed class LangData
{
    public Dictionary<string, string> Strings { get; set; } = new();

    /// <summary>Frases del moogle por situación ("hungry", "r_eat"...). {name} = nombre del moogle.</summary>
    public Dictionary<string, string[]> Phrases { get; set; } = new();
}

/// <summary>
/// Textos traducidos. Si a un idioma le falta un texto se usa el inglés, y si no el español.
/// </summary>
public static class Loc
{
    public static readonly string[] Codes = { "es", "en" };

    /// <summary>Nombres en el selector.</summary>
    public static readonly string[] LanguageLabels = { "Español", "English" };

    private static readonly Dictionary<Language, LangData> Cache = new();
    private static readonly JsonSerializerOptions JsonOptions = new() { ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    public static Language Current { get; set; } = Language.Spanish;

    /// <summary>Idioma de lo que se escribe en el chat del juego.</summary>
    public static Language ChatLanguage => Current;

    public static string T(string key, params object[] args) => Format(Current, key, args);

    public static string Chat(string key, params object[] args) => Format(ChatLanguage, key, args);

    /// <summary>Texto con números: coma decimal en español y punto en inglés, tenga lo que tenga puesto Windows.</summary>
    public static string N(FormattableString text) => text.ToString(Current == Language.Spanish ? Comma : CultureInfo.InvariantCulture);

    private static readonly NumberFormatInfo Comma = new() { NumberDecimalSeparator = "," };

    public static bool Has(string key) => Data(Current).Strings.ContainsKey(key) || Data(Language.English).Strings.ContainsKey(key);

    public static string Format(Language language, string key, params object[] args)
    {
        if (!Data(language).Strings.TryGetValue(key, out var text)
            && !Data(Language.English).Strings.TryGetValue(key, out text)
            && !Data(Language.Spanish).Strings.TryGetValue(key, out text))
            return Generated(language, key);
        try
        {
            return args.Length == 0 ? text : string.Format(CultureInfo.InvariantCulture, text, args);
        }
        catch (FormatException)
        {
            return text;
        }
    }

    /// <summary>Nombres que se montan solos: los hallazgos ("Pelaje de Limsa") y los fondos de zona ("Gridania · Rincón").</summary>
    private static string Generated(Language language, string key)
    {
        if (!key.StartsWith("item.", StringComparison.Ordinal))
            return key;
        var id = key[5..];
        if (Pet.FindCatalog.IsFind(id))
            return Pet.FindCatalog.Name(id, (k, a) => Format(language, k, a));
        if (UI.ScenePainter.PlaceOf(id, out var b) is { } place)
            return Format(language, "place." + place) + " · " + Format(language, b ? "scene.b" : "scene.a");
        return key;
    }

    /// <summary>
    /// Frases de una situación en el idioma actual. Si a ese idioma le falta la situación se usan
    /// sus frases generales ("idle"), para no mezclar idiomas; solo si tampoco hay, las inglesas.
    /// </summary>
    public static IReadOnlyList<string> Phrases(string category)
    {
        var data = Data(Current);
        if (data.Phrases.TryGetValue(category, out var list) && list.Length > 0)
            return list;
        if (category != "baby" && category != "sleeptalk" && data.Phrases.TryGetValue("idle", out list) && list.Length > 0)
            return list;
        if (Data(Language.English).Phrases.TryGetValue(category, out list) && list.Length > 0)
            return list;
        return Array.Empty<string>();
    }

    public static LangData Data(Language language)
    {
        if (Cache.TryGetValue(language, out var data))
            return data;
        data = Load(language) ?? new LangData();
        Cache[language] = data;
        return data;
    }

    /// <summary>
    /// Junta todos los archivos del idioma: "es.json" y los extra ("es.v2.json", "es.actions1.json"...).
    /// Los extra añaden textos y categorías de frases (o las amplían).
    /// </summary>
    private static LangData? Load(Language language)
    {
        var prefix = $"PocketMog.lang.{Codes[(int)language]}.";
        var asm = Assembly.GetExecutingAssembly();
        LangData? result = null;
        var names = Array.FindAll(asm.GetManifestResourceNames(), n => n.StartsWith(prefix, StringComparison.Ordinal) && n.EndsWith(".json", StringComparison.Ordinal));
        Array.Sort(names, (a, b) => a.Length != b.Length ? a.Length.CompareTo(b.Length) : string.CompareOrdinal(a, b));
        foreach (var name in names)
        {
            try
            {
                using var stream = asm.GetManifestResourceStream(name);
                if (stream == null)
                    continue;
                using var reader = new StreamReader(stream);
                var part = JsonSerializer.Deserialize<LangData>(reader.ReadToEnd(), JsonOptions);
                if (part == null)
                    continue;
                if (result == null)
                {
                    result = part;
                    continue;
                }

                foreach (var (k, v) in part.Strings)
                    result.Strings[k] = v;
                foreach (var (k, v) in part.Phrases)
                    result.Phrases[k] = result.Phrases.TryGetValue(k, out var old) ? [.. old, .. v] : v;
            }
            catch (Exception)
            {
                // Un archivo roto no debe dejar sin textos al resto.
            }
        }

        return result;
    }

    /// <summary>Español si Dalamud está en español; inglés en cualquier otro caso.</summary>
    public static Language FromDalamud(string? code) => code == "es" ? Language.Spanish : Language.English;
}
