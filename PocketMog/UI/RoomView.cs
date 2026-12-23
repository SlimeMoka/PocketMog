using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using PocketMog.Localization;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>Dibuja la habitación con el moogle dentro de un rectángulo. La usan la ventana grande y la pequeña.</summary>
public static class RoomView
{
    /// <summary>Qué trozo de la casa enseña cada ventana (borde izquierdo, en unidades de la escena).</summary>
    private static readonly Dictionary<string, float> Views = new();

    private static readonly uint BubbleBg = Vg.Col(255, 253, 245, 245);
    private static readonly uint BubbleLine = Vg.Col(120, 95, 70);
    private static readonly uint BubbleText = Vg.Col(60, 45, 35);

    /// <summary>
    /// Dibuja la escena y devuelve si se ha hecho clic sobre el moogle.
    /// <paramref name="room"/>: con fondo y muebles (si no, solo el moogle).
    /// </summary>
    public static bool Draw(Plugin plugin, Vector2 size, bool room, float moogleScale, string id, SceneZoom? zoom = null)
    {
        // De aventura: en vez de la casa sale el sitio donde está.
        if (plugin.Service.Sim.Away)
            return AdventureView.Draw(plugin, size, moogleScale, id, zoom);

        var service = plugin.Service;
        var sim = service.Sim;
        var dl = ImGui.GetWindowDrawList();
        var min = ImGui.GetCursorScreenPos();
        var max = min + size;
        var t = (float)service.Now;

        var released = ImGui.InvisibleButton(id, size);
        var hovered = ImGui.IsItemHovered();
        var clicked = ImGui.IsItemClicked(ImGuiMouseButton.Left);
        // Con zoom, arrastrar mueve la vista; un clic sin arrastrar sigue siendo una caricia.
        if (zoom != null)
            clicked = zoom.Click(clicked, ImGui.IsItemActive(), released, zoom.OverControls(ImGui.GetMousePos()), false);

        // La casa es la misma en las dos ventanas. Si no cabe entera (la pequeña), se ve el trozo donde está el moogle.
        var anim = service.Animator;
        var walker = anim.Walker;
        var (view, viewEnd) = (min, max);
        var unit = size.Y / 330;
        if (room)
        {
            unit = Math.Max(unit, moogleScale / 1.5f);
            var house = new Vector2(Math.Max(size.X, unit * ScenePainter.WideW), unit * 330);
            var spare = house.X - size.X;
            var at = Math.Clamp((spare / 2) + (walker.X * unit), 0, spare);

            // La vista le sigue con un poco de retraso, para que no vaya a tirones.
            if (!Views.TryGetValue(id, out var seen) || MathF.Abs(seen - (at / unit)) > 330)
                seen = at / unit;
            seen += ((at / unit) - seen) * Math.Clamp(ImGui.GetIO().DeltaTime * 3, 0, 1);
            Views[id] = seen;
            min = new Vector2(view.X - Math.Clamp(seen * unit, 0, spare), viewEnd.Y - house.Y);
            max = min + house;
        }

        var wide = room;
        var (coreMin, coreMax) = ScenePainter.Core(min, max, wide);
        var core = coreMax - coreMin;

        dl.PushClipRect(view, viewEnd, true);
        zoom?.Begin(dl, view, size, hovered);
        if (room)
        {
            ScenePainter.Background(dl, min, max, sim.Profile.Background, t, light: false, wide: wide);
            ScenePainter.Furniture(dl, min, max, sim.Profile.Placed, t, walls: ScenePainter.IsIndoor(sim.Profile.Background), moved: sim.Profile.Moved, wide: wide, track: true);
            ScenePainter.Foreground(dl, min, max, sim.Profile.Background, t);
            ScenePainter.Lighting(dl, min, max, sim.Profile.Background, t);
        }

        var skirting = min.Y + ((max.Y - min.Y) * ScenePainter.FloorAt);
        var floorY = room ? skirting + (walker.Y * unit) : max.Y - (8 * moogleScale);
        // Si el huerto se está viendo, él lleva al moogle.
        if (ImGui.GetFrameCount() - GardenView.LastFrame > 2)
        {
            anim.AllowWander = room;
            anim.ExternalWalk = 0;
            anim.Hold = false;
        }
        var x = ((min.X + max.X) / 2) + (room ? walker.X * unit : 0);
        // Si duerme con el Paissa, se hacen sitio: en la ventana pequeña se corre un poco para que quepan los dos.
        var cuddle = sim.Pet.Sleeping && sim.Cuddles && sim.Garden.ButlerTarget < 0 && sim.Pet.Stage != Stage.Egg;
        if (cuddle && !room)
            x -= 24 * moogleScale;
        var feet = new Vector2(x, floorY);

        // Caquitas en el suelo.
        if (room || sim.Pet.Poops > 0)
            DrawPoops(dl, coreMin, core, room ? skirting + (40 * unit) : floorY, sim.Pet.Poops, moogleScale, t, room);

        // Moogles de los compañeros enlazados que están de visita.
        var duo = plugin.Duo;
        if (room)
        {
            duo.Update(ImGui.GetIO().DeltaTime, anim);
        }

        var mog = service.Look() with { Busy = anim.HandsFull };
        void Me()
        {
            var vg = new Vg(dl, feet, moogleScale);
            var pose = anim.Pose;
            if (room && duo.MyLookAt is { } lookAt)
                pose.LookX = MathF.Sign(lookAt - walker.X);
            if (cuddle)
            {
                var side = room && x + (112 * moogleScale) > max.X ? -1 : 1;
                PaissaPainter.Asleep(vg, mog, t, side, sim.Garden.Data.ButlerSkin);
            }
            else
            {
                MogPainter.Draw(vg, mog, pose, t);
            }

            anim.DrawEffects(vg, sim.Pet, mog);
        }

        if (room)
        {
            // Cada uno delante o detrás de lo que le toca.
            var actors = new List<(float Y, Action Draw)> { (feet.Y, Me) };
            duo.AddActors(actors, dl, new Vector2((min.X + max.X) / 2, skirting), unit, moogleScale, t);
            ScenePainter.Actors(dl, min, max, sim.Profile.Background, t, actors);
            duo.DrawOver(dl, new Vector2((min.X + max.X) / 2, skirting), unit, moogleScale, t);
        }
        else
        {
            Me();
        }

        // Luz apagada: la habitación se oscurece.
        if (sim.Pet.Sleeping && room)
        {
            dl.AddRectFilled(min, max, Vg.Col(10, 15, 45, 110));
            // El farol del tomberi sigue encendido con la luz apagada.
            if (sim.Profile.Background == ScenePainter.TonberryBg)
                ScenePainter.LanternsInTheDark(dl, t);
        }

        var body = new Vector2(x, feet.Y - (MogPainter.HeightOf(sim.Pet.Stage) * 0.5f * moogleScale));
        zoom?.End(dl, body, ImGui.GetIO().DeltaTime);
        var k = zoom?.Factor ?? 1;

        // Los bocadillos y los botones van con la ventana, no con la casa.
        var (houseMin, houseMax) = (min, max);
        (min, max) = (view, viewEnd);
        if (room)
            duo.DrawLines(dl, new Vector2((houseMin.X + houseMax.X) / 2, skirting), unit, moogleScale, min, max, zoom);

        // Bocadillos sin zoom, para que no se salgan de la escena.
        var headTop = feet.Y - ((MogPainter.HeightOf(sim.Pet.Stage) + 26) * moogleScale);
        var head = zoom?.ToScreen(new Vector2(x, headTop)) ?? new Vector2(x, headTop);
        // El tomberi de la guarida (solo en la ventana grande; en la pequeña solo pasea).
        if (room && id == "##room" && sim.Profile.Background == ScenePainter.TonberryBg)
        {
            TonberryTalk.Update(plugin);
            if (TonberryTalk.Text is { } tonText)
            {
                var th = ScenePainter.TonberryHead(houseMin, houseMax, t);
                RoomView.SpeechBubble(dl, Vector2.Max(zoom?.ToScreen(th) ?? th, min + new Vector2(0, 30)), tonText, min, max, 0.9f);
            }
        }
        else if (id == "##room")
        {
            TonberryTalk.Reset();
        }

        var speech = service.Speech;
        if (speech.Speaking(service.Now) && speech.Text is { } text)
            SpeechBubble(dl, Vector2.Max(head, min + new Vector2(0, 30)), text, min, max, room ? 1f : Math.Max(0.85f, moogleScale));
        else if (room && duo.MyLine is { } duoLine)
            SpeechBubble(dl, Vector2.Max(head, min + new Vector2(0, 30)), duoLine, min, max, 1f);
        else if (service.UrgentNeed() is { } need)
        {
            var at = zoom?.ToScreen(new Vector2(x + (34 * moogleScale), headTop + (6 * moogleScale))) ?? new Vector2(x + (34 * moogleScale), headTop + (6 * moogleScale));
            NeedBubble(dl, Vector2.Max(at, min + new Vector2(0, 24 * moogleScale)), need, moogleScale * Math.Min(k, 1.6f), t);
        }

        var mouse = ImGui.GetMousePos();
        var overControls = zoom?.OverControls(mouse) ?? false;

        // El tomberi de la guarida: al pulsarlo dice algo (con 10 s de espera), solo en la ventana grande.
        var onTonberry = false;
        if (room && id == "##room" && hovered && !overControls && sim.Profile.Background == ScenePainter.TonberryBg)
        {
            var (tonCenter, tonRadius) = ScenePainter.TonberryBody(houseMin, houseMax, t);
            onTonberry = Vector2.Distance(zoom?.ToScene(mouse) ?? mouse, tonCenter) < tonRadius;
            if (onTonberry && TonberryTalk.PokeWait <= 0)
            {
                var ring = zoom?.ToScreen(tonCenter) ?? tonCenter;
                dl.AddCircle(ring, tonRadius * k * 1.15f, Vg.Col(255, 220, 140, 140), 32, 1.6f);
            }
        }
        zoom?.DrawControls(dl, hovered);
        dl.PopClipRect();

        // Mientras se arrastra la vista no se toca nada.
        if (zoom is { Dragging: true })
            return false;

        // Clic sobre el cuerpo del moogle.
        var onMoogle = !overControls && Vector2.Distance(zoom?.ToScene(mouse) ?? mouse, body) < 45 * moogleScale;
        if (onTonberry && !onMoogle)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            var wait = TonberryTalk.PokeWait;
            UiKit.WrapTip(wait > 0 ? Loc.T("tonberry.wait", (int)Math.Ceiling(wait)) : Loc.T("tonberry.tip"));
            if (clicked)
                TonberryTalk.Poke(plugin);
            return false;
        }

