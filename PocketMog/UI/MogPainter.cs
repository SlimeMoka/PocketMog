using System;
using System.Numerics;
using PocketMog.Pet;

namespace PocketMog.UI;

public enum Eyes
{
    Open,
    Closed,
    Happy,
    Sad,
    Dizzy,
    Half,
    Wide,

    Tight,

    Star,
    Heart,
}

public enum Mouth
{
    Smile,
    Chew,
    Frown,
    Flat,
    Open,
    None,

    Shout,

    Grin,
    Kiss,

    Wavy,
    Smirk,

    Ooh,
    Tongue,
}

public sealed record MogLook(Stage Stage, Form Form, string Fur, string Pom, string Wings, string Hat, string Accessory)
{
    public float HatchProgress { get; init; }

    public bool Sick { get; init; }

    public BodyType Body { get; init; }

    public EarType Ears { get; init; }

    public PomShape PomShape { get; init; }

    public string Outfit { get; init; } = "outfit_none";

    public float WingSize { get; init; } = 1f;

    public FaceData? Face { get; init; }

    public bool Busy { get; init; }

    public bool Ascended { get; init; }

    public bool PlainForm { get; init; }

    public Form GearForm => PlainForm ? Form.Classic : Form;

    public (string Base, Rarity Rarity)? AdvHead { get; init; }

    public (string Base, Rarity Rarity)? AdvBody { get; init; }

    public int Injury { get; init; }

    public static MogLook Default => new(Stage.Adult, Form.Classic, "fur_white", "pom_red", "wing_purple", "hat_none", "acc_none");
}

public static partial class MogPainter
{
    public static readonly uint Line = Vg.Col(70, 46, 50);
    private static readonly uint BlushCol = Vg.Col(244, 160, 165, 150);
    private static readonly uint EarIn = Vg.Col(244, 164, 176);
    private static readonly uint Gold = Vg.Col(246, 200, 70);
    private static readonly uint GoldDark = Vg.Col(190, 140, 40);

    internal readonly record struct Geo(float BodyY, float BodyRx, float BodyRy, float HeadY, float HeadRx, float HeadRy, float Antenna, float WingScale, float Size);

    private static Geo GeoFor(Stage stage) => stage switch
    {
        Stage.Baby => new(-13, 15, 12, -36, 29, 25, 13, 0.75f, 0.62f),
        Stage.Child => new(-17, 18, 15, -45, 30, 26, 17, 0.95f, 0.76f),
        Stage.Teen => new(-21, 20, 17, -53, 31, 27, 20, 1.1f, 0.88f),
        _ => new(-23, 21, 19, -58, 31, 27, 22, 1.25f, 1f),
    };

    public static float SizeOf(Stage stage) => GeoFor(stage == Stage.Egg ? Stage.Baby : stage).Size;

    public static (float Y, float Rx, float Ry) HeadOf(MogLook look)
    {
        var g = ShapeFor(GeoFor(look.Stage == Stage.Egg ? Stage.Child : look.Stage), look.Body);
        return (g.HeadY * g.Size, g.HeadRx * g.Size, g.HeadRy * g.Size);
    }

    public static (Vector2 Left, Vector2 Right, float R) HandsOf(MogLook look, MogPose pose)
    {
        var g = Dipped(ShapeFor(GeoFor(look.Stage == Stage.Egg ? Stage.Child : look.Stage), look.Body), pose);
        return (ArmOf(g, -1, pose).End * g.Size, ArmOf(g, 1, pose).End * g.Size, 6 * g.Size);
    }

    public static (Vector2 Left, Vector2 Right, float R) HandsAt(MogLook look, MogPose pose)
    {
        var (left, right, r) = HandsOf(look, pose);
        var v = new Vg(default, Vector2.Zero, 1);
        Place(ref v, look, pose);
        return (v.P(left), v.P(right), r);
    }

    internal static void Place(ref Vg v, MogLook look, MogPose pose)
    {
        var g = ShapeFor(GeoFor(look.Stage == Stage.Egg ? Stage.Child : look.Stage), look.Body);
        v = v.At(new Vector2(pose.X, pose.Bob - pose.Jump) * g.Size, pose.Tilt);
        if (pose.Flip != 0)
        {
            var c = new Vector2(0, (g.HeadY + g.BodyY) * 0.5f * g.Size);
            v = v.At(c, pose.Flip * MathF.Tau);
            v.Origin = v.P(-c);
        }

        v.Stretch *= new Vector2(1 + pose.Squash, 1 - pose.Squash);
    }

