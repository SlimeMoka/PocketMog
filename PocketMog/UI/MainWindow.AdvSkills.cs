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

/// <summary>Aventura → Habilidades: especialización del rol y árbol de habilidades con los puntos de cada nivel.</summary>
public sealed partial class MainWindow
{
    private static FontAwesomeIcon SpecIcon(string id) => id switch
    {
        "paladin" => FontAwesomeIcon.ShieldAlt,
        "warrior" => FontAwesomeIcon.Hammer,
        "whitemage" => FontAwesomeIcon.Feather,
        "astrologian" => FontAwesomeIcon.Star,
        "monk" => FontAwesomeIcon.FistRaised,
        "ninja" => FontAwesomeIcon.UserNinja,
        "bard" => FontAwesomeIcon.Music,
        "machinist" => FontAwesomeIcon.Cog,
        "blackmage" => FontAwesomeIcon.Fire,
        _ => FontAwesomeIcon.Dragon,
    };

    /// <summary>«+5 % de defensa», «Aguanta 1 golpe más»...</summary>
    private static string EffectText(SkillEffect e, float value) => Loc.T("adv.eff." + e, value.ToString("0.#"));

    private void AdventureSkills()
    {
        var role = Adv.Data.Role;
        var level = Adv.Level(role);
        var points = Adv.Points(role);
        ImGui.TextColored(Gold, Loc.T("adv.skills_head", Loc.T("adv.role." + role), level));
        ImGui.SameLine();
        ImGui.TextColored(points > 0 ? Good : Dim, Loc.T("adv.skills_points", points));
        ImGui.TextColored(Dim, Loc.T("adv.skills_hint"));
        ImGui.Spacing();

        Section(Loc.T("adv.spec"), FontAwesomeIcon.UserGraduate);
        SpecCards(role, level);
        ImGui.Spacing();

        Section(Loc.T("adv.tree"), FontAwesomeIcon.ProjectDiagram);
        SkillTree(role);
        ImGui.Spacing();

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
            ImGui.SetTooltip(Loc.T("adv.skills_reset_tip"));
    }

    /// <summary>Las dos especializaciones del rol como tarjetas. Desde el nivel 5 se elige una.</summary>
    private void SpecCards(Role role, int level)
    {
        var unlocked = level >= SkillCatalog.SpecLevel;
        if (!unlocked)
            ImGui.TextColored(Dim, Loc.T("adv.spec_locked", SkillCatalog.SpecLevel, Loc.T("adv.role." + role)));
        else if (Adv.Spec(role) == null)
            ImGui.TextColored(Good, Loc.T("adv.spec_choose"));

        var specs = SkillCatalog.SpecsOf(role).ToArray();
        var gap = 8 * S;
        var w = (ImGui.GetContentRegionAvail().X - gap) / 2;
        var h = 98 * S;
        var dl = ImGui.GetWindowDrawList();
        var fs = ImGui.GetFontSize();
        var col = RoleColor(role);
        for (var i = 0; i < specs.Length; i++)
        {
            var spec = specs[i];
            if (i > 0)
                ImGui.SameLine(0, gap);
            var pos = ImGui.GetCursorScreenPos();
            var clicked = ImGui.InvisibleButton($"##spec{spec.Id}", new Vector2(w, h));
            var hovered = ImGui.IsItemHovered();
            var chosen = Adv.Spec(role) == spec.Id;
            var max = pos + new Vector2(w, h);
            var alpha = unlocked ? 1f : 0.45f;
            dl.AddRectFilled(pos, max, chosen ? Vg.WithAlpha(col, 0.25f) : hovered && unlocked ? Vg.Col(255, 255, 255, 26) : Vg.Col(255, 255, 255, 12), 8 * S);
            dl.AddRect(pos, max, chosen ? col : Vg.Col(255, 255, 255, 30), 8 * S, ImDrawFlags.None, chosen ? 2 * S : 1);

            using (ImRaii.PushFont(UiBuilder.IconFont))
                dl.AddText(UiBuilder.IconFont, fs * 1.6f, pos + new Vector2(10 * S, 12 * S), Vg.WithAlpha(col, alpha), SpecIcon(spec.Id).ToIconString());
            var x = pos.X + (48 * S);
            dl.AddText(ImGui.GetFont(), fs * 1.1f, new Vector2(x, pos.Y + (8 * S)), Vg.WithAlpha(chosen ? Vg.Col(255, 255, 255) : Vg.Col(230, 230, 235), alpha), Loc.T("adv.spec." + spec.Id));
            var y = pos.Y + (10 * S) + (fs * 1.2f);
            foreach (var (effect, value) in spec.Passive)
            {
                dl.AddText(new Vector2(x, y), Vg.WithAlpha(Vg.Col(140, 210, 255), alpha), EffectText(effect, value));
                y += fs + (1 * S);
            }

            if (chosen)
                dl.AddText(ImGui.GetFont(), fs * 0.85f, new Vector2(max.X - ImGui.CalcTextSize(Loc.T("adv.spec_active")).X * 0.85f - (10 * S), pos.Y + (8 * S)), col, Loc.T("adv.spec_active"));

            if (hovered)
            {
                var tip = $"{Loc.T("adv.spec." + spec.Id)}\n{Loc.T("adv.spec_desc." + spec.Id)}";
                if (!unlocked)
                    tip += "\n\n" + Loc.T("adv.spec_locked", SkillCatalog.SpecLevel, Loc.T("adv.role." + role));
                else if (!chosen && Adv.Spec(role) != null)
                    tip += "\n\n" + Loc.T("adv.spec_change");
                ImGui.SetTooltip(tip);
                if (unlocked && !chosen && !Adv.Away)
                    ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            }

            if (clicked && unlocked && !chosen && Adv.SetSpec(role, spec.Id))
            {
                message = Loc.T("adv.spec_done", Sim.Pet.Name, Loc.T("adv.spec." + spec.Id));
                messageUntil = DateTime.UtcNow.AddSeconds(5);
                plugin.Service.Sounds.Play(Game.SoundCue.Celebrate);
            }
        }
    }

