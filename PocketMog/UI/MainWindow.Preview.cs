using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.Pet;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

/// <summary>
/// Vista previa antes de comprar o desbloquear: fondos, muebles, pelajes, pompones, alas, sombreros, accesorios,
/// trajes, títulos, juguetes y comida. Se ve tu moogle en tu habitación con el objeto puesto, de día, al atardecer o de noche.
/// </summary>
public sealed partial class MainWindow
{
    private const string PreviewPopup = "##itempreview";

    private string? previewId;
    private bool openPreview;
    private int previewLight;

    /// <summary>Pide abrir la vista previa de un objeto (se abre en el siguiente <see cref="DrawItemPreview"/>).</summary>
    private void PreviewItem(string id)
    {
        previewId = id;
        openPreview = true;
    }

    /// <summary>Se puede previsualizar (todo menos "nada").</summary>
    private static bool CanPreview(ItemDef item) => item.Kind != ItemKind.GardenDecor && !item.Id.EndsWith("_none", StringComparison.Ordinal);

    /// <summary>Miniatura de fondo que abre la vista previa al pulsarla.</summary>
    private void BgThumbButton(string id, Vector2 size)
    {
        var pos = ImGui.GetCursorScreenPos();
        if (ImGui.InvisibleButton("##bgthumb", size))
            PreviewItem(id);
        var hovered = ImGui.IsItemHovered();
        var dl = ImGui.GetWindowDrawList();
        ScenePainter.Thumbnail(dl, pos, pos + size, id, Time);
        if (hovered)
            EyeOverlay(dl, pos, size);
    }

    /// <summary>Icono de objeto que abre la vista previa al pulsarlo.</summary>
    private void PreviewIconButton(ItemDef item, float size, MogLook look)
    {
        var pos = ImGui.GetCursorScreenPos();
        if (Bars.ItemIcon(item.Id, size, Time, buttonId: "##previcon", look: look) && CanPreview(item))
            PreviewItem(item.Id);
        if (!ImGui.IsItemHovered())
            return;
        if (CanPreview(item))
            EyeOverlay(ImGui.GetWindowDrawList(), pos, new Vector2(size));
        var tip = ItemTip(item);
        if (tip.Length > 0)
            UiKit.WrapTip(tip + (CanPreview(item) ? "\n\n" + Loc.T("bgprev.tip") : string.Empty));
    }

    /// <summary>Recuadro al pasar el ratón por un objeto de la tienda: nombre, qué hace y sus bonos.</summary>
    private static string ItemTip(ItemDef item)
    {
        var lines = new List<string> { Loc.T(item.NameKey) };
        if (item.Kind == ItemKind.Food)
            lines.Add(FoodStats(item));
        else if (item.Kind == ItemKind.Furniture && Loc.Has("furn." + item.Id))
            lines.Add(Loc.T("furn." + item.Id));
        if (item.ShowsBonus)
            lines.Add(BonusText(item));
        return lines.Count > 1 ? string.Join("\n", lines) : string.Empty;
    }

    private static void EyeOverlay(ImDrawListPtr dl, Vector2 pos, Vector2 size)
    {
        ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        dl.AddRectFilled(pos, pos + size, Vg.Col(0, 0, 0, 70), 4);
        using (ImRaii.PushFont(UiBuilder.IconFont))
        {
            var eye = FontAwesomeIcon.Eye.ToIconString();
            var ts = ImGui.CalcTextSize(eye);
            dl.AddText(pos + ((size - ts) / 2), Vg.Col(255, 255, 255), eye);
        }

        UiKit.WrapTip(Loc.T("bgprev.tip"));
    }

    /// <summary>Los objetos entre los que se pasa con las flechas: los de la misma clase (y la misma parte, si es ropa).</summary>
    private static ItemDef[] PreviewList(ItemDef item)
    {
        if (item.Found)
            return new[] { item };
        IEnumerable<ItemDef> list = item.Kind switch
        {
            ItemKind.Background => Catalog.Backgrounds,
            ItemKind.Furniture => Catalog.Furniture,
            ItemKind.Toy => Catalog.Toys,
            ItemKind.Food => Catalog.Foods,
            ItemKind.Title => Catalog.Titles,
            _ => Catalog.Skins.Where(s => s.Part == item.Part),
        };
        return list.Where(CanPreview).ToArray();
    }

    /// <summary>Tu moogle con la prenda puesta (si el objeto es ropa).</summary>
    private MogLook PreviewLook(ItemDef item)
    {
        var look = Service.Look();
        if (look.Stage == Stage.Egg)
            look = look with { Stage = Stage.Child };
        if (item.Kind != ItemKind.Skin)
            return look;
        return item.Part switch
        {
            SkinPart.Fur => look with { Fur = item.Id },
            SkinPart.Pom => look with { Pom = item.Id },
            SkinPart.Wings => look with { Wings = item.Id },
            SkinPart.Hat => look with { Hat = item.Id },
            SkinPart.Accessory => look with { Accessory = item.Id },
            SkinPart.Outfit => look with { Outfit = item.Id },
            _ => look,
        };
    }

