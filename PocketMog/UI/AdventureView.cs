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
        var released = ImGui.InvisibleButton(id, size);
        var hovered = ImGui.IsItemHovered();
        zoom?.Click(ImGui.IsItemClicked(ImGuiMouseButton.Left), ImGui.IsItemActive(), released, zoom.OverControls(ImGui.GetMousePos()), false);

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
        var blow = 0f;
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
                    blow = swing;
                    pose.ArmR = MathF.Max(pose.ArmR, 5 + (MathF.Sin(swing * MathF.PI) * 13));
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
                AdventurePainter.Chest(chest, open);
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
                AdventurePainter.Campfire(fire, t);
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
        HeldItem(new Vg(dl, feet, scale), active.Role, adv.Spec(active.Role), pose, look, weapon?.Base, weapon?.Rarity ?? Rarity.Common, t, blow);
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
        look = look with { AdvHead = null, AdvBody = null, Busy = true };
        if (head != null)
            look = Wear(look, head);
        return body == null ? look : Wear(look, body);
    }

    /// <summary>Le pone un casco o una armadura, con el aspecto que se le haya fundido en la fragua (puede ser ropa del armario).</summary>
    public static MogLook Wear(MogLook look, GearItem g)
    {
        var cloth = g.Look != null && ForgeCatalog.ParseLook(g.Look) == null;
        var seen = ForgeCatalog.LookOf(g);
        return g.Slot switch
        {
            GearSlot.Head when cloth => look with { AdvHead = null, Hat = g.Look! },
            GearSlot.Head => look with { AdvHead = seen },
            GearSlot.Body when cloth => look with { AdvBody = null, Outfit = g.Look! },
            GearSlot.Body => look with { AdvBody = seen },
            _ => look,
        };
    }

    /// <summary>La pieza tal y como se ve: con el tipo y la rareza de su aspecto.</summary>
    public static GearItem Seen(GearItem g)
    {
        var (type, rarity) = ForgeCatalog.LookOf(g);
        return type == g.Base && rarity == g.Rarity ? g : new GearItem { Id = g.Id, Base = type, Rarity = rarity, Slot = g.Slot, Role = g.Role, Level = g.Level };
    }


    /// <summary>El arma que lleva puesta para ese rol, tal y como se ve (null si no lleva ninguna suya).</summary>
    public static GearItem? WeaponOf(AdventureSim adv, Role role)
        => adv.Equipped(GearSlot.Weapon) is { } w && (w.Role == null || w.Role == role) ? Seen(w) : null;

    /// <summary>Lo que lleva en la mano: la versión del arma que lleva puesta o, con la básica, la del rol o la especialización. Las raras brillan en azul y las épicas en morado con chispitas.</summary>
    public static void HeldItem(Vg v, Role role, string? spec, MogPose pose, MogLook look, string? weapon = null, Rarity rarity = Rarity.Common, float time = 0, float swing = 0)
        => AdventureGear.Weapon(v, role, spec, pose, look, weapon, rarity, time, swing);
}
