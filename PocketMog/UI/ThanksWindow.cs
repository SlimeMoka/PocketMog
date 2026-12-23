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
        var w = MathF.Min(560 * S, ImGui.GetMainViewport().Size.X * 0.9f);
        var t = (float)ImGui.GetTime();
        var at = ImGui.GetCursorScreenPos();
        var scene = new Vector2(w, MathF.Min(ThanksScene.Height * S, ImGui.GetMainViewport().Size.Y * 0.32f));
        ImGui.Dummy(scene);
        ThanksScene.Draw(ImGui.GetWindowDrawList(), at, scene, Service.Look(), t);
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
            ImGui.TextWrapped(Loc.T("thanks.done"));
            ImGui.Spacing();
            ImGui.TextWrapped(Loc.T("thanks.gift"));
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

    /// <summary>Las dos tarjetas de lo que se regala, repartidas a lo ancho.</summary>
    private static void Gifts(float w, float t)
    {
        var gap = 8 * S;
        var cw = (w - gap) / 2;
        var names = new[] { Loc.T("thanks.nuts"), Loc.T("thanks.stamps") };
        var counts = new[] { ThanksGift.Nuts, ThanksGift.Stamps };
        var textH = 0f;
        foreach (var n in names)
            textH = MathF.Max(textH, ImGui.CalcTextSize(n, false, cw - (12 * S)).Y);
        var ch = (62 * S) + ImGui.GetTextLineHeight() + textH + (12 * S);
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(w, ch));
        var dl = ImGui.GetWindowDrawList();
        var accents = new[] { Vg.Col(250, 204, 96), Vg.Col(246, 140, 176) };
        for (var i = 0; i < 2; i++)
        {
            var p = pos + new Vector2(i * (cw + gap), 0);
            var q = p + new Vector2(cw, ch);
            dl.AddRectFilled(p, q, Vg.WithAlpha(accents[i], 0.13f), 9 * S);
            dl.AddRect(p, q, Vg.WithAlpha(accents[i], 0.75f), 9 * S, ImDrawFlags.None, 1.4f * S);
            var icon = new Vg(dl, new Vector2((p.X + q.X) / 2, p.Y + (35 * S) + (MathF.Sin((t * 2) + i) * 1.6f * S)), 1.35f * S);
            switch (i)
            {
                case 0:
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
}
