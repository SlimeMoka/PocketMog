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

/// <summary>Huerto → Habilidades: el nivel de granjero y el árbol de habilidades (tres ramas, hay que elegir).</summary>
public sealed partial class MainWindow
{
    private bool confirmSkillReset;

    private static readonly SkillBranch[] Branches = { SkillBranch.Green, SkillBranch.Trade, SkillBranch.Stamina, SkillBranch.Guard };

    private static uint BranchColor(SkillBranch b, int alpha = 255) => b switch
    {
        SkillBranch.Green => Vg.Col(110, 205, 95, alpha),
        SkillBranch.Trade => Vg.Col(245, 195, 70, alpha),
        SkillBranch.Guard => Vg.Col(225, 120, 200, alpha),
        _ => Vg.Col(100, 170, 250, alpha),
    };

    /// <summary>Etiqueta de la pestañita: con los puntos libres, para que se vea que hay algo que gastar.</summary>
    private string SkillsTabLabel()
    {
        var free = GardenSkills.PointsFree(Garden.Data);
        return free > 0 ? Loc.T("skills.tab_points", free) : Loc.T("skills.tab");
    }

    private void DrawSkills()
    {
        var data = Garden.Data;
        var level = Garden.FarmLevel;
        var from = GardenSkills.XpFor(level);
        var to = GardenSkills.XpFor(level + 1);
        var max = level >= GardenSkills.MaxLevel;
        var frac = max ? 1f : (float)((data.FarmXp - from) / Math.Max(1, to - from));
        var label = max ? Loc.T("skills.level_max", level) : Loc.T("skills.level", level, (int)(data.FarmXp - from), (int)(to - from));
        var free = GardenSkills.PointsFree(data);
        using (var card = Card("farmlevel", free > 0))
        {
            if (card.Visible)
            {
                var size = 54 * S;
                var pos = ImGui.GetCursorScreenPos();
                ImGui.Dummy(new Vector2(size));
                var dl = ImGui.GetWindowDrawList();
                AbilityPainter.Tile(dl, pos, size, Vg.Col(120, 190, 96), Vg.Col(246, 206, 108));
                GardenPainter.WateringCan(new Vg(dl, pos + new Vector2(size * 0.57f, size * 0.52f), size / 52), -0.12f);
                ImGui.SameLine(0, 10 * S);
                ImGui.BeginGroup();
                var w = card.Inner - size - (10 * S);
                using (ImRaii.TextWrapPos(ImGui.GetCursorPosX() + w))
                {
                    ImGui.TextColored(Gold, label);
                    Bars.Progress(frac, new Vector2(w, 9 * S), Vg.Col(150, 210, 110), max ? null : Loc.T("bar.xp", (int)(data.FarmXp - from), (int)(to - from)));
                    if (ImGui.IsItemHovered())
                        UiKit.WrapTip(Loc.T("skills.xp_tip"));
                    ImGui.TextColored(free > 0 ? Good : Dim, Loc.T("skills.points", free, GardenSkills.PointsEarned(data)));
                }

                ImGui.EndGroup();
            }
        }

        ImGui.Spacing();

        DrawSkillTree(data);
        using (ImRaii.Disabled(data.Skills.Count == 0))
        {
            var text = confirmSkillReset ? Loc.T("skills.reset_confirm") : Loc.T("skills.reset", GardenSkills.ResetPrice);
            if (IconButton(FontAwesomeIcon.Undo, text + "##skillreset"))
            {
                if (!confirmSkillReset)
                {
                    confirmSkillReset = true;
                }
                else
                {
                    confirmSkillReset = false;
                    var r = Garden.ResetSkills();
                    message = r == SkillResult.Ok ? Loc.T("skills.reset_done") : Loc.T("skills.res." + r);
                    messageUntil = DateTime.UtcNow.AddSeconds(4);
                }
            }
        }

        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            UiKit.WrapTip(Loc.T("skills.reset_tip"));
        if (confirmSkillReset && !ImGui.IsItemHovered() && ImGui.IsMouseClicked(ImGuiMouseButton.Left))
            confirmSkillReset = false;
    }

    private void DrawSkillTree(GardenData data)
    {
        // Las cuatro ramas en fila si hay mucho sitio; si no, de dos en dos (así el texto tiene sitio); muy estrecha, una debajo de otra.
        var avail = ImGui.GetContentRegionAvail().X;
        if (avail >= 4 * 230 * S)
        {
            DrawSkillRow(data, Branches, avail);
        }
        else if (avail >= 2 * 200 * S)
        {
            DrawSkillRow(data, Branches[..2], avail);
            ImGui.Spacing();
            DrawSkillRow(data, Branches[2..], avail);
        }
        else
        {
            foreach (var branch in Branches)
            {
                DrawSkillRow(data, new[] { branch }, avail);
                ImGui.Spacing();
            }
        }
    }

