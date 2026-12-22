using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Dalamud.Game.Chat;
using Dalamud.Game.Text;
using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Game.Text.SeStringHandling.Payloads;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.System.String;
using FFXIVClientStructs.FFXIV.Client.UI;
using PocketMog.Localization;
using PocketMog.Pet;
using PocketMog.UI;

namespace PocketMog.Game;

/// <summary>Cómo es el moogle de otro jugador y su casa (lo que hace falta para dibujarlo y para que hablen).</summary>
public sealed class PeerProfile
{
    public string MogName { get; set; } = "Mog";
    public MogLook Look { get; set; } = MogLook.Default;
    public Personality Personality { get; set; } = Personality.Cheerful;
    public string Background { get; set; } = "bg_house";
    public List<string> Furniture { get; set; } = new();

    /// <summary>Lo pasa a texto para mandarlo: campos separados por «;», sin «~».</summary>
    public string Encode()
    {
        var f = Look.Face ?? new FaceData();
        static string Clean(string s) => new string(s.Where(c => c is not (';' or '~' or ',' or '|')).ToArray());
        var parts = new[]
        {
            Clean(MogName), ((int)Look.Stage).ToString(), ((int)Look.Form).ToString(), Look.Fur, Look.Pom, Look.Wings, Look.Hat, Look.Accessory,
            ((int)Look.Body).ToString(), ((int)Look.Ears).ToString(), ((int)Look.PomShape).ToString(), Look.Outfit, ((int)(Look.WingSize * 100)).ToString(CultureInfo.InvariantCulture),
            ((int)f.Eyes).ToString(), ((int)f.Mouth).ToString(), ((int)f.Brows).ToString(), ((int)f.Mark).ToString(), ((int)f.Tuft).ToString(),
            f.EyeColor.ToString(), f.NoseColor.ToString(), f.BlushColor.ToString(), ((int)Personality).ToString(), Background, string.Join(",", Furniture), Look.Ascended ? "1" : "0", Look.PlainForm ? "1" : "0",
        };
        return string.Join(";", parts);
    }

    public static PeerProfile? Decode(string text)
    {
        var p = text.Split(';');
        if (p.Length < 24)
            return null;
        try
        {
            int I(int i) => int.Parse(p[i], CultureInfo.InvariantCulture);
            T E<T>(int i)
                where T : struct, Enum
            {
                var v = I(i);
                return Enum.IsDefined(typeof(T), v) ? (T)(object)v : default;
            }

            var face = new FaceData
            {
                Eyes = E<EyeStyle>(13), Mouth = E<MouthStyle>(14), Brows = E<BrowStyle>(15), Mark = E<FaceMark>(16), Tuft = E<Tuft>(17),
                EyeColor = Math.Clamp(I(18), 0, FaceData.EyeColors - 1), NoseColor = Math.Clamp(I(19), 0, FaceData.NoseColors - 1), BlushColor = Math.Clamp(I(20), 0, FaceData.BlushColors - 1),
            };
            string Item(int i, string fallback) => Catalog.Get(p[i]) != null ? p[i] : fallback;
            var stage = E<Stage>(1);
            return new PeerProfile
            {
                MogName = p[0].Length is > 0 and <= 20 ? p[0] : "Mog",
                Look = new MogLook(stage == Stage.Egg ? Stage.Baby : stage, E<Form>(2), Item(3, "fur_white"), Item(4, "pom_red"), Item(5, "wing_purple"), Item(6, "hat_none"), Item(7, "acc_none"))
                {
                    Body = E<BodyType>(8),
                    Ears = E<EarType>(9),
                    PomShape = E<PomShape>(10),
                    Outfit = Item(11, "outfit_none"),
                    WingSize = Math.Clamp(I(12) / 100f, 0.5f, 2f),
                    Face = face,
                    // Campo nuevo al final: las versiones de antes no lo mandan (y lo ignoran si les llega).
                    Ascended = p.Length > 24 && p[24] == "1",
                    PlainForm = p.Length > 25 && p[25] == "1",
                },
                Personality = E<Personality>(21),
                Background = Catalog.Get(p[22]) != null ? p[22] : "bg_house",
                Furniture = p[23].Split(',', StringSplitOptions.RemoveEmptyEntries).Where(id => Catalog.Get(id) != null).Take(8).ToList(),
            };
        }
        catch (FormatException)
        {
            return null;
        }
    }
}

