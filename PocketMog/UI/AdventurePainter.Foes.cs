using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace PocketMog.UI;

/// <summary>El encuadre para dibujar cualquiera dentro de una ficha.</summary>
public static partial class AdventurePainter
{
    /// <summary>
    /// Lo que ocupa cada criatura con toda su animación (vuelos, saltos y aleteos), desde el punto entre sus pies.
    /// Medido fotograma a fotograma: si cambias el dibujo de una, vuelve a medirla.
    /// </summary>
    private static (float Left, float Top, float Right, float Bottom) EnemyBox(string kind) => kind switch
    {
        "slime" => (-26, -52, 26, 4),
        "bunny" => (-19, -69, 21, 3),
        "bee" => (-25, -75, 27, -17),
        "ladybug" => (-33, -41, 26, 4),
        "snail" => (-37, -43, 37, 4),
        "shroom" => (-27, -64, 27, 3),
        "wolf" => (-37, -56, 43, 4),
        "boar" => (-35, -49, 37, 4),
        "spider" => (-35, -44, 35, 4),
        "butterfly" => (-32, -73, 32, -2),
        "crab" => (-34, -47, 34, 4),
        "bird" => (-33, -87, 41, -17),
        "turtle" => (-35, -40, 36, 5),
        "jelly" => (-25, -77, 25, -7),
        "ghost" => (-29, -65, 29, -5),
        "treant" => (-37, -63, 37, 4),
        "frog" => (-31, -46, 31, 4),
        "bat" => (-34, -90, 34, -39),
        "wisp" => (-32, -73, 32, 4),
        "golem" => (-33, -76, 33, 4),
        "mole" => (-32, -59, 39, 3),
        "scorpion" => (-39, -50, 36, 4),
        "cactus" => (-26, -65, 25, 3),
        "snake" => (-26, -55, 39, 4),
        "mummy" => (-28, -64, 23, 3),
        "armor" => (-32, -73, 31, 4),
        "octopus" => (-32, -58, 32, 4),
        "yeti" => (-35, -63, 35, 4),
        "penguin" => (-31, -66, 31, 3),
        "griffin" => (-34, -77, 43, -1),
        "salamander" => (-33, -47, 46, 5),
        "crystal" => (-32, -65, 32, -1),
        "drake" => (-35, -77, 43, -8),
        "bomb" => (-28, -72, 28, 1),
        "star" => (-30, -65, 35, -1),
        _ => (-34, -86, 42, 4),
    };

    /// <summary>
    /// Una criatura dentro de un cuadro, sin que nada de su movimiento se salga: se encoge si no cabe, se centra a lo
    /// ancho y las que vuelan bajan lo justo. <paramref name="scale"/>: el tamaño que tendría si cupiera entera.
    /// </summary>
    public static void EnemyIn(ImDrawListPtr dl, Vector2 min, Vector2 size, string kind, float t, float scale)
    {
        var b = EnemyBox(kind);
        var pad = 3 * scale;
        var s = MathF.Min(scale, MathF.Min((size.X - (pad * 2)) / (b.Right - b.Left), (size.Y - (pad * 2)) / (b.Bottom - b.Top)));
        var x = min.X + (size.X / 2) - ((b.Left + b.Right) / 2 * s);

        // De pie sobre el borde de abajo; las que vuelan, a media altura.
        var y = b.Bottom < -4
            ? min.Y + (size.Y / 2) - ((b.Top + b.Bottom) / 2 * s)
            : MathF.Max(min.Y + size.Y - pad - (MathF.Max(0, b.Bottom) * s), min.Y + pad - (b.Top * s));
        Enemy(new Vg(dl, new Vector2(x, y), s), kind, t);
    }
}
