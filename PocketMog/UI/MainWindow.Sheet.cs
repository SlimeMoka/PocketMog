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

/// <summary>Aventura → Ficha: las cinco clases, sus estadísticas, el equipo puesto y las habilidades de combate.</summary>
public sealed partial class MainWindow
{
    private static readonly Vector4 SpecColor = new(0.78f, 0.67f, 1f, 1);

    private void AdventureSheet()
    {
        var role = Adv.Data.Role;
        Section(Loc.T("adv.roles"), FontAwesomeIcon.UserShield);
        RoleCards();
        if (Adv.Away)
            ImGui.TextColored(Dim, Loc.T("adv.role_locked"));
        else if (Adv.Data.Tower != null)
            ImGui.TextColored(Dim, Loc.T("adv.role_tower"));
        if (Adv.FormBonus(role) > 0)
            ImGui.TextColored(BonusColor, Loc.T("adv.form_bonus", (int)(Adv.FormBonus(role) * 100), Loc.T("form." + Sim.Pet.Form)));

        ImGui.Spacing();
        Section(Loc.T("adv.stats"), FontAwesomeIcon.ChartBar);
        StatTiles();

        // Especialización del rol actual y lo que le da.
        if (SkillCatalog.Spec(Adv.Spec(role)) is { } sp)
        {
            ImGui.TextColored(SpecColor, Loc.T("adv.spec_line", Loc.T("adv.spec." + sp.Id)));
            DotLine(0, sp.Passive.Select(p => new DotPart(EffectText(p.Effect, p.Value), Dim)).ToArray());
        }
        else if (Adv.Level() >= SkillCatalog.SpecLevel)
        {
            ImGui.TextColored(Good, Loc.T("adv.spec_none"));
        }

        // Comida de aventura que sigue haciendo efecto.
        foreach (var b in Adv.ActiveBuffs)
            ImGui.TextColored(new Vector4(1f, 0.75f, 0.45f, 1), Loc.T("adv.buff_line", BuffSource(b.Source), EffectText(b.Effect, b.Value), GardenView.GardenTime(Math.Max(0, (b.UntilUtc - Sim.Now).TotalHours))));

        ImGui.Spacing();
        Section(Loc.T("adv.gear"), FontAwesomeIcon.Tshirt);
        WornGear();
        ImGui.Spacing();
        ClassAbilitySection(role);
        ImGui.Spacing();
        ImGui.TextColored(Dim, Loc.T("adv.record", Adv.Data.Count, Adv.Data.Successes));
    }