    private static Geo Dipped(Geo g, MogPose pose)
    {
        var dip = pose.Dip + (pose.Sit * 3);
        return dip == 0 ? g : g with { BodyY = g.BodyY + dip, HeadY = g.HeadY + (dip * 1.15f) };
    }

    internal static Vector2 Fit(Geo g, Vector2 p)
    {
        Span<float> from = stackalloc float[] { 0, -30.6f, -58, -85 };
        Span<float> to = stackalloc float[] { 0, g.BodyY - (g.BodyRy * 0.4f), g.HeadY, g.HeadY - g.HeadRy };
        float y;
        if (p.Y <= -85)
        {
            y = to[3] + p.Y + 85;
        }
        else
        {
            var i = p.Y > -30.6f ? 0 : p.Y > -58 ? 1 : 2;
            var k = (p.Y - from[i]) / (from[i + 1] - from[i]);
            y = to[i] + ((to[i + 1] - to[i]) * k);
        }

        var body = g.BodyRx / 21f;
        var head = g.HeadRx / 31f;
        return new Vector2(p.X * (body + ((head - body) * Math.Clamp((-p.Y - 26) / 16, 0, 1))), y);
    }

    public static float HeightOf(Stage stage)
    {
        if (stage == Stage.Egg)
            return 60;
        var g = GeoFor(stage);
        return (-g.HeadY + g.HeadRy) * g.Size;
    }

    public static (uint Fur, uint Shade) FurColors(string id, float time = 0)
    {
        if (FindCatalog.Parse(id) is { } found)
        {
            var c = Vg.Hsv(found.Hue, 0.28f, 0.97f);
            return (c, Vg.Darken(c, 0.2f));
        }

        if (id == "fur_galaxy")
        {
            var c = Vg.Hsv(0.72f + (MathF.Sin(time * 0.4f) * 0.08f), 0.55f, 0.55f);
            return (c, Vg.Darken(c, 0.25f));
        }

        return FurColorsFixed(id);
    }

    private static (uint Fur, uint Shade) FurColorsFixed(string id) => id switch
    {
        "fur_eorzea" => (Vg.Col(248, 223, 214), Vg.Col(200, 162, 174)),
        "fur_snow" => (Vg.Col(236, 244, 255), Vg.Col(196, 212, 236)),
        "fur_sand" => (Vg.Col(232, 210, 160), Vg.Col(196, 170, 120)),
        "fur_cherry" => (Vg.Col(248, 190, 200), Vg.Col(220, 140, 156)),
        "fur_lemon" => (Vg.Col(252, 240, 160), Vg.Col(220, 200, 110)),
        "fur_ash" => (Vg.Col(150, 146, 150), Vg.Col(112, 108, 114)),
        "fur_ocean" => (Vg.Col(150, 200, 230), Vg.Col(100, 156, 196)),
        "fur_moss" => (Vg.Col(176, 204, 150), Vg.Col(134, 166, 108)),
        "fur_ruby" => (Vg.Col(230, 120, 130), Vg.Col(186, 76, 92)),
        "fur_cream" => (Vg.Col(245, 228, 196), Vg.Col(214, 192, 152)),
        "fur_gray" => (Vg.Col(206, 206, 214), Vg.Col(160, 160, 172)),
        "fur_peach" => (Vg.Col(252, 214, 186), Vg.Col(226, 172, 140)),
        "fur_sky" => (Vg.Col(200, 226, 250), Vg.Col(150, 186, 226)),
        "fur_cocoa" => (Vg.Col(190, 145, 108), Vg.Col(150, 108, 76)),
        "fur_pink" => (Vg.Col(250, 212, 224), Vg.Col(222, 168, 188)),
        "fur_mint" => (Vg.Col(212, 242, 226), Vg.Col(160, 210, 186)),
        "fur_lavender" => (Vg.Col(228, 216, 246), Vg.Col(188, 170, 222)),
        "fur_shadow" => (Vg.Col(92, 86, 108), Vg.Col(64, 58, 80)),
        "fur_gold" => (Vg.Col(250, 220, 120), Vg.Col(214, 172, 70)),
        _ => (Vg.Col(248, 243, 234), Vg.Col(218, 208, 192)),
    };