        if (hovered && onMoogle)
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        return clicked && onMoogle;
    }

    private static void DrawPoops(ImDrawListPtr dl, Vector2 min, Vector2 size, float floorY, int count, float scale, float t, bool room)
    {
        for (var i = 0; i < count; i++)
        {
            var px = room ? min.X + (size.X * (0.25f + (i * 0.22f))) : min.X + (size.X * (0.15f + (i * 0.12f)));
            var v = new Vg(dl, new Vector2(px, floorY + (room ? 8 * scale : 0)), scale * (room ? 0.9f : 0.6f));
            var brown = Vg.Col(130, 85, 50);
            v.Ellipse(0, -4, 11, 5, brown, Vg.Col(90, 55, 30), 1.2f);
            v.Ellipse(0, -9, 8, 4, brown, Vg.Col(90, 55, 30), 1.2f);
            v.Ellipse(0, -13, 5, 3, brown, Vg.Col(90, 55, 30), 1.2f);
            v.Circle(-2, -14, 1, Vg.Col(255, 255, 255, 140));
            for (var s = 0; s < 2; s++)
            {
                var wob = MathF.Sin((t * 3) + s + i) * 2;
                v.Curve(-4 + (s * 8), -18, -1 + (s * 8) + wob, -23, -4 + (s * 8), -28, Vg.Col(120, 160, 90, 160), 1.2f);
            }
        }
    }

    /// <summary>Bocadillo con lo que dice el moogle, sin salirse de la escena.</summary>
    public static void SpeechBubble(ImDrawListPtr dl, Vector2 anchor, string text, Vector2 min, Vector2 max, float scale)
    {
        var font = ImGui.GetFont();
        var fontSize = ImGui.GetFontSize() * Math.Clamp(scale, 0.8f, 1.2f);
        var wrap = Math.Min(220 * scale, (max.X - min.X) - 20);
        var ratio = fontSize / ImGui.GetFontSize();
        var textSize = ImGui.CalcTextSize(text, false, wrap / ratio) * ratio;
        var pad = new Vector2(8, 5);
        var boxSize = textSize + (pad * 2);
        var pos = new Vector2(anchor.X - (boxSize.X / 2), anchor.Y - boxSize.Y - 10);
        pos.X = Math.Clamp(pos.X, min.X + 4, Math.Max(min.X + 4, max.X - boxSize.X - 4));
        pos.Y = Math.Max(min.Y + 4, pos.Y);

        dl.AddRectFilled(pos, pos + boxSize, BubbleBg, 8);
        dl.AddRect(pos, pos + boxSize, BubbleLine, 8, ImDrawFlags.None, 1.5f);
        var tail = new Vector2(Math.Clamp(anchor.X, pos.X + 12, pos.X + boxSize.X - 12), pos.Y + boxSize.Y);
        dl.AddTriangleFilled(tail + new Vector2(-6, -1), tail + new Vector2(6, -1), tail + new Vector2(0, 9), BubbleBg);
        dl.AddLine(tail + new Vector2(-6, 0), tail + new Vector2(0, 9), BubbleLine, 1.5f);
        dl.AddLine(tail + new Vector2(6, 0), tail + new Vector2(0, 9), BubbleLine, 1.5f);
        dl.AddText(font, fontSize, pos + pad, BubbleText, text, wrap);
    }

    /// <summary>Bocadillo redondo con el icono de lo que necesita.</summary>
    public static void NeedBubble(ImDrawListPtr dl, Vector2 c, string need, float scale, float t)
    {
        var r = 13 * Math.Max(0.8f, scale);
        c.Y += MathF.Sin(t * 3) * 2;
        dl.AddCircleFilled(c, r, BubbleBg, 24);
        dl.AddCircle(c, r, BubbleLine, 24, 1.5f);
        dl.AddCircleFilled(c + new Vector2(-r * 0.7f, r * 0.9f), r * 0.22f, BubbleBg);
        dl.AddCircle(c + new Vector2(-r * 0.7f, r * 0.9f), r * 0.22f, BubbleLine, 12, 1.2f);

        var (icon, col) = NeedIcon(need);
        using (ImRaii.PushFont(UiBuilder.IconFont))
        {
            var s = icon.ToIconString();
            var size = ImGui.CalcTextSize(s);
            dl.AddText(c - (size / 2), col, s);
        }
    }

    public static (FontAwesomeIcon Icon, uint Color) NeedIcon(string need) => need switch
    {
        "sick" => (FontAwesomeIcon.Pills, Vg.Col(90, 170, 110)),
        "sleep" => (FontAwesomeIcon.Moon, Vg.Col(90, 110, 190)),
        "poop" => (FontAwesomeIcon.Poo, Vg.Col(130, 85, 50)),
        "hunger" => (FontAwesomeIcon.Utensils, Vg.Col(210, 110, 50)),
        "energy" => (FontAwesomeIcon.Bed, Vg.Col(90, 110, 190)),
        "hygiene" => (FontAwesomeIcon.Bath, Vg.Col(70, 150, 210)),
        _ => (FontAwesomeIcon.HeartBroken, Vg.Col(220, 80, 120)),
    };
}
