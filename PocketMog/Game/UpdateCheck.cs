using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace PocketMog.Game;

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

    public Version Current { get; }

    public Version? Available { get; private set; }

    public event Action<Version>? Found;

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
        }
        finally
        {
            busy = false;
        }
    }

    public void Dispose() => http.Dispose();
}