    /// <summary>Tres columnas (Viajero, la del rol y la de la especialización), con las habilidades de arriba abajo.</summary>
    private void SkillTree(Role role)
    {
        var spec = Adv.Spec(role);
        var gap = 8 * S;
        var colW = (ImGui.GetContentRegionAvail().X - (gap * 2)) / 3;
        var nodeH = 58 * S;
        var vgap = 14 * S;
        var dl = ImGui.GetWindowDrawList();
        var fs = ImGui.GetFontSize();
        var start = ImGui.GetCursorScreenPos();
        var headH = fs + (8 * S);
        var maxRows = 4;
        var roleCol = RoleColor(role);

        for (var b = 0; b < 3; b++)
        {
            var x0 = start.X + (b * (colW + gap));
            var title = b switch
            {
                0 => Loc.T("adv.branch.travel"),
                1 => Loc.T("adv.branch." + role),
                _ => spec != null ? Loc.T("adv.spec." + spec) : Loc.T("adv.branch.spec"),
            };
            var bcol = b == 0 ? Vg.Col(200, 180, 120) : roleCol;
            var ts = ImGui.CalcTextSize(title);
            dl.AddText(new Vector2(x0 + ((colW - ts.X) / 2), start.Y), bcol, title);

            var skills = SkillCatalog.Branch(b, role, spec).OrderBy(s => s.Tier).ToList();
            if (b == 2 && spec == null)
            {
                var msg = Loc.T("adv.branch.spec_none");
                var wrap = colW - (16 * S);
                var ms = ImGui.CalcTextSize(msg, false, wrap);
                var box0 = new Vector2(x0, start.Y + headH);
                var box1 = box0 + new Vector2(colW, nodeH);
                dl.AddRect(box0, box1, Vg.Col(255, 255, 255, 30), 8 * S);
                dl.AddText(ImGui.GetFont(), fs, new Vector2(x0 + ((colW - ms.X) / 2), box0.Y + ((nodeH - ms.Y) / 2)), Vg.Col(170, 170, 180), msg, wrap);
                continue;
            }

            for (var i = 0; i < skills.Count; i++)
            {
                var s = skills[i];
                var y0 = start.Y + headH + (i * (nodeH + vgap));
                var pos = new Vector2(x0, y0);
                var max = pos + new Vector2(colW, nodeH);

                // Línea que une con la de arriba.
                if (i > 0)
                {
                    var lit = Adv.Rank(role, skills[i - 1].Id) > 0;
                    dl.AddLine(new Vector2(x0 + (colW / 2), y0 - vgap), new Vector2(x0 + (colW / 2), y0), lit ? bcol : Vg.Col(255, 255, 255, 40), 3 * S);
                }

                ImGui.SetCursorScreenPos(pos);
                var clicked = ImGui.InvisibleButton($"##skill{s.Id}", new Vector2(colW, nodeH));
                var hovered = ImGui.IsItemHovered();
                var rank = Adv.Rank(role, s.Id);
                var why = Adv.CantLearn(role, s);
                var full = rank >= s.MaxRank;
                var can = why == null;
                var bg = full ? Vg.WithAlpha(bcol, 0.3f) : rank > 0 ? Vg.WithAlpha(bcol, 0.16f) : Vg.Col(255, 255, 255, hovered && can ? 30 : 10);
                dl.AddRectFilled(pos, max, bg, 8 * S);
                dl.AddRect(pos, max, can ? Vg.Col(140, 230, 140, 200) : rank > 0 ? bcol : Vg.Col(255, 255, 255, 35), 8 * S, ImDrawFlags.None, can ? 2 * S : 1);

                // Nombre (más pequeño si no cabe), efecto y rangos.
                var name = Loc.T("adv.skill." + s.Id);
                var nfs = fs;
                var ns = ImGui.CalcTextSize(name);
                if (ns.X > colW - (12 * S))
                {
                    nfs = fs * (colW - (12 * S)) / ns.X;
                    ns *= nfs / fs;
                }

                var dim = rank == 0 && !can;
                dl.AddText(ImGui.GetFont(), nfs, new Vector2(pos.X + ((colW - ns.X) / 2), pos.Y + (5 * S)), dim ? Vg.Col(160, 160, 170) : Vg.Col(240, 240, 245), name);
                var eff = EffectText(s.Effect, s.PerRank * Math.Max(1, rank));
                var efs = fs * 0.85f;
                var es = ImGui.CalcTextSize(eff) * 0.85f;
                if (es.X > colW - (8 * S))
                {
                    efs *= (colW - (8 * S)) / es.X;
                    es *= (colW - (8 * S)) / es.X;
                }

                dl.AddText(ImGui.GetFont(), efs, new Vector2(pos.X + ((colW - es.X) / 2), pos.Y + (7 * S) + fs), Vg.Col(140, 210, 255, dim ? 140 : 255), eff);
                var dotR = 3.5f * S;
                var dotsW = (s.MaxRank * dotR * 2) + ((s.MaxRank - 1) * 4 * S);
                var dx = pos.X + ((colW - dotsW) / 2) + dotR;
                var dy = max.Y - (9 * S);
                for (var r = 0; r < s.MaxRank; r++)
                {
                    var c = new Vector2(dx + (r * ((dotR * 2) + (4 * S))), dy);
                    if (r < rank)
                        dl.AddCircleFilled(c, dotR, Vg.Col(246, 210, 110));
                    else
                        dl.AddCircle(c, dotR, Vg.Col(255, 255, 255, 90), 12, 1.2f * S);
                }

                if (hovered)
                {
                    var tip = $"{name}  ({rank}/{s.MaxRank})\n{Loc.T("adv.skill_per_rank", EffectText(s.Effect, s.PerRank))}";
                    if (rank > 0)
                        tip += "\n" + Loc.T("adv.skill_now", EffectText(s.Effect, s.PerRank * rank));
                    tip += "\n\n" + (why == null ? Loc.T("adv.skill_click") : Loc.T(why));
                    ImGui.SetTooltip(tip);
                    if (can)
                        ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
                }

                if (clicked && can && Adv.Learn(role, s.Id))
                    plugin.Service.Sounds.Play(Game.SoundCue.Buy);
            }
        }

        // Deja sitio para todo el árbol.
        ImGui.SetCursorScreenPos(start);
        ImGui.Dummy(new Vector2(ImGui.GetContentRegionAvail().X, headH + (maxRows * (nodeH + vgap))));
    }
}
