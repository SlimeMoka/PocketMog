using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Dalamud.Plugin.Services;
using PocketMog.Pet;

namespace PocketMog.Game;

public sealed class SaveStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new SafeEnumConverterFactory() },
    };

    private readonly string directory;
    private readonly IPluginLog log;

    public SaveStore(string configDirectory, IPluginLog log)
    {
        directory = configDirectory;
        this.log = log;
    }

    public bool LastLoadFailed { get; private set; }

    private ulong unreadableCharacter;

    private string LegacyPath => Path.Combine(directory, "pocketmog.json");

    private static string Prefix(ulong character) => $"pocketmog_{character:X16}";

    private string PathFor(ulong character) => Path.Combine(directory, Prefix(character) + ".json");

    private static string Stamp() => DateTime.Now.ToString("yyyyMMdd-HHmmss");

    public SaveData Load(ulong character)
    {
        LastLoadFailed = false;
        unreadableCharacter = 0;
        var path = PathFor(character);
        if (!File.Exists(path) && File.Exists(LegacyPath))
        {
            if (!TryRead(LegacyPath, out var legacy))
            {
                LastLoadFailed = true;
                return new SaveData();
            }

            try
            {
                Write(path, legacy);
                File.Move(LegacyPath, LegacyPath + ".migrated", overwrite: true);
                log.Information("Pocket Mog: el moogle de antes pasa al primer personaje con el que se ha entrado");
            }
            catch (Exception ex)
            {
                log.Error(ex, "No se pudo pasar el moogle antiguo al personaje");
            }

            return legacy;
        }

        if (!File.Exists(path))
            return new SaveData();

        if (TryRead(path, out var data))
        {
            data = FillFromCopies(character, path, data);

            try
            {
                if (data.Pet.Created)
                {
                    File.Copy(path, path + ".backup", overwrite: true);
                    Keep(character);
                }
            }
            catch (Exception ex)
            {
                log.Warning(ex, "No se pudo hacer la copia de seguridad");
            }

            return data;
        }

        LastLoadFailed = true;
        unreadableCharacter = character;
        try
        {
            File.Copy(path, Path.Combine(directory, $"{Prefix(character)}.unreadable-{Stamp()}.json"), overwrite: false);
        }
        catch (Exception ex)
        {
            log.Error(ex, "No se pudo apartar la partida que no se puede leer");
        }

        return new SaveData();
    }

    public void Save(ulong character, SaveData data)
    {
        if (character == 0)
            return;
        if (character == unreadableCharacter)
        {
            if (!data.Pet.Created)
                return;
            unreadableCharacter = 0;
        }

        try
        {
            Write(PathFor(character), data);
        }
        catch (Exception ex)
        {
            log.Error(ex, "No se pudo guardar el moogle");
        }
    }

    private const int KeptCopies = 8;
    private static readonly TimeSpan KeepEvery = TimeSpan.FromHours(1);

    public void Keep(ulong character)
    {
        if (character == 0 || character == unreadableCharacter)
            return;
        try
        {
            var path = PathFor(character);
            if (!File.Exists(path))
                return;
            var auto = Prefix(character) + ".saved-auto-";
            var copies = Directory.GetFiles(directory, auto + "*.json").OrderByDescending(File.GetLastWriteTimeUtc).ToList();
            if (copies.Count > 0 && File.GetLastWriteTimeUtc(path) - File.GetLastWriteTimeUtc(copies[0]) < KeepEvery)
                return;
            File.Copy(path, Path.Combine(directory, auto + Stamp() + ".json"), overwrite: false);
            foreach (var old in copies.Skip(KeptCopies - 1))
                File.Delete(old);
        }
        catch (Exception ex)
        {
            log.Warning(ex, "No se pudo guardar la copia con fecha");
        }
    }

    private SaveData FillFromCopies(ulong character, string path, SaveData data)
    {
        try
        {
            if (!data.Pet.Created || JsonNode.Parse(File.ReadAllText(path)) is not JsonObject root || root["Profile"] is not JsonObject profile)
                return data;
            var missing = typeof(ProfileData).GetProperties().Select(p => p.Name).Where(n => n != nameof(ProfileData.Unknown) && !profile.ContainsKey(n)).ToList();
            if (missing.Count == 0)
                return data;
            var found = false;
            foreach (var copy in Backups(character).Where(b => b.Created))
            {
                if (JsonNode.Parse(File.ReadAllText(copy.Path))?["Profile"] is not JsonObject from
                    || !TryRead(copy.Path, out var old, quiet: true) || old.Profile.NutsEarned > data.Profile.NutsEarned)
                    continue;
                foreach (var name in missing.Where(from.ContainsKey).ToList())
                {
                    profile[name] = from[name]?.DeepClone();
                    missing.Remove(name);
                    found = true;
                }

                if (missing.Count == 0)
                    break;
            }

            if (!found || root.Deserialize<SaveData>(JsonOptions) is not { } whole)
                return data;
            Write(path, whole);
            log.Information("Pocket Mog: lo que faltaba en la partida ha vuelto de una copia");
            return whole;
        }
        catch (Exception ex)
        {
            log.Warning(ex, "No se pudo completar la partida con las copias");
            return data;
        }
    }

    public sealed record Backup(string Path, DateTime When, string Kind, string? Name, bool Readable, bool Created);

    public List<Backup> Backups(ulong character)
    {
        var list = new List<Backup>();
        if (character == 0 || !Directory.Exists(directory))
            return list;
        var main = PathFor(character);
        foreach (var file in Directory.GetFiles(directory, Prefix(character) + "*"))
        {
            if (string.Equals(file, main, StringComparison.OrdinalIgnoreCase) || file.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase))
                continue;
            var name = System.IO.Path.GetFileName(file);
            var kind = name.Contains(".unreadable-", StringComparison.Ordinal) ? "unreadable"
                : name.Contains(".before-restore-", StringComparison.Ordinal) ? "before_restore"
                : name.Contains(".saved-", StringComparison.Ordinal) ? "saved"
                : name.EndsWith(".backup", StringComparison.Ordinal) ? "backup"
                : "old";
            var ok = TryRead(file, out var data, quiet: true);
            list.Add(new Backup(file, File.GetLastWriteTime(file), kind, ok && data.Pet.Created ? data.Pet.Name : null, ok, ok && data.Pet.Created));
        }

        return list.OrderByDescending(b => b.When).ToList();
    }

    public SaveData? AutoRescue(ulong character, SaveData current, out Backup? from)
    {
        from = null;
        if (character == 0)
            return null;
        List<Backup> copies;
        try
        {
            copies = Backups(character).Where(b => b.Created).ToList();
        }
        catch (Exception ex)
        {
            log.Error(ex, "No se pudieron revisar las copias");
            return null;
        }

        if (copies.Count == 0)
            return null;

        var lost = copies.Where(b => b.Kind is "old" or "unreadable").ToList();
        Backup? pick = null;
        if (LastLoadFailed || (!current.Pet.Created && !current.ResetOnPurpose))
            pick = copies[0];
        else if (current.Pet.Created)
            pick = lost.FirstOrDefault(b => current.Pet.BornUtc > b.When.ToUniversalTime());

        SaveData? result = null;
        if (pick != null && Restore(character, pick.Path, out var data))
        {
            log.Information("Pocket Mog: el moogle se ha recuperado solo de una copia ({Kind})", pick.Kind);
            from = pick;
            result = data;
        }

        var n = 0;
        foreach (var b in lost)
        {
            try
            {
                File.Move(b.Path, Path.Combine(directory, $"{Prefix(character)}.saved-{Stamp()}-{n++}.json"), overwrite: false);
            }
            catch (Exception ex)
            {
                log.Warning(ex, "No se pudo renombrar una copia revisada");
            }
        }

        return result;
    }

    public bool Restore(ulong character, string backupPath, out SaveData data)
    {
        data = new SaveData();
        if (character == 0 || !File.Exists(backupPath) || !TryRead(backupPath, out var read))
            return false;
        var path = PathFor(character);
        try
        {
            if (File.Exists(path))
                File.Copy(path, Path.Combine(directory, $"{Prefix(character)}.before-restore-{Stamp()}.json"), overwrite: false);
            Write(path, read);
        }
        catch (Exception ex)
        {
            log.Error(ex, "No se pudo restaurar la copia");
            return false;
        }

        data = read;
        LastLoadFailed = false;
        unreadableCharacter = 0;
        return true;
    }

    private bool TryRead(string path, out SaveData data, bool quiet = false)
    {
        try
        {
            data = JsonSerializer.Deserialize<SaveData>(File.ReadAllText(path), JsonOptions) ?? new SaveData();
            return true;
        }
        catch (Exception ex)
        {
            if (!quiet)
                log.Error(ex, "No se pudo leer {File}", System.IO.Path.GetFileName(path));
            data = new SaveData();
            return false;
        }
    }

    private void Write(string path, SaveData data)
    {
        Directory.CreateDirectory(directory);
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(data, JsonOptions));
        File.Move(temp, path, overwrite: true);
    }
}

public sealed class SafeEnumConverterFactory : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert) => typeToConvert.IsEnum;

    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
        => (JsonConverter)Activator.CreateInstance(typeof(SafeEnumConverter<>).MakeGenericType(typeToConvert))!;
}

public sealed class SafeEnumConverter<T> : JsonConverter<T>
    where T : struct, Enum
{
    public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String)
            return Enum.TryParse<T>(reader.GetString(), ignoreCase: true, out var v) ? v : default;
        if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt64(out var n))
        {
            try
            {
                return (T)Enum.ToObject(typeof(T), n);
            }
            catch
            {
                return default;
            }
        }

        return default;
    }

    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) => writer.WriteStringValue(value.ToString());

    public override T ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var text = reader.GetString();
        if (Enum.TryParse<T>(text, ignoreCase: true, out var v))
            return v;
        try
        {
            var hash = 0;
            foreach (var c in text ?? string.Empty)
                hash = unchecked((hash * 31) + c);
            return (T)Enum.ToObject(typeof(T), -1 - (hash & 0x3FFF));
        }
        catch
        {
            return default;
        }
    }

    public override void WriteAsPropertyName(Utf8JsonWriter writer, T value, JsonSerializerOptions options) => writer.WritePropertyName(value.ToString());
}
