using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>La hoguera: se echan las ramas, se tuestan nubes de azúcar sin que se quemen y, mientras tanto, los vecinos cuentan historias por turnos.</summary>
public sealed partial class RestView
{
    public const int Marshes = 5;

    /// <summary>Lo tostada que tiene que estar: templada, dorada (la buena), pasada y quemada.</summary>
    private const float Warmed = 0.5f;
    private const float Golden = 0.72f;
    private const float Brown = 0.95f;
    private const float Burnt = 1.15f;

    private const float BranchFly = 0.55f;
    private const float EatAfter = 0.9f;

    private readonly string[] party;
    private readonly List<float> thrown = new();
    private readonly float[] toastMarks = { -1, -1, -1, -1, -1 };
    private readonly List<(Vector2 At, float Since)> sparks = new();
    private float campHour = 21.5f;
    private float litAt = -1;
    private float toast;
    private float lowered;
    private float liftedAt;
    private bool dipped;
    private int marsh;
    private float marshAt = -99;
    private float eatenAt = -99;
    private float burntAt = -99;
    private float lastToast;
    private float crackleAt;
    private int stories;
    private string? listener;
    private float gladAt = -99;
    private bool campRefused;

    /// <summary>Se está acercando la nube al fuego: el ratón o la barra espaciadora siguen pulsados. Lo pone la ventana.</summary>
    public bool Held { get; set; }

    public bool Lit => litAt >= 0;

    /// <summary>Nubes que ya se han comido (o quemado).</summary>
    public int Toasted => marsh;

    /// <summary>La alegría que ha dado la merienda, cuando se acaban las nubes.</summary>
    public int Joy { get; private set; }

    /// <summary>Quedan historias que nadie ha contado aún esta noche.</summary>
    public bool StoriesLeft => stories < party.Length * 2;

    private Vector2 Pit => new(w / 2, 268);

    private Vector2 CampSeat => new((w / 2) - 122, 294);

    /// <summary>Quién viene: primero los que estén despiertos y, si faltan, los que se despiertan con el olor a azúcar tostado.</summary>
    public static string[] PartyFor(TownSim town, float hour, Random rng)
    {
        var plan = TownRoutine.Plan(TownRoutine.TurnNow, hour, town.Data.Works);
        var all = plan.Where(p => OrderCatalog.Neighbor(p.Key) != null).OrderBy(p => p.Value.Kind == "sleep" ? 1 : 0).ThenBy(_ => rng.Next()).Select(p => p.Key).Take(3).ToList();

        // El marinero y la enfermera viven al lado: muchas noches se acercan.
        if (rng.NextDouble() < 0.55)
            all[^1] = SeaCatalog.Sailor;
        if (rng.NextDouble() < 0.4)
            all[^2] = SeaCatalog.Nurse;
        return all.OrderBy(_ => rng.Next()).ToArray();
    }

    /// <summary>Al otro lado del fuego: dos detrás y uno delante.</summary>
    private Vector2 PartySeat(int i) => i switch
    {
        0 => new Vector2((w / 2) + 122, 292),
        1 => new Vector2((w / 2) + 70, 246),
        _ => new Vector2((w / 2) - 84, 240),
    };

    private static float PartyScale(int i) => i == 0 ? SitScale : 0.8f;

    private Vector2 PartyHead(string? who)
    {
        var i = Array.IndexOf(party, who);
        if (i < 0)
            return Pit - new Vector2(0, 90);
        var tall = who == SeaCatalog.Nurse ? 62 * 1.5f : MogPainter.HeightOf(Stage.Adult);
        return PartySeat(i) - new Vector2(0, (tall * PartyScale(i)) + 12);
    }

    // ---------------- Las historias ----------------

