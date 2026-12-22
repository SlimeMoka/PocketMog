using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using PocketMog.Localization;
using PocketMog.Pet;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

/// <summary>Menú Pueblo: los encargos del día, los vecinos (amistad y regalo de cada uno) y el pueblo moogle.</summary>
public sealed partial class MainWindow
{
    private int townSub;

    /// <summary>
    /// Los sitios del pueblo. Cada uno es una pestaña y una tarjeta en «El pueblo»: para añadir otro basta con ponerlo aquí
    /// (con sus textos «hint.town.N») y dibujarlo en <see cref="DrawTown"/>.
    /// </summary>
    private (FontAwesomeIcon Icon, string Key, uint Color, int Badge)[] TownPlaces() => new[]
    {
        (FontAwesomeIcon.ClipboardList, "order.tab", Vg.Col(225, 185, 80), Garden.OrdersReady),
        (FontAwesomeIcon.UserFriends, "town.neighbors", Vg.Col(230, 130, 175), 0),
        (FontAwesomeIcon.Fish, "lake.name", Vg.Col(95, 185, 235), 0),
        (FontAwesomeIcon.Tree, "woods.name", Vg.Col(120, 200, 105), 0),
        (FontAwesomeIcon.Home, "town.place", Vg.Col(170, 130, 235), 0),
    };

    private void DrawTown()
    {
        var places = TownPlaces();
        var sub = new TileTab[places.Length];
        for (var i = 0; i < places.Length; i++)
        {
            var (icon, key, color, badge) = places[i];
            var label = Loc.T(key);
            sub[i] = new TileTab(icon, label, color, badge, WithHint("town", i, i == 0 && badge > 0 ? OrdersTabLabel() : null), Old: badge > 0 ? $"{label} ({badge})" : null);
        }

        townSub = TileTabs("towntabs", sub, Math.Clamp(townSub, 0, places.Length - 1));
        if (Classic)
            UiKit.Line();

        using var child = ImRaii.Child("##townlist" + townSub, Vector2.Zero, false);
        if (!child)
            return;

        using var wrapText = ImRaii.TextWrapPos(0);
        ImGui.SetScrollX(0);
        switch (townSub)
        {
            case 0:
                DrawOrders();
                break;
            case 1:
                DrawNeighbors();
                break;
            case LakePlaceSub:
                DrawLake();
                break;
            case WoodsPlaceSub:
                DrawWoods();
                break;
            default:
                DrawTownPlaces(places);
                break;
        }
    }

    /// <summary>«El pueblo»: una tarjeta por sitio, con lo que hay en él y el botón para entrar.</summary>
    private void DrawTownPlaces((FontAwesomeIcon Icon, string Key, uint Color, int Badge)[] places)
    {
        var enter = Loc.T("town.enter");
        using (var grid = Cards("##places", 262))
        {
            if (grid.Open)
            {
                for (var i = 0; i < places.Length; i++)
                {
                    if (i == townSub)
                        continue;
                    using var id = ImRaii.PushId(i);
                    var (icon, key, color, badge) = places[i];
                    var index = i;
                    using var card = grid.Next(badge > 0);
                    card.Body(
                        44 * S,
                        SideWidth(enter),
                        () =>
                        {
                            var size = 44 * S;
                            var pos = IconBox(new Vector2(size));
                            var dl = ImGui.GetWindowDrawList();
                            CenteredIcon(dl, icon, pos + new Vector2(size / 2), size * 0.55f, Vg.Lighten(color, 0.15f), 1.5f);
                            if (badge > 0)
                                CountBadge(dl, pos + new Vector2(size - (5 * S), 5 * S), badge);
                        },
                        () =>
                        {
                            ImGui.TextColored(Gold, Loc.T(key));
                            ImGui.TextColored(Dim, Hint("town", index));
                        },
                        () =>
                        {
                            if (SideButton(enter, true, badge > 0))
                                townSub = index;
                        });
                }
            }
        }

        ImGui.Spacing();
        ImGui.TextColored(Dim, Loc.T("town.soon"));
    }

