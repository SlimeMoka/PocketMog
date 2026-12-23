using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using PocketMog.Achievements;
using PocketMog.Localization;
using PocketMog.Pet;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

/// <summary>Colección (hallazgos, álbum y logros) y los títulos del armario.</summary>
public sealed partial class MainWindow
{
    private static readonly Vector4 NameColor = new(1f, 0.95f, 0.86f, 1);

    // ---------------- Armario: títulos ----------------

    private void DrawTitles()
    {
        var wear = Loc.T("prev.wear");
        var see = Loc.T("bgprev.view");
        using var grid = Cards("##titles", 285, 2);
        if (!grid.Open)
            return;
        foreach (var title in Catalog.Titles)
        {
            var has = Sim.Has(title.Id);
            var worn = Sim.TitleId == title.Id;
            using var card = grid.Next(worn);
            if (!card.Visible)
                continue;
            var medal = title.Achievement == null ? null : AchievementList.All.FirstOrDefault(a => a.Id == title.Achievement);
            card.Body(46 * S, SideWidth(wear, see), () =>
            {
                var size = 44 * S;
                var pos = ImGui.GetCursorScreenPos();
                ImGui.Dummy(new Vector2(size));
                var dl = ImGui.GetWindowDrawList();
                if (medal != null)
                    AchievementPainter.Medal(dl, pos + new Vector2(size / 2), size * 0.47f, medal, !has, Time);
                else
                {
                    AbilityPainter.Tile(dl, pos, size, Vg.Col(196, 150, 104), Vg.Col(200, 164, 120));
                    AchievementPainter.Crown(new Vg(dl, pos + new Vector2(size / 2, size * 0.54f), size / 46));
                }
            }, () =>
            {
                ImGui.TextColored(worn ? Gold : has ? NameColor : Dim, title.Id == "title_none" ? Loc.T("wardrobe.no_title") : Loc.T(title.NameKey, Sim.Pet.Name));
                if (medal != null)
                    ImGui.TextColored(has ? Good : Dim, Loc.T("shop.locked", AchievementName(title.Achievement!)));
            }, () =>
            {
                if (worn)
                    SideDone();
                else if (!has && SideButton(see + "##" + title.Id))
                    PreviewItem(title.Id);
                else if (has && SideButton(wear + "##" + title.Id))
                    Sim.Wear(title.Id);
            });
            if (!ImGui.IsMouseHoveringRect(card.Pos, card.Pos + new Vector2(card.Width, card.Height)) || !ImGui.IsWindowHovered() || AchievementOrigin(title) is not { } from)
                continue;
            UiKit.WrapTip(has ? from : from + "\n" + Loc.T("shop.locked", AchievementName(title.Achievement!)));
        }
    }

    // ---------------- Hallazgos ----------------

    private void DrawFinds()
    {
        var visited = Sim.Profile.VisitedMaps;
        var found = Sim.Profile.Owned.Count(FindCatalog.IsFind);
        var total = visited.Count * FindCatalog.PerMap;
        CollectionHead("findhead", FontAwesomeIcon.MapMarkedAlt, Vg.Col(235, 110, 100), Loc.T("find.summary", found, total, Sim.CompletedMaps, visited.Count), total == 0 ? 0 : found / (float)total,
            Service.CurrentMap == 0 ? null : Loc.T("find.here", FindCatalog.MapName(Service.CurrentMap), FindCatalog.PerMap - Sim.Missing(Service.CurrentMap), FindCatalog.PerMap));
        ImGui.Spacing();

        using var child = ImRaii.Child("##collection", Vector2.Zero, false);
        if (!child)
            return;

        using var wrapText = ImRaii.TextWrapPos(0);
        ImGui.SetScrollX(0);
        if (visited.Count == 0)
        {
            ImGui.TextColored(Dim, Loc.T("find.none"));
            return;
        }

        var look = Service.Look();
        var maps = visited.Select(m => (Map: m, Name: FindCatalog.MapName(m))).OrderByDescending(m => m.Map == Service.CurrentMap).ThenBy(m => m.Name, StringComparer.CurrentCulture);
        using var grid = Cards("##findmaps", 290, 2);
        if (!grid.Open)
            return;
        foreach (var (map, name) in maps)
        {
            using var id = ImRaii.PushId((int)map);
            var have = FindCatalog.PerMap - Sim.Missing(map);
            var here = map == Service.CurrentMap;
            using var card = grid.Next(here);
            if (!card.Visible)
                continue;
            using (ImRaii.TextWrapPos(ImGui.GetCursorPosX() + card.Inner))
                ImGui.TextColored(have == FindCatalog.PerMap ? Good : here ? Gold : NameColor, name);
            Bars.Progress(have / (float)FindCatalog.PerMap, new Vector2(card.Inner - (46 * S), 9 * S), have == FindCatalog.PerMap ? Vg.Col(120, 214, 110) : Vg.Col(235, 130, 110), $"{have}/{FindCatalog.PerMap}");
            ImGui.Spacing();

            // Los seis hallazgos caben siempre en una fila.
            var gap = 6 * S;
            var size = MathF.Min(46 * S, MathF.Floor((card.Inner - (gap * (FindCatalog.PerMap - 1))) / FindCatalog.PerMap));
            for (var i = 0; i < FindCatalog.PerMap; i++)
            {
                if (i > 0)
                    ImGui.SameLine(0, gap);
                var itemId = FindCatalog.Id(map, i);
                if (Sim.Has(itemId))
                {
                    Bars.ItemIcon(itemId, size, Time, buttonId: "##f" + i, look: look);
                    if (ImGui.IsItemHovered())
                        UiKit.WrapTip(Loc.T("item." + itemId));
                    continue;
                }

                var pos = ImGui.GetCursorScreenPos();
                ImGui.Dummy(new Vector2(size));
                var dl = ImGui.GetWindowDrawList();
                Slot(dl, pos, pos + new Vector2(size));
                Unknown(dl, pos + new Vector2(size / 2), size * 0.5f);
                if (ImGui.IsItemHovered())
                    UiKit.WrapTip(Loc.T("find.missing_" + ((FindKind)i).ToString().ToLowerInvariant()));
            }
        }
    }

