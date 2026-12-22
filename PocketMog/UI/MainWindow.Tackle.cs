using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.Pet;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

/// <summary>Las cañas y los cebos del lago y las redes de los bosques: elegir, comprar y saber de dónde sale cada uno.</summary>
public sealed partial class MainWindow
{
    /// <summary>Lo que se enseña de una caña o una red en su tarjeta.</summary>
    private readonly record struct Tool(string Id, string NameKey, string DescKey, string? PerkKey, string Stats, int Price, int StampPrice, string? Achievement, bool Found, bool Has, bool Used, Action<Vg> Draw, Action Use, Func<ActionResult> Buy);

    private Tool RodTool(RodDef r) => new(
        "rod" + r.Id,
        r.NameKey,
        r.DescKey,
        r.Special ? r.PerkKey : null,
        r.Zone + r.Line + r.Reel <= 0 ? Loc.T("tackle.plain") : Loc.T("rod.stats", Pct(r.Zone), Pct(r.Line), Pct(r.Reel)),
        r.Price,
        r.StampPrice,
        r.Achievement,
        r.Found,
        Lake.HasRod(r),
        Lake.Rod == r,
        v => TacklePainter.RodIcon(v, r.Id, Time),
        () => Lake.UseRod(r),
        () => Lake.BuyRod(r));

    private Tool NetTool(NetDef n) => new(
        "net" + n.Id,
        n.NameKey,
        n.DescKey,
        n.Special ? n.PerkKey : null,
        n.Size + n.Speed + n.Quiet <= 0 ? Loc.T("tackle.plain") : Loc.T("net.stats", Pct(n.Size), Pct(n.Speed), Pct(n.Quiet)),
        n.Price,
        n.StampPrice,
        n.Achievement,
        n.Found,
        Woods.HasNet(n),
        Woods.Net == n,
        v => TacklePainter.NetIcon(v, n.Id, Time),
        () => Woods.UseNet(n),
        () => Woods.BuyNet(n));

    private static int Pct(float x) => (int)MathF.Round(x * 100);

    private static void TackleIcon(float size, bool dim, Action<Vg> draw)
    {
        var pos = IconBox(new Vector2(size), dim);
        var dl = ImGui.GetWindowDrawList();
        dl.PushClipRect(pos, pos + new Vector2(size), true);
        draw(new Vg(dl, pos + new Vector2(size / 2), size / 58f));
        if (dim)
            dl.AddRectFilled(pos, pos + new Vector2(size), Vg.Col(24, 24, 34, 60), 6 * S);
        dl.PopClipRect();
    }

    private void ToolCards(string id, IEnumerable<Tool> tools)
    {
        var (buy, use, used) = (Loc.T("shop.buy"), Loc.T("tackle.use"), Loc.T("tackle.used"));
        using var grid = Cards(id, 300);
        if (!grid.Open)
            return;
        foreach (var tool in tools)
        {
            using var pid = ImRaii.PushId(tool.Id);
            var forSale = tool.Price > 0 || tool.StampPrice > 0;
            using var card = grid.Next(tool.Used);
            card.Body(
                78 * S,
                SideWidth(buy, use, used),
                () => TackleIcon(78 * S, !tool.Has && !forSale, tool.Draw),
                () =>
                {
                    ImGui.TextColored(tool.Has || forSale ? Gold : Dim, Loc.T(tool.NameKey));
                    ImGui.TextColored(BonusColor, tool.Stats);
                    if (tool.PerkKey != null)
                        ImGui.TextColored(KupoColor, Loc.T("tackle.perk", Loc.T(tool.PerkKey)));
                    ImGui.TextColored(Dim, Loc.T(tool.DescKey));
                    if (tool.Has)
                        return;
                    if (tool.Achievement != null)
                        ImGui.TextColored(new Vector4(0.6f, 0.82f, 1f, 1), Loc.T("tackle.from_achv", Loc.T("achv." + tool.Achievement)));
                    else if (tool.Found)
                        ImGui.TextColored(new Vector4(0.6f, 0.82f, 1f, 1), Loc.T("tackle.from_adv", TackleCatalog.RodPlaceLevel));
                },
                () =>
                {
                    if (tool.Has)
                    {
                        if (SideButton(tool.Used ? used : use, !tool.Used))
                            tool.Use();
                    }
                    else if (forSale)
                    {
                        ToolPrice(tool.Price, tool.StampPrice);
                        if (SideButton(buy))
                            Bought(tool.Buy(), Loc.T("tackle.bought", Loc.T(tool.NameKey)));
                    }
                });
        }
    }