    private static readonly Vector2 PortraitSize = new(78, 100);

    /// <summary>Retrato del vecino (contento si <paramref name="happy"/>), con lo suyo si tiene un oficio.</summary>
    private void NeighborPortrait(NeighborDef nb, bool happy, int index)
    {
        var t = Time;
        var dl = ImGui.GetWindowDrawList();
        var portrait = PortraitSize * S;
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(portrait);
        dl.AddRectFilled(pos, pos + portrait, NeighborPainter.Colors(nb.Id).Wall, 6 * S);
        var look = new MogLook(Stage.Adult, nb.Form, nb.Fur, nb.Pom, nb.Wings, nb.Hat, nb.Accessory) { Body = BodyType.Round, Outfit = nb.Outfit };
        var pose = MogPose.Neutral;
        pose.Bob = MathF.Sin((t * 2) + index) * 1.5f;
        pose.Eyes = happy ? Eyes.Happy : Eyes.Open;
        pose.Mouth = happy ? Mouth.Open : Mouth.Smile;
        NeighborPainter.Hold(ref pose, nb.Id, t);
        dl.PushClipRect(pos, pos + portrait, true);
        var vg = new Vg(dl, pos + new Vector2(portrait.X / 2, portrait.Y - (4 * S)), 0.7f * S);
        NeighborPainter.Behind(vg, nb.Id, t);
        MogPainter.Draw(vg, look, pose, t);
        NeighborPainter.Front(vg, look, pose, nb.Id, t);
        dl.PopClipRect();
        dl.AddRect(pos, pos + portrait, Vg.Col(74, 48, 38), 6 * S, ImDrawFlags.None, 2.4f * S);
        dl.AddRect(pos + new Vector2(1.6f * S), pos + portrait - new Vector2(1.6f * S), Vg.Col(232, 190, 110, 150), 5 * S, ImDrawFlags.None, 1 * S);
    }

    /// <summary>Todos los vecinos: cómo va la amistad, qué suelen pedir, si hoy tienen encargo y qué regalan.</summary>
    private void DrawNeighbors()
    {
        var today = Garden.TodayOrders;
        var (go, gift) = (Loc.T("town.see_order"), OrderCatalog.BestFriend);
        using var grid = Cards("##neighbors", 330);
        if (!grid.Open)
            return;

        for (var i = 0; i < OrderCatalog.Neighbors.Length; i++)
        {
            var nb = OrderCatalog.Neighbors[i];
            var index = i;
            var friend = Garden.Friendship(nb.Id);
            var best = friend >= gift;
            var order = today.FirstOrDefault(o => o.Neighbor == nb.Id);
            using var pid = ImRaii.PushId(nb.Id);
            using var card = grid.Next(order is { Done: false });
            card.Body(
                PortraitSize.X * S,
                SideWidth(go),
                () => NeighborPortrait(nb, best || order?.Done == true, index),
                () =>
                {
                    ImGui.TextColored(Gold, nb.Name);
                    ImGui.TextColored(Dim, Loc.Has("town.job_" + nb.Id) ? Loc.T("town.job_" + nb.Id) : FormText.Name(nb.Form));
                    Bars.Progress(Math.Min(1, friend / (float)gift), new Vector2(110 * S, 9 * S), Vg.Col(240, 130, 165), best ? Loc.T("order.best_friend") : Loc.T("order.friend", friend, gift));
                    ImGui.TextWrapped(Loc.T(nb.AsksKey));
                    if (order != null)
                        ImGui.TextColored(order.Done ? Good : Gold, Loc.T(order.Done ? "town.order_done" : "town.order_today"));
                    ImGui.TextColored(best ? Good : Dim, Loc.T(best ? "town.gift_got" : "town.gift", Loc.T("item.title_friend_" + nb.Id, Sim.Pet.Name)));
                },
                order is not { Done: false } ? null : () =>
                {
                    if (SideButton(go))
                        townSub = 0;
                });
        }
    }
}
