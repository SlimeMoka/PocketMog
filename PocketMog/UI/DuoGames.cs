using System;
using PocketMog.Game;

namespace PocketMog.UI;

/// <summary>
/// Las partidas entre jugadores están apagadas en esta versión: tenis y ahorcado se juegan solo contra bots (carpeta Games).
/// Sincronizar para que los moogles se visiten sigue funcionando. Si alguien con una versión anterior te reta, se le contesta que no.
/// </summary>
public sealed class DuoGames : IDisposable
{
    private readonly MogLink link;

    public DuoGames(Plugin plugin)
    {
        link = plugin.Link;
        link.GameMessage += OnMessage;
    }

    public void Dispose() => link.GameMessage -= OnMessage;

    private void OnMessage(Peer peer, string type, string[] fields)
    {
        if (type == "GI")
            link.SendGame(peer, "GD");
    }
}
