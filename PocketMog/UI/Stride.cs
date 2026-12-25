using System;
using System.Numerics;

namespace PocketMog.UI;

public sealed class Stride
{
    public Vector2 Drive { get; private set; }

    public float Run { get; private set; }

    public float Going { get; private set; }

    public bool Moving => Drive != Vector2.Zero;

    public Vector2 Push(Vector2 dir, float force, float dt, float grip = 10, bool rush = false)
    {
        var want = dir == Vector2.Zero ? dir : Vector2.Normalize(dir) * force;
        Drive += (want - Drive) * (1 - MathF.Exp(-dt * (want == Vector2.Zero ? 14 : grip)));
        if (want == Vector2.Zero && Drive.Length() < 0.07f)
            Drive = Vector2.Zero;
        Going = want == Vector2.Zero ? 0 : Going + dt;
        Run = Math.Clamp(Run + (rush ? dt * 2.4f : -dt * 3.5f), 0, 1);
        return Drive;
    }

    public void Stop() => (Drive, Run, Going) = (Vector2.Zero, 0, 0);
}

public sealed class ChaseCam
{
    private Vector2 lead;

    public Vector2 Eye { get; private set; }

    public bool Set { get; private set; }

    public void Reset() => (Set, lead) = (false, Vector2.Zero);

    public Vector2 Follow(Vector2 at, Vector2 speed, float dt)
    {
        lead += ((speed * 0.42f) - lead) * (1 - MathF.Exp(-dt * 2.4f));
        if (!Set)
            (Eye, Set) = (at, true);
        Eye += (at + lead - Eye) * (1 - MathF.Exp(-dt * 6));
        return Eye;
    }
}
