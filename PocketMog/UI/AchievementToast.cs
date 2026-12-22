using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using PocketMog.Achievements;
using PocketMog.Localization;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>
/// Ventana emergente arriba en el centro de la pantalla cuando consigues un logro, con el premio.
/// Enseña los logros de uno en uno, unos segundos cada uno, aunque la ventana grande esté cerrada.
/// </summary>
public sealed class AchievementToast : Window
{
    private const double ShowSeconds = 5;

    private readonly Plugin plugin;
    private AchievementDef? current;
    private DateTime shownUtc;

    public AchievementToast(Plugin plugin)
        : base("##PocketMogAchievementToast",
            ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoInputs | ImGuiWindowFlags.NoNav
            | ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoFocusOnAppearing
            | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoMove)
    {
        this.plugin = plugin;
        IsOpen = true;
        RespectCloseHotkey = false;
        BgAlpha = 0.92f;
    }

    public override bool DrawConditions()
    {
        // Los logros esperan en la cola hasta que entras con el personaje.
        if (!Plugin.InGame)
            return false;
        if (current != null && (DateTime.UtcNow - shownUtc).TotalSeconds >= ShowSeconds)
            current = null;
        if (current == null && plugin.Service.PendingToasts.TryDequeue(out var next))
        {
            current = next;
            shownUtc = DateTime.UtcNow;
        }

        return current != null;
    }

    public override void PreDraw()
    {
        var viewport = ImGui.GetMainViewport();
        var top = new Vector2(viewport.Pos.X + (viewport.Size.X / 2), viewport.Pos.Y + (90 * ImGuiHelpers.GlobalScale));
        ImGui.SetNextWindowPos(top, ImGuiCond.Always, new Vector2(0.5f, 0));
        ImGui.PushStyleColor(ImGuiCol.Border, TierColor(current?.Tier ?? Tier.Gold));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 2f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 10f);
    }

    public override void PostDraw()
    {
        ImGui.PopStyleVar(2);
        ImGui.PopStyleColor();
    }

    public override void Draw()
    {
        if (current is not { } a)
            return;
        var scale = ImGuiHelpers.GlobalScale;
        var size = 78 * scale;
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(size));
        var pop = (float)Math.Min(1, (DateTime.UtcNow - shownUtc).TotalSeconds * 4);
        AchievementPainter.Medal(ImGui.GetWindowDrawList(), pos + new Vector2(size / 2), size * 0.45f * (0.6f + (0.4f * pop)), a, false, (float)ImGui.GetTime());

        ImGui.SameLine();
        ImGui.BeginGroup();
        ImGui.TextColored(new Vector4(1f, 0.82f, 0.3f, 1f), Loc.T("achv.toast"));
        ImGui.SetWindowFontScale(1.25f);
        ImGui.TextUnformatted(Loc.T(a.NameKey));
        ImGui.SetWindowFontScale(1f);
        ImGui.TextColored(TierColor(a.Tier), Loc.T($"achv.tier{(int)a.Tier}"));
        var name = plugin.Service.Sim.Pet.Name;
        var rewards = AchievementRewards.Names(a.Id, name);
        if (rewards.Count > 0)
            ImGui.TextColored(new Vector4(0.6f, 0.95f, 0.6f, 1), Loc.T("achv.reward", string.Join(", ", rewards)));
        ImGui.EndGroup();
    }

    public static Vector4 TierColor(Tier tier) => tier switch
    {
        Tier.Bronze => new Vector4(0.86f, 0.55f, 0.32f, 1f),
        Tier.Silver => new Vector4(0.78f, 0.82f, 0.88f, 1f),
        Tier.Gold => new Vector4(1f, 0.82f, 0.3f, 1f),
        _ => new Vector4(0.72f, 0.9f, 1f, 1f),
    };
}
