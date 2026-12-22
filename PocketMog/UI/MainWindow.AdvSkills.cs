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

/// <summary>Aventura → Habilidades: especialización del rol y árbol de habilidades con los puntos de cada nivel.</summary>
public sealed partial class MainWindow
{
    /// <summary>«+5 % de defensa», «Aguanta 1 golpe más»...</summary>
    private static string EffectText(SkillEffect e, float value) => Loc.T("adv.eff." + e, value.ToString("0.#"));

    private void AdventureSkills()
    {
        var role = Adv.Data.Role;
        var level = Adv.Level(role);
        var points = Adv.Points(role);
        RoleBanner(role, level, points);
        ImGui.Spacing();

        Section(Loc.T("adv.spec"), FontAwesomeIcon.UserGraduate);
        SpecCards(role, level);
        ImGui.Spacing();

        Section(Loc.T("adv.tree"), FontAwesomeIcon.ProjectDiagram, Loc.T("adv.skills_points", points));
        ImGui.TextColored(Dim, Loc.T("sktree.tip"));
        ImGui.Spacing();
        SkillTree(role);

        // Reiniciar los puntos de este rol.
        var cost = SkillCatalog.ResetCost(level);
        using (ImRaii.Disabled(Adv.Away || Adv.Spent(role) == 0 || Sim.Profile.Nuts < cost))
        {
            if (IconButton(FontAwesomeIcon.Undo, Loc.T("adv.skills_reset", cost)))
            {
                if (Adv.ResetSkills(role))
                {
                    message = Loc.T("adv.skills_reset_done");
                    messageUntil = DateTime.UtcNow.AddSeconds(4);
                }
            }
        }

        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            UiKit.WrapTip(Loc.T("adv.skills_reset_tip"));
        ImGui.Spacing();
        ClassAbilitySection(role);
    }

    /// <summary>Todas las habilidades y hechizos de combate de la clase, con lo que hacen y cómo se consiguen.</summary>
    private void ClassAbilitySection(Role role)
    {
        var tiles = ClassAbilities(role);
        if (!Fold("adv.abilities", Loc.T("cs.section"), FontAwesomeIcon.Magic, Loc.T("cs.section_note", tiles.Count(t => t.Known), tiles.Count)))
            return;
        ImGui.TextColored(Dim, Loc.T("cs.section_tip"));
        ImGui.Spacing();
        AbilityGrid("class", tiles, 265, 3, false);
    }

    /// <summary>La clase de ahora: emblema, nivel, experiencia y puntos para repartir.</summary>
    private void RoleBanner(Role role, int level, int points)
    {
        using var card = Card("rolebanner", points > 0);
        if (!card.Visible)
            return;
        var size = 54 * S;
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(size));
        TreePainter.Emblem(ImGui.GetWindowDrawList(), pos, size, role, RoleColor(role), Time);
        ImGui.SameLine(0, 10 * S);
        ImGui.BeginGroup();
        var w = card.Inner - size - (10 * S);
        using (ImRaii.TextWrapPos(ImGui.GetCursorPosX() + w))
        {
            ImGui.TextColored(Gold, Loc.T("adv.skills_head", Loc.T("adv.role." + role), level));
            if (Adv.Spec(role) is { } spec)
                InlineText(new Vector4(0.78f, 0.67f, 1f, 1), Loc.T("adv.spec." + spec));
            var xp = Adv.Data.Xp.GetValueOrDefault(role);
            var (from, to) = (AdventureCatalog.XpFor(level), AdventureCatalog.XpFor(level + 1));
            var top = level >= AdventureCatalog.MaxLevel;
            Bars.Progress(top ? 1 : (float)(xp - from) / Math.Max(1, to - from), new Vector2(w, 9 * S), RoleColor(role));
            if (ImGui.IsItemHovered())
                WrapTip(top ? Loc.T("adv.xp_max") : Loc.T("adv.xp_tip", xp - from, to - from));
            ImGui.TextColored(points > 0 ? Good : Dim, Loc.T("adv.skills_points", points));
        }

