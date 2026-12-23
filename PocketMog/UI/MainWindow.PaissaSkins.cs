using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using PocketMog.Achievements;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.Pet;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

/// <summary>Los aspectos del Paissa: el escaparate del Bazar Kupo y el vestidor del mayordomo.</summary>
public sealed partial class MainWindow
{
    /// <summary>Apartado del Paissa dentro del Bazar Kupo.</summary>
    private const int BazaarPaissa = 6;

    private static ItemDef[] PaissaLooks => Catalog.PaissaSkins;

    private bool HasLook(ItemDef s) => s.Id == "paissa_none" || Sim.Has(s.Id);

    private string PaissaCount => $"{PaissaLooks.Count(HasLook)}/{PaissaLooks.Length}";

    /// <summary>En el Bazar: lo que se vende y, debajo, lo que se gana con logros.</summary>
    private void DrawPaissaShop()
    {
        using (ImRaii.PushColor(ImGuiCol.Text, Dim))
            ImGui.TextWrapped(Loc.T(Garden.Data.Butler ? "paissa.shop_intro" : "paissa.shop_wait"));
        if (Garden.Data.Butler && ActionButton(FontAwesomeIcon.Feather, Loc.T("paissa.wardrobe"), false))
            OpenGarden(UpgradesSub, "butler");
        ImGui.Spacing();
        if (Fold("paissa.sold", Loc.T("paissa.sold"), FontAwesomeIcon.Store))
            PaissaGrid("##paissasold", PaissaLooks.Where(s => s.Achievement == null && s.Id != "paissa_none"), true);
        if (Fold("paissa.won", Loc.T("paissa.won"), FontAwesomeIcon.Medal))
            PaissaGrid("##paissawon", PaissaLooks.Where(s => s.Achievement != null), true);
    }

    /// <summary>En la pestaña del mayordomo: todos, para ponérselos.</summary>
    private void PaissaWardrobe()
    {
        if (!Fold("paissa.looks", Loc.T("paissa.looks"), FontAwesomeIcon.PaintBrush, PaissaCount))
            return;
        using (ImRaii.PushColor(ImGuiCol.Text, Dim))
            ImGui.TextWrapped(Loc.T("paissa.looks_d"));

        // Quitárselo, sin tener que buscar la ficha de siempre.
        if (Garden.Data.Butler && Garden.Data.ButlerSkin != null && ActionButton(FontAwesomeIcon.Undo, Loc.T("paissa.undress"), false))
            UndressPaissa();
        PaissaGrid("##paissalooks", PaissaLooks.OrderBy(s => HasLook(s) ? 0 : 1), false);
    }

    private void UndressPaissa()
    {
        if (Garden.DressButler("paissa_none"))
            Service.Sounds.Play(SoundCue.Click);
    }

    private void PaissaGrid(string name, IEnumerable<ItemDef> list, bool shop)
    {
        var (wear, buy, go, see, off) = (Loc.T("farm.skin_use"), Loc.T("shop.buy"), Loc.T("paissa.go_shop"), Loc.T("bgprev.view"), Loc.T("paissa.off"));
        using var grid = Cards(name, 300);
        if (!grid.Open)
            return;
        foreach (var s in list)
        {
            using var id = ImRaii.PushId(s.Id);
            var has = HasLook(s);
            var on = has && (Garden.Data.ButlerSkin ?? "paissa_none") == s.Id;
            using var card = grid.Next(on);
            card.Body(
                74 * S,
                SideWidth(wear, buy, shop ? buy : go, see, off, "9999"),
                () => ArtBox(74 * S, v => PaissaPainter.Draw(v.At(new Vector2(0, 32), 0, 0.92f), PaissaPainter.Pose.Idle, Time + (s.Id.Length * 3), false, 0, null, 0, s.Id), 80),
                () =>
                {
                    ImGui.TextColored(has ? Gold : NameColor, Loc.T(s.NameKey));
                    ImGui.TextColored(Dim, Loc.T(s.Id + ".d"));
                    if (s.Achievement is not { } achv || AchievementList.ById.GetValueOrDefault(achv) is not { } a)
                        return;
                    if (has)
                    {
                        ImGui.TextColored(Good, Loc.T("prev.prize_of", Loc.T(a.NameKey)));
                        return;
                    }

                    var (cur, goal) = a.Progress(Sim.Data);
                    ImGui.TextColored(BonusColor, Loc.T("paissa.win", Loc.T(a.NameKey), Loc.T(a.DescKey)) + (goal > 1 ? $" ({cur}/{goal})" : string.Empty));
                },
                () =>
                {
                    if (on)
                    {
                        SideDone();
                        if (s.Id != "paissa_none" && SideButton(off))
                            UndressPaissa();
                    }
                    else if (has)
                    {
                        if (Garden.Data.Butler && SideButton(wear, true, true) && Garden.DressButler(s.Id))
                            Service.Sounds.Play(SoundCue.Click);
                    }
                    else if (s.Achievement == null)
                    {
                        PaissaPrice(s);
                        if (shop)
                        {
                            if (SideButton(buy, PaissaAffords(s), true))
                                BuyPaissa(s);
                        }
                        else if (SideButton(go))
                        {
                            OpenBazaar(BazaarPaissa);
                        }
                    }

                    if (s.Id != "paissa_none" && SideButton(see))
                        PreviewItem(s.Id);
                });
        }
    }

    private bool PaissaAffords(ItemDef s) => s.Special ? Sim.Profile.Stamps >= s.StampPrice : Sim.Profile.Nuts >= s.Price;

    private void PaissaPrice(ItemDef s)
        => SidePrice(s.Special ? StampIcon : NutIcon, (s.Special ? s.StampPrice : s.Price).ToString(), !PaissaAffords(s) ? Bad : s.Special ? StampColor : Gold);

    /// <summary>Lo compra y, si el Paissa ya trabaja en el huerto, se lo pone.</summary>
    private void BuyPaissa(ItemDef s)
    {
        var r = s.Special ? Sim.BuySpecial(s.Id) : Sim.Buy(s.Id);
        Show(r, Loc.T("shop.bought", Loc.T(s.NameKey)));
        if (r == ActionResult.Ok && Garden.Data.Butler)
            Garden.DressButler(s.Id);
    }

    /// <summary>Abre el Bazar Kupo por uno de sus apartados.</summary>
    private void OpenBazaar(int kind)
    {
        tab = DailyTab;
        dailySub = 1;
        bazaarKind = kind;
    }
}
