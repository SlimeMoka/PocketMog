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

        // Si le toca elegir especialización, es lo primero; ya elegida, estorba menos debajo del árbol.
        var choosing = Adv.Spec(role) == null && level >= SkillCatalog.SpecLevel;
        if (choosing)
            SpecSection(role, level);

        Section(Loc.T("adv.tree"), FontAwesomeIcon.ProjectDiagram, Loc.T("adv.skills_points", points));
        using (ImRaii.TextWrapPos(0))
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
        if (!choosing)
            SpecSection(role, level);
        ClassAbilitySection(role);
    }

    private void SpecSection(Role role, int level)
    {
        Section(Loc.T("adv.spec"), FontAwesomeIcon.UserGraduate);
        SpecCards(role, level);
        ImGui.Spacing();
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
            Bars.Progress(top ? 1 : (float)(xp - from) / Math.Max(1, to - from), new Vector2(w, 9 * S), RoleColor(role), top ? Loc.T("adv.xp_max") : Loc.T("bar.xp", xp - from, to - from));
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
                message = Loc.T("adv.spec_done", Sim.Pet.Name, Loc.T("adv.spec." + spec.Id));
                messageUntil = DateTime.UtcNow.AddSeconds(5);
                plugin.Service.Sounds.Play(Game.SoundCue.Celebrate);
            });
        }
    }

    /// <summary>Habilidad del árbol que se está mirando: su ficha está siempre encima del árbol.</summary>
    private string? treePick;
    private float treeCard;

    /// <summary>
    /// Arriba, la ficha de la habilidad elegida, con el botón de aprenderla: baja con la lista para no perderla de vista. Debajo, tres ramas
    /// (Viajero, la del rol y la de la especialización). Cada habilidad es una tablilla que dice cómo está; la elegida se ve clara, como en los menús.
    /// </summary>
    private void SkillTree(Role role)
    {
        var spec = Adv.Spec(role);
        var branches = new List<AdvSkillDef>[3];
        for (var b = 0; b < 3; b++)
            branches[b] = b == 2 && spec == null ? new() : SkillCatalog.Branch(b, role, spec).OrderBy(s => s.Tier).ToList();

        // Siempre hay una elegida: de entrada, la primera que pueda aprender.
        var all = new[] { 1, 2, 0 }.SelectMany(b => branches[b]).ToList();
        if (all.All(s => s.Id != treePick))
            treePick = (all.FirstOrDefault(s => Adv.CantLearn(role, s) == null) ?? all[0]).Id;

        var dl = ImGui.GetWindowDrawList();
        var fs = ImGui.GetFontSize();
        var avail = ImGui.GetContentRegionAvail().X;
        var gap = 8 * S;
        var colW = (avail - (gap * 2)) / 3;
        var top = ImGui.GetCursorScreenPos();
        var cardH = treeCard > 0 ? treeCard : 130 * S;
        var start = top + new Vector2(0, cardH + (9 * S));

        // Con sitio, el icono va a la izquierda del texto; si no, encima.
        var wide = colW >= 188 * S;
        var pad = 8 * S;
        var icon = wide ? 46 * S : MathF.Min(50 * S, colW * 0.5f);
        var tileW = colW - (pad * 2);
        var textW = wide ? tileW - icon - (22 * S) : tileW - (8 * S);
        var small = fs * (colW < 118 * S ? 0.86f : 0.94f);
        var tiny = small * 0.92f;
        var line = small * 1.1f;
        var head = (fs * 2) + (22 * S);
        var pips = 13 * S;
        var chain = 15 * S;
        var rows = Math.Max(4, branches.Max(b => b.Count));

        // Alto de cada fila: el del nombre y el aviso más largos.
        var texts = new Dictionary<string, (List<string> Name, List<string> State, uint Color)>();
        var rowH = new float[rows];
        for (var r = 0; r < rows; r++)
        {
            foreach (var s in branches.Where(b => b.Count > r).Select(b => b[r]))
            {
                var (state, col) = NodeState(role, s);
                var t = (Name: WrapToWidth(Loc.T("adv.skill." + s.Id), textW, small / fs), State: WrapToWidth(state, textW, tiny / fs), col);
                texts[s.Id] = t;
                var words = ((t.Name.Count + t.State.Count) * line) + pips;
                rowH[r] = Math.Max(rowH[r], (wide ? Math.Max(icon, words) : icon + words + (4 * S)) + (14 * S));
            }

            rowH[r] = Math.Max(rowH[r], icon);
        }

        var rowY = new float[rows + 1];
        rowY[0] = start.Y + head + (12 * S);
        for (var r = 0; r < rows; r++)
            rowY[r + 1] = rowY[r] + rowH[r] + chain;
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
            if (branches[b].Count > 0)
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
                TreePainter.Chain(dl, new Vector2(cx, rowY[i - 1] + rowH[i - 1]), new Vector2(cx, rowY[i]), S, col, lit, Time, b + i);
            }
        }

        // La ficha va en su propia ventanita: así se queda por encima del árbol cuando este sube.
        var view = ImGui.GetWindowPos().Y + (4 * S);
        var stick = cardH < ImGui.GetWindowHeight() * 0.42f ? Math.Clamp(view, top.Y, Math.Max(top.Y, bottom - cardH)) : top.Y;
        var edge = 5 * S;
        ImGui.SetCursorScreenPos(new Vector2(top.X - edge, stick - edge));
        using (ImRaii.PushStyle(ImGuiStyleVar.WindowPadding, Vector2.Zero))
        using (var child = ImRaii.Child("##treecard", new Vector2(avail + edge, cardH + (edge * 2)), false, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoBackground))
        {
            if (child)
            {
                var at = new Vector2(top.X, stick);
                if (stick > top.Y + 1)
                    Plate(ImGui.GetWindowDrawList(), at, at + new Vector2(avail, cardH), UiKit.BoardColor | 0xFF000000, 17, ChosenEdge, 1.9f, 8);
                ImGui.SetCursorScreenPos(at);
                NodeCard(role, all.First(s => s.Id == treePick));
                treeCard = ImGui.GetItemRectSize().Y;
            }
        }

        // Habilidades.
        for (var b = 0; b < 3; b++)
        {
            var x = start.X + (b * (colW + gap)) + pad;
            for (var i = 0; i < branches[b].Count; i++)
                SkillTile(dl, role, branches[b][i], new Vector2(x, rowY[i]), new Vector2(tileW, rowH[i]), icon, wide, texts[branches[b][i].Id], small, tiny, line, b == 0 ? Vg.Col(236, 186, 104) : RoleColor(role));
        }

        // Deja sitio para todo el árbol.
        ImGui.SetCursorScreenPos(top);
        ImGui.Dummy(new Vector2(avail, bottom - top.Y + (4 * S)));
    }

    /// <summary>Cómo está una habilidad, en dos palabras: si se puede aprender, los puntos que lleva o lo que falta.</summary>
    private (string Text, uint Color) NodeState(Role role, AdvSkillDef s)
    {
        var rank = Adv.Rank(role, s.Id);
        return Adv.CantLearn(role, s) switch
        {
            null => (Loc.T(rank > 0 ? "sktree.st_improve" : "sktree.st_learn"), Vg.Col(150, 236, 130)),
            "adv.skill_max" => (Loc.T("sktree.st_max"), Vg.Col(255, 216, 116)),
            _ when rank > 0 => (Loc.T("sktree.st_rank", rank, s.MaxRank), Vg.Col(176, 210, 250)),
            "adv.skill_level" => (Loc.T("sktree.st_level", s.MinLevel), Vg.Col(214, 180, 246)),
            "adv.skill_prev" => (Loc.T("sktree.st_prev"), Vg.Col(196, 184, 174)),
            "adv.skill_points" => (Loc.T("sktree.st_points"), Vg.Col(196, 184, 174)),
            _ => (Loc.T("sktree.st_away"), Vg.Col(196, 184, 174)),
        };
    }

    private void SkillTile(ImDrawListPtr dl, Role role, AdvSkillDef s, Vector2 pos, Vector2 size, float icon, bool wide, (List<string> Name, List<string> State, uint Color) text, float small, float tiny, float line, uint col)
    {
        var rank = Adv.Rank(role, s.Id);
        var why = Adv.CantLearn(role, s);
        var picked = treePick == s.Id;
        ImGui.SetCursorScreenPos(pos);
        if (ImGui.InvisibleButton("##skill" + s.Id, size))
            treePick = s.Id;
        var hovered = ImGui.IsItemHovered();
        if (hovered)
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        if (!ImGui.IsItemVisible())
            return;

        // Elegida, clara como en los menús; si se puede aprender, el borde late en verde.
        var pulse = 0.5f + (0.5f * MathF.Sin(Time * 3.6f));
        var end = pos + size;
        if (why == null)
            dl.AddRect(pos - new Vector2(1.6f * S), end + new Vector2(1.6f * S), Vg.Col(140, 236, 120, (int)(70 + (130 * pulse))), 8 * S, ImDrawFlags.None, 2.6f * S);
        Plate(dl, pos, end, picked ? ChosenColor : hovered ? BeamColor : UiKit.BoardColor, LabelSeed(s.Id), picked ? ChosenEdge : 0, picked ? 2.2f : 1.2f, 7, picked ? 0.5f : 0.8f);

        var words = ((text.Name.Count + text.State.Count) * line) + (13 * S);
        var tall = wide ? 0 : icon + words + (4 * S);
        var at = wide ? new Vector2(pos.X + (8 * S), pos.Y + ((size.Y - icon) / 2)) : new Vector2(pos.X + ((size.X - icon) / 2), pos.Y + ((size.Y - tall) / 2));
        if (rank > 0)
            dl.AddRectFilled(at - new Vector2(2.6f * S), at + new Vector2(icon + (2.6f * S)), rank >= s.MaxRank ? Vg.Col(250, 208, 104) : Vg.WithAlpha(col, 0.9f), (icon * 0.21f) + (2.6f * S));
        TreePainter.Node(dl, at, icon, s, Time, true);
        if (rank == 0 && why != null)
            TreePainter.Closed(dl, at, icon);

        // Nombre, gemas de los puntos y cómo está.
        var left = at.X + icon + (9 * S);
        var mid = pos.X + (size.X / 2);
        var y = wide ? pos.Y + ((size.Y - words) / 2) : at.Y + icon + (4 * S);
        void Row(string row, float px, uint color)
        {
            Write(dl, row, px, new Vector2(wide ? left : mid - (Measure(row, px).X / 2), y), color);
            y += line;
        }

        foreach (var row in text.Name)
            Row(row, small, picked ? ChosenText : rank > 0 || why == null ? Vg.Col(255, 248, 232) : Vg.Col(206, 196, 186));
        for (var p = 0; p < s.MaxRank; p++)
            TreePainter.Pip(dl, new Vector2(wide ? left + (5 * S) + (p * 12 * S) : mid + ((p - ((s.MaxRank - 1) / 2f)) * 12 * S), y + (6 * S)), 3.9f * S, p < rank, col);
        y += 13 * S;
        foreach (var row in text.State)
            Row(row, tiny, picked ? Vg.Darken(text.Color, 0.76f) : text.Color);
    }

    /// <summary>La ficha de la habilidad elegida: lo que da ahora y con un punto más, lo que hace en los combates y el botón de aprenderla.</summary>
    private void NodeCard(Role role, AdvSkillDef s)
    {
        var rank = Adv.Rank(role, s.Id);
        var why = Adv.CantLearn(role, s);
        var full = rank >= s.MaxRank;
        var label = Loc.T(rank > 0 ? "sktree.improve" : "sktree.learn");
        using var card = Card("treenode", true);
        // Estrecha, el botón va debajo para que el texto tenga sitio.
        var side = Math.Max(150 * S, ImGui.CalcTextSize(label).X + (58 * S));
        card.Body(62 * S, card.Inner < 440 * S ? card.Inner : side, () =>
        {
            var pos = ImGui.GetCursorScreenPos();
            ImGui.Dummy(new Vector2(58 * S));
            TreePainter.Node(ImGui.GetWindowDrawList(), pos, 58 * S, s, Time, true);
        }, () =>
        {
            var blue = new Vector4(0.6f, 0.84f, 1f, 1);
            ImGui.TextColored(Gold, Loc.T("adv.skill." + s.Id));
            InlineText(Dim, Loc.T("sktree.rank", rank, s.MaxRank));
            if (rank > 0)
                ImGui.TextColored(Good, Loc.T("adv.skill_now", EffectText(s.Effect, s.PerRank * rank)));
            if (!full)
                ImGui.TextColored(blue, Loc.T(rank > 0 ? "sktree.next" : "sktree.first", EffectText(s.Effect, s.PerRank * (rank + 1))));
            if (CombatSkills.Get(s.Id) is { } fight)
            {
                ImGui.TextColored(new Vector4(1f, 0.84f, 0.45f, 1), Loc.T(rank > 0 ? "sktree.in_fights" : "sktree.unlocks"));
                InlineText(new Vector4(0.6f, 0.76f, 1f, 1), SkillText.Cost(fight));
                ImGui.TextWrapped(SkillText.Describe(fight, 1 + (CombatSkill.PerRank * Math.Max(0, rank - 1))));
                if (s.MaxRank > 1)
                    ImGui.TextColored(Dim, Loc.T("sktree.stronger", (int)MathF.Round(CombatSkill.PerRank * 100)));
            }

            if (why != null)
                ImGui.TextColored(full ? Good : new Vector4(1f, 0.72f, 0.5f, 1), Loc.T(why, s.MinLevel));
        }, () =>
        {
            if (full)
            {
                SideDone();
                return;
            }

            var w = Math.Min(ImGui.GetContentRegionAvail().X, side);
            if (GameButton("treelearn", rank > 0 ? FontAwesomeIcon.ArrowUp : FontAwesomeIcon.Plus, label, AgainColor, new Vector2(w, GameButtonHeight), why == null, why == null, why == null ? null : Loc.T(why, s.MinLevel)) && Adv.Learn(role, s.Id))
                plugin.Service.Sounds.Play(Game.SoundCue.Buy);
        });
    }
}
