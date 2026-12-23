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

/// <summary>El cuaderno de casos: las pistas que se tienen y los sospechosos, que se tachan pulsando en su cara.</summary>
public sealed partial class MainWindow
{
    private void CaseSection()
    {
        Section(Loc.T("case.book"), FontAwesomeIcon.Search);
        if (Town.Data.Case is not { } c)
        {
            ImGui.TextColored(Dim, Loc.T("case.quiet"));
            if (Town.Data.Cases > 0)
                ImGui.TextColored(Gold, Loc.T("case.solved", Town.Data.Cases));
            ImGui.Spacing();
            return;
        }

        var victim = Town.CaseVictim!;
        var go = Loc.T("town.go_there");
        if (!c.Active)
        {
            using var offer = Cards("##caseoffer", 250);
            if (!offer.Open)
                return;
            using var card = offer.Next(true);
            card.Body(38 * S, SideWidth(go), () => NeighborHead(victim, 38 * S, false), () =>
            {
                ImGui.TextColored(Gold, CaseName(c));
                ImGui.TextColored(Dim, Loc.T("case.offer", TownText.Name(victim)));
            }, () =>
            {
                if (SideButton(go, true, true))
                    GoToNeighbor(victim);
            });
            return;
        }

        ImGui.TextColored(Gold, CaseName(c));
        ImGui.TextColored(Town.CaseReady ? Good : Dim, Town.CaseReady ? Loc.T("case.ready", TownText.Name(victim)) : Loc.T("case.how"));
        using (var grid = Cards("##clues", 250))
        {
            if (grid.Open)
            {
                for (var i = 0; i < c.Clues.Count; i++)
                    ClueCard(grid, c.Clues[i], i, go);
            }
        }

        ImGui.TextColored(Gold, Loc.T("case.suspects"));
        ImGui.TextColored(Dim, Loc.T("case.cross"));
        SuspectRow(c);
        if (IconButton(FontAwesomeIcon.CommentDots, Loc.T("town.talk_to", TownText.Name(victim))))
            GoToNeighbor(victim);
        ImGui.Spacing();
    }

    private void ClueCard(CardGrid grid, CaseClue clue, int index, string go)
    {
        using var id = ImRaii.PushId("clue" + index);
        using var card = grid.Next(clue.Found);
        card.Body(
            38 * S,
            clue.Found ? 0 : SideWidth(go),
            () =>
            {
                if (clue.Witness != null)
                {
                    NeighborHead(clue.Witness, 38 * S, clue.Found);
                    return;
                }

                var pos = ImGui.GetCursorScreenPos();
                var size = 38 * S;
                ImGui.Dummy(new Vector2(size));
                var dl = ImGui.GetWindowDrawList();
                Slot(dl, pos, pos + new Vector2(size), clue.Found, 6);
                var v = new Vg(dl, pos + new Vector2(size / 2), size / 40);
                if (clue.Found)
                    ScenePainter.Trait(v, clue.Kind, clue.Says);
                else
                    ScenePainter.Lens(v, Time);
            },
            () =>
            {
                if (clue.Found)
                {
                    ImGui.TextUnformatted(ClueText(clue));
                    if (clue.Kind == "rumor")
                        ImGui.TextColored(Dim, Loc.T("case.rumor_tip"));
                    return;
                }

                ImGui.TextUnformatted(clue.Witness != null ? Loc.T("case.go_ask", TownText.Name(clue.Witness)) : Loc.T(clue.Night ? "town.need.look_night" : "town.need.look", TownText.Place(string.Empty, clue.Place)));
            },
            clue.Found ? null : () =>
            {
                if (!SideButton(go, true))
                    return;
                if (clue.Witness != null)
                    GoToNeighbor(clue.Witness);
                else
                    GoToThing("clue", index.ToString());
            });
    }

    private void GoToThing(string kind, string id)
    {
        Village.Talk.Close();
        Village.WalkToThing(kind, id);
    }

    /// <summary>Los siete sospechosos con sus tres costumbres. Pulsar en uno lo tacha o lo destacha.</summary>
    private void SuspectRow(TownCase c)
    {
        var all = Town.Suspects.ToList();
        var wide = ImGui.GetContentRegionAvail().X;
        var gap = 6 * S;
        var least = 74 * S;
        var cols = Math.Clamp((int)((wide + gap) / (least + gap)), 1, all.Count);
        var w = MathF.Min(104 * S, (wide - (gap * (cols - 1))) / cols);
        var line = ImGui.GetTextLineHeight();
        var icon = MathF.Min(20 * S, (w - (10 * S)) / 3);
        var h = (46 * S) + line + icon + (14 * S);
        var dl = ImGui.GetWindowDrawList();
        for (var i = 0; i < all.Count; i++)
        {
            var who = all[i];
            if (i % cols != 0)
                ImGui.SameLine(0, gap);
            var pos = ImGui.GetCursorScreenPos();
            if (ImGui.InvisibleButton("##suspect" + who, new Vector2(w, h)))
                Town.Cross(who);
            var over = ImGui.IsItemHovered();
            var crossed = c.Crossed.Contains(who);
            Slot(dl, pos, pos + new Vector2(w, h), over, 8);
            HeadAt(dl, pos + new Vector2((w - (44 * S)) / 2, 4 * S), 44 * S, who, !crossed);
            var name = TownText.Name(who);
            var scale = MathF.Min(1, (w - (6 * S)) / ImGui.CalcTextSize(name).X);
            dl.AddText(ImGui.GetFont(), ImGui.GetFontSize() * scale, pos + new Vector2((w - (ImGui.CalcTextSize(name).X * scale)) / 2, 50 * S), ImGui.GetColorU32(ImGuiCol.Text), name);
            var traits = CaseCatalog.Traits(who);
            for (var k = 0; k < 3; k++)
            {
                var kind = CaseCatalog.Kinds[k];
                var at = pos + new Vector2((w / 2) + ((k - 1) * icon * 1.12f), (54 * S) + line + (icon / 2));
                ScenePainter.Trait(new Vg(dl, at, icon / 34), kind, traits.Say(kind));
            }

            if (crossed)
            {
                dl.AddRectFilled(pos, pos + new Vector2(w, h), Vg.Col(24, 16, 22, 130), 8 * S);
                foreach (var (a, b) in new[] { (new Vector2(0.16f, 0.12f), new Vector2(0.84f, 0.84f)), (new Vector2(0.84f, 0.12f), new Vector2(0.16f, 0.84f)) })
                {
                    dl.AddLine(pos + (a * new Vector2(w, h)), pos + (b * new Vector2(w, h)), Vg.Col(70, 20, 26, 230), 6 * S);
                    dl.AddLine(pos + (a * new Vector2(w, h)), pos + (b * new Vector2(w, h)), Vg.Col(232, 76, 80), 3.4f * S);
                }
            }

            if (!over)
                continue;
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            WrapTip(name + "\n" + string.Join("\n", CaseCatalog.Kinds.Select(k => "· " + Loc.T($"case.trait.{k}.{traits.Say(k)}"))));
        }

        ImGui.Spacing();
    }
}
