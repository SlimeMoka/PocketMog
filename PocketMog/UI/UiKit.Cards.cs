using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;

namespace PocketMog.UI;

public readonly record struct DotPart(string Text, Vector4 Color, string? Tip = null);

public sealed class CardScope : IDisposable
{
    private readonly uint key;
    private readonly float pad;
    private bool alone = true;

    internal CardScope(uint key, bool gold, float minHeight)
    {
        this.key = key;
        pad = 9 * UiKit.S;
        Pos = ImGui.GetCursorScreenPos();
        Width = Math.Max(40 * UiKit.S, ImGui.GetContentRegionAvail().X);
        var known = UiKit.CardHeight(key);
        Height = Math.Max(minHeight, known);
        Visible = known <= 0 || ImGui.IsRectVisible(Pos, Pos + new Vector2(Width, Height));
        if (!Visible)
            return;
        UiKit.CardBack(Pos, new Vector2(Width, Height), gold);
        ImGui.SetCursorScreenPos(Pos + new Vector2(pad));
        ImGui.BeginGroup();
    }

    public Vector2 Pos { get; }

    public float Width { get; }

    public float Inner => Width - (pad * 2);

    public float InnerHeight => Height - (pad * 2);

    public float Height { get; }

    public bool Visible { get; }

    public void Body(float iconWidth, float sideWidth, Action icon, Action center, Action? side = null, bool alone = true)
    {
        this.alone = alone;
        if (!Visible)
            return;
        var under = side != null && Inner - iconWidth - sideWidth < 150 * UiKit.S;
        var columns = side != null && !under ? 3 : 2;
        using (ImRaii.PushStyle(ImGuiStyleVar.CellPadding, new Vector2(5 * UiKit.S, 0)))
        {
            using var table = ImRaii.Table("##card" + key, columns, ImGuiTableFlags.NoPadOuterX | ImGuiTableFlags.NoSavedSettings, new Vector2(Inner, 0));
            if (!table)
                return;
            ImGui.TableSetupColumn("##i", ImGuiTableColumnFlags.WidthFixed, iconWidth);
            ImGui.TableSetupColumn("##c", ImGuiTableColumnFlags.WidthStretch);
            if (columns == 3)
                ImGui.TableSetupColumn("##s", ImGuiTableColumnFlags.WidthFixed, sideWidth);
            ImGui.TableNextColumn();
            Middle(1, icon);
            ImGui.TableNextColumn();
            using (ImRaii.TextWrapPos(0))
            {
                Middle(2, () =>
                {
                    center();
                    if (under)
                    {
                        UiKit.SideStart(true, sideWidth);
                        side!();
                    }
                });
            }

            if (columns == 3)
            {
                ImGui.TableNextColumn();
                UiKit.SideStart(false, sideWidth);
                Middle(3, side!);
            }
        }
    }

    private float Part(uint part) => UiKit.CardHeight(key ^ (part * 0x9E3779B1));

    private void Middle(uint part, Action draw)
    {
        var k = key ^ (part * 0x9E3779B1);
        var known = Part(part);

        var room = alone ? InnerHeight : Math.Max(Part(1), Math.Max(Part(2), Part(3)));
        if (known > 0 && known < room - 1)
            ImGui.SetCursorPosY(ImGui.GetCursorPosY() + MathF.Floor((room - known) / 2));
        ImGui.BeginGroup();
        draw();
        ImGui.EndGroup();
        UiKit.MeasureCard(k, ImGui.GetItemRectSize().Y);
    }

    public void Dispose()
    {
        var own = UiKit.CardHeight(key);
        if (Visible)
        {
            ImGui.EndGroup();
            own = ImGui.GetItemRectMax().Y - Pos.Y + pad;
        }

        UiKit.MeasureCard(key, own);
        ImGui.SetCursorScreenPos(Pos);
        ImGui.Dummy(new Vector2(Width, Math.Max(own, Height)));
    }
}