    /// <summary>Las cinco clases: emblema, nombre, nivel, especialización y experiencia. Pulsar una la elige.</summary>
    private void RoleCards()
    {
        var roles = Enum.GetValues<Role>();
        var avail = ImGui.GetContentRegionAvail().X;
        var gap = 7 * S;
        var perRow = avail >= 5 * 100 * S ? 5 : 3;
        var w = (avail - (gap * (perRow - 1))) / perRow;
        var fs = ImGui.GetFontSize();
        var icon = 50 * S;
        var h = icon + (fs * 3) + (40 * S);
        var dl = ImGui.GetWindowDrawList();
        var free = !Adv.Away && Adv.Data.Tower == null;
        for (var i = 0; i < roles.Length; i++)
        {
            var role = roles[i];

            // La última fila, centrada si no se llena.
            if (i % perRow != 0)
                ImGui.SameLine(0, gap);
            else if (roles.Length - i < perRow)
                ImGui.SetCursorPosX(ImGui.GetCursorPosX() + ((avail - (w * (roles.Length - i)) - (gap * (roles.Length - i - 1))) / 2));
            var pos = ImGui.GetCursorScreenPos();
            var clicked = ImGui.InvisibleButton($"##rolecard{role}", new Vector2(w, h));
            var hovered = ImGui.IsItemHovered();
            var selected = Adv.Data.Role == role;
            var col = RoleColor(role);
            var hot = hovered && free && !selected;
            if (selected)
            {
                for (var g = 3; g > 0; g--)
                    dl.AddRect(pos - new Vector2(g * S), pos + new Vector2(w, h) + new Vector2(g * S), Vg.WithAlpha(col, 0.2f), (8 + g) * S, ImDrawFlags.None, 2 * S);
            }

            Plate(dl, pos, pos + new Vector2(w, h), Vg.Mix(PanelColor, col, selected ? 0.3f : hot ? 0.18f : 0.05f), (uint)role + 51, selected ? Vg.Col(250, 212, 118) : Vg.WithAlpha(col, hot ? 0.9f : 0.4f), selected ? 2.2f : 1.4f, 9, 0.85f, true);
            TreePainter.Emblem(dl, pos + new Vector2((w - icon) / 2, 8 * S), icon, role, col, Time, selected || hot);

            void Line(string text, float y, uint ink, float scale)
            {
                var px = fs * scale;
                var tw = Measure(text, px).X;
                if (tw > w - (10 * S))
                {
                    px *= (w - (10 * S)) / tw;
                    tw = w - (10 * S);
                }

                Write(dl, text, px, new Vector2(pos.X + ((w - tw) / 2), y + (((fs * scale) - px) / 2)), ink);
            }

            var lv = Adv.Level(role);
            var xp = Adv.Data.Xp.GetValueOrDefault(role);
            var (from, to) = (AdventureCatalog.XpFor(lv), AdventureCatalog.XpFor(lv + 1));
            var top = lv >= AdventureCatalog.MaxLevel;
            var name = Loc.T("adv.role." + role);
            var level = Loc.T("adv.level", lv);
            var spec = Adv.Spec(role);
            var y0 = pos.Y + icon + (13 * S);
            Line(name, y0, selected ? Vg.Col(255, 246, 220) : Vg.Col(228, 216, 198), 1.05f);
            Line(level, y0 + (fs * 1.1f), Vg.Col(246, 210, 110), 0.95f);
            if (spec != null)
                Line(Loc.T("adv.spec." + spec), y0 + (fs * 2.1f), Vg.Col(200, 172, 255), 0.9f);
            else if (lv >= SkillCatalog.SpecLevel)
                Line(Loc.T("adv.spec_pick"), y0 + (fs * 2.1f), Vg.Col(150, 224, 140), 0.9f);
            NeedPainter.Tube(dl, new Vector2(pos.X + (9 * S), pos.Y + h - (16 * S)), new Vector2(pos.X + w - (9 * S), pos.Y + h - (7 * S)), col, top ? 1 : Math.Clamp((float)(xp - from) / Math.Max(1, to - from), 0, 1), 0, Time, i + 40);
            if (hovered)
            {
                WrapTip($"{name} · {level}{(spec != null ? " · " + Loc.T("adv.spec." + spec) : string.Empty)}\n{Loc.T("adv.role_tip." + role)}\n{(top ? Loc.T("adv.xp_max") : Loc.T("adv.xp_tip", xp - from, to - from))}{(free ? string.Empty : "\n\n" + Loc.T(Adv.Away ? "adv.role_locked" : "adv.role_tower"))}");
                if (free)
                    ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            }

            if (clicked && free)
                Adv.SetRole(role);
        }
    }

    /// <summary>Ataque, magia, defensa, vida, suerte y la fuerza total, cada una con su dibujo.</summary>
    private void StatTiles()
    {
        var s = Adv.Stats();
        var stats = new (string Key, string Value, uint Color, Action<Vg> Draw)[]
        {
            ("atk", $"{s.Atk}", Vg.Col(240, 116, 104), v => AbilityPainter.Sword(v.At(Vector2.Zero, 0.7f, 0.86f), Vg.Col(220, 228, 242))),
            ("mag", $"{s.Mag}", Vg.Col(176, 128, 244), v => AbilityPainter.Star(v.At(Vector2.Zero, MathF.Sin(Time) * 0.15f), 14, Vg.Col(255, 222, 116))),
            ("def", $"{s.Def}", Vg.Col(108, 158, 240), v => AbilityPainter.Shield(v.At(Vector2.Zero, 0, 0.86f), Vg.Col(108, 164, 240))),
            ("hp", $"{s.Hp}", Vg.Col(240, 120, 150), v =>
            {
                v.Heart(0, 1, 16.4f, MogPainter.Line);
                v.Heart(0, 1, 13.6f, Vg.Col(240, 92, 120));
                v.Circle(-5, -4, 2.6f, Vg.Col(255, 230, 236));
            }),
            ("luck", $"{s.Luck}", Vg.Col(122, 210, 126), v => AbilityPainter.Clover(v.At(Vector2.Zero, 0, 1.05f), Time)),
            ("power", $"{(int)s.Power}", Vg.Col(246, 200, 96), v => AbilityPainter.Fist(v.At(Vector2.Zero, 0, 0.95f), Vg.Col(240, 150, 96))),
        };
        var avail = ImGui.GetContentRegionAvail().X;
        var gap = 6 * S;
        var cols = avail >= 6 * 104 * S ? 6 : avail >= 3 * 104 * S ? 3 : 2;
        var w = (avail - (gap * (cols - 1))) / cols;
        var fs = ImGui.GetFontSize();
        var h = 46 * S;
        var dl = ImGui.GetWindowDrawList();
        for (var i = 0; i < stats.Length; i++)
        {
            if (i % cols != 0)
                ImGui.SameLine(0, gap);
            var (key, value, col, draw) = stats[i];
            var pos = ImGui.GetCursorScreenPos();
            ImGui.Dummy(new Vector2(w, h));
            if (ImGui.IsItemHovered())
                WrapTip(Loc.T("adv.stat." + key) + ": " + value + "\n" + Loc.T(key == "power" ? "adv.power_tip" : "adv.stat_tip." + key));
            var gold = key == "power";
            Plate(dl, pos, pos + new Vector2(w, h), Vg.Mix(PanelColor, col, 0.12f), (uint)i + 61, gold ? Vg.Col(250, 212, 118) : Vg.WithAlpha(col, 0.6f), gold ? 1.9f : 1.3f, 8, 0.8f);
            var size = h - (10 * S);
            var ip = pos + new Vector2(5 * S);
            AbilityPainter.Tile(dl, ip, size, col, Vg.Col(206, 176, 126));
            draw(new Vg(dl, ip + new Vector2(size / 2), size / 44));
            var x = ip.X + size + (7 * S);
            var room = pos.X + w - (5 * S) - x;
            var name = Loc.T("adv.stat." + key);
            dl.AddText(ImGui.GetFont(), fs * Math.Clamp(room / Math.Max(1, ImGui.CalcTextSize(name).X), 0.68f, 0.9f), new Vector2(x, pos.Y + (5 * S)), Vg.Col(212, 198, 180), name);
            WriteOutlined(dl, value, fs * 1.2f, new Vector2(x, pos.Y + (4 * S) + (fs * 0.95f)), gold ? Vg.Col(255, 222, 130) : Vg.Col(255, 250, 238), Vg.Col(30, 18, 20, 190), S);
        }
    }

