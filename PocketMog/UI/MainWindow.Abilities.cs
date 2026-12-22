using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Localization;
using PocketMog.Pet;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

/// <summary>Las tarjetas de las habilidades de combate: las mismas en la ficha, en el árbol y como botones en los combates.</summary>
public sealed partial class MainWindow
{
    /// <summary>Una habilidad para enseñar. <c>Note</c>: lo que falta para tenerla o para poder usarla.</summary>
    private readonly record struct AbilityTile(CombatSkill Skill, float Boost, bool Known, string? Note = null, bool Usable = true, float Charge = -1);

    private const float AbilityIcon = 46;

    /// <summary>
    /// Rejilla de habilidades: dibujo, nombre, coste y lo que hace. Todas las de una fila miden lo mismo.
    /// Con <paramref name="buttons"/> se pueden pulsar; devuelve la pulsada (o -1).
    /// </summary>
    private int AbilityGrid(string id, IReadOnlyList<AbilityTile> tiles, float minWidth, int max, bool buttons)
    {
        var clicked = -1;
        if (tiles.Count == 0)
            return clicked;
        var gap = 7 * S;
        var avail = ImGui.GetContentRegionAvail().X;
        var cols = Math.Clamp((int)((avail + gap) / ((minWidth * S) + gap)), 1, Math.Min(max, tiles.Count));
        var w = MathF.Floor((avail - (gap * (cols - 1))) / cols);
        var pad = 8 * S;
        var icon = AbilityIcon * S;
        var fs = ImGui.GetFontSize();
        var wrap = w - (pad * 2) - icon - (9 * S);
        var dl = ImGui.GetWindowDrawList();
        var texts = tiles.Select(t => SkillText.Describe(t.Skill, t.Boost)).ToArray();
        var names = tiles.Select(t => WrapToWidth(SkillText.Name(t.Skill), wrap - ImGui.CalcTextSize(SkillText.Cost(t.Skill)).X - (12 * S), 1.05f)).ToArray();

        float HeightOf(int i)
        {
            var h = (names[i].Count * fs * 1.12f) + (3 * S) + ImGui.CalcTextSize(texts[i], false, wrap).Y;
            if (tiles[i].Note is { } note)
                h += (3 * S) + ImGui.CalcTextSize(note, false, wrap).Y;
            return Math.Max(icon, h) + (pad * 2);
        }

        for (var row = 0; row < tiles.Count; row += cols)
        {
            var n = Math.Min(cols, tiles.Count - row);
            var h = Enumerable.Range(row, n).Max(HeightOf);
            var start = ImGui.GetCursorScreenPos();
            for (var c = 0; c < n; c++)
            {
                var i = row + c;
                var tile = tiles[i];
                var s = tile.Skill;
                var pos = start + new Vector2(c * (w + gap), 0);
                ImGui.SetCursorScreenPos(pos);
                var hit = ImGui.InvisibleButton($"##{id}{s.Id}", new Vector2(w, h));
                if (!ImGui.IsItemVisible())
                    continue;
                var over = buttons && ImGui.IsItemHovered();
                var hot = over && tile.Usable;
                if (hot)
                    ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
                if (hit && buttons && tile.Usable)
                    clicked = i;
                var down = hot && ImGui.IsItemActive() ? new Vector2(0, 1.5f * S) : Vector2.Zero;
                var (a, b) = (pos + down, pos + down + new Vector2(w, h));
                var tint = AbilityPainter.Tint(s);
                var live = tile.Known && (tile.Usable || !buttons);
                var full = s.Limit && tile.Usable && buttons;
                if (full)
                {
                    var k = 0.5f + (0.5f * MathF.Sin(Time * 4));
                    for (var g = 3; g > 0; g--)
                        dl.AddRect(a - new Vector2(g * S), b + new Vector2(g * S), Vg.Col(255, 214, 110, (int)(40 + (60 * k) - (g * 10))), (7 + g) * S, ImDrawFlags.None, 1.6f * S);
                }

                var back = Vg.Mix(PanelColor, tint, live ? (hot ? 0.26f : 0.12f) : 0.02f);
                Plate(dl, a, b, live ? back : Vg.Darken(back, 0.22f), (uint)((i * 7919) + 13), live ? Vg.WithAlpha(s.Limit ? Vg.Col(255, 212, 110) : Vg.Mix(tint, Vg.Col(240, 214, 160), 0.4f), hot ? 1 : 0.7f) : Vg.Col(120, 112, 108, 120), hot ? 2 : 1.3f, 8, 0.8f);

                // El medidor del Límite llena la tarjeta por debajo.
                if (tile.Charge is >= 0 and < 1)
                    dl.AddRectFilled(new Vector2(a.X + (6 * S), b.Y - (6 * S)), new Vector2(a.X + (6 * S) + ((w - (12 * S)) * tile.Charge), b.Y - (3 * S)), Vg.Col(255, 206, 96), 2 * S);

                AbilityPainter.Icon(dl, a + new Vector2(pad, Math.Max(pad, (h - icon) / 2)), icon, s, Time, tile.Known);
                if (tile.Known && !live)
                    dl.AddRectFilled(a + new Vector2(pad, Math.Max(pad, (h - icon) / 2)), a + new Vector2(pad + icon, Math.Max(pad, (h - icon) / 2) + icon), Vg.Col(20, 14, 18, 130), 7 * S);
                var x = a.X + pad + icon + (9 * S);
                var y = a.Y + pad;
                var cost = SkillText.Cost(s);
                dl.AddText(new Vector2(b.X - pad - ImGui.CalcTextSize(cost).X, y), s.Limit ? Vg.Col(255, 214, 110) : live ? Vg.Col(146, 190, 255) : Vg.Col(150, 150, 160), cost);
                foreach (var line in names[i])
                {
                    Write(dl, line, fs * 1.05f, new Vector2(x, y), live ? Vg.Col(255, 246, 226) : Vg.Col(188, 180, 172));
                    y += fs * 1.12f;
                }

                y += 3 * S;
                dl.AddText(ImGui.GetFont(), fs, new Vector2(x, y), live ? Vg.Col(222, 212, 196) : Vg.Col(166, 158, 150), texts[i], wrap);
                if (tile.Note is { } msg)
                    dl.AddText(ImGui.GetFont(), fs, new Vector2(x, y + ImGui.CalcTextSize(texts[i], false, wrap).Y + (3 * S)), tile.Known ? Vg.Col(255, 190, 110) : Vg.Col(255, 170, 130), msg, wrap);
            }

            ImGui.SetCursorScreenPos(start);
            ImGui.Dummy(new Vector2(avail, h + (2 * S)));
        }

        return clicked;
    }

    /// <summary>Todas las de una clase: las que tiene y, con candado, qué hay que aprender en el árbol para tener las demás.</summary>
    private List<AbilityTile> ClassAbilities(Role role)
    {
        var spec = Adv.Spec(role);
        var list = new List<AbilityTile> { new(CombatSkills.LimitOf(role, spec), 1, true) };
        foreach (var s in CombatSkills.Of(role, spec))
        {
            var rank = s.Node == null ? 1 : Adv.Rank(role, s.Node);
            var boost = 1 + (CombatSkill.PerRank * Math.Max(0, rank - 1));
            string? note = null;
            if (rank == 0 && SkillCatalog.Skill(s.Node!) is { } def)
                note = Loc.T(Adv.Level(role) < def.MinLevel ? "cs.locked_level" : "cs.locked", def.MinLevel);
            list.Add(new AbilityTile(s, boost, rank > 0, note));
        }

        return list;
    }
}