    /// <summary>La siguiente historia: cada noche empieza uno, y cada uno sabe dos. Cuando se acaban, se charla.</summary>
    private void NextStory()
    {
        if (!Lit || party.Length == 0)
            return;
        while (StoriesLeft)
        {
            var who = party[stories % party.Length];
            var which = 1 + ((story + (stories / party.Length)) % 2);
            stories++;
            if (!TownTalk.Book(who).Story.TryGetValue("hoguera " + which, out var scene))
                continue;
            foreach (var l in scene)
                Say(l.Who == 'M', l.Text, l.By is { } by && party.Contains(by) ? by : who);
            Town.Shared("fire", who);

            // Lo que dice al final otro de los que escuchan.
            var others = party.Where(p => p != who).ToArray();
            if (others.Length > 0)
                Say(false, Phrase("rest_fire_react"), others[rng.Next(others.Length)]);
            return;
        }

        Loose(party[rng.Next(party.Length)]);
    }

    private void Loose(string who)
    {
        if (TownTalk.Book(who).Of("hoguera").Count > 0)
            Say(false, TownTalk.Pick(who, "hoguera"), who);
    }

    // ---------------- Lo que pasa ----------------

    private void ThrowBranch()
    {
        if (thrown.Count >= RestCatalog.FireBranches || (thrown.Count > 0 && t - thrown[^1] < 0.35f))
            return;
        thrown.Add(t);
        Sounds.PlayFarm("camp_toss", false, 1, true);
    }

    private void Light()
    {
        // Las ramas se gastan ahora: si se va antes de encenderla, no pierde nada.
        if (Town.Camp(campHour) != RestResult.Ok)
        {
            campRefused = true;
            Over = true;
            return;
        }

        litAt = marshAt = quietSince = t;
        Gained = RestCatalog.FireEnergy;
        lines.Clear();
        line = null;
        Sounds.PlayFarm("camp_whoosh", false, 1, true);
        Say(true, Phrase("rest_fire_lit"));
    }

    private void UpdateCamp(float dt, Vector2 mouse, bool click, bool key)
    {
        sparks.RemoveAll(s => t - s.Since > 1.4f);
        if (campRefused)
            return;
        if (!greeted && t > 0.5f)
        {
            greeted = true;
            Say(true, Phrase("rest_fire_in"));
        }

        if (!Lit)
        {
            // Las ramas: una con cada clic o, si no, él solo.
            if ((click || key) && t > 0.4f)
                ThrowBranch();
            else if (t > 4 + (thrown.Count * 2.6f) + (thrown.Count > 0 ? thrown[^1] - (4 + ((thrown.Count - 1) * 2.6f)) : 0))
                ThrowBranch();
            if (thrown.Count >= RestCatalog.FireBranches && t - thrown[^1] > BranchFly + 0.25f)
                Light();
            return;
        }

        if (t > crackleAt)
        {
            crackleAt = t + 2.2f + ((float)rng.NextDouble() * 2.6f);
            Sounds.PlayFarm("camp_crackle", true);
        }

        if (click)
            ClickCamp(mouse);
        UpdateToast(dt, mouse);
        if (!Talking && ((stories == 0 && t - litAt > 5) || t - quietSince > 9))
        {
            quietSince = t;
            if (StoriesLeft)
                NextStory();
            else if (party.Length > 0 && rng.Next(3) > 0)
                Loose(party[rng.Next(party.Length)]);
            else
                Say(true, Phrase(rng.Next(3) == 0 && plugin.Service.Raining ? "rest_fire_rain" : "rest_fire"));
        }
    }

    private void ClickCamp(Vector2 mouse)
    {
        if (PartyAt(mouse) is { } who)
        {
            (listener, gladAt) = (who, t);
            if (who == SeaCatalog.Nurse || !Talking)
                Sounds.PlayNeighbor(who, "kupo");
            if (!Talking)
                Loose(who);
        }
        else if (MathF.Abs(mouse.X - Pit.X) < 32 && mouse.Y < Pit.Y + 12 && mouse.Y > Pit.Y - 74)
        {
            sparks.Add((mouse, t));
            Sounds.PlayFarm("camp_crackle", false, 0.7f, true);
        }
    }

    private string? PartyAt(Vector2 m)
    {
        for (var i = 0; i < party.Length; i++)
        {
            var (seat, k) = (PartySeat(i), PartyScale(i));
            if (MathF.Abs(m.X - seat.X) < 38 * k && m.Y < seat.Y + 6 && m.Y > seat.Y - (104 * k))
                return party[i];
        }

        return null;
    }