    /// <summary>El moogle con lo que lleva puesto y, al lado (o debajo si no cabe), una tarjeta por pieza.</summary>
    private void WornGear()
    {
        var avail = ImGui.GetContentRegionAvail().X;
        GearPreview();
        var side = avail - (118 * S) > 230 * S;
        if (side)
            ImGui.SameLine(0, 8 * S);
        ImGui.BeginGroup();
        var w = side ? avail - (118 * S) : avail;
        var h = 46 * S;
        var dl = ImGui.GetWindowDrawList();
        var line = ImGui.GetTextLineHeight();
        var off = Loc.T("adv.unequip");
        var bw = ImGui.CalcTextSize(off).X + (14 * S);
        foreach (var slot in Enum.GetValues<GearSlot>())
        {
            var g = Adv.Equipped(slot);
            var wrong = g is { Role: { } r } && r != Adv.Data.Role;
            var pos = ImGui.GetCursorScreenPos();
            Plate(dl, pos, pos + new Vector2(w, h), PanelColor, (uint)slot + 71, g == null ? Vg.Col(150, 140, 130, 80) : ImGui.ColorConvertFloat4ToU32(GearColor(g) with { W = 0.7f }), 1.3f, 8, 0.8f);
            ImGui.SetCursorScreenPos(pos + new Vector2(5 * S));
            GearIcon(g, slot, h - (10 * S));
            var over = g != null && ImGui.IsMouseHoveringRect(pos, pos + new Vector2(w - bw - (10 * S), h)) && ImGui.IsWindowHovered();
            var x = pos.X + h + (4 * S);
            var room = pos.X + w - (g == null ? 6 * S : bw + (14 * S)) - x;
            dl.PushClipRect(new Vector2(x, pos.Y), new Vector2(x + room, pos.Y + h), true);
            dl.AddText(new Vector2(x, pos.Y + (4 * S)), wrong ? Vg.Col(255, 150, 130) : Vg.Col(204, 190, 172), wrong ? Loc.T("adv.wrong_role") : Loc.T("adv.slot." + slot));
            var name = g == null ? Loc.T("adv.empty_slot") : GearName(g);
            dl.AddText(ImGui.GetFont(), ImGui.GetFontSize() * Math.Clamp(room / Math.Max(1, ImGui.CalcTextSize(name).X), 0.74f, 1), new Vector2(x, pos.Y + (7 * S) + line), g == null ? Vg.Col(170, 162, 154) : ImGui.ColorConvertFloat4ToU32(GearColor(g)), name);
            dl.PopClipRect();
            if (over)
                WrapTip(GearTip(g!));
            if (g != null)
            {
                ImGui.SetCursorScreenPos(new Vector2(pos.X + w - bw - (7 * S), pos.Y + ((h - ImGui.GetFrameHeight()) / 2)));
                using (ImRaii.Disabled(Adv.Away))
                {
                    if (UiKit.Button(off + "##un" + slot, new Vector2(bw, ImGui.GetFrameHeight())))
                        Adv.Unequip(slot);
                }
            }

            ImGui.SetCursorScreenPos(pos);
            ImGui.Dummy(new Vector2(w, h));
        }

        ImGui.EndGroup();
    }
}
