using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using PocketMog.Achievements;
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

    /// <summary>Logro del que se mira el premio (null: se mira un objeto suelto).</summary>
    private string? previewAchv;

    /// <summary>Dónde está la ventana principal, para centrar la vista previa y oscurecer lo de detrás.</summary>
    private (Vector2 A, Vector2 B) mainRect;

    /// <summary>Pide abrir la vista previa de un objeto (se abre en el siguiente <see cref="DrawItemPreview"/>).</summary>
    private void PreviewItem(string id, string? achievement = null)
    {
        previewId = id;
        previewAchv = achievement;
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
    private string ItemTip(ItemDef item)
    {
        var lines = new List<string> { Loc.T(item.NameKey) };
        if (item.Kind == ItemKind.Food)
            lines.Add(FoodStats(item));
        else if (item.Kind == ItemKind.Furniture && Loc.Has("furn." + item.Id))
            lines.Add(Loc.T("furn." + item.Id));
        if (item.ShowsBonus)
            lines.Add(BonusText(item));
        if (AchievementOrigin(item) is { } origin)
            lines.Add(origin);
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
            ItemKind.PaissaSkin => Catalog.PaissaSkins,
            _ => Catalog.Skins.Where(s => s.Part == item.Part),
        };
        return list.Where(CanPreview).ToArray();
    }

    /// <summary>Tu moogle como va ahora (si aún es un huevo, un moogle niño).</summary>
    private MogLook PreviewBase()
        => Service.Look() is var look && look.Stage == Stage.Egg ? look with { Stage = Stage.Child } : look;

    /// <summary>Tu moogle con la prenda puesta (si el objeto es ropa).</summary>
    private MogLook PreviewLook(ItemDef item)
    {
        var look = PreviewBase();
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

    /// <summary>
    /// Dibuja la ventanita de vista previa si está abierta. Llamar una vez por frame, fuera de los PushId de las filas.
    /// Arriba, qué es; en medio, cómo queda (la ropa, comparada con la de ahora); debajo, qué hace y qué se puede hacer con ello.
    /// </summary>
    private void DrawItemPreview()
    {
        if (openPreview)
        {
            ImGui.OpenPopup(PreviewPopup);
            openPreview = false;
        }

        if (!ImGui.IsPopupOpen(PreviewPopup))
            return;
        var (a, b) = mainRect;
        ImGui.SetNextWindowPos((a + b) / 2, ImGuiCond.Always, new Vector2(0.5f));
        var pad = new Vector2(16, 14) * S;
        var width = Math.Clamp(b.X - a.X - (70 * S), 300 * S, 620 * S);
        ImGui.SetNextWindowSize(new Vector2(width + (pad.X * 2), 0));
        using var nopad = ImRaii.PushStyle(ImGuiStyleVar.WindowPadding, pad);
        using var clear = ImRaii.PushColor(ImGuiCol.PopupBg, 0u).Push(ImGuiCol.Border, 0u);
        using var popup = ImRaii.Popup(PreviewPopup, ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);
        if (!popup || previewId == null || Catalog.Get(previewId) is not { } item)
            return;

        // Lo de detrás se oscurece: así se ve que esto va encima.
        var dl = ImGui.GetWindowDrawList();
        var (wa, wb) = (ImGui.GetWindowPos(), ImGui.GetWindowPos() + ImGui.GetWindowSize());
        dl.PushClipRectFullScreen();
        dl.AddRectFilled(a, b, Vg.Col(8, 5, 8, 150));
        Board(dl, wa, wb);
        dl.PopClipRect();

        PreviewHeader(item);
        var all = previewAchv == null ? PreviewList(item) : Catalog.RewardsOf(previewAchv).Where(CanPreview).ToArray();
        var room = b.Y - a.Y - (330 * S);
        DrawPreviewScene(item, new Vector2(width, Math.Clamp(width * 0.5f, 150 * S, Math.Max(150 * S, room))));
        PreviewArrows(item, all, width);

        // La luz solo importa en lo que va en la casa.
        if (item.Kind is ItemKind.Background or ItemKind.Furniture)
        {
            var lights = new (FontAwesomeIcon, string)[]
            {
                (FontAwesomeIcon.Clock, Loc.T("bgprev.now")),
                (FontAwesomeIcon.Sun, Loc.T("cycle.AlwaysDay")),
                (FontAwesomeIcon.CloudSun, Loc.T("cycle.AlwaysDusk")),
                (FontAwesomeIcon.Moon, Loc.T("cycle.AlwaysNight")),
            };
            previewLight = SmallPills("prev_light", lights, previewLight);
        }

        using (ImRaii.TextWrapPos(ImGui.GetCursorPosX() + width))
        {
            foreach (var (text, color) in PreviewFacts(item))
                ImGui.TextColored(color, text);
        }

        UiKit.Line();
        DrawPreviewActions(item);
    }

    /// <summary>Qué se está mirando: su dibujo, de qué tipo es y su nombre; si es un premio, de qué logro. A la derecha, cerrar.</summary>
    private void PreviewHeader(ItemDef item)
    {
        var width = ImGui.GetContentRegionAvail().X;
        var left = ImGui.GetCursorPosX();
        var size = 52 * S;
        if (item.Kind == ItemKind.Background)
        {
            var pos = ItemFrame(size, null, false);
            ScenePainter.Thumbnail(ImGui.GetWindowDrawList(), pos + new Vector2(2 * S), pos + new Vector2(size - (2 * S)), item.Id, Time);
        }
        else
        {
            Bars.ItemIcon(item.Id, size, Time, buttonId: "##previewicon", look: Service.Look());
        }

        ImGui.SameLine(0, 10 * S);
        var close = ImGui.GetFrameHeight() + (10 * S);
        ImGui.BeginGroup();
        using (ImRaii.TextWrapPos(left + width - close))
        {
            var kind = item.Kind switch
            {
                ItemKind.Skin => Loc.T("part." + item.Part),
                ItemKind.Title => Loc.T("prev.title_kind"),
                ItemKind.PaissaSkin => Loc.T("paissa.kind"),
                _ => ShopCategory(item.Kind),
            };
            ImGui.TextColored(Dim, kind);
            ImGui.TextColored(Gold, item.Kind == ItemKind.Title ? Loc.T(item.NameKey, Sim.Pet.Name) : Loc.T(item.NameKey));
            if (previewAchv != null)
                ImGui.TextColored(Service.Achievements.IsUnlocked(previewAchv) ? Good : new Vector4(0.85f, 0.75f, 0.5f, 1), Loc.T("prev.prize_of", Loc.T("achv." + previewAchv)));
        }

        ImGui.EndGroup();
        var bottom = Math.Max(ImGui.GetWindowContentRegionMin().Y + size, ImGui.GetItemRectMax().Y - ImGui.GetWindowPos().Y);
        ImGui.SameLine(left + width - ImGui.GetFrameHeight());
        ImGui.SetCursorPosY(ImGui.GetWindowContentRegionMin().Y);
        if (IconOnly(FontAwesomeIcon.Times, "prev_x", Loc.T("bgprev.close")))
            ImGui.CloseCurrentPopup();
        ImGui.SetCursorPosY(bottom + (8 * S));
    }

    /// <summary>Flechas para pasar al anterior o al siguiente de su clase (o a otro premio del mismo logro), con el puesto en medio.</summary>
    private void PreviewArrows(ItemDef item, ItemDef[] all, float width)
    {
        if (all.Length < 2)
            return;
        var index = Math.Max(0, Array.FindIndex(all, x => x.Id == item.Id));
        var text = previewAchv != null ? Loc.T("prev.prize_n", index + 1, all.Length) : Loc.T("prev.nth", index + 1, all.Length);
        var (prev, next) = (Loc.T("bgprev.prev"), Loc.T("bgprev.next"));
        var left = ImGui.GetCursorPosX();
        if (IconButton(FontAwesomeIcon.ChevronLeft, prev))
            previewId = all[(index + all.Length - 1) % all.Length].Id;
        ImGui.SameLine(left + ((width - ImGui.CalcTextSize(text).X) / 2));
        ImGui.AlignTextToFramePadding();
        ImGui.TextColored(Dim, text);
        ImGui.SameLine(left + width - previewNext);
        if (IconButton(FontAwesomeIcon.ChevronRight, next))
            previewId = all[(index + 1) % all.Length].Id;
        previewNext = ImGui.GetItemRectSize().X;
    }

    /// <summary>Lo que ocupa el botón «Siguiente», para pegarlo a la derecha.</summary>
    private float previewNext = 100;

    /// <summary>Qué hace el objeto y cómo se consigue o si ya es tuyo.</summary>
    private IEnumerable<(string Text, Vector4 Color)> PreviewFacts(ItemDef item)
    {
        var white = new Vector4(0.94f, 0.92f, 0.9f, 1);
        if (item.Special && Loc.Has("bazaar.desc." + item.Id))
            yield return (Loc.T("bazaar.desc." + item.Id), white);
        else if (item.Kind == ItemKind.Furniture && Loc.Has("furn." + item.Id))
            yield return (Loc.T("furn." + item.Id), white);
        else if (item.Kind == ItemKind.PaissaSkin)
            yield return (Loc.T(item.Id + ".d"), white);
        if (item.Kind == ItemKind.Food)
            yield return (FoodStats(item), white);
        if (item.ShowsBonus)
            yield return (BonusText(item), BonusColor);

        // Todo lo que da el logro, por si además trae nueces o sellos.
        if (previewAchv != null && AchievementRewards.Names(previewAchv, Sim.Pet.Name) is { Count: > 1 } names)
            yield return (Loc.T("achv.reward", string.Join(", ", names)), Dim);

        var owned = item.Kind != ItemKind.Food && Sim.Has(item.Id);
        if (owned)
        {
            yield return (Loc.T("shop.owned"), Good);
            if (previewAchv == null && AchievementOrigin(item) is { } origin)
                yield return (origin, Dim);
        }
        else if (item.Found)
            yield return (Loc.T("find.only", FindCatalog.MapName(FindCatalog.Parse(item.Id)?.Map ?? 0)), Dim);
        else if (previewAchv != null)
            yield return (Loc.T("prev.how", Loc.T("achv." + previewAchv + ".desc")), Dim);
        else if (item.Achievement != null)
            yield return (AchievementOrigin(item)!, Dim);
        else if (item.CodeOnly)
            yield return (Loc.T(item.Secret ? "shop.secret" : "shop.collector"), Collector);
        else if (item.AdvPlace != null)
            yield return (Loc.T("adv.furn_only", Loc.T("adv.place." + item.AdvPlace)), Dim);
        else if (item.Smith)
            yield return (Loc.T("town.smith.only"), Dim);
        else if (!item.Special && item.Price <= 0)
            yield return (Loc.T("prev.free"), Dim);
    }

    /// <summary>Lo que se prueba: la ropa, en el probador; lo de la casa, en tu habitación.</summary>
    private void DrawPreviewScene(ItemDef item, Vector2 size)
    {
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(size);
        var dl = ImGui.GetWindowDrawList();
        dl.PushClipRect(pos, pos + size, true);
        if (item.Kind is ItemKind.Background or ItemKind.Furniture)
            PreviewRoom(dl, item, pos, size);
        else
            PreviewStage(dl, item, pos, size);
        dl.PopClipRect();
        PictureFrame(dl, pos, pos + size);
    }

    private MogPose PreviewPose(float phase, bool happy)
    {
        var pose = MogPose.Neutral;
        var t = Time + phase;
        pose.Bob = MathF.Sin(t * 2) * 1.5f;
        pose.Wing = MathF.Sin(t * 3) * 0.2f;
        pose.Sway = MathF.Sin(t * 1.6f) * 0.25f;
        pose.Eyes = (t % 3.7f) < 0.13f ? Eyes.Closed : happy ? Eyes.Happy : Eyes.Open;
        return pose;
    }

    /// <summary>El probador: a un lado tu moogle como va ahora y al otro, más grande, con la prenda puesta. La comida y los juguetes, en su tarima.</summary>
    private void PreviewStage(ImDrawListPtr dl, ItemDef item, Vector2 pos, Vector2 size)
    {
        var u = size.Y / 330f;
        var v = new Vg(dl, new Vector2(pos.X + (size.X / 2), pos.Y + size.Y), u);
        var half = size.X / 2 / u;
        FittingRoom.Draw(v, half, Time);
        var now = PreviewBase();

        void Spot(float x, float scale, float r, string label, MogLook look, bool happy, bool gold)
        {
            FittingRoom.Podium(v, x, r, gold);
            MogPainter.Draw(v.At(new Vector2(x, -62), 0, scale), look, PreviewPose(x, happy), Time);
            Tag(x, label, gold);
        }

        void Tag(float x, string label, bool gold)
        {
            var ts = ImGui.CalcTextSize(label);
            var mid = v.P(x, -20);
            mid.Y = Math.Min(mid.Y, pos.Y + size.Y - (ts.Y / 2) - (9 * S));
            var (p, q) = (mid - (ts / 2) - (new Vector2(11, 4) * S), mid + (ts / 2) + (new Vector2(11, 4) * S));
            dl.AddRectFilled(p, q, gold ? Vg.Col(255, 226, 140) : Vg.Col(255, 247, 230), 7 * S);
            dl.AddRect(p, q, Vg.Col(84, 56, 40), 7 * S, ImDrawFlags.None, 1.6f * S);
            dl.AddText(mid - (ts / 2), Vg.Col(76, 48, 34), label);
        }

        if (item.Kind is ItemKind.Toy or ItemKind.Food)
        {
            Spot(-half * 0.36f, 1.5f, 74, Sim.Pet.Name, now, true, false);
            var x = half * 0.4f;
            FittingRoom.Podium(v, x, 80, true);
            var bob = MathF.Sin(Time * 2.4f) * 4;
            if (item.Kind == ItemKind.Toy)
                ItemPainter.Toy(v.At(new Vector2(x, -108 + bob), 0, 3.1f), item.Id, Time);
            else
                ItemPainter.Food(v.At(new Vector2(x, -108 + bob), 0, 3.1f), item.Id, Time);
            Tag(x, Loc.T(item.NameKey), true);
            return;
        }

        if (item.Kind == ItemKind.PaissaSkin)
        {
            // El Paissa como va ahora y, más grande, con el aspecto nuevo; a ratos canta y a ratos anda.
            var pose = ((int)(Time / 4) % 3) switch { 0 => PaissaPainter.Pose.Idle, 1 => PaissaPainter.Pose.Walk, _ => PaissaPainter.Pose.Sing };
            FittingRoom.Podium(v, -half * 0.5f, 66, false);
            PaissaPainter.Draw(v.At(new Vector2(-half * 0.5f, -62), 0, 1.7f), PaissaPainter.Pose.Idle, Time, false, 0, null, 0, Garden.Data.ButlerSkin);
            Tag(-half * 0.5f, Loc.T("bgprev.now"), false);
            FittingRoom.Podium(v, half * 0.36f, 92, true);
            PaissaPainter.Draw(v.At(new Vector2(half * 0.36f, -62), 0, 2.6f), pose, Time, false, 0, null, 0, item.Id);
            Tag(half * 0.36f, Loc.T("prev.with"), true);
            FittingRoom.Arrow(v, -half * 0.13f, -118, Time);
            return;
        }

        if (item.Kind == ItemKind.Title)
        {
            Spot(0, 1.6f, 88, Loc.T(item.NameKey, Sim.Pet.Name), now, true, true);
            return;
        }

        if (Sim.SkinOf(item.Part) == item.Id)
        {
            Spot(0, 1.8f, 92, Loc.T("prev.worn"), now, true, true);
            return;
        }

        Spot(-half * 0.5f, 1.2f, 66, Loc.T("bgprev.now"), now, false, false);
        Spot(half * 0.36f, 1.75f, 92, Loc.T("prev.with"), PreviewLook(item), true, true);
        FittingRoom.Arrow(v, -half * 0.13f, -118, Time);
    }

    /// <summary>Tu habitación con el fondo a probar, o con el mueble nuevo iluminado y lo demás en penumbra.</summary>
    private void PreviewRoom(ImDrawListPtr dl, ItemDef item, Vector2 pos, Vector2 size)
    {
        var background = item.Kind == ItemKind.Background ? item.Id : Sim.Profile.Background;
        var savedHour = ScenePainter.Hour;
        ScenePainter.Hour = previewLight switch
        {
            1 => GameClock.SceneHour(DayCycle.AlwaysDay),
            2 => GameClock.SceneHour(DayCycle.AlwaysDusk),
            3 => GameClock.SceneHour(DayCycle.AlwaysNight),
            _ => savedHour,
        };
        ScenePainter.Background(dl, pos, pos + size, background, Time, light: false);
        if (item.Kind == ItemKind.Furniture)
        {
            var rest = Sim.Profile.Placed.Where(p => p.Key != item.Slot && p.Value != item.Id).ToDictionary(p => p.Key, p => p.Value);
            ScenePainter.Furniture(dl, pos, pos + size, rest, Time, walls: true, moved: Sim.Profile.Moved);
            ScenePainter.Foreground(dl, pos, pos + size, background, Time);
            dl.AddRectFilled(pos, pos + size, Vg.Col(22, 14, 34, 172));
            ScenePainter.Furniture(dl, pos, pos + size, new Dictionary<Slot, string> { [item.Slot] = item.Id }, Time, walls: true, moved: Sim.Profile.Moved);
        }

        else
        {
            ScenePainter.Foreground(dl, pos, pos + size, background, Time);
        }

        var unit = size.Y / 330f;
        var feet = new Vector2(pos.X + (size.X / 2), pos.Y + (size.Y * (ScenePainter.FloorAt + 0.12f)));
        MogPainter.Draw(new Vg(dl, feet, unit * 1.2f), PreviewLook(item), PreviewPose(0, false), Time);
        ScenePainter.Lighting(dl, pos, pos + size, background, Time);
        ScenePainter.Hour = savedHour;
    }

    /// <summary>Los botones: usarlo si ya es tuyo, o comprarlo con su precio al lado. Al final, cerrar.</summary>
    private void DrawPreviewActions(ItemDef item)
    {
        var owned = item.Kind != ItemKind.Food && Sim.Has(item.Id);
        if (owned)
        {
            switch (item.Kind)
            {
                case ItemKind.Background:
                {
                    var inUse = Sim.Profile.Background == item.Id;
                    using (ImRaii.Disabled(inUse))
                    {
                        if (ActionButton(FontAwesomeIcon.Check, inUse ? Loc.T("bgprev.in_use") : Loc.T("bgprev.use"), !inUse))
                            Sim.SetBackground(item.Id);
                    }

                    ImGui.SameLine();
                    break;
                }

                case ItemKind.Furniture:
                {
                    var placed = Sim.HasPlaced(item.Id);
                    if (ActionButton(placed ? FontAwesomeIcon.Undo : FontAwesomeIcon.Check, placed ? Loc.T("prev.remove") : Loc.T("prev.place"), !placed))
                        PlaceResult(Sim.TogglePlace(item.Id), false);
                    ImGui.SameLine();
                    break;
                }

                case ItemKind.Skin:
                case ItemKind.Title:
                {
                    var worn = item.Kind == ItemKind.Title ? Sim.TitleId == item.Id : Sim.SkinOf(item.Part) == item.Id;
                    using (ImRaii.Disabled(worn))
                    {
                        if (ActionButton(FontAwesomeIcon.Check, worn ? Loc.T("prev.worn") : Loc.T("prev.wear"), !worn))
                            Sim.Wear(item.Id);
                    }

                    ImGui.SameLine();
                    break;
                }

                case ItemKind.PaissaSkin:
                {
                    // Sin Paissa todavía no hay a quién ponérselo.
                    if (!Garden.Data.Butler)
                        break;
                    var on = Garden.Data.ButlerSkin == item.Id;
                    using (ImRaii.Disabled(on))
                    {
                        if (ActionButton(FontAwesomeIcon.Check, on ? Loc.T("prev.worn") : Loc.T("prev.wear"), !on))
                            Garden.DressButler(item.Id);
                    }

                    ImGui.SameLine();
                    break;
                }

                case ItemKind.Toy:
                    if (ActionButton(FontAwesomeIcon.BowlingBall, Loc.T("act.play"), true))
                        Show(Sim.Play(item.Id));
                    ImGui.SameLine();
                    break;
            }
        }
        else if (!item.Found && item.Achievement == null && !item.CodeOnly && item.AdvPlace == null && !item.Smith && (item.Special || item.Price > 0))
        {
            ImGui.AlignTextToFramePadding();
            if (item.Special)
            {
                StampPrice(item.StampPrice);
            }
            else
            {
                NutIcon();
                ImGui.SameLine();
                ImGui.TextColored(Sim.Profile.Nuts >= item.Price ? Gold : Bad, item.Price.ToString());
            }

            ImGui.SameLine(0, 12 * S);
            if (ActionButton(FontAwesomeIcon.ShoppingCart, Loc.T("shop.buy"), true))
                Show(item.Special ? Sim.BuySpecial(item.Id) : Sim.Buy(item.Id), Loc.T("shop.bought", Loc.T(item.NameKey)));
            ImGui.SameLine();
        }

        if (IconButton(FontAwesomeIcon.Times, Loc.T("bgprev.close")))
            ImGui.CloseCurrentPopup();
    }
}