    /// <summary>Hay una nube en el palo, sin comer ni quemar.</summary>
    private bool OnStick => Lit && marsh < Marshes && t >= marshAt + 0.5f && t - eatenAt > ChewTime && burntAt < marshAt;

    /// <summary>La llama no calienta siempre igual: a ratos sube y tuesta más deprisa.</summary>
    private float FlameNow => 1 + (0.32f * MathF.Sin(t * 1.15f)) + (0.14f * MathF.Sin(t * 2.9f));

    private void UpdateToast(float dt, Vector2 mouse)
    {
        var down = Held && OnStick && PartyAt(mouse) == null;
        lowered = Math.Clamp(lowered + (dt * (down ? 4.2f : -4.6f)), 0, 1);
        if (!OnStick)
            return;
        if (down)
        {
            dipped = true;
            liftedAt = t;
            if (lowered > 0.6f)
                toast += dt * 0.165f * FlameNow;
            if (toast >= Burnt)
            {
                burntAt = t;
                Sounds.PlayFarm("camp_whoosh", false, 0.8f, true);
                Mark(0);
                Blurt2("rest_fire_burnt");
            }

            return;
        }

        if (dipped && toast >= Warmed && t - liftedAt > EatAfter)
        {
            eatenAt = t;
            var mark = toast < Golden ? 0.6f : toast < Brown ? 1 : 0.5f;
            Sounds.PlayFarm("camp_munch", false, 1, true);
            if (mark >= 1)
                Sounds.PlayNote(3 + marsh);
            Mark(mark);
            Blurt2(mark >= 1 ? "rest_fire_golden" : toast < Golden ? "rest_fire_soft" : "rest_fire_dark");
        }
    }

    /// <summary>Lo dice solo si no interrumpe una historia.</summary>
    private void Blurt2(string category)
    {
        if (!Talking)
            Say(true, Phrase(category));
    }

    private void Mark(float mark)
    {
        lastToast = toast;
        toastMarks[marsh] = mark;
        marsh++;
        toast = 0;
        dipped = false;
        marshAt = t + (mark <= 0 ? 1.7f : ChewTime);
        if (marsh >= Marshes)
            CountToast();
    }

    /// <summary>Se cuentan las nubes: al acabarlas o al irse antes.</summary>
    private void CountToast()
    {
        if (Kind != RestKind.Campfire || !Lit || Joy > 0)
            return;
        Joy = Town.Toasted(toastMarks.Where(m => m > 0).Sum() / Marshes);
    }

    /// <summary>Se acaba el rato: lo que quede por contar, se cuenta.</summary>
    public void Close()
    {
        if (marsh > 0)
            CountToast();
    }

    // ---------------- El dibujo ----------------

    /// <summary>Sentado junto al fuego, con una mano hacia la lumbre. <paramref name="side"/>: dónde queda el fuego.</summary>
    private static MogPose ByFire(float clock, bool talk, bool listen, float side, float glad, Vector2 warm)
    {
        var p = Seated(clock, talk, listen, side, glad);
        if (!talk && !listen)
            p.LookX = side * (0.5f + (0.3f * MathF.Sin(clock * 0.4f)));
        var reach = new Vector2(side * warm.X, warm.Y + (MathF.Sin(clock * 1.3f) * 0.8f));
        if (side > 0)
            p.HandR = reach;
        else
            p.HandL = reach;
        return p;
    }

