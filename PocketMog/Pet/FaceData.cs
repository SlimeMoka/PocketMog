using System;

namespace PocketMog.Pet;

public enum EyeStyle
{
    Classic,
    Big,
    Small,
    Sleepy,
    Sparkly,
    Eorzean,
    Lashes,
    Dot,
    Heart,
    Wink,
    Anime,
}

public enum MouthStyle
{
    Classic,
    Cat,
    Fang,
    Grin,
    Small,
    Tongue,
    Ooh,
    Smirk,
    Teeth,
}

public enum BrowStyle
{
    None,
    Thin,
    Thick,
    Worried,
    Bold,
    Angry,
    Dots,
}

public enum FaceMark
{
    None,
    Freckles,
    Patch,
    Mole,
    Stripes,
    Star,
    Heart,
    Bandage,
    Sparkles,
    Whiskers,
}

public enum Tuft
{
    None,
    Curl,
    Spikes,
    Fringe,
    Bow,
    Ahoge,
    Bun,
    Leaf,
}

/// <summary>La cara que eliges al crear el moogle. Los colores son índices de paletas.</summary>
public sealed class FaceData
{
    public EyeStyle Eyes { get; set; } = EyeStyle.Classic;

    public MouthStyle Mouth { get; set; } = MouthStyle.Classic;

    public BrowStyle Brows { get; set; } = BrowStyle.None;

    public FaceMark Mark { get; set; } = FaceMark.None;

    public Tuft Tuft { get; set; } = Tuft.None;

    /// <summary>Color de ojos (0 = oscuro de siempre).</summary>
    public int EyeColor { get; set; }

    /// <summary>Color de nariz (0 = roja de siempre).</summary>
    public int NoseColor { get; set; }

    /// <summary>Color de mofletes (0 = rosa de siempre; el último = sin mofletes).</summary>
    public int BlushColor { get; set; }

    public const int EyeColors = 6;
    public const int NoseColors = 6;
    public const int BlushColors = 5;

    public FaceData Clone() => (FaceData)MemberwiseClone();

    public static FaceData Random(Random rng)
    {
        T Pick<T>()
            where T : struct, Enum
        {
            var v = Enum.GetValues<T>();
            return v[rng.Next(v.Length)];
        }

        return new FaceData
        {
            Eyes = Pick<EyeStyle>(),
            Mouth = Pick<MouthStyle>(),
            Brows = rng.Next(3) == 0 ? Pick<BrowStyle>() : BrowStyle.None,
            Mark = rng.Next(3) == 0 ? Pick<FaceMark>() : FaceMark.None,
            Tuft = rng.Next(2) == 0 ? Pick<Tuft>() : Tuft.None,
            EyeColor = rng.Next(2) == 0 ? 0 : rng.Next(EyeColors),
            NoseColor = rng.Next(3) == 0 ? rng.Next(NoseColors) : 0,
            BlushColor = rng.Next(3) == 0 ? rng.Next(BlushColors) : 0,
        };
    }
}
