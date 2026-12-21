using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using PocketMog.Localization;
using PocketMog.Pet;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

public sealed partial class MainWindow
{
    /// <summary>Color de las piezas del Bazar Kupo (en la bolsa y en el Bazar).</summary>
    private static readonly Vector4 KupoColor = new(1f, 0.78f, 0.35f, 1f);

    /// <summary>El Bazar Kupo, sección de aventura: piezas con habilidad especial que crecen contigo.</summary>
    private void DrawKupoGearShop()
    {
        using (ImRaii.PushColor(ImGuiCol.Text, Dim))
            ImGui.TextWrapped(Loc.T("kgear.intro"));
        ImGui.Spacing();

        foreach (var def in BazaarGearCatalog.All)
        {
            using var id = ImRaii.PushId("kg" + def.Id);
            var b = def.Base;
            var sample = new GearItem { Base = b.Id, Slot = b.Slot, Role = b.Role, Rarity = Rarity.Rare, Kupo = def.Id };
            BazaarGearCatalog.SetLevel(sample, Adv.KupoLevel(sample));
            KupoPortrait(sample, new Vector2(70 * S, 90 * S));
            ImGui.SameLine();
            ImGui.BeginGroup();
            ImGui.TextColored(KupoColor, Loc.T("kgear." + def.Id));
            var where = Loc.T("adv.slot." + b.Slot) + (b.Role is { } r ? " · " + Loc.T("adv.only_role", Loc.T("adv.role." + r)) : string.Empty);
            ImGui.TextColored(Dim, where);
            ImGui.TextColored(Gold, Loc.T("kgear.perk"));
            foreach (var (effect, value) in def.Perks)
                ImGui.TextColored(BonusColor, "  · " + EffectText(effect, value));
            ImGui.TextColored(Dim, Loc.T("kgear.stats", sample.Level) + "  " + Loc.T("adv.stats_line", sample.Atk, sample.Mag, sample.Def, sample.Hp, sample.Luck));

            if (Adv.HasKupoGear(def.Id))
            {
                ImGui.TextColored(Good, Loc.T("kgear.owned"));
            }
            else
            {
                StampPrice(def.StampPrice);
                ImGui.SameLine();
                using (ImRaii.Disabled(Adv.Away))
                {
                    if (SmallButton(Loc.T("shop.buy")))
                    {
                        var res = Adv.BuyKupoGear(def.Id);
                        if (res == ActionResult.Ok)
                            plugin.Service.Sounds.Play(Game.SoundCue.Buy);
                        message = res switch
                        {
                            ActionResult.Ok => Loc.T("kgear.bought", Loc.T("kgear." + def.Id)),
                            ActionResult.Full => Loc.T("kgear.bag_full"),
                            ActionResult.Away => Loc.T("kgear.away", Sim.Pet.Name),
                            _ => Loc.T("res." + res, Sim.Pet.Name),
                        };
                        messageUntil = DateTime.UtcNow.AddSeconds(4);
                    }
                }
            }

            ImGui.EndGroup();
            ImGui.Spacing();
        }
    }

    /// <summary>El moogle con la pieza puesta (las armas, en manos del rol que las usa).</summary>
    private void KupoPortrait(GearItem g, Vector2 size)
    {
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(size);
        var dl = ImGui.GetWindowDrawList();
        var max = pos + size;
        dl.AddRectFilled(pos, max, Vg.Col(255, 200, 90, 22), 8 * S);
        dl.AddRect(pos, max, Vg.Col(255, 200, 90, 140), 8 * S, ImDrawFlags.None, 1.2f * S);
        dl.PushClipRect(pos, max, true);
        var t = Time;
        var pose = MogPose.Neutral;
        pose.LookX = 1;
        pose.Bob = MathF.Sin(t * 2) * 1.2f;
        var feet = new Vector2(pos.X + (size.X / 2), max.Y - (8 * S));
        var scale = 0.68f * S;
        var look = AdventureView.Dressed(Sim, plugin.Service.Look());
        look = g.Slot switch
        {
            GearSlot.Head => look with { AdvHead = (g.Base, g.Rarity) },
            GearSlot.Body => look with { AdvBody = (g.Base, g.Rarity) },
            _ => look,
        };
        var role = g.Role ?? Adv.Data.Role;
        MogPainter.Draw(new Vg(dl, feet, scale), look, pose, t);
        var weapon = g.Slot == GearSlot.Weapon ? g : AdventureView.WeaponOf(Adv, role);
        AdventureView.HeldItem(new Vg(dl, feet, scale), role, Adv.Spec(role), pose, look, weapon?.Base, weapon?.Rarity ?? Rarity.Common, t);
        dl.PopClipRect();
    }
}
