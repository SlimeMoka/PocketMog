using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using PocketMog.Localization;
using PocketMog.Pet;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

/// <summary>La Bolsa de aventura: cada objeto en su tarjeta, con su dibujo y su rareza, agrupados por tipo.</summary>
public sealed partial class MainWindow
{
    /// <summary>Tipos de equipo, en el orden en que salen (en la Bolsa y en el Bazar).</summary>
    private static readonly (GearSlot Slot, string Key, FontAwesomeIcon Icon)[] GearGroups =
    {
        (GearSlot.Weapon, "gearkind.Weapon", FontAwesomeIcon.FistRaised),
        (GearSlot.Head, "gearkind.Head", FontAwesomeIcon.HardHat),
        (GearSlot.Body, "gearkind.Body", FontAwesomeIcon.ShieldAlt),
    };

    private void AdventureBag()
    {
        var data = Adv.Data;
        gearTry = gearTryNext;
        gearTryNext = null;

        // Lo que lleva puesto (o la pieza señalada, en prueba).
        Section(Loc.T("adv.bag", data.Bag.Count, AdventureCatalog.BagSize), FontAwesomeIcon.Briefcase);
        WornPanel();
        ImGui.Spacing();

        string? sell = null;
        if (data.Bag.Count == 0)
            ImGui.TextColored(Dim, Loc.T("adv.bag_empty"));
        foreach (var (slot, key, icon) in GearGroups)
        {
            // Primero lo que puede llevar ahora; dentro, lo más raro y de más nivel.
            var list = data.Bag.Where(g => g.Slot == slot)
                .OrderBy(g => g.Role == null || g.Role == data.Role ? -1 : (int)g.Role)
                .ThenByDescending(g => g.Kupo != null)
                .ThenByDescending(g => g.Rarity)
                .ThenByDescending(g => g.Level)
                .ToList();
            if (list.Count == 0 || !Fold("bag." + slot, Loc.T(key), icon, list.Count.ToString()))
                continue;
            using var grid = Cards("##bag" + slot, 285);
            if (!grid.Open)
                continue;
            foreach (var g in list)
                sell = GearCard(grid, g) ? g.Id : sell;
        }

        var treasures = AdventureCatalog.Treasures.Where(t => Adv.TreasureCount(t.Id) > 0).OrderByDescending(t => t.Rarity).ThenByDescending(t => t.Price).ToList();
        TreasureGroup("bag.food", Loc.T("bag.food"), FontAwesomeIcon.Utensils, treasures.Where(t => t.Eat != null).ToList());
        if (treasures.Count == 0)
        {
            Section(Loc.T("adv.treasures"), FontAwesomeIcon.Gem);
            ImGui.TextColored(Dim, Loc.T("adv.no_treasures"));
        }

        TreasureGroup("bag.treasures", Loc.T("adv.treasures"), FontAwesomeIcon.Gem, treasures.Where(t => t.Eat == null).ToList());
        RareSeedsSection();
        if (sell != null)
            SoldMessage(Adv.SellGear(sell));
    }

    // ---------------- Equipo ----------------

    /// <summary>El moogle con su equipo y, al lado, las tres piezas que lleva.</summary>
    private void WornPanel()
    {
        GearPreview(gearTry);
        ImGui.SameLine(0, 10 * S);
        ImGui.BeginGroup();
        using (ImRaii.TextWrapPos(0))
        {
            var size = 38 * S;
            foreach (var (slot, _, _) in GearGroups)
            {
                var g = Adv.Equipped(slot);
                var pos = ImGui.GetCursorScreenPos();
                GearIcon(g, slot, size);
                if (g != null && ImGui.IsItemHovered())
                    GearTooltip(g);
                ImGui.SameLine(0, 8 * S);
                ImGui.BeginGroup();
                ImGui.TextColored(Dim, Loc.T("adv.slot." + slot));
                if (g != null)
                    ImGui.TextColored(GearColor(g), GearName(g));
                else
                    ImGui.TextColored(Dim, Loc.T("adv.empty_slot"));
                ImGui.EndGroup();
                ImGui.SetCursorScreenPos(new Vector2(pos.X, Math.Max(ImGui.GetCursorScreenPos().Y, pos.Y + size + (4 * S))));
            }

            if (Adv.Data.Bag.Count > 0)
                ImGui.TextColored(Dim, Loc.T("adv.try_hint"));
        }

        ImGui.EndGroup();
    }

