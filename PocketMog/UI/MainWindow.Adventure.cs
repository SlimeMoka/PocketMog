using System.Collections.Generic;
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

/// <summary>La pestaña Aventura: salir de viaje, ver cómo va, la ficha del moogle y su bolsa.</summary>
public sealed partial class MainWindow
{
    private static readonly Vector4 RareColor = new(0.45f, 0.7f, 1f, 1f);
    private static readonly Vector4 EpicColor = new(0.8f, 0.55f, 1f, 1f);

    private int advSub;
    private string advPlace = "meadow";
    private int advHours = 1;

    /// <summary>Pieza de la Bolsa sobre la que está el ratón: el moogle de la vista previa se la prueba.</summary>
    private GearItem? gearTry;
    private GearItem? gearTryNext;

    /// <summary>Se ha pulsado «Hacerle volver» y falta confirmarlo.</summary>
    private bool recallAsk;

    private AdventureSim Adv => Sim.Adventure;

    private static Vector4 RarityColor(Rarity r) => r switch { Rarity.Epic => EpicColor, Rarity.Rare => RareColor, _ => new Vector4(0.92f, 0.92f, 0.92f, 1) };

    private static Vector4 GearColor(GearItem g) => g.Kupo != null ? KupoColor : RarityColor(g.Rarity);

    private static FontAwesomeIcon RoleIcon(Role r) => r switch
    {
        Role.Tank => FontAwesomeIcon.ShieldAlt,
        Role.Healer => FontAwesomeIcon.HandHoldingHeart,
        Role.Melee => FontAwesomeIcon.FistRaised,
        Role.Ranged => FontAwesomeIcon.Crosshairs,
        _ => FontAwesomeIcon.HatWizard,
    };

    private void DrawAdventure()
    {
        Adv.EnsureStarter();

        // En mitad de un combate de la torre solo se ven las órdenes: nada que pulsar por error.
        if (towerFight != null)
        {
            advSub = TowerSub;
            TowerOrders();
            return;
        }

        if (Adv.HasNews && Adv.Data.Last is { } last)
            AdventureResultBox(last);

        var sub = new (FontAwesomeIcon, string)[]
        {
            (FontAwesomeIcon.Compass, Loc.T(Adv.Away ? "adv.sub_trip" : "adv.sub_go")),
            (FontAwesomeIcon.IdCard, Loc.T("adv.sub_sheet")),
            (FontAwesomeIcon.ProjectDiagram, Loc.T("adv.sub_skills")),
            (FontAwesomeIcon.Briefcase, Loc.T("adv.sub_bag")),
            (FontAwesomeIcon.Paw, Loc.T(Adv.AnyBestiaryToClaim ? "adv.sub_bestiary_new" : "adv.sub_bestiary")),
            (FontAwesomeIcon.Dungeon, Loc.T(Adv.Data.Tower != null ? "tower.sub_on" : "tower.sub")),
            (FontAwesomeIcon.History, Loc.T("adv.sub_history")),
        };
        advSub = PillTabs("advtabs", sub, advSub, tips: Hints("adventure", sub.Length));
        ImGui.Spacing();
        switch (advSub)
        {
            case 0:
                if (Adv.Away)
                    AdventureProgress();
                else
                    AdventureDeparture();
                break;
            case 1:
                AdventureSheet();
                break;
            case 2:
                AdventureSkills();
                break;
            case 3:
                AdventureBag();
                break;
            case 4:
                AdventureBestiary();
                break;
            case TowerSub:
                AdventureTower();
                break;
            default:
                AdventureHistory();
                break;
        }
    }

    // ---------------- Ficha ----------------

    private static uint RoleColor(Role r) => r switch
    {
        Role.Tank => Vg.Col(110, 160, 240),
        Role.Healer => Vg.Col(120, 220, 150),
        Role.Melee => Vg.Col(240, 120, 110),
        Role.Ranged => Vg.Col(240, 190, 90),
        _ => Vg.Col(190, 140, 250),
    };