    private void Camper(Vg v, int i)
    {
        var who = party[i];
        var (seat, k) = (PartySeat(i), PartyScale(i));
        var side = seat.X > Pit.X ? -1f : 1f;
        ScenePainter.CampLog(v.At(seat + new Vector2(side * -4, -3), 0, k), 40);
        var glad = listener == who ? Math.Clamp(1 - ((t - gladAt) / 0.9f), 0, 1) : 0;
        var talk = line is { } l && l.Who == who && t - lineAt < lineFor * 0.7f;
        var listen = line != null && !talk;
        var bounce = new Vector2(0, -MathF.Abs(MathF.Sin(glad * 9)) * 5 * glad);
        if (who == SeaCatalog.Nurse)
        {
            PaissaPainter.Nurse(v.At(seat + bounce + new Vector2(0, 2), 0, k * NurseScale / MogScale), talk || glad > 0, t + i, side < 0);
            return;
        }

        var look = TownView.LookOf(TownView.Neighbor(who)) with { Busy = true };
        var clock = t + (i * 2.3f) + 1.1f;
        var pose = ByFire(clock, talk, listen, side, glad, new Vector2(18, -24));
        var body = v.At(seat + bounce, 0, k);
        MogPainter.Draw(body, look, pose, clock);

        // Cada uno tuesta la suya a su ritmo, sin prisa.
        var hands = MogPainter.HandsAt(look, pose);
        var hand = seat + bounce + ((side > 0 ? hands.Right : hands.Left) * k);
        var tip = Pit + new Vector2(-side * (26 + (i * 5)), -50 - (i * 9) + (MathF.Sin(clock * 0.8f) * 4));
        ScenePainter.MarshStick(v, hand, tip, Math.Clamp(((t - litAt) * 0.03f) + (i * 0.1f), 0, 0.86f), t, !Lit, 0.72f);
    }

    private void DrawCamp(ImDrawListPtr dl, Vector2 min, Vector2 size, float s, Vector2 mouse)
    {
        // Aquí siempre es de noche: se queda la hora a la que se ha venido.
        var real = ScenePainter.Hour;
        ScenePainter.Hour = campHour;
        try
        {
            PaintCamp(dl, min, size, s, mouse);
        }
        finally
        {
            ScenePainter.Hour = real;
        }
    }

    private void PaintCamp(ImDrawListPtr dl, Vector2 min, Vector2 size, float s, Vector2 mouse)
    {
        var max = min + size;
        var raining = plugin.Service.Raining;
        var v = new Vg(dl, min, s);
        var fire = Lit ? Math.Clamp((t - litAt) / 1.1f, 0, 1) : 0;
        fire = fire * fire * (3 - (2 * fire));
        ScenePainter.CampScene(dl, min, max, t, raining, fire);
        if (!raining)
        {
            // De vez en cuando, una estrella fugaz.
            var pass = t % 11;
            var from = (int)(t / 11) * 0.37f % 1;
            if (pass < 1.6f)
                ScenePainter.ShootingStar(v.At(new Vector2((w * (0.35f + (0.4f * from))) - (pass * 60), 26 + (pass * 24))), pass / 1.6f, false);
        }

        // Detrás del fuego, los que quedan más lejos.
        for (var i = party.Length - 1; i >= 1; i--)
            Camper(v, i);

        // La leña y la llama. Las ramas que faltan esperan en la arena.
        var landed = thrown.Count(b => t - b > BranchFly);
        ScenePainter.CampPit(v.At(Pit), landed, fire * (0.9f + (0.1f * FlameNow)), t);
        for (var i = thrown.Count; i < RestCatalog.FireBranches; i++)
            ScenePainter.CampBranch(v.At(new Vector2((w / 2) - 34 + (i * 9), 316 - (i * 6)), (i - 1) * 0.12f, 0.82f), i);
        if (!Lit && landed > 0)
        {
            for (var i = 0; i < 4; i++)
            {
                var k = ((t * 0.4f) + (i * 0.25f)) % 1;
                v.Soft(Pit.X + (MathF.Sin((k * 5) + i) * 7), Pit.Y - 12 - (k * 46), 7 + (k * 9), 6 + (k * 7), Vg.Col(206, 206, 222), 0.4f * landed / 3 * MathF.Sin(k * MathF.PI));
            }
        }

        foreach (var (at, since) in sparks)
            Sparks(v, at, (t - since) / 1.4f);
        if (Lit && t - litAt < 1.2f)
            Sparks(v, Pit - new Vector2(0, 26), (t - litAt) / 1.2f);
        if (party.Length > 0)
            Camper(v, 0);
        DrawMe(v);
        for (var i = 0; i < thrown.Count; i++)
        {
            var k = (t - thrown[i]) / BranchFly;
            if (k >= 1)
                continue;
            var at = Vector2.Lerp(CampSeat + new Vector2(24, -34), Pit - new Vector2(0, 8), k) - new Vector2(0, MathF.Sin(k * MathF.PI) * 46);
            ScenePainter.CampBranch(v.At(at, k * 5.4f, 0.9f), i);
        }

        // Sin fuego todavía, todo está en penumbra; con él, los baña la luz de la lumbre.
        if (fire < 1)
            dl.AddRectFilled(min, max, Vg.Col(16, 18, 58, (int)(104 * (1 - fire))));
        v.Soft(Pit.X, Pit.Y - 24, 210, 116, Vg.Col(255, 156, 74), 0.15f * fire * FlameNow);
        ScenePainter.CampFront(dl, min, max, t, raining, fire);
        if (Lit)
            ToastMarks(v);

        var mine = CampSeat - new Vector2(0, (MogPainter.HeightOf(plugin.Service.Look().Stage) * SitScale) + 12);
        Bubble(dl, min, max, s, mine, PartyHead(line?.Who));
        if (OnStick)
            Gauge(v);
        if (!Lit || PartyAt(mouse) != null || (MathF.Abs(mouse.X - Pit.X) < 32 && mouse.Y < Pit.Y + 12 && mouse.Y > Pit.Y - 74))
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
    }