    /// <summary>Una pieza en su tarjeta. Devuelve si se ha pulsado vender.</summary>
    private bool GearCard(CardGrid grid, GearItem g)
    {
        using var id = ImRaii.PushId("gear" + g.Id);
        var data = Adv.Data;
        var worn = data.Equipped.TryGetValue(g.Slot, out var eq) && eq == g.Id;
        var wrongRole = g.Role != null && g.Role != data.Role;
        var (equip, price) = (Loc.T("adv.equip"), Loc.T("adv.sell_gear", AdventureCatalog.GearPrice(g)));
        var sold = false;
        using var card = grid.Next(worn);
        card.Body(
            54 * S,
            SideWidth(equip, Loc.T("adv.sell_gear", 9999)),
            () =>
            {
                GearIcon(g, g.Slot, 54 * S);
                if (ImGui.IsItemHovered())
                    GearTooltip(g);
            },
            () =>
            {
                ImGui.TextColored(GearColor(g), BaseName(g));
                RarityChip(g.Rarity, g.Kupo != null);
                if (g.Kupo == null)
                    ImGui.SameLine(0, 8 * S);
                ImGui.TextUnformatted(Loc.T("adv.level", g.Level));
                if (g.Role is { } r)
                    ImGui.TextColored(wrongRole ? new Vector4(1f, 0.7f, 0.5f, 1) : Dim, Capital(Loc.T("adv.only_role", Loc.T("adv.role." + r))));
                StatsLine(g);
                if (ForgeNote(g) is { } forged)
                    ImGui.TextColored(ForgeColor, forged);
                foreach (var (effect, value) in BazaarGearCatalog.Get(g.Kupo)?.Perks ?? Array.Empty<(SkillEffect, float)>())
                    ImGui.TextColored(BonusColor, "· " + EffectText(effect, value));
                if (worn)
                    ImGui.TextColored(Good, Loc.T("bag.worn"));
            },
            () =>
            {
                if (!worn)
                {
                    if (SideButton(equip, !Adv.Away && !wrongRole, gold: true))
                        Adv.Equip(g.Id);
                    if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
                    {
                        gearTryNext = g;
                        if (Adv.Away)
                            WrapTip(Loc.T("adv.eat_away", Sim.Pet.Name));
                        else if (wrongRole)
                            WrapTip(Loc.T("adv.only_role", Loc.T("adv.role." + g.Role)));
                    }
                }

                sold = SideButton(price, !Adv.Away);
                if (Adv.Away && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
                    WrapTip(Loc.T("adv.eat_away", Sim.Pet.Name));
            });
        return sold;
    }

    /// <summary>Al señalar una pieza: cómo le queda puesta y todos sus datos.</summary>
    private void GearTooltip(GearItem g)
    {
        gearTryNext = g;
        ImGui.BeginTooltip();
        GearPreview(g);
        ImGui.SameLine(0, 10 * S);
        ImGui.BeginGroup();
        using (ImRaii.TextWrapPos(ImGui.GetCursorPosX() + (230 * S)))
            ImGui.TextUnformatted(GearTip(g));
        ImGui.EndGroup();
        ImGui.EndTooltip();
    }

    /// <summary>Recuadro con el dibujo de una pieza y el borde del color de su rareza (vacío si no lleva ninguna).</summary>
    private void GearIcon(GearItem? g, GearSlot slot, float size)
    {
        var pos = ItemFrame(size, g == null ? null : GearColor(g), g is { Rarity: Rarity.Epic });
        var dl = ImGui.GetWindowDrawList();
        var mid = pos + new Vector2(size / 2);
        if (g == null)
            CenteredIcon(dl, GearGroups.First(x => x.Slot == slot).Icon, mid, size * 0.5f, Vg.Col(255, 255, 255, 60));
        else
            AdventureGear.Icon(new Vg(dl, mid, size / 40), AdventureView.Seen(g), Time);
    }

    /// <summary>Hueco para un dibujo con el borde de un color; los épicos llevan un destello. Devuelve su esquina.</summary>
    private static Vector2 ItemFrame(float size, Vector4? color, bool epic)
    {
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(size));
        var dl = ImGui.GetWindowDrawList();
        var max = pos + new Vector2(size);
        Slot(dl, pos, max, false, 7);
        if (color is not { } c)
            return pos;
        var col = Vg.Col(c);
        var round = 7 * S * (Classic ? 0.5f : 1);
        dl.AddRectFilled(pos, max, Vg.WithAlpha(col, 0.13f), round);
        dl.AddRect(pos, max, Vg.WithAlpha(col, 0.9f), round, ImDrawFlags.None, 1.7f * S);
        if (epic)
            new Vg(dl, new Vector2(max.X - (4 * S), pos.Y + (4 * S)), S).Star(0, 0, 4.6f + (MathF.Sin((float)ImGui.GetTime() * 3) * 0.8f), Vg.Lighten(col, 0.5f));
        return pos;
    }

