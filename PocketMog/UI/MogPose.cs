using System;
using System.Numerics;

namespace PocketMog.UI;

public struct MogPose
{
    public float Bob;
    public float Squash;
    public float Wing;
    public float Sway;
    public float Jump;
    public float Tilt;
    public float ArmL;
    public float ArmR;
    public float LookX;
    public float Chew;
    public float Blush;

    public float X;

    public float Dip;

    public float Flip;

    public float Spin;

    public float HeadX;
    public float HeadY;
    public float HeadTilt;
    public float LookY;

    public float Brow;

    public float Sit;

    public Vector2 HandL;
    public Vector2 HandR;
    public float ReachL;
    public float ReachR;

    public Vector2 FootL;
    public Vector2 FootR;

    public bool Free;

    public string? PropL;
    public string? PropR;
    public string? Fx;
    public string? Mark;
    public float FxTime;
    public float MarkTime;

    public float Time;

    public Eyes Eyes;
    public Mouth Mouth;

    public int Wink;

    public static MogPose Neutral => new() { Blush = 0.6f };

    public static MogPose Mix(in MogPose a, in MogPose b, float k)
    {
        if (k >= 1)
            return b;
        float F(float x, float y) => x + ((y - x) * k);
        float Turn(float x, float y) => F(x - MathF.Round(x), y - MathF.Round(y));
        var p = b;
        p.Bob = F(a.Bob, b.Bob);
        p.Squash = F(a.Squash, b.Squash);
        p.Wing = F(a.Wing, b.Wing);
        p.Sway = F(a.Sway, b.Sway);
        p.Jump = F(a.Jump, b.Jump);
        p.Tilt = F(a.Tilt, b.Tilt);
        p.ArmL = F(a.ArmL, b.ArmL);
        p.ArmR = F(a.ArmR, b.ArmR);
        p.LookX = F(a.LookX, b.LookX);
        p.Chew = F(a.Chew, b.Chew);
        p.Blush = F(a.Blush, b.Blush);
        p.X = F(a.X, b.X);
        p.Dip = F(a.Dip, b.Dip);
        p.Flip = Turn(a.Flip, b.Flip);
        p.Spin = Turn(a.Spin, b.Spin);
        p.HeadX = F(a.HeadX, b.HeadX);
        p.HeadY = F(a.HeadY, b.HeadY);
        p.HeadTilt = F(a.HeadTilt, b.HeadTilt);
        p.LookY = F(a.LookY, b.LookY);
        p.Brow = F(a.Brow, b.Brow);
        p.Sit = F(a.Sit, b.Sit);
        p.HandL = Hand(a.HandL, a.ReachL, b.HandL, b.ReachL, k);
        p.HandR = Hand(a.HandR, a.ReachR, b.HandR, b.ReachR, k);
        p.ReachL = F(a.ReachL, b.ReachL);
        p.ReachR = F(a.ReachR, b.ReachR);
        p.FootL = Vector2.Lerp(a.FootL, b.FootL, k);
        p.FootR = Vector2.Lerp(a.FootR, b.FootR, k);
        return p;
    }

    public readonly MogPose Mirrored()
    {
        static Vector2 M(Vector2 v) => new(-v.X, v.Y);
        var p = this;
        (p.X, p.Tilt, p.Sway, p.LookX, p.HeadX, p.HeadTilt) = (-X, -Tilt, -Sway, -LookX, -HeadX, -HeadTilt);
        (p.Spin, p.Flip, p.Wink) = (-Spin, -Flip, -Wink);
        (p.ArmL, p.ArmR, p.ReachL, p.ReachR) = (ArmR, ArmL, ReachR, ReachL);
        (p.HandL, p.HandR, p.FootL, p.FootR) = (M(HandR), M(HandL), M(FootR), M(FootL));
        (p.PropL, p.PropR) = (PropR, PropL);
        return p;
    }

    internal static Vector2 Hand(Vector2 a, float ra, Vector2 b, float rb, float k) => ra < 0.01f ? b : rb < 0.01f ? a : Vector2.Lerp(a, b, k);
}
