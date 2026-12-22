using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.Pet;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

/// <summary>
/// Mensaje de gracias con regalo. Sale solo al entrar, únicamente en la versión de <see cref="ThanksGift"/>,
/// y se cierra con «Aceptar», que es cuando se cobra. En combate o en un contenido espera a que termine.
/// </summary>
public sealed class ThanksWindow : Window
{
    private readonly Plugin plugin;

    public ThanksWindow(Plugin plugin)
        : base("Pocket Mog###PocketMogThanks", ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoDocking | ImGuiWindowFlags.NoSavedSettings)
    {
        this.plugin = plugin;
        RespectCloseHotkey = false;
        ShowCloseButton = false;
    }

    private PetService Service => plugin.Service;

    /// <summary>Está abierta exactamente mientras quede el regalo por aceptar.</summary>
    public override void PreOpenCheck() => IsOpen = Service.Character != 0 && ThanksGift.Due(Service.Sim, NewsWindow.Installed);

    public override bool DrawConditions() => Plugin.InGame && !Service.Game.InDuty && !Service.Game.InCombat && !plugin.RescueWindow.IsOpen;

    public override void PreDraw()
    {
        WindowName = $"Pocket Mog · {Loc.T("thanks.title")}###PocketMogThanks";
        ImGui.SetNextWindowPos(ImGui.GetMainViewport().GetCenter(), ImGuiCond.Appearing, new Vector2(0.5f));
        UiKit.PushTheme();
    }

    public override void PostDraw() => UiKit.PopTheme();

    public override void Draw()
    {
        UiKit.WindowBack();
        var w = MathF.Min(500 * S, ImGui.GetMainViewport().Size.X * 0.9f);
        var t = (float)ImGui.GetTime();
        Party(new Vector2(w, 172 * S), t);
        ImGui.Spacing();

        ImGui.SetWindowFontScale(1.35f);
        var head = Loc.T("thanks.head");
        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + MathF.Max(0, (w - ImGui.CalcTextSize(head).X) / 2));
        ImGui.TextColored(Gold, head);
        ImGui.SetWindowFontScale(1f);
        ImGui.Spacing();

        var name = Service.Sim.Pet.Name;
        using (ImRaii.TextWrapPos(ImGui.GetCursorPosX() + w))
        {
            ImGui.TextWrapped(Loc.T("thanks.body", name));
            ImGui.Spacing();
            ImGui.TextWrapped(Loc.T("thanks.gift", name));
        }

        ImGui.Spacing();
        Gifts(w, t);
        ImGui.Spacing();
        using (ImRaii.TextWrapPos(ImGui.GetCursorPosX() + w))
        using (ImRaii.PushColor(ImGuiCol.Text, Dim))
            ImGui.TextWrapped(Loc.T("thanks.where"));
        ImGui.Spacing();