public readonly ref struct CardGrid
{
    private readonly uint seed;
    private readonly ImRaii.TableDisposable table;
    private readonly float minHeight;

    internal CardGrid(string id, float minWidth, int max, float minHeight)
    {
        seed = ImGui.GetID(id);
        this.minHeight = minHeight;
        var gap = 7 * UiKit.S;
        Columns = Limit.Clamp((int)((ImGui.GetContentRegionAvail().X + gap) / (minWidth + gap)), 1, max);
        using (ImRaii.PushStyle(ImGuiStyleVar.CellPadding, new Vector2(gap / 2, gap / 2)))
            table = ImRaii.Table(id, Columns, ImGuiTableFlags.SizingStretchSame | ImGuiTableFlags.NoPadOuterX | ImGuiTableFlags.NoSavedSettings);
        Open = table;
    }

    public int Columns { get; }

    public bool Open { get; }

    public CardScope Next(bool gold = false)
    {
        ImGui.TableNextColumn();
        return new CardScope(seed + ((uint)(ImGui.TableGetRowIndex() + 1) * 2654435761), gold, minHeight);
    }

    public void Dispose() => table.Dispose();
}

public static partial class UiKit
{
    private static readonly Dictionary<uint, (float Last, float Now, int Frame)> CardSizes = new();

    private static bool sideRow;
    private static bool sideFirst;
    private static float sideWidth;

    internal static float CardHeight(uint key)
    {
        if (!CardSizes.TryGetValue(key, out var c))
            return 0;
        return c.Frame == ImGui.GetFrameCount() ? c.Last : c.Now;
    }

    internal static void MeasureCard(uint key, float height)
    {
        var frame = ImGui.GetFrameCount();
        CardSizes.TryGetValue(key, out var c);
        CardSizes[key] = c.Frame == frame ? (c.Last, Math.Max(c.Now, height), frame) : (c.Now, height, frame);
    }

    internal static void CardBack(Vector2 pos, Vector2 size, bool gold)
    {
        var dl = ImGui.GetWindowDrawList();
        if (!ImGui.IsRectVisible(pos, pos + size))
            return;
        var seed = SeedOf(size) + (uint)(ImGui.GetCursorPosY() / (40 * S)) + ((uint)(ImGui.GetCursorPosX() / (90 * S)) * 13);
        var veilFrom = dl.VtxBuffer.Size;
        Plate(dl, pos, pos + size, BoardColor, seed, gold ? ChosenEdge : 0, gold ? 1.9f : 1.3f, 8);
        Veil(dl, veilFrom, PanelVeil);
        if (size.X < 90 * S || size.Y < 44 * S)
            return;
        if (Classic && seed % 3 != 1 && size.X > 150 * S)
        {
            var left = seed % 2 == 0;
            Moss(dl, new Vector2(left ? pos.X + (24 * S) : pos.X + size.X - (30 * S), pos.Y + size.Y - S), 28 * S, seed, true);
        }

        var n = 5.2f * S;
        Nail(dl, pos + new Vector2(n), 1.5f);
        Nail(dl, pos + new Vector2(size.X - n, n), 1.5f);
        Nail(dl, pos + new Vector2(n, size.Y - n), 1.5f);
        Nail(dl, pos + size - new Vector2(n), 1.5f);
    }

    public static CardGrid Cards(string id, float minWidth, int max = 3, float minHeight = 0) => new(id, minWidth * S, max, minHeight * S);

    public static CardScope Card(string id, bool gold = false) => new(ImGui.GetID(id), gold, 0);

    internal static void SideStart(bool row, float width)
    {
        sideRow = row;
        sideFirst = true;
        sideWidth = width;
    }

    private static void SideNext(float width)
    {
        if (sideRow)
        {
            if (!sideFirst)
                ImGui.SameLine(0, 8 * S);
            WrapIfNeeded(width);
        }
        else if (width < sideWidth)
        {
            ImGui.SetCursorPosX(ImGui.GetCursorPosX() + ((sideWidth - width) / 2));
        }

        sideFirst = false;
    }

    public static float SideWidth(params string[] labels)
    {
        var w = 64 * S;
        foreach (var label in labels)
            w = Math.Max(w, ImGui.CalcTextSize(label).X + (ImGui.GetStyle().FramePadding.X * 2) + (8 * S));
        return w;
    }

    public static float PairWidth(string first, string second)
        => ImGui.CalcTextSize(first).X + ImGui.CalcTextSize(second).X + (20 * S);

