using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Dalamud.Plugin.Services;
using PocketMog.Pet;

namespace PocketMog.Game;

/// <summary>
/// Guarda el moogle y el progreso de cada personaje en su propio archivo (pocketmog_XXXXXXXXXXXXXXXX.json,
/// con el identificador interno del personaje, nunca su nombre) en la carpeta de configuración del plugin.
/// Escribe primero a un archivo temporal para no dejarlo a medias.
/// <para>
/// Para no perder nunca un moogle:
/// lo que la versión no conoce (por ejemplo, un hueco del huerto de una versión más nueva) se ignora en vez de fallar;
/// cada vez que se carga bien se guarda una copia (.backup); y si aun así no se puede leer,
/// el archivo se aparta con un nombre único (nunca se sobrescribe) y se puede restaurar desde Ajustes.
/// </para>
/// </summary>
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

    /// <summary>La última carga no pudo leer el archivo: el moogle está apartado como copia.</summary>
    public bool LastLoadFailed { get; private set; }

    /// <summary>
    /// Personaje cuya partida no se pudo leer: mientras no tenga un moogle nuevo, su archivo no se toca
    /// (así una versión que sí sepa leerlo lo encuentra intacto).
    /// </summary>
    private ulong unreadableCharacter;

    /// <summary>El archivo de antes (un solo moogle para todos los personajes).</summary>
    private string LegacyPath => Path.Combine(directory, "pocketmog.json");

    private static string Prefix(ulong character) => $"pocketmog_{character:X16}";

    private string PathFor(ulong character) => Path.Combine(directory, Prefix(character) + ".json");

    private static string Stamp() => DateTime.Now.ToString("yyyyMMdd-HHmmss");

    /// <summary>
    /// El moogle de un personaje. Si aún no tiene y existe el archivo antiguo (de antes de separar por personaje),
    /// ese moogle pasa a este personaje; el archivo antiguo se queda como copia con otro nombre.
    /// </summary>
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
            // Copia de la última partida que se cargó bien (por si algo sale mal después).
            try
            {
                if (data.Pet.Created)
                    File.Copy(path, path + ".backup", overwrite: true);
            }
            catch (Exception ex)
            {
                log.Warning(ex, "No se pudo hacer la copia de seguridad");
            }

            return data;
        }

        // No se puede leer: se aparta con un nombre único (nunca se pisa) y se empieza de cero.
        // El moogle se puede recuperar en Ajustes > Copias de seguridad.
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

    /// <summary>Una copia de seguridad de un personaje.</summary>
    public sealed record Backup(string Path, DateTime When, string Kind, string? Name, bool Readable, bool Created);

    /// <summary>Las copias de un personaje (la más nueva primero).</summary>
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

    /// <summary>
    /// Recuperación automática, sin que el jugador pulse nada. Devuelve la partida recuperada, o null si no hacía falta.
    /// <list type="bullet">
    /// <item>La partida no se pudo leer, o el personaje está sin moogle sin haberlo dejado así a propósito
    /// («Nuevo huevo» o «Borrar todo»): vuelve la copia más reciente que tenga moogle.</item>
    /// <item>Hay una copia de un fallo de lectura de una versión antigua (.bak) y el moogle de ahora nació después
    /// (el jugador tuvo que crear otro): vuelve el moogle perdido.</item>
    /// </list>
    /// Lo que hubiera en ese momento se guarda antes como otra copia, y las copias de fallos ya revisadas
    /// cambian de nombre para no volver a revisarse.
    /// </summary>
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

        // Copias que dejó un fallo de lectura (de esta versión o de una antigua) y que ahora sí se leen.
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

        // Las copias de fallos ya revisadas pasan a ser copias normales (siguen en Ajustes, pero no se revisan más).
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

    /// <summary>
    /// Pone una copia como partida del personaje. La partida de ahora no se pierde: se guarda antes como copia.
    /// </summary>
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

/// <summary>
/// Enumerados guardados por su nombre, como antes, pero sin fallar con nombres que esta versión no conoce
/// (de una versión más nueva): un valor desconocido pasa a ser el de por defecto, y una clave de diccionario
/// desconocida se guarda aparte con un número propio para que no pise a ninguna otra.
/// </summary>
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
        // Desconocida: un número negativo propio (el código no la usa, pero no se mezcla con las demás).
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