    /// <summary>Dibuja la ventanita de vista previa si está abierta. Llamar una vez por frame, fuera de los PushId de las filas.</summary>
    private void DrawItemPreview()
    {
        if (openPreview)
        {
            ImGui.OpenPopup(PreviewPopup);
            openPreview = false;
        }

        ImGui.SetNextWindowPos(ImGui.GetWindowPos() + (ImGui.GetWindowSize() / 2), ImGuiCond.Appearing, new Vector2(0.5f));
        using var popup = ImRaii.Popup(PreviewPopup, ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoMove);
        if (!popup || previewId == null || Catalog.Get(previewId) is not { } item)
            return;

        var all = PreviewList(item);
        var index = Math.Max(0, Array.FindIndex(all, b => b.Id == item.Id));

        // Cabecera: anterior / nombre / siguiente.
        using (ImRaii.Disabled(all.Length < 2))
        {
            if (IconOnly(FontAwesomeIcon.ChevronLeft, "prev_prev", Loc.T("bgprev.prev")))
                previewId = all[(index + all.Length - 1) % all.Length].Id;
        }

        ImGui.SameLine();
        var name = item.Kind == ItemKind.Title ? Loc.T(item.NameKey, Sim.Pet.Name) : Loc.T(item.NameKey);
        ImGui.TextColored(Gold, name);
        ImGui.SameLine();
        ImGui.TextColored(Dim, $"{index + 1}/{all.Length}");
        ImGui.SameLine();
        using (ImRaii.Disabled(all.Length < 2))
        {
            if (IconOnly(FontAwesomeIcon.ChevronRight, "prev_next", Loc.T("bgprev.next")))
                previewId = all[(index + 1) % all.Length].Id;
        }

        DrawPreviewScene(item);

        // Luz: la de ahora o fija.
        var lights = new (FontAwesomeIcon, string)[]
        {
            (FontAwesomeIcon.Clock, Loc.T("bgprev.now")),
            (FontAwesomeIcon.Sun, Loc.T("cycle.AlwaysDay")),
            (FontAwesomeIcon.CloudSun, Loc.T("cycle.AlwaysDusk")),
            (FontAwesomeIcon.Moon, Loc.T("cycle.AlwaysNight")),
        };
        previewLight = SmallPills("prev_light", lights, previewLight);

        DrawPreviewActions(item);
        ImGui.SameLine();
        ImGui.Dummy(new Vector2(12 * S, 0));
        ImGui.SameLine();
        if (IconButton(FontAwesomeIcon.Times, Loc.T("bgprev.close")))
            ImGui.CloseCurrentPopup();
    }

    /// <summary>La habitación (o el fondo a probar) con el moogle, los muebles y el objeto.</summary>
    private void DrawPreviewScene(ItemDef item)
    {
        var size = new Vector2(560, 330) * S;
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(size);
        var dl = ImGui.GetWindowDrawList();
        var background = item.Kind == ItemKind.Background ? item.Id : Sim.Profile.Background;
        var placed = Sim.Profile.Placed;
        if (item.Kind == ItemKind.Furniture)
            placed = new Dictionary<Slot, string>(placed) { [item.Slot] = item.Id };

        var savedHour = ScenePainter.Hour;
        ScenePainter.Hour = previewLight switch
        {
            1 => GameClock.SceneHour(DayCycle.AlwaysDay),
            2 => GameClock.SceneHour(DayCycle.AlwaysDusk),
            3 => GameClock.SceneHour(DayCycle.AlwaysNight),
            _ => savedHour,
        };
        dl.PushClipRect(pos, pos + size, true);
        ScenePainter.Background(dl, pos, pos + size, background, Time, light: false);
        ScenePainter.Furniture(dl, pos, pos + size, placed, Time, walls: ScenePainter.IsIndoor(background) || item.Kind == ItemKind.Furniture, moved: Sim.Profile.Moved);
        ScenePainter.Foreground(dl, pos, pos + size, background, Time);

        // Moogle: un poco más grande si lo que se prueba es ropa.
        var dressing = item.Kind is ItemKind.Skin or ItemKind.Title;
        var unit = size.Y / 330f;
        var pose = MogPose.Neutral;
        pose.Bob = MathF.Sin(Time * 2) * 1.5f;
        pose.Wing = MathF.Sin(Time * 3) * 0.2f;
        pose.Sway = MathF.Sin(Time * 1.6f) * 0.25f;
        pose.Eyes = (Time % 3.7f) < 0.13f ? Eyes.Closed : item.Kind is ItemKind.Toy or ItemKind.Food ? Eyes.Happy : Eyes.Open;
        var feet = new Vector2(pos.X + (size.X / 2), pos.Y + (size.Y * (ScenePainter.FloorAt + 0.12f)));
        var mogScale = unit * (dressing ? 1.75f : 1.3f);
        MogPainter.Draw(new Vg(dl, feet, mogScale), PreviewLook(item), pose, Time);

        // Juguete o comida al lado.
        if (item.Kind == ItemKind.Toy)
            ItemPainter.Toy(new Vg(dl, feet + (new Vector2(70, -14) * unit), unit * 1.3f), item.Id, Time);
        else if (item.Kind == ItemKind.Food)
            ItemPainter.Food(new Vg(dl, feet + (new Vector2(62, -40 - (MathF.Sin(Time * 3) * 4)) * unit), unit * 1.5f), item.Id, Time);

        ScenePainter.Lighting(dl, pos, pos + size, background, Time);
        ScenePainter.Hour = savedHour;

        // Título: el nombre como se vería.
        if (item.Kind == ItemKind.Title)
        {
            var text = Loc.T(item.NameKey, Sim.Pet.Name);
            var ts = ImGui.CalcTextSize(text);
            var at = new Vector2(pos.X + ((size.X - ts.X) / 2), pos.Y + (14 * S));
            dl.AddRectFilled(at - new Vector2(10, 6), at + ts + new Vector2(10, 6), Vg.Col(255, 250, 235, 240), 8);
            dl.AddRect(at - new Vector2(10, 6), at + ts + new Vector2(10, 6), Vg.Col(120, 95, 70), 8, ImDrawFlags.None, 2);
            dl.AddText(at, Vg.Col(60, 45, 35), text);
        }

        dl.PopClipRect();
        dl.AddRect(pos, pos + size, Vg.Col(0, 0, 0, 140), 4, ImDrawFlags.None, 1);
    }