    public static bool SideButton(string label, bool enabled = true, bool gold = false)
    {
        var hash = label.IndexOf("##", StringComparison.Ordinal);
        var shown = hash >= 0 ? label[..hash] : label;
        var w = sideRow ? ImGui.CalcTextSize(shown).X + (ImGui.GetStyle().FramePadding.X * 2) + (8 * S) : sideWidth;
        SideNext(w);
        using var off = ImRaii.Disabled(!enabled);
        using var col = GoldColors(gold && enabled);
        return UiKit.Button(label, new Vector2(w, ImGui.GetFrameHeight()));
    }

    public static int SidePair(string first, string second)
    {
        if (sideRow)
            return SideButton(first) ? 1 : SideButton(second) ? 2 : 0;
        var gap = 4 * S;
        float Need(string label) => ImGui.CalcTextSize(label).X + (8 * S);
        var left = Math.Max(Math.Min((sideWidth - gap) * 0.4f, sideWidth - gap - Need(second)), Need(first));
        var right = Math.Max(sideWidth - gap - left, Need(second));
        SideNext(left + gap + right);
        using var pad = ImRaii.PushStyle(ImGuiStyleVar.FramePadding, new Vector2(2 * S, ImGui.GetStyle().FramePadding.Y));
        var size = ImGui.GetFrameHeight();
        var one = UiKit.Button(first, new Vector2(left, size));
        ImGui.SameLine(0, gap);
        return UiKit.Button(second, new Vector2(right, size)) ? 2 : one ? 1 : 0;
    }

