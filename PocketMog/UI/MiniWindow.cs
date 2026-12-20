using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;
using PocketMog.Localization;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>
/// Modo reducido: una ventanita sin bordes con el moogle en pequeño para ver qué hace sin que
/// moleste. Clic = caricia, doble clic = ventana grande, clic derecho = menú rápido.
/// </summary>
public sealed class MiniWindow : Window
{
    private readonly Plugin plugin;

    public MiniWindow(Plugin plugin)
        : base("##PocketMogMini", ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoResize
            | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoFocusOnAppearing
            | ImGuiWindowFlags.NoDocking)
    {
        this.plugin = plugin;
        IsOpen = true;
        RespectCloseHotkey = false;
        Position = new Vector2(80, 300);
        PositionCondition = ImGuiCond.FirstUseEver;
    }

    private Configuration Config => plugin.Config;

    public override bool DrawConditions()
    {
        if (!Plugin.InGame || !Config.MiniOpen || plugin.MainWindow.IsOpen || !plugin.Service.Sim.Pet.Created)
            return false;
        var c = Plugin.Condition;
        if (Config.HideInCombat && c[ConditionFlag.InCombat])
            return false;
        if (Config.HideInDuty && c[ConditionFlag.BoundByDuty])
            return false;
        if (Config.HideInCutscene && (c[ConditionFlag.OccupiedInCutSceneEvent] || c[ConditionFlag.WatchingCutscene] || c[ConditionFlag.WatchingCutscene78] || Plugin.ClientState.IsGPosing))
            return false;
        return true;
    }

    public override void PreDraw()
    {
        var scale = ImGuiHelpers.GlobalScale * Config.MiniScale;
        var height = (Config.MiniShowRoom ? 180 : 158) + (Config.MiniShowBars ? 18 : 0);
        Size = new Vector2((Config.MiniShowRoom ? 185 : 165) * scale, height * scale);
        SizeCondition = ImGuiCond.Always;
        BgAlpha = Config.MiniBgAlpha;

        Flags &= ~(ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoInputs | ImGuiWindowFlags.NoBackground);
        if (Config.MiniLocked)
            Flags |= ImGuiWindowFlags.NoMove;
        if (Config.MiniClickThrough)
            Flags |= ImGuiWindowFlags.NoInputs;
        if (Config.MiniBgAlpha <= 0.01f)
            Flags |= ImGuiWindowFlags.NoBackground;

        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(4));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 10f);
    }

    public override void PostDraw() => ImGui.PopStyleVar(2);

    /// <summary>Zoom con la rueda del ratón sobre la ventana pequeña.</summary>
    private readonly SceneZoom zoom = new() { ShowControls = false };

    public override void Draw()
    {
        var scale = ImGuiHelpers.GlobalScale * Config.MiniScale;
        var avail = ImGui.GetContentRegionAvail();
        var sceneHeight = avail.Y - (Config.MiniShowBars ? 16 * scale : 0);
        var service = plugin.Service;

        if (RoomView.Draw(plugin, new Vector2(avail.X, sceneHeight), Config.MiniShowRoom, (Config.MiniShowRoom ? 1f : 1.1f) * scale, "##minimog", zoom))
            service.Sim.Caress();

        // La escena es un botón: mientras se pulsa, la ventana no cuenta como «señalada» sin este permiso.
        var hoveredWin = ImGui.IsWindowHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem | ImGuiHoveredFlags.ChildWindows);
        if (hoveredWin && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left))
            plugin.ShowMain();

        if (hoveredWin && ImGui.IsMouseClicked(ImGuiMouseButton.Right))
            ImGui.OpenPopup("##minimenu");

        if (ImGui.IsWindowHovered() && !ImGui.IsPopupOpen("##minimenu"))
        {
            ImGui.BeginTooltip();
            ImGui.TextUnformatted(service.DisplayName);
            ImGui.TextDisabled(Loc.T("mini.tip"));
            ImGui.EndTooltip();
        }

        if (Config.MiniShowBars)
            MiniBars(avail.X, 12 * scale);

        DrawMenu();
    }

    private void MiniBars(float width, float height)
    {
        var p = plugin.Service.Sim.Pet;
        if (p.Stage == Stage.Egg)
            return;
        var values = new[] { p.Hunger, p.Happiness, p.Energy, p.Hygiene, p.Health };
        var dl = ImGui.GetWindowDrawList();
        var pos = ImGui.GetCursorScreenPos() + new Vector2(0, 2);
        var gap = 3f;
        var w = (width - (gap * 4)) / 5;
        for (var i = 0; i < values.Length; i++)
        {
            var a = pos + new Vector2(i * (w + gap), 0);
            var b = a + new Vector2(w, height * 0.55f);
            dl.AddRectFilled(a, b, Vg.Col(40, 30, 30, 160), 3);
            var fill = a + new Vector2(w * Math.Clamp(values[i] / 100f, 0, 1), height * 0.55f);
            dl.AddRectFilled(a, fill, Bars.ColorFor(i, values[i]), 3);
        }

        ImGui.Dummy(new Vector2(width, height));
    }

    private void DrawMenu()
    {
        if (!ImGui.BeginPopup("##minimenu"))
            return;
        var sim = plugin.Service.Sim;

        ImGui.TextDisabled(plugin.Service.DisplayName);
        ImGui.Separator();
        if (ImGui.BeginMenu(Loc.T("act.feed")))
        {
            var any = false;
            foreach (var food in Catalog.Foods.Where(f => sim.PantryCount(f.Id) > 0))
            {
                any = true;
                if (ImGui.MenuItem($"{Loc.T(food.NameKey)}  x{sim.PantryCount(food.Id)}"))
                    sim.Feed(food.Id);
            }

            if (!any)
                ImGui.TextDisabled(Loc.T("act.no_food"));
            ImGui.EndMenu();
        }

        if (ImGui.BeginMenu(Loc.T("act.play")))
        {
            foreach (var toy in Catalog.Toys.Where(t => sim.Has(t.Id)).Concat(sim.Profile.Owned.Where(FindCatalog.IsFind).Select(Catalog.Get).OfType<ItemDef>().Where(i => i.Kind == ItemKind.Toy)))
            {
                if (ImGui.MenuItem(Loc.T(toy.NameKey)))
                    sim.Play(toy.Id);
            }

            ImGui.EndMenu();
        }

        if (ImGui.MenuItem(Loc.T("act.clean")))
            sim.Clean();
        if (ImGui.MenuItem(Loc.T("act.pet")))
            sim.Caress();
        if (ImGui.MenuItem(sim.Pet.Sleeping ? Loc.T("act.wake") : Loc.T("act.sleep")))
            sim.ToggleSleep();
        ImGui.Separator();
        if (ImGui.MenuItem(Loc.T("mini.expand")))
            plugin.ShowMain();
        if (ImGui.MenuItem(Loc.T("tab.settings")))
            plugin.OpenSettings();
        var room = Config.MiniShowRoom;
        if (ImGui.MenuItem(Loc.T("mini.show_room"), string.Empty, ref room))
        {
            Config.MiniShowRoom = room;
            Config.Save();
        }

        var locked = Config.MiniLocked;
        if (ImGui.MenuItem(Loc.T("mini.lock"), string.Empty, ref locked))
        {
            Config.MiniLocked = locked;
            Config.Save();
        }

        if (ImGui.MenuItem(Loc.T("mini.hide")))
        {
            Config.MiniOpen = false;
            Config.Save();
        }

        ImGui.EndPopup();
    }
}