    /// <summary>Unas cuantas ramas lado a lado, cada una en su tablón. Cada piso es tan alto como el texto más largo de ese piso.</summary>
    private void DrawSkillRow(GardenData data, SkillBranch[] branches, float avail)
    {
        var dl = ImGui.GetWindowDrawList();
        var gap = 8 * S;
        var colW = (avail - (gap * (branches.Length - 1))) / branches.Length;
        var pad = 11 * S;
        var icon = 46 * S;
        var fs = ImGui.GetFontSize();
        var lineH = ImGui.GetTextLineHeight();
        var chain = 15 * S;
        var textW = Math.Max(60 * S, colW - (pad * 2) - icon - (9 * S));
        var origin = ImGui.GetCursorScreenPos();

        // Textos de cada piso, ya partidos en líneas, para saber lo que mide todo antes de dibujar.
        var tiers = Enumerable.Range(1, GardenSkills.Tiers).Select(tier => branches.Select(b =>
        {
            var skill = GardenSkills.Branch(b).First(s => s.Tier == tier);
            var owned = data.Skills.Contains(skill.Id);
            var sub = owned ? Loc.T("skills.owned") : Loc.T(skill.Cost == 1 ? "skills.cost1" : "skills.cost", skill.Cost);
            if (skill.Capstone && !owned)
                sub += " · " + Loc.T("skills.final");
            return (Skill: skill, Owned: owned, Name: WrapLines(Loc.T(skill.NameKey), textW), Desc: WrapLines(Loc.T(skill.DescKey), textW), Sub: WrapLines(sub, textW));
        }).ToArray()).ToArray();
        var rowH = tiers.Select(cells => Math.Max(icon, cells.Max(c => (c.Name.Count + c.Desc.Count + c.Sub.Count) * lineH))).ToArray();
        var subs = branches.Select(b => WrapLines(Loc.T("skills.branch." + b + ".sub"), colW - (40 * S))).ToArray();
        var head = (fs * 1.2f) + (subs.Max(s => s.Count) * lineH * 0.92f) + (24 * S);
        var rowY = new float[tiers.Length + 1];
        rowY[0] = origin.Y + head + (12 * S);
        for (var i = 0; i < tiers.Length; i++)
            rowY[i + 1] = rowY[i] + rowH[i] + chain;
        var bottom = rowY[^1] - chain + pad;

        for (var b = 0; b < branches.Length; b++)
        {
            var x = origin.X + (b * (colW + gap));
            var col = BranchColor(branches[b]);
            var mid = x + (colW / 2);

            // Tablón, estandarte y título.
            Plate(dl, new Vector2(x, origin.Y), new Vector2(x + colW, bottom), Vg.Mix(PanelColor, col, 0.07f), (uint)branches[b] + 61, Vg.WithAlpha(col, 0.55f), 1.5f, 9, 0.8f, true);
            TreePainter.Banner(dl, new Vector2(x + (12 * S), origin.Y + (9 * S)), new Vector2(x + colW - (12 * S), origin.Y + head + (2 * S)), Vg.Darken(col, 0.45f), S);
            var title = Loc.T("skills.branch." + branches[b]);
            var px = Math.Min(fs * 1.15f, fs * 1.15f * (colW - (34 * S)) / Math.Max(1, Measure(title, fs * 1.15f).X));
            WriteOutlined(dl, title, px, new Vector2(mid - (Measure(title, px).X / 2), origin.Y + (15 * S)), Vg.Col(255, 244, 214), Vg.Col(40, 22, 26, 210), 1.1f * S);
            var y = origin.Y + (17 * S) + (fs * 1.15f);
            foreach (var l in subs[b])
            {
                Write(dl, l, fs * 0.92f, new Vector2(mid - (Measure(l, fs * 0.92f).X / 2), y), Vg.Col(246, 230, 200));
                y += lineH * 0.92f;
            }

            for (var i = 0; i < tiers.Length; i++)
            {
                var (skill, owned, name, desc, sub) = tiers[i][b];
                var state = GardenSkills.Check(data, skill.Id);
                var can = state == SkillResult.Ok;
                var pos = new Vector2(x + pad, rowY[i] + ((rowH[i] - icon) / 2));
                var center = pos + new Vector2(icon / 2);
                if (i + 1 < tiers.Length)
                {
                    var next = rowY[i + 1] + ((rowH[i + 1] - icon) / 2);
                    TreePainter.Chain(dl, new Vector2(center.X, pos.Y + icon + (3 * S)), new Vector2(center.X, next - (3 * S)), S, col, owned, Time, b + i);
                }

                // Zona de clic: el icono y el texto.
                ImGui.SetCursorScreenPos(new Vector2(x + (4 * S), rowY[i] - (3 * S)));
                if (ImGui.InvisibleButton("##skill" + skill.Id, new Vector2(colW - (8 * S), rowH[i] + (6 * S))))
                    TryLearn(skill);
                var hovered = ImGui.IsItemHovered();
                if (hovered)
                {
                    if (can)
                        ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
                    dl.AddRectFilled(ImGui.GetItemRectMin(), ImGui.GetItemRectMax(), Vg.Col(255, 240, 210, 20), 7 * S);
                    SkillTooltip(skill, owned, state);
                }

                DrawSkillNode(dl, pos, icon, skill, col, owned, can);

                var nameCol = owned ? Vg.Lighten(col, 0.25f) : can ? Vg.Col(255, 248, 232) : Vg.Col(188, 176, 166);
                var subCol = owned ? Vg.Col(150, 230, 140) : can ? Vg.Col(255, 214, 120) : Vg.Col(176, 166, 158);
                var textX = pos.X + icon + (9 * S);
                var ty = rowY[i] + ((rowH[i] - ((name.Count + desc.Count + sub.Count) * lineH)) / 2);
                foreach (var (lines, color) in new[] { (name, nameCol), (desc, owned || can ? Vg.Col(224, 214, 200) : Vg.Col(186, 178, 172)), (sub, subCol) })
                {
                    foreach (var l in lines)
                    {
                        dl.AddText(new Vector2(textX, ty), color, l);
                        ty += lineH;
                    }
                }
            }
        }

        ImGui.SetCursorScreenPos(origin);
        ImGui.Dummy(new Vector2(avail, bottom - origin.Y + (3 * S)));
    }