    public static uint PomColor(string id, float time)
    {
        if (FindCatalog.Parse(id) is { } found)
            return Vg.Hsv(found.Hue, 0.75f, 0.95f);
        return id switch
        {
        "pom_orange" => Vg.Col(245, 150, 50),
        "pom_yellow" => Vg.Col(250, 220, 60),
        "pom_cyan" => Vg.Col(70, 210, 230),
        "pom_black" => Vg.Col(50, 45, 60),
        "pom_crystal" => Vg.Hsv(0.5f + (MathF.Sin(time * 0.8f) * 0.12f), 0.35f, 1f, 230),
        "pom_fire" => Vg.Mix(Vg.Col(255, 90, 30), Vg.Col(255, 210, 60), 0.5f + (0.5f * MathF.Sin(time * 9))),
        "pom_blue" => Vg.Col(70, 140, 230),
        "pom_pink" => Vg.Col(245, 120, 170),
        "pom_purple" => Vg.Col(150, 90, 210),
        "pom_white" => Vg.Col(250, 250, 250),
        "pom_green" => Vg.Col(90, 190, 90),
        "pom_gold" => Vg.Col(250, 200, 50),
        "pom_rainbow" => Vg.Hsv(time * 0.25f, 0.7f, 1f),
        _ => Vg.Col(230, 68, 60),
        };
    }