    private void ToolPrice(int nuts, int stamps)
    {
        if (stamps > 0)
            SidePrice(StampIcon, stamps.ToString(), Sim.Profile.Stamps >= stamps ? StampColor : Bad);
        else
            SidePrice(NutIcon, nuts.ToString(), Sim.Profile.Nuts >= nuts ? Gold : Bad);
    }

    private void Bought(ActionResult result, string text)
    {
        Show(result, text);
        if (result == ActionResult.Ok)
            Service.Sounds.Play(SoundCue.Buy);
    }

    // ---------------- El lago ----------------

    private void LakeTackle()
    {
        Section(Loc.T("tackle.rods"), FontAwesomeIcon.Fish, $"{Lake.RodCount}/{TackleCatalog.Rods.Length}");
        ImGui.TextColored(Dim, Loc.T("tackle.rods_tip"));
        ToolCards("##rods", TackleCatalog.Rods.Select(RodTool));

        Section(Loc.T("tackle.baits"), FontAwesomeIcon.Bug, TackleCatalog.Baits.Sum(Lake.BaitCount).ToString());
        ImGui.TextColored(Dim, Loc.T("tackle.baits_tip"));
        var (one, ten, use, used, off) = (Loc.T("tackle.buy1"), Loc.T("tackle.buy10"), Loc.T("tackle.use"), Loc.T("tackle.used"), Loc.T("tackle.take_off"));
        using var grid = Cards("##baits", 300);
        if (!grid.Open)
            return;
        foreach (var b in TackleCatalog.Baits)
        {
            using var pid = ImRaii.PushId(b.Id);
            var units = Lake.BaitCount(b);
            var on = Lake.Bait == b;
            using var card = grid.Next(on);
            card.Body(
                68 * S,
                Math.Max(SideWidth(one, ten, use, used, off), PairWidth(one, ten)),
                () => TackleIcon(68 * S, units == 0 && b.Found, v => TacklePainter.Bait(v, b.Id, Time)),
                () =>
                {
                    ImGui.TextColored(units > 0 || !b.Found ? Gold : Dim, Loc.T(b.NameKey));
                    InlineText(new Vector4(1, 1, 1, 1), $"x{units}");
                    ImGui.TextColored(BonusColor, BaitStats(b));
                    ImGui.TextColored(Dim, Loc.T(b.DescKey));
                    if (b.Found)
                        ImGui.TextColored(new Vector4(0.6f, 0.82f, 1f, 1), b.FromLevel <= 1 ? Loc.T("bait.from_any") : Loc.T("bait.from_level", b.FromLevel));
                },
                () =>
                {
                    if (b.Price > 0)
                    {
                        ToolPrice(b.Price, 0);
                        var n = SidePair(one, ten) switch { 1 => 1, 2 => 10, _ => 0 };
                        if (n > 0)
                            Bought(Lake.BuyBait(b, n), Loc.T("bait.bought", Loc.T(b.NameKey), n));
                    }

                    if (units > 0 && SideButton(on ? off : use))
                        Lake.UseBait(on ? null : b);
                });
        }
    }

    private static string BaitStats(BaitDef b)
    {
        var text = Loc.T("bait.stats", Pct(1 - b.Wait), Pct(b.Size));
        return b.Rare > 1 ? text + " · " + Loc.T("bait.rare", Loc.N($"{b.Rare:0.#}")) : text;
    }