    /// <summary>Precio y comprar, logro que lo da, o usarlo si ya es tuyo.</summary>
    private void DrawPreviewActions(ItemDef item)
    {
        var owned = item.Kind != ItemKind.Food && Sim.Has(item.Id);
        if (owned)
        {
            ImGui.TextColored(Good, Loc.T("shop.owned"));
            ImGui.SameLine();
            switch (item.Kind)
            {
                case ItemKind.Background:
                {
                    var inUse = Sim.Profile.Background == item.Id;
                    using (ImRaii.Disabled(inUse))
                    {
                        if (IconButton(FontAwesomeIcon.Check, inUse ? Loc.T("bgprev.in_use") : Loc.T("bgprev.use")))
                            Sim.SetBackground(item.Id);
                    }

                    break;
                }

                case ItemKind.Furniture:
                {
                    var placed = Sim.HasPlaced(item.Id);
                    if (IconButton(placed ? FontAwesomeIcon.Undo : FontAwesomeIcon.Check, placed ? Loc.T("prev.remove") : Loc.T("prev.place")))
                        PlaceResult(Sim.TogglePlace(item.Id), false);
                    break;
                }

                case ItemKind.Skin:
                case ItemKind.Title:
                {
                    var worn = item.Kind == ItemKind.Title ? Sim.TitleId == item.Id : Sim.SkinOf(item.Part) == item.Id;
                    using (ImRaii.Disabled(worn))
                    {
                        if (IconButton(FontAwesomeIcon.Check, worn ? Loc.T("prev.worn") : Loc.T("prev.wear")))
                            Sim.Wear(item.Id);
                    }

                    break;
                }

                case ItemKind.Toy:
                    if (IconButton(FontAwesomeIcon.BowlingBall, Loc.T("act.play")))
                        Show(Sim.Play(item.Id));
                    break;
            }
        }
        else if (item.Found)
        {
            ImGui.TextColored(Dim, Loc.T("find.only", FindCatalog.MapName(FindCatalog.Parse(item.Id)?.Map ?? 0)));
        }
        else if (item.Achievement != null)
        {
            ImGui.TextColored(Dim, Loc.T("shop.locked", AchievementName(item.Achievement)));
        }
        else if (item.CodeOnly)
        {
            ImGui.TextColored(Collector, Loc.T(item.Secret ? "shop.secret" : "shop.collector"));
        }
        else if (item.Special)
        {
            StampPrice(item.StampPrice);
            ImGui.SameLine();
            if (IconButton(FontAwesomeIcon.ShoppingCart, Loc.T("shop.buy")))
                Show(Sim.BuySpecial(item.Id), Loc.T("shop.bought", Loc.T(item.NameKey)));
        }
        else if (item.Price > 0)
        {
            NutIcon();
            ImGui.SameLine();
            ImGui.TextColored(Sim.Profile.Nuts >= item.Price ? Gold : Bad, item.Price.ToString());
            ImGui.SameLine();
            if (IconButton(FontAwesomeIcon.ShoppingCart, Loc.T("shop.buy")))
                Show(Sim.Buy(item.Id), Loc.T("shop.bought", Loc.T(item.NameKey)));
        }
        else
        {
            ImGui.TextColored(Dim, Loc.T("prev.free"));
        }
    }
}
