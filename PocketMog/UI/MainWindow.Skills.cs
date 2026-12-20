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

    private static FontAwesomeIcon SkillIcon(string id) => id switch
    {
        "g_roots" => FontAwesomeIcon.Seedling,
        "g_soil" => FontAwesomeIcon.Tint,
        "g_healthy" => FontAwesomeIcon.ShieldAlt,
        "g_sunmoon" => FontAwesomeIcon.Sun,
        "g_compost" => FontAwesomeIcon.Leaf,
        "g_nophica" => FontAwesomeIcon.Star,
        "m_haggle" => FontAwesomeIcon.Coins,
        "m_seeds" => FontAwesomeIcon.Tags,
        "m_eye" => FontAwesomeIcon.Eye,
        "m_abundant" => FontAwesomeIcon.ShoppingBasket,
        "m_brand" => FontAwesomeIcon.Award,
        "m_king" => FontAwesomeIcon.Crown,
        "e_hands" => FontAwesomeIcon.HandPaper,
        "e_can" => FontAwesomeIcon.Shower,
        "e_light" => FontAwesomeIcon.Feather,
        "e_learn" => FontAwesomeIcon.BookOpen,
        "e_happy" => FontAwesomeIcon.Smile,
        "p_hammer" => FontAwesomeIcon.Hammer,
        "p_ladybug" => FontAwesomeIcon.Bug,
        "p_worms" => FontAwesomeIcon.Recycle,
        "p_calm" => FontAwesomeIcon.ShieldAlt,
        "p_hunter" => FontAwesomeIcon.Crosshairs,
        "p_guardian" => FontAwesomeIcon.Dragon,
        "e_breath" => FontAwesomeIcon.Bolt,
        _ => FontAwesomeIcon.Bolt,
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
        Bars.Progress(frac, new Vector2(Math.Min(300 * S, ImGui.GetContentRegionAvail().X * 0.55f), 13 * S), Vg.Col(150, 210, 110), label);
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip(Loc.T("skills.xp_tip"));

        var free = GardenSkills.PointsFree(data);
        ImGui.TextColored(free > 0 ? Gold : Dim, Loc.T("skills.points", free, GardenSkills.PointsEarned(data)));
        ImGui.SameLine(0, 16 * S);
        using (ImRaii.Disabled(data.Skills.Count == 0))
        {
            var text = confirmSkillReset ? Loc.T("skills.reset_confirm") : Loc.T("skills.reset", GardenSkills.ResetPrice);
            if (SmallButton(text + "##skillreset"))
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

        if (ImGui.IsItemHovered())
            ImGui.SetTooltip(Loc.T("skills.reset_tip"));
        if (confirmSkillReset && !ImGui.IsItemHovered() && ImGui.IsMouseClicked(ImGuiMouseButton.Left))
            confirmSkillReset = false;

        using (ImRaii.PushColor(ImGuiCol.Text, Dim))
            ImGui.TextWrapped(Loc.T("skills.intro"));
        ImGui.Spacing();

        DrawSkillTree(data);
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
            ImGui.Separator();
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

    /// <summary>Unas cuantas ramas lado a lado. Cada piso es tan alto como el texto más largo de ese piso.</summary>
    private void DrawSkillRow(GardenData data, SkillBranch[] branches, float avail)
    {
        var dl = ImGui.GetWindowDrawList();
        var colW = avail / branches.Length;
        var r = 19 * S;
        var lineH = ImGui.GetTextLineHeight();
        var textW = Math.Max(60 * S, colW - (r * 2) - (26 * S));
        var origin = ImGui.GetCursorScreenPos();

        // Cabeceras (con salto de línea si hace falta).
        var titleH = 0f;
        var titles = branches.Select(b => (Title: WrapLines(Loc.T("skills.branch." + b), colW - 10 * S), Sub: WrapLines(Loc.T("skills.branch." + b + ".sub"), colW - 10 * S))).ToArray();
        foreach (var t in titles)
            titleH = Math.Max(titleH, (t.Title.Count + t.Sub.Count) * lineH);
        for (var b = 0; b < branches.Length; b++)
        {
            var y = origin.Y;
            foreach (var l in titles[b].Title)
            {
                dl.AddText(new Vector2(origin.X + (b * colW) + 6 * S, y), BranchColor(branches[b]), l);
                y += lineH;
            }

            foreach (var l in titles[b].Sub)
            {
                dl.AddText(new Vector2(origin.X + (b * colW) + 6 * S, y), Vg.Col(170, 170, 185), l);
                y += lineH;
            }
        }

        var y0 = origin.Y + titleH + (12 * S);
        var prev = new Vector2?[branches.Length];
        var prevOwned = new bool[branches.Length];
        for (var tier = 1; tier <= GardenSkills.Tiers; tier++)
        {
            // Textos de este piso en cada rama, ya partidos en líneas.
            var cells = branches.Select(b =>
            {
                var skill = GardenSkills.Branch(b).First(s => s.Tier == tier);
                var owned = data.Skills.Contains(skill.Id);
                var sub = owned ? Loc.T("skills.owned") : Loc.T(skill.Cost == 1 ? "skills.cost1" : "skills.cost", skill.Cost);
                if (skill.Capstone && !owned)
                    sub += " · " + Loc.T("skills.final");
                return (Skill: skill, Owned: owned, Name: WrapLines(Loc.T(skill.NameKey), textW), Desc: WrapLines(Loc.T(skill.DescKey), textW), Sub: WrapLines(sub, textW));
            }).ToArray();
            var rowH = Math.Max(r * 2, cells.Max(c => (c.Name.Count + c.Desc.Count + c.Sub.Count) * lineH));

            for (var b = 0; b < branches.Length; b++)
            {
                var (skill, owned, name, desc, sub) = cells[b];
                var col = BranchColor(skill.Branch);
                var state = GardenSkills.Check(data, skill.Id);
                var x0 = origin.X + (b * colW);
                var center = new Vector2(x0 + (10 * S) + r, y0 + (rowH / 2));

                if (prev[b] is { } p)
                    dl.AddLine(p + new Vector2(0, r), center - new Vector2(0, r), owned && prevOwned[b] ? col : Vg.Col(90, 90, 105), (owned && prevOwned[b] ? 3.5f : 2f) * S);

                DrawSkillNode(dl, center, r, skill, owned, state);

                var nameCol = owned ? col : state == SkillResult.Ok ? Vg.Col(235, 235, 240) : Vg.Col(150, 150, 165);
                var subCol = owned ? Vg.Col(150, 230, 140) : Vg.Col(160, 160, 175);
                var textX = center.X + r + (10 * S);
                var ty = center.Y - ((name.Count + desc.Count + sub.Count) * lineH / 2);
                foreach (var l in name)
                {
                    dl.AddText(new Vector2(textX, ty), nameCol, l);
                    ty += lineH;
                }

                foreach (var l in desc)
                {
                    dl.AddText(new Vector2(textX, ty), owned ? Vg.Col(205, 225, 205) : Vg.Col(190, 200, 215), l);
                    ty += lineH;
                }

                foreach (var l in sub)
                {
                    dl.AddText(new Vector2(textX, ty), subCol, l);
                    ty += lineH;
                }

                // Zona de clic: el círculo y el texto.
                ImGui.SetCursorScreenPos(new Vector2(x0 + 6 * S, y0));
                if (ImGui.InvisibleButton("##skill" + skill.Id, new Vector2(colW - 12 * S, rowH)))
                    TryLearn(skill);
                if (ImGui.IsItemHovered())
                    SkillTooltip(skill, owned, state);

                prev[b] = center;
                prevOwned[b] = owned;
            }

            y0 += rowH + (18 * S);
        }

        ImGui.SetCursorScreenPos(new Vector2(origin.X, y0));
        ImGui.Dummy(new Vector2(avail, 2 * S));
    }

    /// <summary>Parte un texto en líneas que quepan en <paramref name="width"/> píxeles (por palabras).</summary>
    private static System.Collections.Generic.List<string> WrapLines(string text, float width)
    {
        var lines = new System.Collections.Generic.List<string>();
        var current = string.Empty;
        foreach (var word in text.Split(' '))
        {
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

    /// <summary>El icono de la habilidad: círculo del color de la rama, más vivo si la tienes y con brillo si puedes aprenderla.</summary>
    private void DrawSkillNode(ImDrawListPtr dl, Vector2 center, float r, SkillDef skill, bool owned, SkillResult state)
    {
        var col = BranchColor(skill.Branch);
        var can = state == SkillResult.Ok;
        if (can)
        {
            var pulse = 0.5f + (0.5f * MathF.Sin(Time * 4));
            dl.AddCircleFilled(center, r + (4 + (3 * pulse)) * S, BranchColor(skill.Branch, (int)(40 + (50 * pulse))), 32);
        }

        if (skill.Capstone)
        {
            // Las finales llevan un aro dorado con puntas.
            for (var i = 0; i < 8; i++)
            {
                var a = (i * MathF.Tau / 8) + (Time * 0.3f);
                var tip = center + (new Vector2(MathF.Cos(a), MathF.Sin(a)) * (r + 7 * S));
                dl.AddCircleFilled(tip, 2.2f * S, owned ? Vg.Col(255, 220, 110) : Vg.Col(120, 110, 90), 8);
            }
        }

        var fill = owned ? Vg.Mix(col, Vg.Col(255, 255, 255), 0.15f) : can ? Vg.Col(45, 45, 60) : Vg.Col(32, 32, 42);
        dl.AddCircleFilled(center, r, fill, 32);
        dl.AddCircle(center, r, owned ? Vg.Col(255, 255, 255, 220) : can ? col : Vg.Col(85, 85, 100), 32, (owned || can ? 2.4f : 1.5f) * S);

        var icon = SkillIcon(skill.Id).ToIconString();
        using (ImRaii.PushFont(UiBuilder.IconFont))
        {
            var size = ImGui.CalcTextSize(icon);
            var iconCol = owned ? Vg.Col(40, 35, 50) : can ? col : Vg.Col(100, 100, 115);
            dl.AddText(center - (size / 2), iconCol, icon);
        }

        // Coste en una bolita arriba a la derecha.
        if (!owned)
        {
            var badge = center + new Vector2(r * 0.75f, -r * 0.75f);
            dl.AddCircleFilled(badge, 7.5f * S, can ? Vg.Col(255, 210, 90) : Vg.Col(70, 70, 85), 16);
            var cost = skill.Cost.ToString();
            var ts = ImGui.CalcTextSize(cost);
            dl.AddText(badge - (ts / 2), can ? Vg.Col(40, 30, 20) : Vg.Col(190, 190, 200), cost);
        }
    }

    private void SkillTooltip(SkillDef skill, bool owned, SkillResult state)
    {
        ImGui.BeginTooltip();
        ImGui.PushTextWrapPos(300 * S);
        using (ImRaii.PushColor(ImGuiCol.Text, ImGui.ColorConvertU32ToFloat4(BranchColor(skill.Branch))))
            ImGui.TextUnformatted(Loc.T(skill.NameKey));
        ImGui.TextColored(Dim, Loc.T("skills.tier", Loc.T("skills.branch." + skill.Branch), skill.Tier));
        ImGui.Separator();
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