    /// <summary>Cabecera de una parte de la colección: icono, cuenta y barra.</summary>
    private static void CollectionHead(string id, FontAwesomeIcon icon, uint tint, string text, float frac, string? extra = null)
    {
        using var card = Card(id);
        if (!card.Visible)
            return;
        var size = 42 * S;
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(size));
        var dl = ImGui.GetWindowDrawList();
        AbilityPainter.Tile(dl, pos, size, tint, Vg.Col(246, 206, 108));
        CenteredIcon(dl, icon, pos + new Vector2(size / 2), size * 0.46f, Vg.Col(255, 250, 236), 1.4f);
        ImGui.SameLine(0, 10 * S);
        ImGui.BeginGroup();
        var w = card.Inner - size - (10 * S);
        using (ImRaii.TextWrapPos(ImGui.GetCursorPosX() + w))
        {
            ImGui.TextColored(Gold, text);
            Bars.Progress(frac, new Vector2(w, 11 * S), tint);
            if (extra != null)
                ImGui.TextColored(Dim, extra);
        }

        ImGui.EndGroup();
    }

    /// <summary>Interrogación grabada, para lo que aún no se ha descubierto.</summary>
    private static void Unknown(ImDrawListPtr dl, Vector2 center, float px)
    {
        var ts = Measure("?", px);
        WriteOutlined(dl, "?", px, center - (ts / 2), Vg.Col(255, 236, 200, 120), Vg.Col(20, 10, 14, 120), S);
    }

    // ---------------- Logros ----------------

    private void DrawAchievements()
    {
        // Los del puerto no se enseñan hasta que se puede llegar a él.
        var list = AchievementList.All.Where(a => !a.Id.StartsWith("sea_", StringComparison.Ordinal) || Sea.Open || Service.Achievements.IsUnlocked(a.Id)).ToArray();
        var total = list.Length;
        var done = Service.Achievements.UnlockedCount;
        CollectionHead("achvhead", FontAwesomeIcon.Trophy, Vg.Col(225, 185, 80), Loc.T("achv.summary", done, total), done / (float)total);
        ImGui.Spacing();
        DrawItemPreview();
        achvFilter.Draw("achvfilter", done, total, Loc.T("filter.search_achv"));

        using var child = ImRaii.Child("##achvlist", Vector2.Zero, false);
        if (!child)
            return;

        using var wrapText = ImRaii.TextWrapPos(0);
        ImGui.SetScrollX(0);
        var see = Loc.T("prev.reward");
        using (var grid = Cards("##achv", 330, 2))
        {
            if (grid.Open)
            {
                foreach (var a in list)
                {
                    var unlocked = Service.Achievements.IsUnlocked(a.Id);
                    var secret = a.Hidden && !unlocked;
                    if (!achvFilter.Matches(unlocked, secret ? Loc.T("achv.hidden") : Loc.T(a.NameKey), secret ? null : Loc.T(a.DescKey), secret || !achvFilter.Searching ? null : string.Join(" ", AchievementRewards.Names(a.Id, Sim.Pet.Name))))
                        continue;
                    using var card = grid.Next();

                    // Los que quedan fuera de la vista solo reservan su sitio: con más de 200 logros se nota.
                    if (card.Visible)
                        AchievementCard(card, a, unlocked, secret, see);
                }
            }
        }

        achvFilter.DrawEmpty();
    }

    private void AchievementCard(CardScope card, AchievementDef a, bool unlocked, bool secret, string see)
    {
        var show = secret ? null : Catalog.RewardsOf(a.Id).FirstOrDefault(CanPreview);
        card.Body(60 * S, SideWidth(see), () =>
        {
            var medal = 58 * S;
            AchievementPainter.Medal(ImGui.GetWindowDrawList(), ImGui.GetCursorScreenPos() + new Vector2(medal / 2), (medal / 2) - (2 * S), a, !unlocked, Time);
            ImGui.Dummy(new Vector2(medal));
        }, () =>
        {
            ImGui.TextColored(unlocked ? AchievementToast.TierColor(a.Tier) : NameColor, secret ? Loc.T("achv.hidden") : Loc.T(a.NameKey));
            ImGui.TextColored(Dim, secret ? Loc.T("achv.hidden_desc") : Loc.T(a.DescKey));
            if (secret)
                return;
            var (cur, goal) = a.Progress(Sim.Data);
            if (goal > 1 && !unlocked)
            {
                var label = $"{cur}/{goal}";
                Bars.Progress(cur / (float)goal, new Vector2(MathF.Max(40 * S, ImGui.GetContentRegionAvail().X - ImGui.CalcTextSize(label).X - (12 * S)), 9 * S), Vg.Col(120, 170, 240), label);
            }

            var rewards = AchievementRewards.Names(a.Id, Sim.Pet.Name);
            if (rewards.Count > 0)
                ImGui.TextColored(unlocked ? Good : new Vector4(0.95f, 0.82f, 0.52f, 1), Loc.T("achv.reward", string.Join(", ", rewards)));
        }, show == null ? null : () =>
        {
            if (SideButton(see + "##" + a.Id))
                PreviewItem(show.Id, a.Id);
        });
    }

    // ---------------- Álbum de formas ----------------

    private void DrawAlbum()
    {
        var raised = AlbumForms.Count(Sim.Profile.FormsRaised.Contains);
        CollectionHead("albumhead", FontAwesomeIcon.BookOpen, Vg.Col(170, 130, 235), Loc.T("achv.album"), raised / (float)AlbumForms.Length, Loc.T("collection.album_count", raised, AlbumForms.Length));
        ImGui.Spacing();

        // Cada forma en su retrato, con el nombre en una placa; los nombres largos se parten en dos líneas.
        var gap = ImGui.GetStyle().ItemSpacing.X;
        var avail = ImGui.GetContentRegionAvail().X;
        var columns = Math.Max(2, (int)((avail + gap) / ((116 * S) + gap)));
        var width = MathF.Min(150 * S, MathF.Floor((avail - (gap * (columns - 1))) / columns));
        var line = ImGui.GetTextLineHeight();
        var pic = new Vector2(width - (12 * S), 118 * S);
        var size = new Vector2(width, pic.Y + (line * 2) + (18 * S));
        var n = 0;
        foreach (var form in AlbumForms)
        {
            if (n++ % columns != 0)
                ImGui.SameLine();
            var got = Sim.Profile.FormsRaised.Contains(form);
            var ascended = Sim.Profile.FormsAscended?.Contains(form) ?? false;
            var name = got ? FormText.Name(form, ascended) : "?";
            var pos = ImGui.GetCursorScreenPos();
            ImGui.Dummy(size);
            var hovered = ImGui.IsItemHovered();
            var dl = ImGui.GetWindowDrawList();
            CardBack(pos, size, got && ascended || hovered);
            var min = pos + new Vector2(6 * S);
            Slot(dl, min, min + pic);
            var mid = new Vector2(pos.X + (size.X / 2), min.Y);
            if (got)
            {
                TowerScenes.Glow(new Vg(dl, mid + new Vector2(0, pic.Y * 0.52f), S), 0, 0, 52, ascended ? Vg.Col(255, 214, 110) : Vg.Col(200, 160, 240), 1.2f);
                var pose = MogPose.Neutral;
                pose.Eyes = Eyes.Happy;
                pose.Sway = MathF.Sin(Time + (int)form) * 0.2f;
                dl.PushClipRect(min + new Vector2(2 * S), min + pic - new Vector2(2 * S), true);
                MogPainter.Draw(new Vg(dl, mid + new Vector2(0, pic.Y - (7 * S)), 0.76f * S), MogLook.Default with { Form = form, Ascended = ascended }, pose, Time);
                dl.PopClipRect();
            }
            else
            {
                Unknown(dl, mid + new Vector2(0, pic.Y / 2), 44 * S);
            }

            var parts = got ? SplitName(name, size.X - (10 * S)) : new[] { "???" };
            var y = min.Y + pic.Y + (6 * S) + ((2 - parts.Length) * line / 2);
            foreach (var part in parts)
            {
                var ts = ImGui.CalcTextSize(part);
                dl.AddText(new Vector2(mid.X - (ts.X / 2), y), got ? Vg.Col(255, 215, 120) : Vg.Col(190, 176, 160), part);
                y += line;
            }

            if (hovered)
                UiKit.WrapTip(got ? name : Loc.T("achv.album_unknown"));
        }
    }

    /// <summary>Parte un nombre en una o dos líneas para que quepa en <paramref name="width"/>.</summary>
    private static string[] SplitName(string name, float width)
    {
        var cut = name.LastIndexOf(' ');
        return ImGui.CalcTextSize(name).X <= width || cut < 0 ? new[] { name } : new[] { name[..cut], name[(cut + 1)..] };
    }
}
