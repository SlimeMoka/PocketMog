using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using PocketMog.Game;
using PocketMog.Localization;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

public sealed partial class MainWindow
{
    private const int GamesTab = 5;

    private bool scrollGamesTop;

    private DuoGames Duo => plugin.DuoGames;

    /// <summary>Botón de la cabecera: lleva a «Juegos para dos» (sincronizar con la party). Brilla si alguien te pide algo.</summary>
    private void PartyButton()
    {
        var pending = plugin.Link.Requests.Count + Duo.Invites.Count;
        var linked = plugin.Link.Linked.Count();
        var col = pending > 0 ? new Vector4(0.45f, 0.95f, 0.45f, 0.55f + (0.45f * MathF.Abs(MathF.Sin(Time * 4)))) : linked > 0 ? Good : ImGui.GetStyle().Colors[(int)ImGuiCol.Text];
        bool clicked;
        using (ImRaii.PushColor(ImGuiCol.Text, col))
            clicked = IconOnly(FontAwesomeIcon.UserFriends, "party", pending > 0 ? Loc.T("ui.party_pending", pending) : Loc.T("ui.party_tip", linked));
        if (clicked)
        {
            tab = GamesTab;
            scrollGamesTop = true;
        }
    }

    /// <summary>La partida a dos en la escena, con sus botones debajo.</summary>
    private void DrawDuoScene(Vector2 sceneSize, float dt)
    {
        if (Duo.Result == null)
            Service.MarkBusy();
        Duo.Draw(sceneSize, dt);
        Duo.DrawControls();
        if (IconButton(FontAwesomeIcon.DoorOpen, Loc.T(Duo.Result == null && Duo.Rival?.Peer != null ? "duo.forfeit" : "game.exit")))
            Duo.Quit();
        if (ImGui.IsItemHovered() && Duo.Result == null && Duo.Rival?.Peer != null)
            ImGui.SetTooltip(Loc.T("duo.forfeit_tip"));
        if (Duo.Result != null && Sim.CanPlayMinigame)
        {
            var kind = Duo.Active;
            if (Duo.Rival is { IsBot: true })
            {
                ImGui.SameLine();
                if (IconButton(FontAwesomeIcon.Redo, Loc.T("game.again")))
                    Duo.StartBot(kind);
            }
            else if (Duo.Rival?.Peer is { Linked: true } peer)
            {
                ImGui.SameLine();
                if (IconButton(FontAwesomeIcon.Redo, Loc.T("duo.rematch")))
                {
                    Duo.Quit();
                    Duo.Invite(peer, kind);
                }
            }
        }
    }

    /// <summary>Juegos para dos y sincronizar con la party (al principio de la pestaña de juegos).</summary>
    private void DrawDuoSection()
    {
        Section(Loc.T("duo.title"), FontAwesomeIcon.UserFriends);
        ImGui.TextWrapped(Loc.T("duo.intro"));
        var busy = Duo.Active != DuoKind.None && Duo.Result == null;
        var link = plugin.Link;

        // Retos recibidos.
        foreach (var invite in Duo.Invites.ToList())
        {
            using var id = ImRaii.PushId("inv" + invite.Peer.Address);
            ImGui.TextColored(Good, Loc.T("duo.invite_row", invite.Peer.Name, Loc.T("duo." + invite.Kind)));
            if (invite.Kind == DuoKind.Hangman && Duo.MixedWith(invite.Peer))
                ImGui.TextColored(Gold, Loc.T("hang.lang_invite", invite.Peer.Name));
            using (ImRaii.Disabled(!Sim.CanPlayMinigame || busy))
            {
                if (IconButton(FontAwesomeIcon.Check, Loc.T("duo.accept")))
                    Duo.Accept(invite);
            }

            ImGui.SameLine();
            if (IconButton(FontAwesomeIcon.Times, Loc.T("duo.decline")))
                Duo.Decline(invite);
        }

        if (Duo.Outgoing is { } outgoing)
        {
            ImGui.TextColored(Dim, Loc.T("duo.waiting_answer", outgoing.Peer.Name, Loc.T("duo." + outgoing.Kind)));
            ImGui.SameLine();
            if (SmallButton(Loc.T("duo.cancel") + "##cancelinv"))
                Duo.CancelInvite();
        }

        // Los dos juegos.
        DuoCard(DuoKind.Tennis, FontAwesomeIcon.TableTennis, busy);
        DuoCard(DuoKind.Hangman, FontAwesomeIcon.Font, busy);

        // La party.
        ImGui.Spacing();
        ImGui.TextColored(Gold, Loc.T("duo.party"));
        var members = MogLink.PartyMembers();
        if (members.Count == 0)
        {
            ImGui.TextColored(Dim, Loc.T("duo.no_party"));
        }

        foreach (var (name, world) in members)
        {
            using var id = ImRaii.PushId("pm" + name + world);
            var peer = link.Find($"{name}@{world}");
            ImGui.AlignTextToFramePadding();
            ImGui.TextUnformatted(name);
            ImGui.SameLine();
            if (peer is { Linked: true })
            {
                ImGui.TextColored(Good, peer.Profile != null ? Loc.T("duo.synced", peer.Profile.MogName) : Loc.T("duo.synced_wait"));
                ImGui.SameLine();
                if (SmallButton(Loc.T("duo.unsync") + "##unsync"))
                    link.Unlink(peer);
            }
            else if (peer != null && link.Waiting(peer))
            {
                ImGui.TextColored(Dim, Loc.T("duo.waiting_sync"));
                ImGui.SameLine();
                if (SmallButton(Loc.T("duo.cancel") + "##cancelsync"))
                    link.Cancel(peer);
            }
            else
            {
                var asked = peer != null && link.Requests.Contains(peer);
                if (asked)
                {
                    ImGui.TextColored(Good, Loc.T("duo.wants_sync"));
                    ImGui.SameLine();
                }

                if (SmallButton(Loc.T("duo.sync") + "##sync"))
                    link.Sync(name, world);
                if (ImGui.IsItemHovered())
                    ImGui.SetTooltip(Loc.T("duo.sync_tip"));
                if (asked)
                {
                    ImGui.SameLine();
                    if (SmallButton(Loc.T("duo.decline") + "##nosync"))
                        link.Cancel(peer!);
                }
            }
        }

        ImGui.TextColored(Dim, Loc.T("duo.privacy"));
        ImGui.Separator();
    }

    private void DuoCard(DuoKind kind, FontAwesomeIcon icon, bool busy)
    {
        using var id = ImRaii.PushId("duo" + kind);
        ImGui.Spacing();
        using (ImRaii.PushFont(UiBuilder.IconFont))
            ImGui.TextColored(Gold, icon.ToIconString());
        ImGui.SameLine();
        ImGui.TextColored(Gold, Loc.T("duo." + kind));
        ImGui.TextWrapped(Loc.T("duo." + kind + ".desc"));
        using var disabled = ImRaii.Disabled(!Sim.CanPlayMinigame || busy || games.Active != MinigameKind.None);
        if (IconButton(FontAwesomeIcon.Robot, Loc.T("duo.vs_bot")))
        {
            Duo.StartBot(kind);
            Service.Sounds.Play(Game.SoundCue.Click);
        }

        foreach (var peer in plugin.Link.Linked)
        {
            using var pid = ImRaii.PushId(peer.Address);
            using var waiting = ImRaii.Disabled(Duo.Outgoing != null);
            if (IconButton(FontAwesomeIcon.UserFriends, Loc.T("duo.challenge", peer.Profile?.MogName ?? peer.Name)))
                Duo.Invite(peer, kind);
        }
    }
}