    /// <summary>El moogle con el equipo puesto, en un recuadro (así ves cómo le queda antes de salir).</summary>
    private void GearPreview(GearItem? tryOn = null)
    {
        var size = new Vector2(110 * S, 150 * S);
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(size);
        var dl = ImGui.GetWindowDrawList();
        var max = pos + size;
        var col = RoleColor(Adv.Data.Role);
        Slot(dl, pos, max, false, 8);
        dl.AddRectFilled(pos, max, Vg.WithAlpha(col, 0.12f), 8 * S);
        dl.AddRect(pos, max, Vg.WithAlpha(col, 0.6f), 8 * S);
        dl.PushClipRect(pos, max, true);
        var t = Time;
        var pose = MogPose.Neutral;
        pose.LookX = 1;
        pose.Bob = MathF.Sin(t * 2) * 1.5f;
        pose.Wing = MathF.Sin(t * 3) * 0.2f;
        var feet = new Vector2(pos.X + (size.X / 2), max.Y - (12 * S));
        var scale = 1.05f * S * (Sim.Pet.Stage == Stage.Adult ? 1f : 1.1f);
        new Vg(dl, feet, scale).Ellipse(0, 0, 30, 5, Vg.Col(0, 0, 0, 50));
        // Con una pieza «en prueba», se ve puesta en lugar de la que lleva (un arma enseña el arma de su rol).
        var look = AdventureView.Dressed(Sim, plugin.Service.Look());
        var role = Adv.Data.Role;
        if (tryOn != null)
        {
            look = tryOn.Slot switch
            {
                GearSlot.Head => look with { AdvHead = (tryOn.Base, tryOn.Rarity) },
                GearSlot.Body => look with { AdvBody = (tryOn.Base, tryOn.Rarity) },
                _ => look,
            };
            if (tryOn.Role is { } r)
                role = r;
        }

        MogPainter.Draw(new Vg(dl, feet, scale), look, pose, t);
        var weapon = tryOn is { Slot: GearSlot.Weapon } ? tryOn : AdventureView.WeaponOf(Adv, role);
        AdventureView.HeldItem(new Vg(dl, feet, scale), role, Adv.Spec(role), pose, look, weapon?.Base, weapon?.Rarity ?? Rarity.Common, t);
        dl.PopClipRect();

        var label = tryOn != null ? Loc.T("adv.trying") : Loc.T("adv.wearing");
        var ls = ImGui.CalcTextSize(label) * 0.85f;
        dl.AddText(ImGui.GetFont(), ImGui.GetFontSize() * 0.85f, new Vector2(pos.X + ((size.X - ls.X) / 2), pos.Y + (4 * S)), tryOn != null ? Vg.Col(246, 210, 110) : Vg.Col(200, 200, 210), label);
    }

    private void SoldMessage(int nuts)
    {
        if (nuts <= 0)
            return;
        message = Loc.T("adv.sold", nuts);
        messageUntil = DateTime.UtcNow.AddSeconds(4);
        plugin.Service.Sounds.Play(Game.SoundCue.Buy);
    }

    private static string GearName(GearItem g) => $"{BaseName(g)} +{g.Level}";

    /// <summary>Nombre de la pieza: las del Bazar Kupo tienen el suyo.</summary>
    private static string BaseName(GearItem g) => g.Kupo != null ? Loc.T("kgear." + g.Kupo) : Loc.T("gear." + g.Base);

    private static string GearTip(GearItem g)
    {
        var tip = $"{BaseName(g)} · {(g.Kupo != null ? Loc.T("kgear.tag") : Loc.T("adv.rarity." + g.Rarity))} · {Loc.T("adv.level", g.Level)}\n{Loc.T("adv.slot." + g.Slot)}";
        if (g.Role is { } r)
            tip += " · " + Loc.T("adv.only_role", Loc.T("adv.role." + r));
        tip += "\n" + Loc.T("adv.stats_line", g.Atk, g.Mag, g.Def, g.Hp, g.Luck);
        if (BazaarGearCatalog.Get(g.Kupo) is { } kd)
        {
            tip += "\n" + Loc.T("kgear.perk");
            foreach (var (effect, value) in kd.Perks)
                tip += "\n  · " + EffectText(effect, value);
            tip += "\n" + Loc.T("kgear.grows");
        }

        return tip;
    }
}