    public static void Draw(Vg vg, MogLook look, MogPose pose, float time)
    {
        vg.Rich = false;
        if (look.Stage == Stage.Egg)
        {
            DrawEgg(vg, look, pose, time);
            return;
        }

        var g = ShapeFor(GeoFor(look.Stage), look.Body);
        var (fur, shade) = FurColors(look.Fur, time);
        if (look.Form == Form.Grumpy)
            (fur, shade) = (Vg.Darken(fur, 0.12f), Vg.Darken(shade, 0.12f));
        if (look.Sick)
            (fur, shade) = (Vg.Mix(fur, Vg.Col(200, 230, 190), 0.35f), Vg.Mix(shade, Vg.Col(150, 190, 140), 0.35f));
        var line = look.Fur == "fur_shadow" ? Vg.Col(40, 32, 48) : Line;

        var baseVg = vg;
        var stand = g;
        g = Dipped(g, pose);
        Place(ref vg, look, pose);
        vg.Scale *= g.Size;

        var (turnX, facing) = MathF.SinCos(pose.Spin * MathF.Tau);
        var back = pose.Spin != 0 && facing < -0.15f;

        var hv = vg;
        if (pose.HeadTilt != 0 || pose.HeadX != 0 || pose.HeadY != 0)
        {
            var neck = new Vector2(0, g.HeadY + g.HeadRy - 5);
            hv = vg.At(neck + new Vector2(pose.HeadX, pose.HeadY), pose.HeadTilt);
            hv.Origin = hv.P(-neck);
        }

        if (pose.Fx != null)
            EmoteArt.Behind(baseVg.At(new Vector2(pose.X * g.Size, 0), 0, g.Size), pose, time);

        if (look.Ascended)
            AscendedAura(baseVg, g, time);

        var shadow = baseVg;
        shadow.Scale *= g.Size;
        var shrink = 1 - Math.Clamp(pose.Jump / 50, 0, 0.6f);
        var flat = Math.Clamp((MathF.Abs(pose.Tilt) - 0.6f) / 0.8f, 0, 1);
        shadow.Soft(pose.X + (MathF.Sin(pose.Tilt) * 40 * flat), 1, (31 + (flat * 18)) * shrink, 6.6f * shrink, Vg.Col(52, 30, 56), 0.5f, 0.15f);

        var wingY = g.BodyY - (g.BodyRy * 0.55f);
        void Wings()
        {
            foreach (var side in new[] { -1, 1 })
                DrawWing(vg, look.Wings, side, new Vector2(side * g.BodyRx * (back ? 0.3f : 0.7f), wingY), g.WingScale * Math.Clamp(look.WingSize, 0.5f, 1.8f), pose.Wing, line, time);
        }

        if (!back)
        {
            Wings();
            DrawBack(vg, look, g, line, time);
        }

        var fluffy = look.Body == BodyType.Fluffy;
        var soft = Vg.Mix(fur, shade, 0.75f);
        var fine = vg.Scale > 0.62f;
        var fv = FeetFrame(baseVg, vg, stand, pose);
        if (pose.Sit < 0.5f)
            DrawFeet(fv, vg, g, pose, fur, soft, line, fine);
        DrawTorso(vg, g, fluffy, fur, soft, line, look.AdvBody == null && look.Outfit == "outfit_none", fine);

        if (look.Fur == "fur_galaxy")
            FurStars(vg, g, false, time);

        if (look.AdvBody is { } advBody)
            AdventureGear.Body(vg, advBody.Base, advBody.Rarity, g.BodyY, g.BodyRx, g.BodyRy, line, time, g.HeadY + g.HeadRy - 3);
        else
            DrawOutfit(vg, look.Outfit, g, line, time);

        if (Vg.Fine)
            vg.Soft(0, g.HeadY + g.HeadRy - 1, g.BodyRx * 0.8f, 9, Vg.Col(60, 30, 66), 0.5f, 0.2f);

        DrawStraps(vg, look, g, line, time);

        var sleeve = SleeveOf(look);
        void Arm(int side)
        {
            var a = ArmOf(g, side, pose);
            var prop = side < 0 ? pose.PropL : pose.PropR;
            if (prop != null)
                EmoteArt.Prop(vg, prop, a.End, side, pose, time, line);
            else if (!pose.Free)
                DrawHeld(vg, look, g, side, a.Hand, line, time);
            DrawArm(vg, a, side, sleeve, fur, soft, line, fine);
            if (prop != null)
                EmoteArt.PropFront(vg, prop, a.End, side, pose, time, line);
            if (look.AdvBody is { } armor)
                AdventureGear.Shoulder(vg, armor.Base, armor.Rarity, side, a.Shoulder, g.BodyRx / 21f, line);
        }

        var (highL, highR) = (ArmOf(g, -1, pose).High, ArmOf(g, 1, pose).High);
        if (back)
        {
            Wings();
            DrawBack(vg, look, g, line, time);
        }

        if (!highL || back)
            Arm(-1);
        if (!highR || back)
            Arm(1);

        var hy = g.HeadY;
        foreach (var side in new[] { -1, 1 })
            DrawEar(hv, look.Ears, side, g, fur, soft, line, back: back);
        DrawHead(hv, g, fluffy, fur, soft, line, fine);
        if (look.Fur == "fur_galaxy")
            FurStars(hv, g, true, time);
        if (look.Ears == EarType.Floppy)
        {
            foreach (var side in new[] { -1, 1 })
                DrawEar(hv, look.Ears, side, g, fur, soft, line, front: true);
        }

        DrawAntenna(hv, look, g, pose, line, time);

        if (!back)
        {
            var face = hv.At(new Vector2(turnX * 13, pose.LookY * 4.4f));
            if (pose.Spin != 0)
            {
                face.Stretch.X *= 0.45f + (0.55f * Math.Max(0, facing));
                pose.LookX *= Math.Max(0, 1 - (MathF.Abs(turnX) * 3));
            }

            DrawFace(face, look, g, pose, line, fur, soft, time, fine);
        }

        if (look.AdvHead is { } advHead)
            AdventureGear.Head(hv, advHead.Base, advHead.Rarity, g.HeadY, g.HeadRx, g.HeadRy, line, time);
        else
            DrawHat(hv, look, g, line, time);
        if (look.Accessory == "acc_headphones" && look.AdvHead == null)
            DrawHeadphones(hv, g, line);

        if (!back)
            DrawNeck(vg, look, g, line, time);

        if (look.Injury > 0 && !back)
            DrawBandages(hv, look.Injury, g, hy, line);

        if (pose.Sit >= 0.5f)
            DrawFeet(fv, vg, g, pose, fur, soft, line, fine);
        if (highL && !back)
            Arm(-1);
        if (highR && !back)
            Arm(1);
        if (pose.Mark != null)
            EmoteArt.Mark(hv, pose.Mark, g.HeadY, g.HeadRx, g.HeadRy, pose.MarkTime, time);
        if (pose.Fx != null)
        {
            var scene = baseVg.At(new Vector2(pose.X * g.Size, 0), 0, g.Size);
            EmoteArt.Front(scene, hv, pose, g.HeadY, Unmap(scene, vg.P(ArmOf(g, -1, pose).End)), Unmap(scene, vg.P(ArmOf(g, 1, pose).End)), time);
        }

        if (pose.PropL == "mouthtoast")
            EmoteArt.MouthToast(hv, g.HeadY, line);
    }

    private static Geo ShapeFor(Geo g, BodyType body) => body switch
    {
        BodyType.Chubby => g with { BodyRx = g.BodyRx * 1.25f, BodyRy = g.BodyRy * 1.05f, HeadRx = g.HeadRx * 1.06f },
        BodyType.Slim => g with { BodyRx = g.BodyRx * 0.82f, BodyRy = g.BodyRy * 1.2f, BodyY = g.BodyY - 3, HeadY = g.HeadY - 6, HeadRx = g.HeadRx * 0.94f },
        BodyType.Eorzean => g with { BodyRx = g.BodyRx * 0.82f, BodyRy = g.BodyRy * 0.85f, BodyY = g.BodyY + 2, HeadRx = g.HeadRx * 1.14f, HeadRy = g.HeadRy * 1.1f, HeadY = g.HeadY + 1, Antenna = g.Antenna * 1.45f, WingScale = g.WingScale * 1.1f },
        _ => g,
    };
}