        ImGui.EndGroup();
    }

    /// <summary>Las dos especializaciones del rol, con su Límite. Desde el nivel 5 se elige una.</summary>
    private void SpecCards(Role role, int level)
    {
        var unlocked = level >= SkillCatalog.SpecLevel;
        if (!unlocked)
            ImGui.TextColored(Dim, Loc.T("adv.spec_locked", SkillCatalog.SpecLevel, Loc.T("adv.role." + role)));
        else if (Adv.Spec(role) == null)
            ImGui.TextColored(Good, Loc.T("adv.spec_choose"));

        var pick = Loc.T("sktree.spec_pick");
        using var grid = Cards("##specs" + role, 300, 2);
        if (!grid.Open)
            return;
        foreach (var spec in SkillCatalog.SpecsOf(role))
        {
            var chosen = Adv.Spec(role) == spec.Id;
            var limit = CombatSkills.LimitOf(role, spec.Id);
            using var card = grid.Next(chosen);
            card.Body(62 * S, SideWidth(pick), () =>
            {
                var pos = ImGui.GetCursorScreenPos();
                var size = 58 * S;
                ImGui.Dummy(new Vector2(size));
                AbilityPainter.Icon(ImGui.GetWindowDrawList(), pos, size, limit, Time, unlocked);
                if (ImGui.IsItemHovered())
                    WrapTip(SkillText.Name(limit) + " (" + SkillText.Cost(limit) + ")\n" + SkillText.Describe(limit));
            }, () =>
            {
                ImGui.TextColored(chosen ? Gold : new Vector4(1f, 0.95f, 0.86f, 1), Loc.T("adv.spec." + spec.Id));
                if (chosen)
                    InlineText(Good, Loc.T("adv.spec_active"));
                ImGui.TextWrapped(Loc.T("adv.spec_desc." + spec.Id));
                foreach (var (effect, value) in spec.Passive)
                    ImGui.TextColored(new Vector4(0.6f, 0.84f, 1f, 1), EffectText(effect, value));
                ImGui.TextColored(new Vector4(1f, 0.84f, 0.45f, 1), Loc.T("sktree.limit", SkillText.Name(limit)));
            }, () =>
            {
                if (chosen)
                {
                    SideDone();
                    return;
                }

                var hit = SideButton(pick + "##spec" + spec.Id, unlocked && !Adv.Away, unlocked && Adv.Spec(role) == null);
                if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
                    WrapTip(!unlocked ? Loc.T("adv.spec_locked", SkillCatalog.SpecLevel, Loc.T("adv.role." + role)) : Adv.Spec(role) != null ? Loc.T("adv.spec_change") : Loc.T("adv.spec_choose"));
                if (!hit || !Adv.SetSpec(role, spec.Id))
                    return;
                treePick = null;
                message = Loc.T("adv.spec_done", Sim.Pet.Name, Loc.T("adv.spec." + spec.Id));
                messageUntil = DateTime.UtcNow.AddSeconds(5);
                plugin.Service.Sounds.Play(Game.SoundCue.Celebrate);
            });
        }
    }

    /// <summary>Habilidad del árbol que se está mirando (su ficha se abre debajo de su fila).</summary>
    private string? treePick;
    private bool treeTouched;
    private float treeCard;

    /// <summary>
    /// Tres ramas (Viajero, la del rol y la de la especialización) unidas con cadenas. Al pulsar una habilidad se abre,
    /// debajo de su fila, la ficha con lo que da, lo que desbloquea para los combates y el botón de aprenderla.
    /// </summary>
    private void SkillTree(Role role)
    {
        var spec = Adv.Spec(role);
        var branches = new List<AdvSkillDef>[3];
        for (var b = 0; b < 3; b++)
            branches[b] = b == 2 && spec == null ? new() : SkillCatalog.Branch(b, role, spec).OrderBy(s => s.Tier).ToList();

        // Mientras no elija ninguna, se ve la primera que pueda aprender.
        if (treePick == null || !branches.Any(b => b.Any(s => s.Id == treePick)))
        {
            treePick = treeTouched ? null : new[] { 1, 2, 0 }.SelectMany(b => branches[b]).FirstOrDefault(s => Adv.CantLearn(role, s) == null)?.Id;
            treeTouched = false;
        }

        var dl = ImGui.GetWindowDrawList();
        var fs = ImGui.GetFontSize();
        var avail = ImGui.GetContentRegionAvail().X;
        var gap = 8 * S;
        var colW = (avail - (gap * 2)) / 3;
        var start = ImGui.GetCursorScreenPos();
        var icon = MathF.Min(58 * S, colW * 0.6f);
        var small = fs * (colW < 118 * S ? 0.88f : 1);
        var head = (fs * 2) + (22 * S);
        var pips = 13 * S;
        var chain = 20 * S;
        var rows = Math.Max(4, branches.Max(b => b.Count));

        // Alto de cada fila: icono, gemas y el nombre más largo.
        var names = new Dictionary<string, List<string>>();
        var rowH = new float[rows];
        for (var r = 0; r < rows; r++)
        {
            foreach (var b in branches.Where(b => b.Count > r))
            {
                names[b[r].Id] = WrapToWidth(Loc.T("adv.skill." + b[r].Id), colW - (8 * S), small / fs);
                rowH[r] = Math.Max(rowH[r], icon + pips + (names[b[r].Id].Count * small * 1.08f) + (6 * S));
            }

            rowH[r] = Math.Max(rowH[r], icon + pips + small);
        }

        var pickRow = -1;
        var pickCol = 0;
        for (var b = 0; b < 3; b++)
        {
            var i = branches[b].FindIndex(s => s.Id == treePick);
            if (i >= 0)
                (pickRow, pickCol) = (i, b);
        }

        var rowY = new float[rows + 1];
        rowY[0] = start.Y + head + (12 * S);
        for (var r = 0; r < rows; r++)
            rowY[r + 1] = rowY[r] + rowH[r] + chain + (r == pickRow ? treeCard + (12 * S) : 0);
        var bottom = rowY[rows] - chain + (10 * S);

        // Paneles, estandartes y cadenas.
        for (var b = 0; b < 3; b++)
        {
            var x = start.X + (b * (colW + gap));
            var col = b == 0 ? Vg.Col(206, 160, 92) : b == 1 ? RoleColor(role) : Vg.Mix(RoleColor(role), Vg.Col(170, 120, 240), 0.6f);
            Plate(dl, new Vector2(x, start.Y), new Vector2(x + colW, bottom), Vg.Mix(PanelColor, col, 0.07f), (uint)b + 91, Vg.WithAlpha(col, 0.55f), 1.5f, 9, 0.8f, true);
            var title = b switch
            {
                0 => Loc.T("adv.branch.travel"),
                1 => Loc.T("adv.branch." + role),
                _ => spec != null ? Loc.T("adv.spec." + spec) : Loc.T("adv.branch.spec"),
            };
            TreePainter.Banner(dl, new Vector2(x + (12 * S), start.Y + (9 * S)), new Vector2(x + colW - (12 * S), start.Y + head + (2 * S)), Vg.Darken(col, 0.4f), S);
            var px = Math.Min(fs * 1.15f, fs * 1.15f * (colW - (32 * S)) / Math.Max(1, Measure(title, fs * 1.15f).X));
            WriteOutlined(dl, title, px, new Vector2(x + ((colW - Measure(title, px).X) / 2), start.Y + (15 * S)), Vg.Col(255, 244, 214), Vg.Col(40, 22, 26, 210), 1.1f * S);
            var spent = Loc.T("sktree.spent", branches[b].Sum(s => Adv.Rank(role, s.Id)), branches[b].Sum(s => s.MaxRank));
            dl.AddText(ImGui.GetFont(), fs * 0.88f, new Vector2(x + ((colW - (ImGui.CalcTextSize(spent).X * 0.88f)) / 2), start.Y + (16 * S) + (fs * 1.1f)), Vg.Col(244, 224, 190), spent);

            if (b == 2 && spec == null)
            {
                var msg = Loc.T("adv.branch.spec_none");
                var wrap = colW - (18 * S);
                var ms = ImGui.CalcTextSize(msg, false, wrap);
                CenteredIcon(dl, FontAwesomeIcon.Lock, new Vector2(x + (colW / 2), rowY[0] + (30 * S)), 30 * S, Vg.Col(230, 214, 190, 150));
                dl.AddText(ImGui.GetFont(), fs, new Vector2(x + ((colW - ms.X) / 2), rowY[0] + (56 * S)), Vg.Col(206, 194, 178), msg, wrap);
                continue;
            }

            for (var i = 1; i < branches[b].Count; i++)
            {
                var lit = Adv.Rank(role, branches[b][i - 1].Id) > 0;
                var cx = x + (colW / 2);
                var from = rowY[i - 1] + icon + pips + (names[branches[b][i - 1].Id].Count * small * 1.08f) + (5 * S);
                TreePainter.Chain(dl, new Vector2(cx, from), new Vector2(cx, rowY[i] - (3 * S)), S, col, lit, Time, b + i);
            }
        }

        // Habilidades.
        for (var b = 0; b < 3; b++)
        {
            var x = start.X + (b * (colW + gap));
            var col = b == 0 ? Vg.Col(236, 186, 104) : RoleColor(role);
            for (var i = 0; i < branches[b].Count; i++)
            {
                var s = branches[b][i];
                var rank = Adv.Rank(role, s.Id);
                var why = Adv.CantLearn(role, s);
                var can = why == null;
                var full = rank >= s.MaxRank;
                var open = rank > 0 || can;
                var pos = new Vector2(x + ((colW - icon) / 2), rowY[i]);
                ImGui.SetCursorScreenPos(new Vector2(x + (3 * S), rowY[i] - (3 * S)));
                if (ImGui.InvisibleButton($"##skill{s.Id}", new Vector2(colW - (6 * S), rowH[i])))
                {
                    treeTouched = true;
                    treePick = treePick == s.Id ? null : s.Id;
                }

                var hovered = ImGui.IsItemHovered();
                var picked = treePick == s.Id;
                if (hovered)
                {
                    ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
                    if (!picked)
                        WrapTip(NodeTip(role, s, rank, why));
                }

                var (a, z) = (pos, pos + new Vector2(icon));
                var round = icon * 0.21f;
                if (can)
                {
                    // Late en verde: se puede aprender ya.
                    var k = 0.5f + (0.5f * MathF.Sin((Time * 3.6f) + i));
                    for (var g = 4; g > 0; g--)
                        dl.AddRect(a - new Vector2(g * 1.4f * S), z + new Vector2(g * 1.4f * S), Vg.Col(150, 240, 130, (int)(34 + (56 * k))), round + (g * S), ImDrawFlags.None, 1.8f * S);
                }

                if (rank > 0)
                    dl.AddRectFilled(a - new Vector2(3.4f * S), z + new Vector2(3.4f * S), full ? Vg.Col(250, 208, 104) : Vg.WithAlpha(col, 0.9f), round + (3 * S));
                if (picked || hovered)
                    dl.AddRect(a - new Vector2(5 * S), z + new Vector2(5 * S), picked ? Vg.Col(255, 246, 210) : Vg.Col(255, 246, 210, 140), round + (5 * S), ImDrawFlags.None, 2 * S);
                TreePainter.Node(dl, pos, icon, s, Time, open);

                // Gemas de los puntos y nombre.
                var pr = 3.9f * S;
                var step = 12 * S;
                for (var p = 0; p < s.MaxRank; p++)
                    TreePainter.Pip(dl, new Vector2(x + (colW / 2) + ((p - ((s.MaxRank - 1) / 2f)) * step), z.Y + (8 * S)), pr, p < rank, col);
                var y = z.Y + pips + (2 * S);
                foreach (var line in names[s.Id])
                {
                    var lw = Measure(line, small).X;
                    Write(dl, line, small, new Vector2(x + ((colW - lw) / 2), y), full ? Vg.Col(255, 226, 140) : rank > 0 ? Vg.Col(255, 248, 232) : can ? Vg.Col(206, 246, 190) : Vg.Col(176, 166, 158));
                    y += small * 1.08f;
                }

                // Las de maestría enseñan el nivel que piden.
                if (s.MinLevel > Adv.Level(role))
                {
                    var tag = Loc.T("sktree.level", s.MinLevel);
                    var ts = ImGui.CalcTextSize(tag) * 0.82f;
                    var tp = new Vector2(z.X - (ts.X * 0.62f), a.Y - (5 * S));
                    dl.AddRectFilled(tp - new Vector2(4 * S, S), tp + ts + new Vector2(4 * S, S), Vg.Col(96, 52, 120), 5 * S);
                    dl.AddRect(tp - new Vector2(4 * S, S), tp + ts + new Vector2(4 * S, S), Vg.Col(236, 200, 255, 200), 5 * S, ImDrawFlags.None, S);
                    dl.AddText(ImGui.GetFont(), fs * 0.82f, tp, Vg.Col(255, 240, 255), tag);
                }
            }
        }

        if (pickRow >= 0)
        {
            var y = rowY[pickRow] + rowH[pickRow] + (6 * S);
            var cx = start.X + (pickCol * (colW + gap)) + (colW / 2);
            ImGui.SetCursorScreenPos(new Vector2(start.X, y));
            ImGui.BeginGroup();
            NodeCard(role, branches[pickCol][pickRow]);
            ImGui.EndGroup();
            treeCard = ImGui.GetItemRectSize().Y;
            dl.AddTriangleFilled(new Vector2(cx - (9 * S), y + S), new Vector2(cx + (9 * S), y + S), new Vector2(cx, y - (8 * S)), Vg.Col(246, 206, 112));
        }

        // Deja sitio para todo el árbol.
        ImGui.SetCursorScreenPos(start);
        ImGui.Dummy(new Vector2(avail, bottom - start.Y + (4 * S)));
    }

    private string NodeTip(Role role, AdvSkillDef s, int rank, string? why)
    {
        var tip = $"{Loc.T("adv.skill." + s.Id)}  ({rank}/{s.MaxRank})\n{Loc.T("adv.skill_per_rank", EffectText(s.Effect, s.PerRank))}";
        if (rank > 0)
            tip += "\n" + Loc.T("adv.skill_now", EffectText(s.Effect, s.PerRank * rank));
        if (CombatSkills.Get(s.Id) is { } fight)
            tip += $"\n\n{Loc.T("sktree.in_fights")} ({SkillText.Cost(fight)})\n{SkillText.Describe(fight, 1 + (CombatSkill.PerRank * Math.Max(0, rank - 1)))}";
        return tip + "\n\n" + (why == null ? Loc.T("sktree.can") : Loc.T(why, s.MinLevel));
    }

    /// <summary>La ficha de una habilidad del árbol: lo que da siempre, lo que desbloquea para los combates y el botón de aprenderla.</summary>
    private void NodeCard(Role role, AdvSkillDef s)
    {
        var rank = Adv.Rank(role, s.Id);
        var why = Adv.CantLearn(role, s);
        using var card = Card("treenode", true);
        if (!card.Visible)
            return;
        using var wrap = ImRaii.TextWrapPos(ImGui.GetCursorPosX() + card.Inner);
        ImGui.TextColored(Gold, Loc.T("adv.skill." + s.Id));
        InlineText(Dim, Loc.T("sktree.rank", rank, s.MaxRank));
        ImGui.TextColored(new Vector4(0.6f, 0.84f, 1f, 1), Loc.T("adv.skill_per_rank", EffectText(s.Effect, s.PerRank)));
        if (rank > 0)
            ImGui.TextColored(Good, Loc.T("adv.skill_now", EffectText(s.Effect, s.PerRank * rank)));
        if (CombatSkills.Get(s.Id) is { } fight)
        {
            var boost = 1 + (CombatSkill.PerRank * Math.Max(0, rank - 1));
            ImGui.Spacing();
            ImGui.TextColored(new Vector4(1f, 0.84f, 0.45f, 1), Loc.T(rank > 0 ? "sktree.in_fights" : "sktree.unlocks"));
            InlineText(new Vector4(0.6f, 0.76f, 1f, 1), SkillText.Cost(fight));
            ImGui.TextWrapped(SkillText.Describe(fight, boost));
            if (s.MaxRank > 1)
                ImGui.TextColored(Dim, Loc.T("sktree.stronger", (int)MathF.Round(CombatSkill.PerRank * 100)));
        }

        ImGui.Spacing();
        if (rank >= s.MaxRank)
        {
            ImGui.TextColored(Good, Loc.T("adv.skill_max"));
            return;
        }

        if (GameButton("treelearn", rank > 0 ? FontAwesomeIcon.ArrowUp : FontAwesomeIcon.Plus, Loc.T(rank > 0 ? "sktree.improve" : "sktree.learn"), AgainColor, new Vector2(Math.Min(card.Inner, 260 * S), GameButtonHeight), why == null, why == null, why == null ? null : Loc.T(why, s.MinLevel)) && Adv.Learn(role, s.Id))
        {
            treeTouched = true;
            plugin.Service.Sounds.Play(Game.SoundCue.Buy);
        }

        if (why != null)
            ImGui.TextColored(new Vector4(1f, 0.72f, 0.5f, 1), Loc.T(why, s.MinLevel));
    }
}
