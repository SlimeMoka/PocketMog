using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace PocketMog.UI;

public static partial class UiKit
{
    public sealed record BigFont(float Times, Func<char, bool> Has, Func<IDisposable?> Push);

    public static List<BigFont> BigFonts { get; } = new();

    public static IDisposable? Crisp(string text, float px)
    {
        var times = px / ImGui.GetFontSize();
        if (times < 1.12f)
            return null;
        BigFont? best = null;
        foreach (var f in BigFonts)
        {
            if (!HasAll(f, text))
                continue;
            best = f;
            if (f.Times >= times * 0.9f)
                break;
        }

        return best?.Push();
    }

    private static bool HasAll(BigFont f, string text)
    {
        foreach (var c in text)
        {
            if (!f.Has(c))
                return false;
        }

        return true;
    }

    public static Vector2 Measure(string text, float px)
    {
        using var font = Crisp(text, px);
        return ImGui.CalcTextSize(text) * (px / ImGui.GetFontSize());
    }

    public static void Write(ImDrawListPtr dl, string text, float px, Vector2 at, uint col)
    {
        using var font = Crisp(text, px);
        dl.AddText(ImGui.GetFont(), px, at, col, text);
    }

    public static void BarName(Vg v, Vector2 at, float ax, float ay, string text)
    {
        var px = ImGui.GetFontSize() * 0.94f;
        var size = ImGui.CalcTextSize(text) * 0.94f;
        WriteOutlined(v.Dl, text, px, v.P(at) - new Vector2(size.X * ax, size.Y * ay), Vg.Col(255, 248, 226), Vg.Col(24, 20, 40, 230), 1.3f * S);
    }

    public static void WriteOutlined(ImDrawListPtr dl, string text, float px, Vector2 at, uint col, uint edge, float thick)
    {
        using var font = Crisp(text, px);
        var f = ImGui.GetFont();
        for (var i = 0; i < 12; i++)
        {
            var (s, c) = MathF.SinCos(i * MathF.Tau / 12);
            dl.AddText(f, px, at + (new Vector2(c, s) * thick), edge, text);
        }

        dl.AddText(f, px, at, col, text);
    }
}
