using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.Pet;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

/// <summary>La estantería de Mogferro: el género, que cambia cada tres días.</summary>
public sealed partial class MainWindow
{
    private const int StockMode = 5;
    private const int SmithShows = 4;
    private const int SmithThanks = 4;

    private void LookAtSmithShelf()
    {
        forgeMode = StockMode;
        if (Village.Present("mogferro") && !Village.Dozing("mogferro"))
            Village.Welcome("mogferro", Loc.T("town.smith.show." + townRng.Next(SmithShows)));
        Service.Sounds.Play(SoundCue.Click);
    }

    private void SmithPanel()
    {
        var left = Town.SmithDaysLeft;
        ImGui.TextColored(Gold, Loc.T(left == 1 ? "town.smith.left_1" : "town.smith.left", left));
        var stock = Town.SmithStock;
        var (buy, sold, see) = (Loc.T("shop.buy"), Loc.T("town.smith.sold"), Loc.T("bgprev.view"));
        using var grid = Cards("##smith", 290);
        if (!grid.Open)
            return;
        for (var i = 0; i < stock.Count; i++)
            SmithCard(grid, stock[i], i, buy, sold, see);
    }

    private void SmithCard(CardGrid grid, SmithWare w, int index, string buy, string sold, string see)
    {
        using var id = ImRaii.PushId("ware" + index);
        var rarity = SmithCatalog.RarityOf(w);
        var price = Town.SmithPrice(w);
        var decor = w.Kind == SmithKind.Decor ? Catalog.Get(w.Item) : null;
        using var card = grid.Next(rarity == Rarity.Epic && !w.Sold);
        card.Body(
            54 * S,
            w.Sold ? 0 : SideWidth(buy, decor != null ? see : buy),
            () =>
            {
                if (w is { Kind: SmithKind.Gear, Sold: false })
                {
                    GearIcon(w.Gear, w.Gear!.Slot, 54 * S);
                    if (ImGui.IsItemHovered())
                        GearTooltip(w.Gear);
                    return;
                }

                var pos = ItemFrame(54 * S, w.Sold ? null : RarityColor(rarity), rarity == Rarity.Epic && !w.Sold);
                var dl = ImGui.GetWindowDrawList();
                ScenePainter.Ware(new Vg(dl, pos + new Vector2(27 * S), 1.36f * S), w, Time);
                if (w.Sold)
                    dl.AddRectFilled(pos, pos + new Vector2(54 * S), Vg.Col(24, 16, 22, 165), 6 * S);
            },
            () =>
            {
                ImGui.TextColored(w.Sold ? Dim : RarityColor(rarity), WareName(w));
                if (w.Sold)
                {
                    ImGui.TextColored(Dim, sold);
                    return;
                }

                switch (w.Kind)
                {
                    case SmithKind.Gear:
                        RarityChip(rarity);
                        ImGui.TextUnformatted(Loc.T("adv.level", w.Gear!.Level));
                        if (w.Gear.Role is { } role)
                            InlineText(Dim, "· " + Loc.T("adv.role." + role));
                        StatsLine(w.Gear);
                        if (ForgeNote(w.Gear) is { } note)
                            ImGui.TextColored(ForgeColor, note);
                        break;
                    case SmithKind.Decor:
                        ImGui.TextColored(Dim, Loc.T("furn." + w.Item));
                        if (decor!.ShowsBonus)
                            ImGui.TextColored(BonusColor, BonusText(decor));
                        break;
                    default:
                        ImGui.TextColored(Dim, Loc.T("town.smith.d." + w.Item));
                        break;
                }
            },
            w.Sold ? null : () =>
            {
                SidePrice(NutIcon, price.ToString(), Sim.Profile.Nuts >= price ? Gold : Bad);
                if (SideButton(buy, Sim.Profile.Nuts >= price, true))
                    BuyWare(w, index);
                if (decor != null && SideButton(see))
                    PreviewItem(decor.Id);
            });
    }

    private void BuyWare(SmithWare w, int index)
    {
        var name = WareName(w);
        var done = Town.BuyWare(index, w);
        if (done != SmithResult.Ok)
        {
            Village.Toast(Loc.T(done switch { SmithResult.Full => "town.smith.full", SmithResult.Busy => "town.forge_busy", SmithResult.Sold => "town.smith.sold", _ => "town.poor" }), Vg.Col(240, 110, 100), FontAwesomeIcon.Store);
            Service.Sounds.Play(SoundCue.Click);
            return;
        }

        Forged(null, Loc.T("town.smith.bought", name));
        if (Village.Inside == "forge" && Village.Present("mogferro") && !Village.Dozing("mogferro"))
            Village.Welcome("mogferro", Loc.T("town.smith.thanks." + townRng.Next(SmithThanks)));
    }

    private static string WareName(SmithWare w) => w.Kind switch
    {
        SmithKind.Gear => BaseName(w.Gear!),
        SmithKind.Decor => Loc.T("item." + w.Item),
        _ => Loc.T("town.smith.i." + w.Item),
    };
}
