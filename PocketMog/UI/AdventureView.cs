using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Localization;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>
/// La escena mientras el moogle está de aventura: el sitio con su luz, el moogle caminando y lo que le va pasando
/// (combates, hallazgos, descansos). Sale en la ventana grande y en la pequeña en lugar de la casa.
/// </summary>
public static class AdventureView
{
    /// <summary>Segundos de cada escena: camina un rato y luego le pasa algo.</summary>
    private const float Cycle = 16f;

    private const float WalkTime = 7f;

    /// <summary>Unidades de escena que anda por segundo.</summary>
    private const float Speed = 34f;

    /// <summary>Dibuja la aventura. Devuelve si se ha hecho clic sobre el moogle (de momento no hace nada: está lejos).</summary>
    public static bool Draw(Plugin plugin, Vector2 size, float moogleScale, string id, SceneZoom? zoom = null)
    {
        var service = plugin.Service;
        var sim = service.Sim;
        var adv = sim.Adventure;
        if (adv.Data.Active is not { } active)
            return false;

        var dl = ImGui.GetWindowDrawList();
        var min = ImGui.GetCursorScreenPos();
        var max = min + size;
        var t = (float)service.Now;
        ImGui.InvisibleButton(id, size);
        var hovered = ImGui.IsItemHovered();

        var anim = service.Animator;
        anim.AllowWander = false;
        anim.ExternalWalk = 0;

        // Qué escena toca ahora: va repasando lo que le ha pasado (lo último, más a menudo).
        var cycle = (int)MathF.Floor(t / Cycle);
        var phase = t - (cycle * Cycle);
        var soFar = adv.SoFar.ToList();
        AdvEvent? ev = null;
        if (soFar.Count > 0)
        {
            var recent = soFar.Skip(Math.Max(0, soFar.Count - 4)).ToList();
            ev = recent[(cycle * 7) % recent.Count];
        }

        var walking = phase < WalkTime || ev == null || ev.Kind == AdvEventKind.Walk;
        var scroll = (cycle * WalkTime * Speed) + (Math.Min(phase, WalkTime) * Speed);
        if (ev == null || ev.Kind == AdvEventKind.Walk)
            scroll = t * Speed;

        dl.PushClipRect(min, max, true);

        // Zoom como en la casa y el huerto: rueda del ratón o botones de la esquina.
        zoom?.Begin(dl, min, size, hovered);
        AdventurePainter.Place(dl, min, max, active.Place, t, scroll, ScenePainter.Hour);

        var s = size.Y / AdventurePainter.H;
        var groundY = min.Y + ((AdventurePainter.Ground + 30) * s);
        var mogX = min.X + (size.X * 0.34f);
        var feet = new Vector2(mogX, groundY);
        var enemyFeet = new Vector2(min.X + (size.X * 0.72f), groundY);
        var k = Math.Clamp((phase - WalkTime) / (Cycle - WalkTime), 0, 1);

        var pose = MogPose.Neutral;
        pose.LookX = 1;
        pose.Eyes = Eyes.Open;
        pose.Mouth = Mouth.Smile;
        if (walking)
        {
            pose.Bob = -MathF.Abs(MathF.Sin(t * 8)) * 3;
            pose.Tilt = MathF.Sin(t * 8) * 0.06f;
            pose.Wing = MathF.Sin(t * 10) * 0.25f;
        }

        var ev2 = walking ? null : ev;
        var healGlow = 0f;
        var scale = moogleScale * 0.9f;
        var ev2Kind = ev2?.Kind ?? AdvEventKind.Walk;

        // Las preguntas respondidas se ven como un hallazgo, un descanso o un paseo según cómo salieron.
        if (ev2Kind == AdvEventKind.Choice)
            ev2Kind = ev2!.Result switch { "good" or "found" => AdvEventKind.Find, "rest" => AdvEventKind.Rest, _ => AdvEventKind.Walk };
        switch (ev2Kind)
        {
            case AdvEventKind.Win:
            case AdvEventKind.Lose:
            {
                // Entra la criatura, pelean y gana uno de los dos.
                var enter = Math.Clamp(k * 4, 0, 1);
                var at = Vector2.Lerp(enemyFeet + new Vector2(size.X * 0.4f, 0), enemyFeet, enter);
                var fight = Math.Clamp((k - 0.25f) / 0.5f, 0, 1);
                var end = Math.Clamp((k - 0.75f) / 0.25f, 0, 1);
                var won = ev2Kind == AdvEventKind.Win;
                var fade = won ? 1 - end : 1;
                var hit = fight > 0 && fight < 1 && (int)(fight * 6) % 2 == 0;
                AdventurePainter.Enemy(new Vg(dl, at, scale), ev2!.Enemy ?? "slime", t, fade, hurt: won && hit);
                if (fight > 0 && fight < 1)
                {
                    var swing = (fight * 3) % 1;
                    AdventurePainter.RoleEffect(new Vg(dl, min, s), active.Role, (feet - min) / s, (at - min) / s, swing, t);
                    pose.Tilt = MathF.Sin(swing * MathF.PI) * 0.15f;
                    pose.Wing = MathF.Sin(t * 14) * 0.4f;
                    pose.Mouth = Mouth.Open;
                    pose.Eyes = Eyes.Wide;
                    if (!won && hit)
                        feet.X += MathF.Sin(t * 60) * 2;
                }
                else if (end > 0 && !won && ev2.Healed)
                {
                    // Perdió, pero se cura al momento: un destello verde y vuelve a sonreír.
                    healGlow = end;
                    var better = end > 0.35f;
                    pose.Eyes = better ? Eyes.Happy : Eyes.Dizzy;
                    pose.Mouth = better ? Mouth.Smile : Mouth.Frown;
                    pose.Squash = better ? 0 : 0.12f;
                    pose.Wing = MathF.Sin(t * 8) * 0.3f;
                }
                else if (end > 0)
                {
                    pose.Eyes = won ? Eyes.Happy : Eyes.Dizzy;
                    pose.Mouth = won ? Mouth.Open : Mouth.Frown;
                    pose.Jump = won ? MathF.Abs(MathF.Sin(t * 7)) * 8 : 0;
                    pose.Squash = won ? 0 : 0.12f;
                }

                break;
            }

            case AdvEventKind.Find:
            {
                // Un cofrecito que se abre con un destello.
                var chest = new Vg(dl, enemyFeet - new Vector2(size.X * 0.14f, 0), scale);
                var open = Math.Clamp((k - 0.3f) * 3, 0, 1);
                chest.Rect(-14, -18, 14, 0, Vg.Col(170, 110, 60), Vg.Col(100, 60, 30), 1.4f);
                chest.Rect(-14, -24 - (open * 6), 14, -18 - (open * 6), Vg.Col(190, 130, 70), Vg.Col(100, 60, 30), 1.4f);
                chest.Rect(-3, -14, 3, -8, Vg.Col(246, 200, 70));
                if (open > 0)
                {
                    var rare = ev2!.Treasure is { } tr && AdventureCatalog.Treasure(tr) is { Rarity: not Rarity.Common };
                    var glow = rare ? Vg.Col(200, 150, 255) : Vg.Col(255, 240, 150);
                    for (var i = 0; i < 6; i++)
                        chest.Star(MathF.Cos(i + t) * 16 * open, -30 - (open * 22) + (MathF.Sin((i * 2) + t) * 6), 4, Vg.WithAlpha(glow, open), t + i);
                    pose.Eyes = Eyes.Happy;
                    pose.Mouth = Mouth.Open;
                    pose.Jump = MathF.Abs(MathF.Sin(t * 6)) * 6 * open;
                }

                break;
            }

            case AdvEventKind.Rest:
            {
                // Hoguera y a descansar un poco.
                var fire = new Vg(dl, feet + new Vector2(size.X * 0.12f, 0), scale);
                var f = 0.85f + (0.15f * MathF.Sin(t * 9));
                fire.Circle(0, -12, 26 * f, Vg.Col(255, 170, 80, 50));
                fire.Line(-10, -2, 10, -6, Vg.Col(110, 75, 50), 4);
                fire.Line(-10, -6, 10, -2, Vg.Col(110, 75, 50), 4);
                fire.Ellipse(0, -12, 7 * f, 11 * f, Vg.Col(255, 150, 60));
                fire.Ellipse(0, -10, 4, 6, Vg.Col(255, 240, 160));
                pose.Eyes = Eyes.Half;
                pose.Mouth = Mouth.Smile;
                pose.Squash = MathF.Sin(t * 1.5f) * 0.05f;
                pose.Sway = 0.4f;
                break;
            }

            case AdvEventKind.Retreat:
                pose.LookX = -1;
                pose.Eyes = Eyes.Sad;
                pose.Mouth = Mouth.Frown;
                pose.Bob = -MathF.Abs(MathF.Sin(t * 10)) * 3;
                break;
        }

        var vg = new Vg(dl, feet, scale);
        var look = Dressed(sim, service.Look());
        MogPainter.Draw(vg, look, pose, t);
        var weapon = WeaponOf(adv, active.Role);
        HeldItem(new Vg(dl, feet, scale), active.Role, adv.Spec(active.Role), pose, look, weapon?.Base, weapon?.Rarity ?? Rarity.Common, t);
        if (healGlow > 0)
            HealSparkles(new Vg(dl, feet, scale), healGlow, t, sim.Pet.Stage);

        // Con zoom se sigue al moogle; si pelea o abre un cofre, se encuadra también lo que tiene delante.
        var body = feet - new Vector2(0, MogPainter.HeightOf(sim.Pet.Stage) * 0.5f * scale);
        var focus = ev2Kind is AdvEventKind.Win or AdvEventKind.Lose or AdvEventKind.Find
            ? new Vector2((feet.X + enemyFeet.X) / 2, body.Y)
            : body;
        zoom?.End(dl, focus, ImGui.GetIO().DeltaTime);
        if (zoom is { Zoomed: true } && sim.Profile.Flags.Add("adv_zoom"))
            sim.Touch();
        Vector2 Screen(Vector2 p) => zoom?.ToScreen(p) ?? p;

        // Dónde está y cuánto le queda.
        var left = Math.Max(0, (active.EndUtc - sim.Now).TotalHours);
        var label = $"{Loc.T("adv.place." + active.Place)} · {GardenView.GardenTime(left)}";
        var pad = new Vector2(6, 3);
        var ts = ImGui.CalcTextSize(label);
        dl.AddRectFilled(min + new Vector2(6, 6), min + new Vector2(6, 6) + ts + (pad * 2), Vg.Col(30, 25, 40, 170), 6);
        dl.AddText(min + new Vector2(6, 6) + pad, Vg.Col(255, 250, 235), label);

        var speech = service.Speech;
        var headTop = feet.Y - ((MogPainter.HeightOf(sim.Pet.Stage) + 26) * scale);
        var question = sim.Adventure.OpenQuestion;
        var bubbleAt = Vector2.Max(Screen(new Vector2(mogX, headTop)), min + new Vector2(0, 40));
        if (speech.Speaking(service.Now) && speech.Text is { } text)
            RoomView.SpeechBubble(dl, bubbleAt, text, min, max, Math.Max(0.85f, Math.Min(1f, moogleScale)));
        else if (question != null)
            RoomView.SpeechBubble(dl, bubbleAt, Loc.T("adv.q." + question.Id) + " " + Loc.T("adv.q_hint_scene"), min, max, Math.Max(0.85f, Math.Min(1f, moogleScale)));

        // Te está preguntando algo: un signo de interrogación que bota sobre su cabeza, y doble clic para ir a las opciones.
        if (question != null)
        {
            var qp = Screen(new Vector2(mogX + (22 * scale), headTop - (6 * scale) - (MathF.Abs(MathF.Sin(t * 4)) * 5 * scale)));
            dl.AddCircleFilled(qp, 9 * scale, Vg.Col(250, 215, 80));
            dl.AddCircle(qp, 9 * scale, Vg.Col(90, 60, 20), 0, 1.5f);
            var qs = ImGui.CalcTextSize("?");
            dl.AddText(qp - (qs / 2), Vg.Col(90, 60, 20), "?");
            var mouse = ImGui.GetMousePos();
            if (ImGui.IsWindowHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem) && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left) && mouse.X >= min.X && mouse.Y >= min.Y && mouse.X <= max.X && mouse.Y <= max.Y)
                plugin.ShowMain();
        }

        zoom?.DrawControls(dl, hovered);
        dl.PopClipRect();
        return false;
    }


    /// <summary>Destello verde de curación: un halo y crucecitas que suben.</summary>
    private static void HealSparkles(Vg v, float k, float t, Stage stage)
    {
        var h = MogPainter.HeightOf(stage);
        var a = MathF.Sin(Math.Clamp(k, 0, 1) * MathF.PI);
        v.Ellipse(0, -h * 0.45f, 34, h * 0.6f, Vg.Col(140, 255, 170, (int)(60 * a)));
        for (var i = 0; i < 6; i++)
        {
            var x = MathF.Sin((i * 2.1f) + 1) * 24;
            var y = -10 - (((k * 1.4f) + (i * 0.17f)) % 1 * h);
            var s = 3.5f;
            var c = Vg.Col(140, 255, 170, (int)(230 * a));
            v.Line(x - s, y, x + s, y, c, 2.2f);
            v.Line(x, y - s, x, y + s, c, 2.2f);
        }

        v.Star(0, -h - 6, 5 + (2 * a), Vg.Col(200, 255, 210, (int)(255 * a)), t * 2);
    }
    /// <summary>El aspecto del moogle con el casco y la armadura que lleva puestos (solo se ven de aventura y en la Ficha).</summary>
    public static MogLook Dressed(PetSim sim, MogLook look)
    {
        var adv = sim.Adventure;
        var head = adv.Equipped(GearSlot.Head);
        var body = adv.Equipped(GearSlot.Body);
        return look with
        {
            AdvHead = head == null ? null : (head.Base, head.Rarity),
            AdvBody = body == null ? null : (body.Base, body.Rarity),
        };
    }


    /// <summary>El arma propia de cada especialización. Devuelve false si no tiene una distinta a la del rol.</summary>
    private static bool SpecItem(Vg v, string spec, float x, float y, uint line, (Vector2 L, Vector2 R, float Rad) hands)
    {
        switch (spec)
        {
            case "warrior":
                // Hacha grande a dos manos.
                v.Line(x - 2, y + 12, x + 8, y - 26, Vg.Col(130, 90, 55), 3.2f);
                v.Poly(new Vector2[] { new(x + 5, y - 22), new(x + 18, y - 30), new(x + 20, y - 14), new(x + 9, y - 12) }, Vg.Col(200, 205, 215), line, 1.3f);
                v.Line(x + 17, y - 29, x + 19, y - 15, Vg.Col(240, 240, 250), 1.2f);
                return true;
            case "astrologian":
                // Globo celeste con su anillo y una estrella.
                v.Circle(x + 4, y - 14, 8, Vg.Col(80, 110, 200), line, 1.3f);
                v.Ellipse(x + 4, y - 14, 12, 4, Vg.Col(0, 0, 0, 0), Vg.Col(246, 200, 70), 1.6f);
                v.Star(x + 2, y - 16, 3, Vg.Col(255, 240, 150));
                v.Line(x + 4, y - 6, x + 4, y + 6, Vg.Col(190, 150, 70), 2.2f);
                return true;
            case "monk":
                // Vendas enrolladas en las dos manos, con un poco de fuego alrededor.
                foreach (var (hand, side) in new[] { (hands.L, -1f), (hands.R, 1f) })
                {
                    var r = hands.Rad;
                    v.Circle(hand.X, hand.Y + 1, r * 1.5f, Vg.Col(255, 150, 60, 55));
                    v.Ellipse(hand.X, hand.Y + (r * 0.3f), r * 1.02f, r * 1.05f, Vg.Col(245, 235, 215), line, 1.2f);
                    v.Line(hand.X - (r * 0.95f), hand.Y - (r * 0.15f), hand.X + (r * 0.95f), hand.Y + (r * 0.2f), Vg.Col(200, 80, 60), 1.3f);
                    v.Line(hand.X - (r * 0.95f), hand.Y + (r * 0.55f), hand.X + (r * 0.95f), hand.Y + (r * 0.9f), Vg.Col(200, 80, 60), 1.3f);
                    v.Curve(hand.X + (side * r * 0.8f), hand.Y + (r * 0.9f), hand.X + (side * (r + 4)), hand.Y + r + 1, hand.X + (side * (r + 3)), hand.Y + r + 6, Vg.Col(245, 235, 215), 1.8f);
                }

                return true;
            case "ninja":
                // Una daga en cada mano, con la punta hacia fuera.
                foreach (var (hand, side) in new[] { (hands.L, -1f), (hands.R, 1f) })
                {
                    var gx = hand.X + side;
                    var gy = hand.Y - 3;
                    v.Line(hand.X, hand.Y + 4, gx, gy, Vg.Col(60, 50, 70), 3);
                    v.Poly(new Vector2[] { new(gx - 1.8f, gy), new(gx + 1.8f, gy), new(gx + (side * 6), gy - 15) }, Vg.Col(210, 215, 225), line, 1.1f);
                    v.Line(gx - 4, gy - 0.5f, gx + 4, gy + 0.5f, Vg.Col(120, 110, 130), 2);
                }

                return true;
            case "machinist":
                // Pistola con cañón largo.
                v.Rect(x - 2, y - 8, x + 18, y - 3, Vg.Col(120, 125, 135), line, 1.2f);
                v.Rect(x - 2, y - 4, x + 4, y + 6, Vg.Col(110, 75, 50), line, 1.2f);
                v.Circle(x + 18, y - 5.5f, 1.6f, Vg.Col(255, 200, 90));
                return true;
            case "blackmage":
                // Vara con una llama en la punta.
                v.Line(x, y + 8, x + 4, y - 22, Vg.Col(60, 45, 70), 2.6f);
                v.Ellipse(x + 4, y - 27, 5, 8, Vg.Col(255, 120, 50));
                v.Ellipse(x + 4, y - 25, 2.5f, 4, Vg.Col(255, 230, 150));
                return true;
            case "summoner":
                // Libro de invocación y una gema flotando encima.
                v.Rect(x - 4, y - 12, x + 10, y + 2, Vg.Col(60, 130, 90), line, 1.3f);
                v.Line(x + 3, y - 12, x + 3, y + 2, Vg.Col(246, 200, 70), 1.2f);
                v.Poly(new Vector2[] { new(x + 3, y - 26), new(x + 7, y - 21), new(x + 3, y - 16), new(x - 1, y - 21) }, Vg.Col(120, 230, 200), line, 1);
                return true;
            default:
                // Paladín, mago blanco y bardo llevan el arma del rol.
                return false;
        }
    }
    /// <summary>El arma que lleva puesta para ese rol (null si no lleva ninguna suya).</summary>
    public static GearItem? WeaponOf(AdventureSim adv, Role role)
        => adv.Equipped(GearSlot.Weapon) is { } w && (w.Role == null || w.Role == role) ? w : null;

    /// <summary>Lo que lleva en la mano: la versión del arma que lleva puesta o, con la básica, la del rol o la especialización. Las raras brillan en azul y las épicas en morado con chispitas.</summary>
    public static void HeldItem(Vg v, Role role, string? spec, MogPose pose, MogLook look, string? weapon = null, Rarity rarity = Rarity.Common, float time = 0)
    {
        var h = MogPainter.HeightOf(look.Stage);
        var x = 18f;
        var y = (-h * 0.38f) + pose.Bob - pose.Jump;
        var line = Vg.Col(70, 50, 40);
        var hands = MogPainter.HandsOf(look, pose);
        var plain = weapon is null or "sword" or "staff" or "axe" or "bow" or "rod";
        var drawSpec = weapon switch
        {
            "daggers" => "ninja",
            "wraps" => "monk",
            "greataxe" => "warrior",
            "globe" => "astrologian",
            "gun" => "machinist",
            "flamerod" => "blackmage",
            "tome" => "summoner",
            _ => plain ? spec : null,
        };
        var custom = !plain && drawSpec == null ? weapon : null;
        var twoHands = drawSpec is "ninja" or "monk" || (custom != null && (custom.StartsWith("daggers", StringComparison.Ordinal) || custom.StartsWith("wraps", StringComparison.Ordinal)));
        var held = (hands.Left, hands.Right, hands.R);
        var spots = twoHands
            ? new[] { (hands.Left + new Vector2(-2, -5), 9f, 13f), (hands.Right + new Vector2(2, -5), 9f, 13f) }
            : new[] { (new Vector2(x + 5, y - 10), 12f, 20f) };
        var trim = rarity == Rarity.Epic ? Vg.Col(190, 120, 255) : Vg.Col(90, 160, 240);

        // Brillo por detrás del arma.
        if (rarity != Rarity.Common)
        {
            foreach (var (c, rx, ry) in spots)
            {
                v.Ellipse(c.X, c.Y, rx * 1.25f, ry * 1.2f, Vg.WithAlpha(trim, rarity == Rarity.Epic ? 0.16f : 0.1f));
                v.Ellipse(c.X, c.Y, rx * 0.85f, ry * 0.85f, Vg.WithAlpha(trim, rarity == Rarity.Epic ? 0.22f : 0.14f));
            }
        }

        var drawn = custom != null && AdventureGear.Weapon(v, custom, rarity, x, y, line, time, held);
        if (!drawn && (drawSpec == null || !SpecItem(v, drawSpec, x, y, line, held)))
            RoleItem(v, role, x, y, line, rarity == Rarity.Common ? null : trim);

        if (rarity == Rarity.Common)
            return;

        // Gema en la empuñadura y, si es épica, chispitas que giran.
        foreach (var (c, rx, ry) in spots)
        {
            var gx = c.X - 3;
            var gy = c.Y + (ry * 0.45f);
            v.Poly(new Vector2[] { new(gx, gy - 3.2f), new(gx + 2.6f, gy), new(gx, gy + 3.2f), new(gx - 2.6f, gy) }, trim, line, 0.9f);
            v.Circle(gx - 0.7f, gy - 1, 0.8f, Vg.Col(255, 255, 255, 220));
            if (rarity != Rarity.Epic)
                continue;
            for (var i = 0; i < 3; i++)
            {
                var a = (time * 1.6f) + (i * MathF.Tau / 3);
                var k = 0.5f + (0.5f * MathF.Sin((time * 4) + i));
                v.Star(c.X + (MathF.Cos(a) * rx), c.Y + (MathF.Sin(a) * ry), 2.2f + k, Vg.Col(235, 210, 255, (int)(120 + (120 * k))), time + i);
            }
        }
    }

    private static void RoleItem(Vg v, Role role, float x, float y, uint line, uint? trim)
    {
        switch (role)
        {
            case Role.Tank:
                v.Line(x, y, x + 6, y - 22, Vg.Col(210, 215, 225), 3);
                v.Line(x - 3, y - 2, x + 5, y + 1, line, 2.4f);
                v.Ellipse(-18, y + 2, 9, 11, Vg.Col(90, 120, 190), line, 1.4f);
                v.Circle(-18, y + 2, 3, Vg.Col(246, 200, 70));
                if (trim is { } t)
                    v.Ellipse(-18, y + 2, 7, 9, Vg.Col(0, 0, 0, 0), t, 1.6f);
                break;
            case Role.Healer:
                v.Line(x, y + 10, x + 4, y - 26, Vg.Col(150, 110, 70), 2.6f);
                v.Circle(x + 4, y - 28, 5, Vg.Col(140, 255, 190), line, 1.2f);
                break;
            case Role.Melee:
            {
                // Hacha: mango de madera con vendas y una hoja ancha de filo curvo.
                v.Line(x, y + 7, x + 6, y - 23, Vg.Col(140, 95, 55), 3);
                for (var i = 0; i < 3; i++)
                    v.Line(x - 1.2f + (i * 0.6f), y + 3 - (i * 3), x + 2 + (i * 0.6f), y + 4 - (i * 3), Vg.Col(90, 60, 40), 1.6f);
                var blade = new Vector2[] { new(x + 4.5f, y - 21.5f), new(x + 11, y - 24.5f), new(x + 15.5f, y - 21.5f), new(x + 17.5f, y - 15.5f), new(x + 15.5f, y - 9), new(x + 11, y - 10.5f), new(x + 5.5f, y - 14.5f) };
                v.Fan(new Vector2(x + 11, y - 17), blade, Vg.Col(200, 205, 215), line, 1.3f);
                v.Arc(x + 10.5f, y - 16.5f, 6.5f, 7.5f, -0.95f, 0.95f, Vg.Col(245, 247, 252), 1.6f);
                v.Tri(x + 4.5f, y - 20.5f, x + 0.5f, y - 18, x + 5, y - 16, Vg.Col(170, 175, 185), line, 1);
                v.Circle(x + 6, y - 23, 1.8f, trim ?? Vg.Col(170, 175, 185), line, 0.9f);
                break;
            }

            case Role.Ranged:
                v.Arc(x + 2, y - 6, 8, 18, -1.4f, 1.4f, Vg.Col(140, 100, 60), 2.6f);
                v.Line(x + 3, y - 23, x + 3, y + 11, Vg.Col(230, 230, 230), 1);
                break;
            default:
                v.Line(x, y + 8, x + 4, y - 22, Vg.Col(90, 60, 110), 2.4f);
                v.Star(x + 4, y - 25, 6, Vg.Col(200, 160, 255));
                break;
        }
    }
}