    /// <summary>Dónde está la nube: en alto, junto a la llama o camino de la boca.</summary>
    private Vector2 StickTip
    {
        get
        {
            var up = Pit + new Vector2(-50, -30 + (MathF.Sin(t * 1.6f) * 2));
            var low = Pit + new Vector2(-13, -27 + (MathF.Sin(t * 3.1f) * 1.4f));
            return Vector2.Lerp(up, low, lowered * lowered * (3 - (2 * lowered)));
        }
    }

    /// <summary>El de casa, sentado en su tronco con el palo en la mano.</summary>
    private void DrawMe(Vg v)
    {
        var seat = CampSeat;
        ScenePainter.CampLog(v.At(seat + new Vector2(-4, -3), 0, SitScale), 42);
        var look = plugin.Service.Look() with { Busy = true };
        var talk = Speaking(true);
        var burning = burntAt > 0 && t - burntAt < 1.7f;
        var chew = (t - eatenAt) / ChewTime;
        var eating = chew is >= 0 and < 1;
        var p = ByFire(t, talk, line is { Mine: false }, 1, 0, new Vector2(18, -22 + (lowered * 5)));
        if (burning)
        {
            // Sopla y sopla.
            p.Eyes = Eyes.Wide;
            p.Mouth = MathF.Sin(t * 14) > 0 ? Mouth.Ooh : Mouth.Shout;
            p.LookX = 1;
        }
        else if (eating)
        {
            p = Biting(p, chew, t);
        }
        else if (lowered > 0.5f)
        {
            // Muy concentrado.
            p.LookX = 1;
            p.LookY = 0.2f;
            p.Eyes = toast is >= Golden and < Brown ? Eyes.Star : Eyes.Open;
            if (!talk)
                p.Mouth = toast >= Brown ? Mouth.Wavy : Mouth.Ooh;
        }

        var body = v.At(seat, 0, SitScale);
        MogPainter.Draw(body, look, p, t);
        if (!Lit)
            return;
        var hand = seat + (MogPainter.HandsAt(look, p).Right * SitScale);
        if (eating)
        {
            // La nube va directa a la boca, sin palo que estorbe.
            if (chew < 0.5f)
                ScenePainter.Marshmallow(v.At(hand + new Vector2(2, -5), 0.3f, chew < 0.3f ? 0.9f : 0.55f), lastToast, t);
            return;
        }

        if (burning)
        {
            ScenePainter.MarshStick(v, hand, Pit + new Vector2(-50, -36), Burnt + 0.1f, t);
            var k = (t - burntAt) / 1.7f;
            var at = Pit + new Vector2(-55, -34);
            Craft.Flame(v, at.X, at.Y, 8 * (1 - k), 24 * (1 - k), t, 3);
            for (var i = 0; i < 5; i++)
            {
                var q = ((t * 0.9f) + (i * 0.2f)) % 1;
                v.Soft(at.X + (MathF.Sin((q * 6) + i) * 6), at.Y - 12 - (q * 44), 8 + (q * 8), 7 + (q * 7), Vg.Col(96, 90, 104), 0.55f * MathF.Sin(q * MathF.PI));
            }

            return;
        }

        ScenePainter.MarshStick(v, hand, StickTip, toast, t, !OnStick);
        if (OnStick && toast is >= Golden and < Brown)
        {
            for (var i = 0; i < 4; i++)
            {
                var (sn, cs) = MathF.SinCos((i * MathF.Tau / 4) + (t * 1.4f));
                v.Star(StickTip.X + (cs * 17), StickTip.Y + (sn * 14), 3 + MathF.Sin((t * 6) + i), Vg.Col(255, 230, 130), t);
            }
        }
    }