    /// <summary>Etiqueta con la rareza escrita, de su color.</summary>
    private static void RarityChip(Rarity rarity, bool kupo = false)
    {
        var color = kupo ? KupoColor : RarityColor(rarity);
        var text = Loc.T("adv.rarity." + rarity) + (kupo ? " · " + Loc.T("kgear.tag") : string.Empty);
        var pad = new Vector2(7 * S, 1.5f * S);
        var size = ImGui.CalcTextSize(text) + (pad * 2);
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(size);
        var dl = ImGui.GetWindowDrawList();
        var col = Vg.Col(color);
        var round = Classic ? 3 * S : size.Y / 2;
        dl.AddRectFilled(pos, pos + size, Vg.Col(20, 14, 18, 150), round);
        dl.AddRectFilled(pos, pos + size, Vg.WithAlpha(col, 0.2f), round);
        dl.AddRect(pos, pos + size, Vg.WithAlpha(col, 0.75f), round, ImDrawFlags.None, 1.1f * S);
        dl.AddText(pos + pad, col, text);
    }

    /// <summary>Ataque, magia, defensa... sin partir ningún dato por la mitad si no cabe la línea.</summary>
    private static void StatsLine(GearItem g, string? before = null)
        => DotLine(0, Loc.T("adv.stats_line", g.Atk, g.Mag, g.Def, g.Hp, g.Luck).Split(" · ").Prepend(before ?? string.Empty).Select(s => new DotPart(s, Dim)).ToArray());

    private static string Capital(string s) => s.Length == 0 ? s : char.ToUpper(s[0], System.Globalization.CultureInfo.CurrentCulture) + s[1..];

    // ---------------- Tesoros y semillas ----------------

    private void TreasureGroup(string id, string title, FontAwesomeIcon icon, List<TreasureDef> list)
    {
        if (list.Count == 0 || !Fold(id, title, icon, list.Sum(t => Adv.TreasureCount(t.Id)).ToString()))
            return;
        using var grid = Cards("##" + id, 285);
        if (!grid.Open)
            return;
        foreach (var t in list)
            TreasureCard(grid, t);
    }