    /// <summary>Debajo de la escena: la caña y el cebo que lleva, para cambiarlos sin salir de la pesca.</summary>
    private void TackleBar(float width)
    {
        using var off = ImRaii.Disabled(fishing is { Phase: not (FishingPhase.Ready or FishingPhase.Landed or FishingPhase.Lost) });
        var gap = 6 * S;
        var half = (width - gap) / 2;
        ToolCombo("##rodpick", half, Loc.T(Lake.Rod.NameKey), v => TacklePainter.RodIcon(v, Lake.Rod.Id, Time), Loc.T("tackle.rod_tip"), () =>
        {
            foreach (var r in TackleCatalog.Rods.Where(Lake.HasRod))
            {
                if (ImGui.Selectable(Loc.T(r.NameKey), r == Lake.Rod))
                    Lake.UseRod(r);
            }
        });
        ImGui.SameLine(0, gap);
        var bait = Lake.Bait;
        ToolCombo("##baitpick", half, bait == null ? Loc.T("bait.none") : $"{Loc.T(bait.NameKey)} x{Lake.BaitCount(bait)}", v => TacklePainter.Bait(v, bait?.Id ?? "none", Time), Loc.T("tackle.bait_tip"), () =>
        {
            if (ImGui.Selectable(Loc.T("bait.none"), bait == null))
                Lake.UseBait(null);
            foreach (var b in TackleCatalog.Baits.Where(b => Lake.BaitCount(b) > 0))
            {
                if (ImGui.Selectable($"{Loc.T(b.NameKey)} x{Lake.BaitCount(b)}", b == bait))
                    Lake.UseBait(b);
            }
        });
    }

    /// <summary>Dibujito y desplegable, del ancho pedido.</summary>
    private static void ToolCombo(string id, float width, string shown, Action<Vg> draw, string tip, Action list)
    {
        var h = ImGui.GetFrameHeight();
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(h));
        var dl = ImGui.GetWindowDrawList();
        Slot(dl, pos, pos + new Vector2(h), false, 5);
        dl.PushClipRect(pos, pos + new Vector2(h), true);
        draw(new Vg(dl, pos + new Vector2(h / 2), h / 54f));
        dl.PopClipRect();
        ImGui.SameLine(0, 3 * S);
        ImGui.SetNextItemWidth(width - h - (3 * S));
        using (var combo = ImRaii.Combo(id, shown))
        {
            if (combo)
            {
                list();
                return;
            }
        }

        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            WrapTip(shown + "\n" + tip);
    }

    // ---------------- Los bosques ----------------

    private void WoodsNets()
    {
        Section(Loc.T("tackle.nets"), FontAwesomeIcon.Bug, $"{Woods.NetCount}/{NetCatalog.All.Length}");
        ImGui.TextColored(Dim, Loc.T("tackle.nets_tip"));
        ToolCards("##nets", NetCatalog.All.Select(NetTool));
    }

    private void NetBar(float width)
    {
        using var off = ImRaii.Disabled(hunting is { Phase: HuntPhase.Chase });
        ToolCombo("##netpick", width, Loc.T(Woods.Net.NameKey), v => TacklePainter.NetIcon(v, Woods.Net.Id, Time), Loc.T("tackle.net_tip"), () =>
        {
            foreach (var n in NetCatalog.All.Where(Woods.HasNet))
            {
                if (ImGui.Selectable(Loc.T(n.NameKey), n == Woods.Net))
                    Woods.UseNet(n);
            }
        });
    }

    // ---------------- El Bazar Kupo ----------------

    /// <summary>Lo que se compra con sellos para pescar y cazar.</summary>
    private void DrawKupoTackle()
    {
        ImGui.TextColored(Dim, Loc.T("bazaar.tackle_tip"));
        if (Fold("bazaar.rods", Loc.T("bazaar.rods"), FontAwesomeIcon.Fish))
            ToolCards("##kuprods", TackleCatalog.Rods.Where(r => r.StampPrice > 0).Select(RodTool));
        if (Fold("bazaar.nets", Loc.T("bazaar.nets"), FontAwesomeIcon.Bug))
            ToolCards("##kupnets", NetCatalog.All.Where(n => n.StampPrice > 0).Select(NetTool));
    }
}