    public static void SideDone()
    {
        var size = ImGui.GetFrameHeight() * 1.2f;
        SideNext(size);
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(size));
        CenteredIcon(ImGui.GetWindowDrawList(), FontAwesomeIcon.CheckCircle, pos + new Vector2(size / 2), size * 0.9f, ImGui.ColorConvertFloat4ToU32(Good), 1.5f);
    }

    public static void SidePrice(Action coin, string price, Vector4 color)
    {
        var space = 5 * S;
        SideNext(ImGui.GetTextLineHeight() + space + ImGui.CalcTextSize(price).X);
        ImGui.BeginGroup();
        coin();
        ImGui.SameLine(0, space);
        ImGui.TextColored(color, price);
        ImGui.EndGroup();
    }

    private static ImRaii.ColorDisposable GoldColors(bool on) => ImRaii.PushColor(ImGuiCol.Button, new Vector4(0.62f, 0.46f, 0.12f, 1), on)
        .Push(ImGuiCol.ButtonHovered, new Vector4(0.75f, 0.57f, 0.18f, 1), on)
        .Push(ImGuiCol.ButtonActive, new Vector4(0.85f, 0.66f, 0.25f, 1), on);

    public static bool ActionButton(FontAwesomeIcon icon, string label, bool gold = false, bool list = false)
    {
        using var col = GoldColors(gold);
        return IconButton(icon, label, list: list);
    }

    public static bool ActionButtonText(string label, Vector2 size, bool gold)
    {
        using var col = GoldColors(gold);
        return UiKit.Button(label, size);
    }

    public static Vector2 IconBox(Vector2 size, bool dim = false)
    {
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(size);
        Slot(ImGui.GetWindowDrawList(), pos, pos + size, false, 6, dim ? 0.55f : 1);
        return pos;
    }

    public static void DotLine(float width, params DotPart[] parts)
    {
        var dl = ImGui.GetWindowDrawList();
        var start = ImGui.GetCursorScreenPos();
        var line = ImGui.GetTextLineHeight();
        var step = line + (3 * S);
        if (width <= 0)
            width = ImGui.GetContentRegionAvail().X;
        const string dot = "  ·  ";
        var dotW = ImGui.CalcTextSize(dot).X;
        var (x, y) = (0f, 0f);
        foreach (var part in parts)
        {
            if (part.Text.Length == 0)
                continue;
            var w = ImGui.CalcTextSize(part.Text).X;
            if (x > 0)
            {
                if (x + dotW + w > width)
                {
                    x = 0;
                    y += step;
                }
                else
                {
                    dl.AddText(start + new Vector2(x, y), ImGui.ColorConvertFloat4ToU32(Dim), dot);
                    x += dotW;
                }
            }

            var at = start + new Vector2(x, y);
            var h = line;
            if (w > width)
            {
                h = ImGui.CalcTextSize(part.Text, false, width).Y;
                w = width;
            }

            dl.AddText(ImGui.GetFont(), ImGui.GetFontSize(), at, ImGui.ColorConvertFloat4ToU32(part.Color), part.Text, h > line ? width : 0);
            if (part.Tip != null && ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(at, at + new Vector2(w, h)))
                WrapTip(part.Tip);
            x += w;
            y += h - line;
        }

        ImGui.Dummy(new Vector2(width, y + line));
    }

    public static float ActionRowHeight(string text, string button, float width)
    {
        var bw = ImGui.CalcTextSize(button).X + (ImGui.GetStyle().FramePadding.X * 2) + (6 * S);
        return Math.Max(ImGui.GetFrameHeight(), ImGui.CalcTextSize(text, false, Math.Max(50 * S, width - (26 * S) - bw - (10 * S))).Y);
    }

    public static bool ActionRow(FontAwesomeIcon icon, uint accent, string text, string button, bool gold, float width)
    {
        var dl = ImGui.GetWindowDrawList();
        var pos = ImGui.GetCursorScreenPos();
        var hash = button.IndexOf("##", StringComparison.Ordinal);
        var bw = ImGui.CalcTextSize(hash >= 0 ? button[..hash] : button).X + (ImGui.GetStyle().FramePadding.X * 2) + (6 * S);
        var bh = ImGui.GetFrameHeight();
        var x = 26 * S;
        var wrap = Math.Max(50 * S, width - x - bw - (10 * S));
        var th = ImGui.CalcTextSize(text, false, wrap).Y;
        var h = Math.Max(bh, th);
        CenteredIcon(dl, icon, pos + new Vector2(10 * S, h / 2), 16 * S, Vg.Lighten(accent, 0.15f));
        dl.AddText(ImGui.GetFont(), ImGui.GetFontSize(), pos + new Vector2(x, (h - th) / 2), ImGui.GetColorU32(ImGuiCol.Text), text, wrap);
        ImGui.SetCursorScreenPos(pos + new Vector2(width - bw, (h - bh) / 2));
        bool clicked;
        using (GoldColors(gold))
            clicked = UiKit.Button(button, new Vector2(bw, bh));
        ImGui.SetCursorScreenPos(pos);
        ImGui.Dummy(new Vector2(width, h));
        return clicked;
    }

    public enum HelpClick
    {
        None,
        Close,
        More,
    }

    public const char HelpTitle = '\u0001';

    public static HelpClick HelpBox(string id, IReadOnlyList<string> texts, string close, string? more = null)
    {
        var avail = ImGui.GetContentRegionAvail();
        var pad = 10 * S;
        var gap = 7 * S;
        var bar = ImGui.GetStyle().ScrollbarSize;
        var wrap = Math.Max(60 * S, avail.X - (pad * 2) - bar);
        var button = ImGui.GetFrameHeight();
        var count = more != null ? 1 : texts.Count;
        var h = 0f;
        for (var i = 0; i < count; i++)
            h += ImGui.CalcTextSize(HelpLine(texts[i]).Text, false, wrap).Y + gap;
        var frame = (pad * 2) + button;
        var textH = Math.Min(h, Math.Max(60 * S, (avail.Y * 0.5f) - frame));
        var start = ImGui.GetCursorPos();
        var corner = ImGui.GetCursorScreenPos();
        var size = new Vector2(avail.X, textH + frame);
        CardBack(corner, size, true);

        ImGui.SetCursorPos(start + new Vector2(pad));
        using (var child = ImRaii.Child("##help" + id, new Vector2(wrap + bar, textH), false))
        {
            if (child)
            {
                using var spacing = ImRaii.PushStyle(ImGuiStyleVar.ItemSpacing, new Vector2(8 * S, gap));
                var dl = ImGui.GetWindowDrawList();
                for (var i = 0; i < count; i++)
                {
                    var (title, text) = HelpLine(texts[i]);
                    var at = ImGui.GetCursorScreenPos();
                    using (ImRaii.TextWrapPos(wrap))
                        ImGui.TextUnformatted(text);
                    if (title != null && ImGui.CalcTextSize(title).X < wrap)
                        dl.AddText(at, ImGui.ColorConvertFloat4ToU32(Gold), title);
                }

                if (ImGui.GetScrollY() < ImGui.GetScrollMaxY() - 1)
                {
                    var (p, q) = (ImGui.GetWindowPos(), ImGui.GetWindowPos() + new Vector2(wrap + (4 * S), textH));
                    var (clear, solid) = (BoardColor & 0x00FFFFFF, BoardColor | 0xFF000000);
                    dl.AddRectFilledMultiColor(new Vector2(p.X, q.Y - (30 * S)), q, clear, clear, solid, solid);
                }
            }
        }

        ImGui.SetCursorPos(start + new Vector2(pad, pad + textH));
        var clicked = UiKit.Button(close + "##closehelp") ? HelpClick.Close : HelpClick.None;
        if (more != null)
        {
            ImGui.SameLine(0, 8 * S);
            if (UiKit.Button(more + "##morehelp"))
                clicked = HelpClick.More;
        }

        ImGui.SetCursorPos(start);
        ImGui.Dummy(size);
        ImGui.Spacing();
        return clicked;
    }

    private static (string? Title, string Text) HelpLine(string line)
    {
        var cut = line.IndexOf(HelpTitle);
        return cut < 0 ? (null, line) : (line[..cut] + ":", line[..cut] + ": " + line[(cut + 1)..]);
    }

    private static readonly Dictionary<uint, bool> HeadersOpen = new();

    public static bool PlateHeader(string id, string text, FontAwesomeIcon icon, bool open = false, bool? force = null)
    {
        var key = ImGui.GetID(id);
        if (force != null)
            HeadersOpen[key] = force.Value;
        else if (HeadersOpen.TryGetValue(key, out var was))
            open = was;
        open = force ?? open;

        var pos = ImGui.GetCursorScreenPos();
        var size = new Vector2(Math.Max(60 * S, ImGui.GetContentRegionAvail().X), ImGui.GetFrameHeight() + (6 * S));
        if (ImGui.InvisibleButton("##head" + id, size))
            HeadersOpen[key] = open = !open;
        if (!ImGui.IsItemVisible())
            return open;
        var hovered = ImGui.IsItemHovered();
        if (hovered)
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        var dl = ImGui.GetWindowDrawList();
        Plate(dl, pos, pos + size, open || hovered ? BeamColor : BoardColor, key, open ? ChosenEdge : 0, open ? 1.6f : 1.2f, 7, 0.8f);
        var r = size.Y * 0.36f;
        var c = new Vector2(pos.X + (8 * S) + r, pos.Y + (size.Y / 2));
        IconMedal(dl, icon, c, r + S, Vg.Col(216, 142, 56), true, false);
        RichIcon(dl, open ? FontAwesomeIcon.ChevronDown : FontAwesomeIcon.ChevronRight, new Vector2(pos.X + size.X - (16 * S), c.Y), 12 * S, Vg.Col(255, 212, 96), 1);
        var fs = ImGui.GetFontSize();
        var left = c.X + r + (9 * S);
        var room = pos.X + size.X - (28 * S) - left;
        var px = Math.Min(fs, fs * room / Math.Max(1, ImGui.CalcTextSize(text).X));
        Write(dl, text, px, new Vector2(left, c.Y - (Measure(text, px).Y / 2)), open ? Vg.Col(255, 226, 140) : Vg.Col(255, 246, 228));
        return open;
    }

    public static bool FoldSection(string id, string text, FontAwesomeIcon icon, string? note, ref bool open)
    {
        var start = ImGui.GetCursorScreenPos();
        var width = ImGui.GetContentRegionAvail().X;
        Section(text, icon, note, open ? FontAwesomeIcon.ChevronDown : FontAwesomeIcon.ChevronRight);
        var after = ImGui.GetCursorScreenPos();
        var h = after.Y - start.Y - ImGui.GetStyle().ItemSpacing.Y;
        ImGui.SetCursorScreenPos(start);
        if (ImGui.InvisibleButton("##fold" + id, new Vector2(width, Math.Max(ImGui.GetTextLineHeight(), h))))
            open = !open;
        if (ImGui.IsItemHovered())
            ImGui.GetWindowDrawList().AddRectFilled(start, start + new Vector2(width, h), Vg.Col(255, 255, 255, 16), 5 * S);
        ImGui.SetCursorScreenPos(after);
        ImGui.Dummy(Vector2.Zero);
        return open;
    }
}