    private void TreasureCard(CardGrid grid, TreasureDef t)
    {
        using var id = ImRaii.PushId(t.Id);
        var n = Adv.TreasureCount(t.Id);
        var (eatLabel, one, all) = (Loc.T("adv.eat"), Loc.T("adv.sell_one", t.Price), Loc.T("adv.sell_all", n, t.Price * n));
        using var card = grid.Next();
        card.Body(
            54 * S,
            SideWidth(eatLabel, one, n > 1 ? all : one),
            () =>
            {
                var pos = ItemFrame(54 * S, RarityColor(t.Rarity), t.Rarity == Rarity.Epic);
                TreasurePainter.Draw(new Vg(ImGui.GetWindowDrawList(), pos + new Vector2(27 * S), 1.36f * S), t.Id, Time);
            },
            () =>
            {
                ImGui.TextColored(RarityColor(t.Rarity), $"{Loc.T("adv.tr." + t.Id)} x{n}");
                RarityChip(t.Rarity);
                ImGui.TextColored(Dim, Capital(Loc.T("adv.place." + t.Place)));
                ImGui.TextColored(Dim, Loc.T("adv.price_each", t.Price));
                if (t.Eat is { } eat)
                {
                    var (eh, ej, el, ev, ehours) = AdventureSim.EatValues(t);
                    ImGui.TextColored(BonusColor, Loc.T("adv.eat_tip", (int)eh, (int)ej, (int)el, (int)ehours, EffectText(eat, ev)));
                }
            },
            () =>
            {
                if (t.Eat != null && SideButton(eatLabel, gold: true))
                {
                    if (Adv.EatTreasure(t.Id) is { } why)
                    {
                        message = Loc.T(why, Sim.Pet.Name);
                    }
                    else
                    {
                        message = Loc.T("adv.eat_ok", Sim.Pet.Name, Loc.T("adv.tr." + t.Id));
                        Service.Speech.Say("adv_eat", Sim.Pet, Service.Now);
                        Service.Sounds.Play(Game.SoundCue.Coin);
                    }

                    messageUntil = DateTime.UtcNow.AddSeconds(4);
                }

                if (SideButton(one))
                    SoldMessage(Adv.SellTreasure(t.Id, 1));
                if (n > 1 && SideButton(all))
                    SoldMessage(Adv.SellTreasure(t.Id, n));
            });
    }

    /// <summary>Semillas raras de aventura, para venderlas (son caras) o plantarlas en el huerto.</summary>
    private void RareSeedsSection()
    {
        var rare = GardenCatalog.Crops.Where(c => c.Rare && Adv.SeedCount(c.Id) > 0).ToList();
        if (rare.Count == 0)
        {
            Section(Loc.T("adv.seeds"), FontAwesomeIcon.Seedling);
            ImGui.TextColored(Dim, Loc.T("adv.no_seeds"));
            return;
        }

        if (!Fold("bag.seeds", Loc.T("adv.seeds"), FontAwesomeIcon.Seedling, rare.Sum(c => Adv.SeedCount(c.Id)).ToString()))
            return;
        ImGui.TextColored(Dim, Loc.T("adv.seeds_hint"));
        using var grid = Cards("##bagseeds", 285);
        if (!grid.Open)
            return;
        foreach (var c in rare)
        {
            using var id = ImRaii.PushId("seed" + c.Id);
            var sell = Loc.T("adv.sell_one", c.SeedPrice);
            using var card = grid.Next();
            card.Body(
                54 * S,
                SideWidth(sell),
                () =>
                {
                    var pos = ItemFrame(54 * S, EpicColor, true);
                    GardenPainter.SeedPacket(new Vg(ImGui.GetWindowDrawList(), pos + new Vector2(27 * S), 1.3f * S), c.Id, Time);
                },
                () =>
                {
                    ImGui.TextColored(EpicColor, $"{Loc.T(c.NameKey)} x{Adv.SeedCount(c.Id)}");
                    if (c.Buff is { } b)
                        ImGui.TextColored(Dim, Loc.T("adv.seed_tip", EffectText(b, AdventureSim.CropBuffValue(b, CropQuality.Normal)), (int)AdventureSim.CropBuffHours, (int)c.GrowHours));
                },
                () =>
                {
                    if (SideButton(sell))
                        SoldMessage(Adv.SellSeed(c.Id));
                });
        }
    }
}