/// <summary>Otro jugador de la party con Pocket Mog.</summary>
public sealed class Peer
{
    public required string Name { get; init; }
    public required string World { get; init; }
    public string Address => $"{Name}@{World}";
    public PeerProfile? Profile { get; set; }
    public bool Linked { get; set; }
    public DateTime LastHeard { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Enlaza tu moogle con el de otros jugadores de la party que tengan el plugin.
/// Todo va por mensajes privados (/tell) solo entre los dos jugadores, y el plugin los oculta: nadie más los ve.
/// Solo se enlaza cuando los dos pulsan «Sincronizar»; nunca de forma automática.
/// </summary>
public sealed class MogLink : IDisposable
{
    public const string Marker = "~PM1~";
    private const int MaxBytes = 480;

    /// <summary>Lo que puede ocupar el perfil: el privado entero, menos «/tell nombre@mundo» y la marca.</summary>
    private const int ProfileBytes = MaxBytes - 80;
    private const double SendGapMs = 1200;

    private readonly Plugin plugin;
    private readonly Queue<(string To, string Text)> queue = new();
    private readonly Dictionary<string, Peer> peers = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> wanted = new(StringComparer.OrdinalIgnoreCase);
    private DateTime lastSend = DateTime.MinValue;
    private DateTime lastPartyCheck = DateTime.MinValue;
    private DateTime lastProfileSent = DateTime.MinValue;
    private string lastProfile = string.Empty;

    public MogLink(Plugin plugin)
    {
        this.plugin = plugin;
        Plugin.ChatGui.ChatMessage += OnChatMessage;
        Plugin.Framework.Update += OnUpdate;
    }

    /// <summary>(quién, tipo, campos) de los mensajes que no son del propio enlace (juegos).</summary>
    public event Action<Peer, string, string[]>? GameMessage;

    /// <summary>Alguien se ha enlazado o desenlazado (para refrescar la escena).</summary>
    public event Action? PeersChanged;

    public IEnumerable<Peer> Peers => peers.Values;

    public IEnumerable<Peer> Linked => peers.Values.Where(p => p.Linked && p.Profile != null);

    /// <summary>Peticiones de enlace que nos han llegado y esperan respuesta.</summary>
    public List<Peer> Requests { get; } = new();

    public Peer? Find(string address) => peers.TryGetValue(address, out var p) ? p : null;

    public void Dispose()
    {
        Plugin.ChatGui.ChatMessage -= OnChatMessage;
        Plugin.Framework.Update -= OnUpdate;
    }

    // ---------------- Party ----------------

    /// <summary>Los de la party (sin ti), con su mundo.</summary>
    public static List<(string Name, string World)> PartyMembers()
    {
        var list = new List<(string, string)>();
        var me = Plugin.ObjectTable.LocalPlayer?.Name.TextValue;
        foreach (var m in Plugin.PartyList)
        {
            var name = m.Name.TextValue;
            if (name.Length == 0 || name == me)
                continue;
            var world = m.World.ValueNullable?.Name.ExtractText() ?? string.Empty;
            if (world.Length > 0)
                list.Add((name, world));
        }

        return list;
    }

    private static bool InParty(string name, string world) => PartyMembers().Any(m => m.Name == name && string.Equals(m.World, world, StringComparison.OrdinalIgnoreCase));

    // ---------------- Enlace ----------------

    /// <summary>Has pulsado «Sincronizar» con esta persona y esperas a que ella también lo pulse.</summary>
    public bool Waiting(Peer peer) => wanted.Contains(peer.Address) && !peer.Linked;

    /// <summary>
    /// Pulsar «Sincronizar». Solo se enlaza cuando los dos lo habéis pulsado: si el otro ya lo había hecho, queda enlazado;
    /// si no, se queda esperando. Nunca se enlaza nada solo.
    /// </summary>
    public void Sync(string name, string world)
    {
        var peer = GetOrAdd(name, world);
        if (peer.Linked)
            return;
        wanted.Add(peer.Address);
        if (Requests.Remove(peer))
        {
            // Él ya lo había pulsado: los dos de acuerdo.
            peer.Linked = true;
            Send(peer, Marker + "K~" + MyProfile());
            Notice(Loc.T("link.linked", peer.Name));
            plugin.Service.Sim.Profile.Flags.Add("duo_link");
            PeersChanged?.Invoke();
        }
        else
        {
            Send(peer, Marker + "L");
            Notice(Loc.T("link.sent", peer.Name));
        }
    }

    /// <summary>Cancelar la espera o rechazar una petición.</summary>
    public void Cancel(Peer peer)
    {
        var told = wanted.Remove(peer.Address) || Requests.Remove(peer);
        if (told)
            Send(peer, Marker + "X");
    }

    public void Unlink(Peer peer)
    {
        if (peer.Linked)
            Send(peer, Marker + "X");
        peer.Linked = false;
        wanted.Remove(peer.Address);
        PeersChanged?.Invoke();
    }

    /// <summary>Manda un mensaje de juego a un enlazado: «~PM1~T~...».</summary>
    public void SendGame(Peer peer, string type, params object[] fields)
    {
        var text = Marker + type + (fields.Length > 0 ? "~" + string.Join("~", fields.Select(f => Convert.ToString(f, CultureInfo.InvariantCulture))) : string.Empty);
        Send(peer, text);
    }

    private string MyProfile()
    {
        var service = plugin.Service;
        var sim = service.Sim;
        var profile = new PeerProfile
        {
            MogName = sim.Pet.Name,
            Look = service.Look(),
            Personality = sim.Pet.Personality,
            Background = sim.Profile.Background,
            Furniture = sim.Profile.Placed.Values.Where(id => !FindCatalog.IsFind(id)).Take(8).ToList(),
        };

        // Si con el nombre y los muebles no cabe en un privado, quita muebles hasta que quepa (mejor sin algún mueble que sin perfil).
        var text = profile.Encode();
        while (Encoding.UTF8.GetByteCount(text) > ProfileBytes && profile.Furniture.Count > 0)
        {
            profile.Furniture.RemoveAt(profile.Furniture.Count - 1);
            text = profile.Encode();
        }

        return text;
    }

    private Peer GetOrAdd(string name, string world)
    {
        var key = $"{name}@{world}";
        if (!peers.TryGetValue(key, out var peer))
        {
            peer = new Peer { Name = name, World = world };
            peers[key] = peer;
        }

        return peer;
    }

    internal static void Notice(string text)
        => Plugin.ChatGui.Print(new XivChatEntry
        {
            Message = new SeStringBuilder().AddUiForeground("[Pocket Mog] ", 48).AddText(text).Build(),
            Type = XivChatType.Echo,
        });

    // ---------------- Envío ----------------

    private void Send(Peer peer, string text)
    {
        // Solo uno pendiente de perfil por persona: el más nuevo.
        queue.Enqueue((peer.Address, text));
    }

    private void OnUpdate(IFramework framework)
    {
        // Al salir del personaje se olvida todo; en una pantalla de carga (sin personaje un momento) solo se espera.
        if (!Plugin.ClientState.IsLoggedIn)
        {
            if (peers.Count > 0 || wanted.Count > 0 || queue.Count > 0)
            {
                peers.Clear();
                wanted.Clear();
                Requests.Clear();
                queue.Clear();
                PeersChanged?.Invoke();
            }

            return;
        }

        if (!Plugin.InGame)
            return;

        var now = DateTime.UtcNow;
        if (queue.Count > 0 && (now - lastSend).TotalMilliseconds >= SendGapMs)
        {
            var (to, text) = queue.Dequeue();
            lastSend = now;
            SendNow(to, text);
        }

        if ((now - lastPartyCheck).TotalSeconds < 3)
            return;
        lastPartyCheck = now;
        CheckParty();
        CheckProfileChanged(now);
    }

    /// <summary>Quita a los que ya no están en la party (y deja de esperarlos).</summary>
    private void CheckParty()
    {
        var members = PartyMembers();
        var changed = false;
        foreach (var peer in peers.Values.ToList())
        {
            if (members.Any(m => m.Name == peer.Name && string.Equals(m.World, peer.World, StringComparison.OrdinalIgnoreCase)))
                continue;
            peers.Remove(peer.Address);
            wanted.Remove(peer.Address);
            Requests.Remove(peer);
            changed |= peer.Linked;
        }

        if (changed)
            PeersChanged?.Invoke();
    }

    /// <summary>Si cambias de ropa, de fondo o de muebles, se lo cuenta a los enlazados (como mucho cada 20 s).</summary>
    private void CheckProfileChanged(DateTime now)
    {
        if (!Linked.Any() || (now - lastProfileSent).TotalSeconds < 20)
            return;
        var profile = MyProfile();
        if (profile == lastProfile)
            return;
        lastProfile = profile;
        lastProfileSent = now;
        foreach (var peer in Linked)
            Send(peer, Marker + "P~" + profile);
    }

    private unsafe void SendNow(string to, string text)
    {
        var full = $"/tell {to} {text.Replace('\n', ' ').Replace('\r', ' ')}";
        if (Encoding.UTF8.GetByteCount(full) > MaxBytes)
        {
            Plugin.Log.Warning("Pocket Mog: mensaje de enlace demasiado largo, no se envía.");
            return;
        }

        var ui = UIModule.Instance();
        if (ui == null)
            return;
        var str = Utf8String.FromString(full);
        ui->ProcessChatBoxEntry(str);
        str->Dtor(true);
    }

    // ---------------- Recepción ----------------

    private void OnChatMessage(IHandleableChatMessage message)
    {
        if (message.LogKind is not (XivChatType.TellIncoming or XivChatType.TellOutgoing))
            return;
        var text = message.Message.TextValue;
        var at = text.IndexOf(Marker, StringComparison.Ordinal);
        if (at < 0)
            return;

        // Nuestros mensajes no se ven en el chat de nadie que tenga el plugin. Los que llegan, solo si son de tu party
        // (un privado de otra persona que por casualidad lleve la marca se sigue viendo).
        if (message.LogKind == XivChatType.TellOutgoing)
        {
            message.PreventOriginal();
            return;
        }

        var player = message.Sender.Payloads.OfType<PlayerPayload>().FirstOrDefault();
        if (player == null)
            return;
        var name = player.PlayerName;
        var world = player.World.ValueNullable?.Name.ExtractText() ?? string.Empty;
        if (world.Length == 0 || !InParty(name, world))
            return;
        message.PreventOriginal();

        var body = text[(at + Marker.Length)..].Trim();
        var parts = body.Split('~');
        if (parts.Length == 0 || parts[0].Length == 0)
            return;
        try
        {
            Handle(GetOrAdd(name, world), parts[0], parts.Skip(1).ToArray());
        }
        catch (Exception ex)
        {
            Plugin.Log.Error(ex, "Pocket Mog: error leyendo un mensaje de enlace");
        }
    }

    private void Handle(Peer peer, string type, string[] fields)
    {
        peer.LastHeard = DateTime.UtcNow;
        switch (type)
        {
            case "L":
                // El otro ha pulsado «Sincronizar». Si tú también, enlazados; si no, se queda como petición.
                if (peer.Linked)
                    break;
                if (wanted.Contains(peer.Address))
                {
                    peer.Linked = true;
                    Send(peer, Marker + "K~" + MyProfile());
                    Notice(Loc.T("link.linked", peer.Name));
            plugin.Service.Sim.Profile.Flags.Add("duo_link");
                    PeersChanged?.Invoke();
                }
                else if (!Requests.Contains(peer))
                {
                    Requests.Add(peer);
                    Notice(Loc.T("link.request", peer.Name));
                    plugin.Service.Sounds.Play(SoundCue.Click);
                }

                break;
            case "K":
                // Nos han aceptado: guardamos su moogle y le mandamos el nuestro.
                // Solo vale si tú habías pulsado «Sincronizar» con él.
                if (!wanted.Contains(peer.Address))
                    break;
                peer.Profile = fields.Length > 0 ? PeerProfile.Decode(fields[0]) : null;
                if (!peer.Linked)
                {
                    peer.Linked = true;
                    Notice(Loc.T("link.linked", peer.Name));
            plugin.Service.Sim.Profile.Flags.Add("duo_link");
                }

                Send(peer, Marker + "P~" + MyProfile());
                PeersChanged?.Invoke();
                break;
            case "P":
                if (peer.Linked && fields.Length > 0 && PeerProfile.Decode(fields[0]) is { } profile)
                {
                    peer.Profile = profile;

                    PeersChanged?.Invoke();
                }

                break;
            case "X":
                Requests.Remove(peer);
                wanted.Remove(peer.Address);
                if (peer.Linked)
                    Notice(Loc.T("link.unlinked", peer.Name));
                peer.Linked = false;
                PeersChanged?.Invoke();
                break;
            default:
                if (peer.Linked)
                    GameMessage?.Invoke(peer, type, fields);
                break;
        }
    }
}
