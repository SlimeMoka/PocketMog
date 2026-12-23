using System;
using System.Numerics;

namespace PocketMog.UI;

/// <summary>
/// El impulso del moogle al pasear: arranca, gira y frena poco a poco en vez de a saltos, y en los trayectos largos echa a
/// correr. Lo usan el pueblo y la granja (también el tractor, que pesa más).
/// </summary>
public sealed class Stride
{
    /// <summary>Hacia dónde va y con cuánta fuerza (de 0 a 1).</summary>
    public Vector2 Drive { get; private set; }

    /// <summary>De 0 (anda) a 1 (corre).</summary>
    public float Run { get; private set; }

    /// <summary>Segundos que lleva andando sin parar.</summary>
    public float Going { get; private set; }

    public bool Moving => Drive != Vector2.Zero;

    /// <summary>
    /// Empuja hacia <paramref name="dir"/> (cero: frena) con esa fuerza. <paramref name="grip"/>: lo rápido que responde.
    /// <paramref name="rush"/>: que vaya corriendo.
    /// </summary>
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

    /// <summary>Se queda parado ya.</summary>
    public void Stop() => (Drive, Run, Going) = (Vector2.Zero, 0, 0);
}

/// <summary>La cámara que sigue al moogle: va suave y se adelanta un poco hacia donde anda, para ver lo que viene.</summary>
public sealed class ChaseCam
{
    private Vector2 lead;

    public Vector2 Eye { get; private set; }

    public bool Set { get; private set; }

    /// <summary>La próxima vez aparece ya en su sitio, sin recorrido.</summary>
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
