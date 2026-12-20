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
        var size = 64 * scale;
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(size));
        var pop = (float)Math.Min(1, (DateTime.UtcNow - shownUtc).TotalSeconds * 4);
        Medal(ImGui.GetWindowDrawList(), pos + new Vector2(size / 2), size * 0.45f * (0.6f + (0.4f * pop)), a, false);

        ImGui.SameLine();
        ImGui.BeginGroup();
        ImGui.TextColored(new Vector4(1f, 0.82f, 0.3f, 1f), Loc.T("achv.toast"));
        ImGui.SetWindowFontScale(1.25f);
        ImGui.TextUnformatted(Loc.T(a.NameKey));
        ImGui.SetWindowFontScale(1f);
        ImGui.TextColored(TierColor(a.Tier), Loc.T($"achv.tier{(int)a.Tier}"));
        var name = plugin.Service.Sim.Pet.Name;
        var rewards = Catalog.RewardsOf(a.Id).Select(r => r.Kind == ItemKind.Title ? Loc.T(r.NameKey, name) : Loc.T(r.NameKey)).ToList();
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

    /// <summary>Medalla redonda del color del nivel con el símbolo del logro.</summary>
    public static void Medal(ImDrawListPtr dl, Vector2 center, float radius, AchievementDef a, bool locked)
    {
        var tier = Vg.Col(TierColor(a.Tier));
        var fill = locked ? Vg.Col(70, 65, 80) : tier;
        var ring = locked ? Vg.Col(110, 105, 120) : Vg.Darken(tier, 0.35f);
        dl.AddCircleFilled(center, radius, fill, 32);
        dl.AddCircle(center, radius, ring, 32, Math.Max(1.5f, radius * 0.12f));
        dl.AddCircle(center, radius * 0.78f, Vg.WithAlpha(Vg.Col(255, 255, 255), locked ? 0.15f : 0.45f), 32, 1);

        var icon = locked && a.Hidden ? FontAwesomeIcon.Question : IconFor(a.Badge);
        using (ImRaii.PushFont(UiBuilder.IconFont))
        {
            var s = icon.ToIconString();
            var fontSize = radius * 0.95f;
            var ts = ImGui.CalcTextSize(s) * (fontSize / ImGui.GetFontSize());
            dl.AddText(ImGui.GetFont(), fontSize, center - (ts / 2), locked ? Vg.Col(150, 145, 160) : Vg.Col(70, 45, 25), s);
        }
    }

    private static FontAwesomeIcon IconFor(Badge badge) => badge switch
    {
        Badge.Egg => FontAwesomeIcon.Egg,
        Badge.Food => FontAwesomeIcon.Utensils,
        Badge.Play => FontAwesomeIcon.Smile,
        Badge.Clean => FontAwesomeIcon.Bath,
        Badge.Heart => FontAwesomeIcon.Heart,
        Badge.Moon => FontAwesomeIcon.Moon,
        Badge.Shop => FontAwesomeIcon.ShoppingCart,
        Badge.Star => FontAwesomeIcon.Star,
        Badge.Sword => FontAwesomeIcon.Shield,
        Badge.Coin => FontAwesomeIcon.Coins,
        Badge.Calendar => FontAwesomeIcon.CalendarAlt,
        Badge.Medal => FontAwesomeIcon.Medal,
        Badge.Crown => FontAwesomeIcon.Crown,
        Badge.Game => FontAwesomeIcon.Gamepad,
        Badge.Leaf => FontAwesomeIcon.Leaf,
        Badge.Skull => FontAwesomeIcon.Skull,
        Badge.Medicine => FontAwesomeIcon.Pills,
        _ => FontAwesomeIcon.Trophy,
    };
}
