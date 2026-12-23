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
    /// <summary>Botón de la cabecera: lleva a los juegos contra rivales, donde se sincroniza con la party. Brilla si alguien te pide algo.</summary>
    private void PartyButton()
    {
        var pending = plugin.Link.Requests.Count;
        var linked = plugin.Link.Linked.Count();
        var col = pending > 0 ? new Vector4(0.45f, 0.95f, 0.45f, 0.55f + (0.45f * MathF.Abs(MathF.Sin(Time * 4)))) : linked > 0 ? Good : ImGui.GetStyle().Colors[(int)ImGuiCol.Text];
        bool clicked;
        using (ImRaii.PushColor(ImGuiCol.Text, col))
            clicked = HeadButton(FontAwesomeIcon.UserFriends, "party", "ui.head_party", pending > 0 ? Loc.T("ui.party_pending", pending) : Loc.T("ui.party_tip", linked));
        if (clicked)
        {
            tab = GamesTab;
            gamesSub = RivalSub;
        }
    }

    /// <summary>Sincronizar con la party, para que los moogles se visiten.</summary>
    private void DrawPartySection()
    {
        Section(Loc.T("duo.party"), FontAwesomeIcon.UserFriends);
        ImGui.TextWrapped(Loc.T("duo.intro"));
        var link = plugin.Link;
        var members = MogLink.PartyMembers();
        if (members.Count == 0)
        {
            ImGui.TextColored(Dim, Loc.T("duo.no_party"));
        }

        ImGui.Spacing();
        using (var grid = Cards("##party", 300, 2))
        {
            if (grid.Open)
            {
                foreach (var (name, world) in members)
                    PartyCard(grid, name, world);
            }
        }

        ImGui.Spacing();
        ImGui.TextColored(Dim, Loc.T("duo.privacy"));
        UiKit.Line();
    }

    /// <summary>Alguien de la party: si su moogle está sincronizado, y los botones para pedirlo, aceptarlo o quitarlo.</summary>
    private void PartyCard(CardGrid grid, string name, string world)
    {
        using var id = ImRaii.PushId("pm" + name + world);
        var link = plugin.Link;
        var peer = link.Find($"{name}@{world}");
        var linked = peer is { Linked: true };
        var waiting = !linked && peer != null && link.Waiting(peer);
        var asked = !linked && !waiting && peer != null && link.Requests.Contains(peer);
        var sync = Loc.T(linked ? "duo.unsync" : waiting ? "duo.cancel" : "duo.sync");
        var decline = Loc.T("duo.decline");
        using var card = grid.Next(asked);
        card.Body(40 * S, asked ? SideWidth(sync, decline) : SideWidth(sync), () =>
        {
            var pos = ImGui.GetCursorScreenPos();
            var size = 38 * S;
            ImGui.Dummy(new Vector2(size));
            var dl = ImGui.GetWindowDrawList();
            AbilityPainter.Tile(dl, pos, size, linked ? Vg.Col(120, 196, 104) : Vg.Col(170, 138, 200), Vg.Col(200, 164, 120), linked);
            CenteredIcon(dl, linked ? FontAwesomeIcon.UserCheck : FontAwesomeIcon.User, pos + new Vector2(size / 2), size * 0.44f, Vg.Col(255, 250, 236), 1.3f);
        }, () =>
        {
            ImGui.TextUnformatted(name);
            if (linked)
                ImGui.TextColored(Good, peer!.Profile != null ? Loc.T("duo.synced", peer.Profile.MogName) : Loc.T("duo.synced_wait"));
            else if (waiting)
                ImGui.TextColored(Dim, Loc.T("duo.waiting_sync"));
            else if (asked)
                ImGui.TextColored(Good, Loc.T("duo.wants_sync"));
        }, () =>
        {
            if (SideButton(sync + "##sync", true, asked))
            {
                if (linked)
                    link.Unlink(peer!);
                else if (waiting)
                    link.Cancel(peer!);
                else
                    link.Sync(name, world);
            }

            if (!linked && !waiting && ImGui.IsItemHovered())
                UiKit.WrapTip(Loc.T("duo.sync_tip"));
            if (asked && SideButton(decline + "##nosync"))
                link.Cancel(peer!);
        });
    }
}
