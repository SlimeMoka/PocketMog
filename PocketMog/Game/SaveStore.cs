using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using Dalamud.Plugin.Services;
using PocketMog.Pet;

namespace PocketMog.Game;

/// <summary>
/// Guarda el moogle y el progreso de cada personaje en su propio archivo (pocketmog_XXXXXXXXXXXXXXXX.json,
/// con el identificador interno del personaje, nunca su nombre) en la carpeta de configuración del plugin.
/// Escribe primero a un archivo temporal para no dejarlo a medias, y si el archivo está dañado
/// guarda una copia antes de empezar de cero.
/// </summary>
public sealed class SaveStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly string directory;
    private readonly IPluginLog log;

    public SaveStore(string configDirectory, IPluginLog log)
    {
        directory = configDirectory;
        this.log = log;
    }

    /// <summary>El archivo de antes (un solo moogle para todos los personajes).</summary>
    private string LegacyPath => Path.Combine(directory, "pocketmog.json");

    private string PathFor(ulong character) => Path.Combine(directory, $"pocketmog_{character:X16}.json");

    /// <summary>
    /// El moogle de un personaje. Si aún no tiene y existe el archivo antiguo (de antes de separar por personaje),
    /// ese moogle pasa a este personaje; el archivo antiguo se queda como copia con otro nombre.
    /// </summary>
    public SaveData Load(ulong character)
    {
        var path = PathFor(character);
        if (!File.Exists(path) && File.Exists(LegacyPath))
        {
            var data = Read(LegacyPath);
            try
            {
                Write(path, data);
                File.Move(LegacyPath, LegacyPath + ".migrated", overwrite: true);
                log.Information("Pocket Mog: el moogle de antes pasa al primer personaje con el que se ha entrado");
            }
            catch (Exception ex)
            {
                log.Error(ex, "No se pudo pasar el moogle antiguo al personaje");
            }

            return data;
        }

        return File.Exists(path) ? Read(path) : new SaveData();
    }

    public void Save(ulong character, SaveData data)
    {
        if (character == 0)
            return;
        try
        {
            Write(PathFor(character), data);
        }
        catch (Exception ex)
        {
            log.Error(ex, "No se pudo guardar el moogle");
        }
    }

    private SaveData Read(string path)
    {
        try
        {
            return JsonSerializer.Deserialize<SaveData>(File.ReadAllText(path), JsonOptions) ?? new SaveData();
        }
        catch (Exception ex)
        {
            log.Error(ex, "No se pudo leer {File}; se guarda una copia y se empieza de cero", Path.GetFileName(path));
            try
            {
                File.Copy(path, path + ".bak", overwrite: true);
            }
            catch
            {
                // Sin copia: no hay más que hacer.
            }
        }

        return new SaveData();
    }

    private void Write(string path, SaveData data)
    {
        Directory.CreateDirectory(directory);
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(data, JsonOptions));
        File.Move(temp, path, overwrite: true);
    }
}
