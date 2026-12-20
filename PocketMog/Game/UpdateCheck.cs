using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace PocketMog.Game;

/// <summary>
/// Mira de vez en cuando si hay una versión nueva en el repositorio del plugin (solo lee su repo.json de GitHub)
/// para avisar y ofrecer el botón de actualizar.
/// </summary>
public sealed class UpdateCheck : IDisposable
{
    private const string RepoUrl = "https://raw.githubusercontent.com/SlimeMoka/PocketMog/main/repo.json";
    private static readonly TimeSpan Every = TimeSpan.FromMinutes(30);

    private readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(15) };
    private DateTime nextCheck = DateTime.MinValue;
    private bool busy;

    public UpdateCheck()
    {
        http.DefaultRequestHeaders.UserAgent.ParseAdd("PocketMog");
        Current = typeof(UpdateCheck).Assembly.GetName().Version ?? new Version(0, 0);
    }

    /// <summary>Versión instalada.</summary>
    public Version Current { get; }

    /// <summary>Versión más nueva publicada, si es mayor que la instalada.</summary>
    public Version? Available { get; private set; }

    /// <summary>Se ha encontrado una versión nueva (la da una sola vez por versión).</summary>
    public event Action<Version>? Found;

    /// <summary>Se llama en cada frame: comprueba como mucho cada media hora, en segundo plano.</summary>
    public void Tick(bool enabled)
    {
        if (!enabled || busy || DateTime.UtcNow < nextCheck)
            return;
        busy = true;
        nextCheck = DateTime.UtcNow + Every;
        _ = Task.Run(CheckAsync);
    }

    private async Task CheckAsync()
    {
        try
        {
            var json = await http.GetStringAsync(RepoUrl + "?t=" + DateTime.UtcNow.Ticks).ConfigureAwait(false);
            using var doc = JsonDocument.Parse(json);
            foreach (var entry in doc.RootElement.EnumerateArray())
            {
                if (entry.TryGetProperty("InternalName", out var name) && name.GetString() != "PocketMog")
                    continue;
                if (entry.TryGetProperty("AssemblyVersion", out var v) && Version.TryParse(v.GetString(), out var remote) && remote > Current)
                {
                    var isNew = Available == null || remote > Available;
                    Available = remote;
                    if (isNew)
                        Found?.Invoke(remote);
                }

                break;
            }
        }
        catch (Exception)
        {
            // Sin conexión o GitHub caído: se vuelve a intentar en la próxima comprobación.
        }
        finally
        {
            busy = false;
        }
    }

    public void Dispose() => http.Dispose();
}