        var size = new Vector2(MathF.Min(w, 220 * S), 36 * S);
        ImGui.SetCursorPosX(ImGui.GetCursorPosX() + ((w - size.X) / 2));
        if (ActionButtonText(Loc.T("thanks.accept"), size, true) && ThanksGift.Accept(Service.Sim, NewsWindow.Installed))
        {
            // Se guarda en el momento: aunque el juego se cierre de golpe, no vuelve a salir.
            Service.Save();
            Service.Sounds.Play(SoundCue.Celebrate);
        }
    }

    /// <summary>Las tres tarjetas de lo que se regala, repartidas a lo ancho.</summary>
    private static void Gifts(float w, float t)
    {
        var gap = 8 * S;
        var cw = (w - (gap * 2)) / 3;
        var names = new[] { Loc.T("thanks.potion"), Loc.T("thanks.nuts"), Loc.T("thanks.stamps") };
        var counts = new[] { ThanksGift.Fantasias, ThanksGift.Nuts, ThanksGift.Stamps };
        var textH = 0f;
        foreach (var n in names)
            textH = MathF.Max(textH, ImGui.CalcTextSize(n, false, cw - (12 * S)).Y);
        var ch = (62 * S) + ImGui.GetTextLineHeight() + textH + (12 * S);
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(w, ch));
        var dl = ImGui.GetWindowDrawList();
        var accents = new[] { Vg.Col(206, 160, 255), Vg.Col(250, 204, 96), Vg.Col(246, 140, 176) };
        for (var i = 0; i < 3; i++)
        {
            var p = pos + new Vector2(i * (cw + gap), 0);
            var q = p + new Vector2(cw, ch);
            dl.AddRectFilled(p, q, Vg.WithAlpha(accents[i], 0.13f), 9 * S);
            dl.AddRect(p, q, Vg.WithAlpha(accents[i], 0.75f), 9 * S, ImDrawFlags.None, 1.4f * S);
            var icon = new Vg(dl, new Vector2((p.X + q.X) / 2, p.Y + (35 * S) + (MathF.Sin((t * 2) + i) * 1.6f * S)), 1.35f * S);
            switch (i)
            {
                case 0:
                    ItemPainter.Fantasia(icon, t);
                    break;
                case 1:
                    ItemPainter.GoldNut(icon, t);
                    break;
                default:
                    ItemPainter.KupoStamp(icon, t);
                    break;
            }

            var count = "×" + counts[i];
            var cs = ImGui.CalcTextSize(count);
            dl.AddText(new Vector2(p.X + ((cw - cs.X) / 2), p.Y + (62 * S)), ImGui.GetColorU32(Gold), count);
            var ns = ImGui.CalcTextSize(names[i], false, cw - (12 * S));
            var at = new Vector2(p.X + ((cw - ns.X) / 2), p.Y + (64 * S) + cs.Y);
            dl.AddText(ImGui.GetFont(), ImGui.GetFontSize(), at, ImGui.GetColorU32(ImGuiCol.Text), names[i], cw - (12 * S));
        }
    }

    /// <summary>Tu moogle celebrándolo con dos amigos, entre regalos, guirnaldas y confeti.</summary>
    private void Party(Vector2 size, float t)
    {
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(size);
        var dl = ImGui.GetWindowDrawList();
        var max = pos + size;
        dl.PushClipRect(pos, max, true);
        var top = Vg.Col(120, 92, 190);
        var low = Vg.Col(255, 178, 160);
        dl.AddRectFilledMultiColor(pos, max, top, top, low, low);
        var k = size.Y / 172;
        var v = new Vg(dl, new Vector2((pos.X + max.X) / 2, max.Y - (20 * k)), k);
        var half = size.X / 2 / k;

        // Rayos que giran despacio detrás del moogle.
        for (var i = 0; i < 14; i++)
        {
            var a = (t * 0.12f) + (i * MathF.Tau / 14);
            v.Tri(0, -60, MathF.Cos(a) * 420, -60 + (MathF.Sin(a) * 420), MathF.Cos(a + 0.2f) * 420, -60 + (MathF.Sin(a + 0.2f) * 420), Vg.Col(255, 240, 200, 30));
        }

        v.Circle(0, -58, 74, Vg.Col(255, 240, 200, 40));
        v.Ellipse(0, 26, half * 1.2f, 40, Vg.Col(120, 190, 120), Vg.Col(76, 140, 92), 2);
        v.Ellipse(-half * 0.5f, 6, half * 0.5f, 12, Vg.Col(146, 210, 138));
        v.Ellipse(half * 0.55f, 10, half * 0.45f, 12, Vg.Col(146, 210, 138));

        // Banderines.
        var flags = new[] { Vg.Col(255, 112, 122), Vg.Col(255, 214, 104), Vg.Col(126, 206, 150), Vg.Col(116, 184, 246), Vg.Col(206, 150, 246) };
        var n = Math.Max(8, (int)(half / 13));
        Vector2 Rope(float f)
        {
            var arc = f * 3 % 1;
            return new Vector2(-half + (f * half * 2), -146 + (MathF.Sin(arc * MathF.PI) * 13));
        }

        for (var i = 0; i < n * 3; i++)
        {
            var a = Rope(i / (n * 3f));
            var b = Rope(MathF.Min(0.9999f, (i + 1) / (n * 3f)));
            v.Line(a.X, a.Y, b.X, b.Y, Vg.Col(96, 60, 84), 1.4f);
        }

        for (var i = 0; i < n * 2; i++)
        {
            var p = Rope((i + 0.5f) / (n * 2f));
            var s = MathF.Sin((t * 2.4f) + i) * 1.6f;
            v.Tri(p.X - 5.4f, p.Y, p.X + 5.4f, p.Y, p.X + s, p.Y + 12, flags[i % flags.Length], Vg.Col(96, 60, 84), 1);
        }

        // Regalos a los lados.
        ItemPainter.GiftBox(v.At(new Vector2(-half * 0.8f, 4), 0, 1.35f), Vg.Col(120, 184, 246), Vg.Col(255, 226, 120));
        ItemPainter.GiftBox(v.At(new Vector2((-half * 0.8f) + 26, 9), 0, 0.95f), Vg.Col(255, 150, 176), Vg.Col(255, 250, 240));
        ItemPainter.GiftBox(v.At(new Vector2(half * 0.82f, 5), 0, 1.3f), Vg.Col(150, 212, 140), Vg.Col(255, 120, 130));
        ItemPainter.GiftBox(v.At(new Vector2((half * 0.82f) - 27, 9), 0, 0.9f), Vg.Col(206, 160, 250), Vg.Col(255, 226, 120));

        MogPose Cheer(float seed)
        {
            var p = MogPose.Neutral;
            p.Jump = MathF.Abs(MathF.Sin((t * 3.4f) + seed)) * 9;
            p.ArmL = 18 + (MathF.Sin((t * 9) + seed) * 6);
            p.ArmR = 18 - (MathF.Sin((t * 9) + seed) * 6);
            p.Wing = MathF.Sin((t * 14) + seed) * 0.5f;
            p.Eyes = Eyes.Happy;
            p.Mouth = Mouth.Open;
            p.Blush = 1.2f;
            return p;
        }

        var side = MathF.Min(92, half * 0.42f);
        MogPainter.Draw(v.At(new Vector2(-side, 0), 0, 0.92f), MogLook.Default with { Stage = Stage.Child, Pom = "pom_yellow", Fur = "fur_cream" }, Cheer(1.4f), t + 3);
        MogPainter.Draw(v.At(new Vector2(side, 0), 0, 0.92f), MogLook.Default with { Stage = Stage.Child, Pom = "pom_blue", Fur = "fur_pink" }, Cheer(2.7f), t + 7);
        var mine = Service.Look();
        if (mine.Stage == Stage.Egg)
            mine = mine with { Stage = Stage.Baby };
        MogPainter.Draw(v.At(new Vector2(0, 6), 0, 1.18f), mine with { Sick = false, Busy = true }, Cheer(0), t);

        // Confeti.
        for (var i = 0; i < 46; i++)
        {
            var f = ((t * (0.1f + (i % 5 * 0.018f))) + (i * 0.377f)) % 1;
            var x = -half + ((i * 0.6180339f % 1) * half * 2) + (MathF.Sin((t * 1.6f) + i) * 7);
            var c = v.At(new Vector2(x, -160 + (f * 196)), (t * 2.4f) + i, 1);
            c.Stretch = new Vector2(1, MathF.Abs(MathF.Cos((t * 4) + i)) + 0.15f);
            c.Rect(-2.4f, -1.5f, 2.4f, 1.5f, Vg.WithAlpha(flags[i % flags.Length], 0.95f));
        }

        dl.PopClipRect();
        dl.AddRect(pos, max, Vg.Col(255, 220, 150, 170), 0, ImDrawFlags.None, 1.6f * S);
    }
}
