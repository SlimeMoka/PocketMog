using System;
using PocketMog.Game;

namespace PocketMog.UI;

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