    /// <summary>Parte un texto en líneas que quepan en <paramref name="width"/> píxeles (por palabras).</summary>
    private static System.Collections.Generic.List<string> WrapLines(string text, float width)
    {
        var lines = new System.Collections.Generic.List<string>();
        var current = string.Empty;
        foreach (var part in text.Replace(" %", "\u0001%").Split(' '))
        {
            // «25 %» no se separa en dos líneas.
            var word = part.Replace('\u0001', ' ');
            var test = current.Length == 0 ? word : current + " " + word;
            if (current.Length > 0 && ImGui.CalcTextSize(test).X > width)
            {
                lines.Add(current);
                current = word;
            }
            else
            {
                current = test;
            }
        }

        if (current.Length > 0)
            lines.Add(current);
        return lines;
    }

    /// <summary>El icono de la habilidad: con marco si la tienes, latiendo en verde si puedes aprenderla y con candado si aún no.</summary>
    private void DrawSkillNode(ImDrawListPtr dl, Vector2 pos, float size, SkillDef skill, uint col, bool owned, bool can)
    {
        var end = pos + new Vector2(size);
        var round = size * 0.21f;
        if (can)
        {
            var k = 0.5f + (0.5f * MathF.Sin(Time * 3.6f));
            for (var g = 4; g > 0; g--)
                dl.AddRect(pos - new Vector2(g * 1.3f * S), end + new Vector2(g * 1.3f * S), Vg.Col(150, 240, 130, (int)(34 + (56 * k))), round + (g * S), ImDrawFlags.None, 1.8f * S);
        }

        if (owned)
            dl.AddRectFilled(pos - new Vector2(3 * S), end + new Vector2(3 * S), skill.Capstone ? Vg.Col(250, 208, 104) : Vg.WithAlpha(col, 0.9f), round + (3 * S));
        FarmPainter.Icon(dl, pos, size, skill, col, Time, owned || can);

        // Lo que cuesta, en una moneda arriba a la derecha.
        if (owned)
            return;
        var c = new Vector2(end.X - (2 * S), pos.Y + (2 * S));
        dl.AddCircleFilled(c, 9 * S, Vg.Col(60, 34, 34), 20);
        dl.AddCircleFilled(c, 7.6f * S, can ? Vg.Col(255, 212, 96) : Vg.Col(150, 138, 132), 20);
        var cost = skill.Cost.ToString();
        var px = ImGui.GetFontSize() * 0.86f;
        Write(dl, cost, px, c - (Measure(cost, px) / 2), Vg.Col(58, 34, 26));
    }

    private void SkillTooltip(SkillDef skill, bool owned, SkillResult state)
    {
        ImGui.BeginTooltip();
        ImGui.PushTextWrapPos(300 * S);
        using (ImRaii.PushColor(ImGuiCol.Text, ImGui.ColorConvertU32ToFloat4(BranchColor(skill.Branch))))
            ImGui.TextUnformatted(Loc.T(skill.NameKey));
        ImGui.TextColored(Dim, Loc.T("skills.tier", Loc.T("skills.branch." + skill.Branch), skill.Tier));
        UiKit.Line();
        ImGui.TextWrapped(Loc.T(skill.DescKey));
        if (skill.Capstone)
            ImGui.TextColored(Gold, Loc.T("skills.final_tip"));
        ImGui.Spacing();
        if (owned)
            ImGui.TextColored(Good, Loc.T("skills.owned"));
        else
            ImGui.TextColored(state == SkillResult.Ok ? Gold : Bad, state == SkillResult.Ok ? Loc.T("skills.click", skill.Cost) : Loc.T("skills.res." + state));
        ImGui.PopTextWrapPos();
        ImGui.EndTooltip();
    }

    private void TryLearn(SkillDef skill)
    {
        var r = Garden.Learn(skill.Id);
        if (r == SkillResult.Owned)
            return;
        message = r == SkillResult.Ok ? Loc.T("skills.learned", Loc.T(skill.NameKey)) : Loc.T("skills.res." + r);
        messageUntil = DateTime.UtcNow.AddSeconds(4);
        if (r == SkillResult.Ok)
            Service.Sounds.Play(Game.SoundCue.Celebrate);
    }
}
