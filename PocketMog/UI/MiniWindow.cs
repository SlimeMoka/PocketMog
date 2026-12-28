using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;
using PocketMog.Localization;
using PocketMog.Pet;

namespace PocketMog.UI;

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
        var height = (Config.MiniShowRoom ? 180 : 158) + (Config.MiniShowBars ? 18 : 0);
        Size = new Vector2((Config.MiniShowRoom ? 185 : 165) * Config.MiniScale, height * Config.MiniScale);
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

    private readonly SceneZoom zoom = new() { ShowControls = false };

    private float GrabStrip(float scale) => (Config.MiniShowBars ? 16 : 8) * scale;

    private float hintHeight;

    private bool hintAgain;
    private bool hintAgainDone;
    private Vector2 hintAgainPos;

    public override void Draw()
    {
        var scale = ImGuiHelpers.GlobalScale * Config.MiniScale;
        var avail = ImGui.GetContentRegionAvail();
        var sceneHeight = avail.Y - GrabStrip(scale);
        var service = plugin.Service;

        if (RoomView.Draw(plugin, new Vector2(avail.X, sceneHeight), Config.MiniShowRoom, (Config.MiniShowRoom ? 0.9f : 1.1f) * scale, "##minimog", zoom))
            service.Sim.Caress();
        WatchDrag(sceneHeight);

        var hoveredWin = ImGui.IsWindowHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem | ImGuiHoveredFlags.ChildWindows);
        if (hoveredWin && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left))
            plugin.ShowMain();

        if (hoveredWin && ImGui.IsMouseClicked(ImGuiMouseButton.Right))
            ImGui.OpenPopup("##minimenu");

        if (ImGui.IsWindowHovered() && !ImGui.IsPopupOpen("##minimenu"))
        {
            ImGui.BeginTooltip();
            ImGui.TextUnformatted(service.DisplayName);
            if (Config.MiniShowBars && service.Sim.Pet is { } p && p.Stage != Stage.Egg)
            {
                var values = new[] { p.Hunger, p.Happiness, p.Energy, p.Hygiene, p.Health };
                for (var i = 0; i < values.Length; i++)
                    ImGui.TextColored(ImGui.ColorConvertU32ToFloat4(Vg.Lighten(Bars.ColorFor(i, values[i]), 0.25f)), $"{Loc.T(Bars.NeedKeys[i])} {Math.Round(values[i])}");
            }

            ImGui.TextDisabled(Loc.T("mini.tip"));
            ImGui.EndTooltip();
        }

        if (Config.MiniShowBars)
            MiniBars(avail.X, 12 * scale);

        DrawMenu();

        if (!Config.MiniHintSeen || hintAgain)
            MoveHint(scale);
    }

    private void WatchDrag(float sceneHeight)
    {
        var pos = ImGui.GetWindowPos();
        if (hintAgain && Vector2.Distance(pos, hintAgainPos) > 1)
            hintAgain = false;
        if (hintAgainDone || !Config.MiniHintSeen || !ImGui.IsMouseDragging(ImGuiMouseButton.Left, 25 * ImGuiHelpers.GlobalScale)
            || !ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows))
            return;
        var from = ImGui.GetIO().MousePos - ImGui.GetMouseDragDelta(ImGuiMouseButton.Left, 0);
        if (from.X < pos.X || from.X > pos.X + ImGui.GetWindowWidth() || from.Y < pos.Y || from.Y > pos.Y + 4 + sceneHeight)
            return;
        hintAgain = hintAgainDone = true;
        hintAgainPos = pos;
    }

    private void MoveHint(float scale)
    {
        var pos = ImGui.GetWindowPos();
        var size = ImGui.GetWindowSize();
        var gs = ImGuiHelpers.GlobalScale;
        var gold = new Vector4(1f, 0.85f, 0.4f, 1f);

        var strip = GrabStrip(scale) + (4 * gs);
        var pulse = 0.55f + (0.45f * MathF.Sin((float)ImGui.GetTime() * 4));
        var dl = ImGui.GetWindowDrawList();
        dl.PushClipRect(pos, pos + size, false);
        dl.AddRect(
            new Vector2(pos.X + 2, pos.Y + size.Y - strip - 2),
            new Vector2(pos.X + size.X - 2, pos.Y + size.Y - 2),
            ImGui.GetColorU32(gold with { W = pulse }), 6 * gs, ImDrawFlags.None, 2 * gs);
        dl.PopClipRect();

        var view = ImGui.GetMainViewport();
        var (from, to) = (view.Pos, view.Pos + view.Size);
        var middle = pos + (size / 2);
        if (middle.X < from.X || middle.X > to.X || middle.Y < from.Y || middle.Y > to.Y)
            (from, to) = (pos - new Vector2(1000 * gs), pos + size + new Vector2(1000 * gs));
        var width = Math.Min(Math.Max(size.X, 230 * gs), to.X - from.X);
        var x = Limit.Clamp(pos.X, from.X, Math.Max(from.X, to.X - width));
        var below = pos.Y + size.Y + (6 * gs);
        var tall = hintHeight > 0 ? hintHeight : 200 * gs;
        var fitsBelow = below + tall < to.Y || pos.Y - (6 * gs) - tall < from.Y;
        ImGui.SetNextWindowPos(fitsBelow ? new Vector2(x, below) : new Vector2(x, pos.Y - (6 * gs)), ImGuiCond.Always, new Vector2(0, fitsBelow ? 0 : 1));
        ImGui.SetNextWindowSize(new Vector2(width, 0), ImGuiCond.Always);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(10 * gs, 8 * gs));
        ImGui.PushStyleColor(ImGuiCol.Border, gold);
        var flags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoSavedSettings
            | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoDocking;
        if (ImGui.Begin("##pmogminihint", flags))
        {
            ImGui.PushTextWrapPos(width - (10 * gs));
            ImGui.PushFont(UiBuilder.IconFont);
            ImGui.TextColored(gold, FontAwesomeIcon.ArrowsAlt.ToIconString());
            ImGui.PopFont();
            ImGui.SameLine();
            ImGui.TextColored(gold, Loc.T("mini.move_title"));
            ImGui.TextWrapped(Loc.T("mini.move_hint"));
            if (Config.MiniLocked)
                ImGui.TextColored(new Vector4(1f, 0.65f, 0.3f, 1f), Loc.T("mini.move_locked"));
            if (Config.MiniClickThrough)
                ImGui.TextColored(new Vector4(1f, 0.65f, 0.3f, 1f), Loc.T("mini.move_through"));
            ImGui.TextDisabled(Loc.T("mini.tip"));
            ImGui.PopTextWrapPos();
            if (UiKit.Button(Loc.T("mini.move_ok")))
            {
                hintAgain = false;
                Config.MiniHintSeen = true;
                Config.Save();
            }

            hintHeight = ImGui.GetWindowHeight();
        }

        ImGui.End();
        ImGui.PopStyleColor();
        ImGui.PopStyleVar();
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
            var r = height * 0.52f;
            var a = pos + new Vector2((i * (w + gap)) + r, height * 0.2f);
            var b = new Vector2(a.X + w - r, a.Y + (height * 0.55f));
            NeedPainter.Tube(dl, a, b, Bars.ColorFor(i, values[i]), values[i] / 100f, r, (float)ImGui.GetTime(), i);
            NeedPainter.Small(dl, new Vector2(a.X, (a.Y + b.Y) / 2), r, i, (float)ImGui.GetTime());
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
            foreach (var food in Catalog.PantryFoods.Where(f => sim.PantryCount(f.Id) > 0))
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