    private static void Sparks(Vg v, Vector2 at, float k)
    {
        for (var i = 0; i < 20; i++)
        {
            var a = -0.25f - (i * 0.139f);
            var far = 26 + (i * 17 % 44);
            var x = at.X + (MathF.Cos(a) * far * MathF.Sqrt(k));
            var y = at.Y + (MathF.Sin(a) * far * 1.6f * MathF.Sqrt(k)) + (k * k * 22);
            v.Circle(x, y, 2.4f * (1 - k), Vg.Mix(Vg.Col(255, 240, 160), Vg.Col(255, 110, 50), k));
        }
    }

    /// <summary>El anillo que dice cuánto le falta: blanco, dorado y rojo.</summary>
    private void Gauge(Vg v)
    {
        if (toast <= 0.01f && lowered <= 0.01f)
            return;
        var at = Pit + new Vector2(-63, 20);
        const float r = 12.5f;
        const float full = 1.25f;
        static float Turn(float k) => (-MathF.PI / 2) + (MathF.Tau * Math.Clamp(k / full, 0, 1));
        v.Circle(at.X, at.Y, r + 4.4f, Vg.Col(34, 26, 52, 226), Vg.Col(255, 246, 220), 1.4f);
        foreach (var (a, b, col) in new[] { (0f, Warmed, Vg.Col(150, 146, 170)), (Warmed, Golden, Vg.Col(255, 240, 206)), (Golden, Brown, Vg.Col(255, 198, 64)), (Brown, Burnt, Vg.Col(196, 112, 60)), (Burnt, full, Vg.Col(222, 62, 62)) })
            v.Arc(at.X, at.Y, r, r, Turn(a), Turn(b), col, 4.2f);
        var (s, c) = MathF.SinCos(Turn(toast));
        v.Line(at.X, at.Y, at.X + (c * (r + 2)), at.Y + (s * (r + 2)), Vg.Col(34, 26, 52), 3.6f);
        v.Line(at.X, at.Y, at.X + (c * (r + 2)), at.Y + (s * (r + 2)), Craft.White, 2);
        v.Circle(at.X, at.Y, 2.4f, Craft.White);
    }

    /// <summary>Una nube por turno, arriba: dorada si ha salido perfecta, tostada si ha salido regular y negra si se ha quemado.</summary>
    private void ToastMarks(Vg v)
    {
        const float gap = 25;
        var x0 = MathF.Max((w / 2) - ((Marshes - 1) * gap / 2), TagEnd + 18);
        for (var i = 0; i < Marshes; i++)
        {
            var next = i == marsh;
            var p = new Vector2(x0 + (i * gap), 22);
            v.Circle(p.X, p.Y, 11, Vg.Col(24, 20, 50, 190), next ? Vg.Col(255, 236, 170) : 0, 1.6f);
            var mark = toastMarks[i];
            if (mark >= 1)
                v.Soft(p.X, p.Y, 15, 15, Vg.Col(255, 206, 90), 0.8f, 0.1f);
            ScenePainter.Marshmallow(v.At(p, -0.2f, next ? 0.72f : 0.66f), mark < 0 ? 0 : mark >= 1 ? 0.84f : mark >= 0.6f ? 0.6f : mark > 0 ? 1.08f : 1.3f, 0);
            if (mark < 0 && !next)
                v.Circle(p.X, p.Y, 9, Vg.Col(24, 20, 50, 120));
        }
    }
}
