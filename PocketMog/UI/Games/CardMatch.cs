using System;
using System.Collections.Generic;
using System.Linq;

namespace PocketMog.UI.Games;

internal enum CardSign
{
    Fire,
    Water,
    Wind,
    Earth,
}

internal sealed record CardDef(string Id, int Stars, CardSign Sign, int N, int E, int S, int W)
{
    public int Side(int d) => d switch { 0 => N, 1 => E, 2 => S, _ => W };

    public int Sum => N + E + S + W;
}

internal static class CardDeck
{
    public const int Hand = 5, Offer = 8, Budget = 13;

    public static readonly CardDef[] All =
    {
        new("slime", 1, CardSign.Water, 2, 4, 5, 3), new("bunny", 1, CardSign.Earth, 5, 3, 2, 4), new("snail", 1, CardSign.Earth, 2, 6, 4, 2),
        new("ladybug", 1, CardSign.Fire, 4, 2, 3, 5), new("shroom", 1, CardSign.Earth, 3, 1, 6, 4), new("bird", 1, CardSign.Wind, 6, 3, 1, 4),
        new("frog", 1, CardSign.Water, 4, 5, 4, 1), new("bee", 1, CardSign.Wind, 1, 4, 3, 6),
        new("butterfly", 2, CardSign.Wind, 6, 5, 2, 4), new("crab", 2, CardSign.Water, 3, 7, 1, 6), new("bat", 2, CardSign.Wind, 7, 2, 4, 4),
        new("mole", 2, CardSign.Earth, 1, 5, 7, 4), new("jelly", 2, CardSign.Water, 4, 4, 7, 2), new("penguin", 2, CardSign.Water, 5, 1, 5, 6),
        new("spider", 2, CardSign.Earth, 2, 6, 3, 7), new("cactus", 2, CardSign.Fire, 6, 3, 6, 3),
        new("wolf", 3, CardSign.Earth, 7, 4, 3, 6), new("boar", 3, CardSign.Earth, 3, 8, 4, 5), new("snake", 3, CardSign.Earth, 4, 3, 8, 5),
        new("scorpion", 3, CardSign.Fire, 8, 5, 2, 5), new("turtle", 3, CardSign.Water, 4, 6, 7, 4), new("ghost", 3, CardSign.Wind, 6, 6, 1, 7),
        new("wisp", 3, CardSign.Fire, 5, 8, 5, 2), new("bomb", 3, CardSign.Fire, 8, 2, 6, 5), new("star", 3, CardSign.Wind, 5, 5, 5, 6),
        new("treant", 4, CardSign.Earth, 4, 6, 9, 4), new("octopus", 4, CardSign.Water, 5, 9, 3, 6), new("mummy", 4, CardSign.Earth, 8, 3, 4, 8),
        new("salamander", 4, CardSign.Fire, 9, 6, 5, 3), new("armor", 4, CardSign.Wind, 6, 8, 6, 3), new("yeti", 4, CardSign.Water, 3, 7, 5, 8),
        new("golem", 5, CardSign.Earth, 7, 4, 10, 5), new("griffin", 5, CardSign.Wind, 10, 8, 2, 6), new("crystal", 5, CardSign.Water, 5, 10, 6, 5),
        new("drake", 5, CardSign.Fire, 9, 3, 7, 7),
    };

    public static CardDef[] Deal(Random rng)
    {
        var hand = new List<CardDef>();
        foreach (var stars in new[] { 5, 4, 3, 3, 2, 2, 1, 1 })
        {
            var free = All.Where(c => c.Stars == stars && !hand.Contains(c)).ToArray();
            hand.Add(free[rng.Next(free.Length)]);
        }

        return hand.ToArray();
    }

    public static List<CardDef[]> Hands(CardDef[] offer)
    {
        var list = new List<CardDef[]>();
        for (var bits = 0; bits < 1 << offer.Length; bits++)
        {
            if (System.Numerics.BitOperations.PopCount((uint)bits) != Hand)
                continue;
            var pick = offer.Where((_, i) => (bits >> i & 1) != 0).ToArray();
            if (pick.Sum(c => c.Stars) <= Budget)
                list.Add(pick);
        }

        return list.OrderByDescending(h => h.Sum(c => c.Stars)).ToList();
    }
}

internal readonly record struct CardMove(int Slot, int Cell, bool Boost);

internal enum FlipKind
{
    Beat,
    Same,
    Plus,
    Combo,
}

internal readonly record struct CardFlip(int Cell, FlipKind Kind, int Wave);

internal readonly record struct Placed(CardDef Card, int Owner, int Extra)
{
    public int Side(int d) => Math.Clamp(Card.Side(d) + Extra, 1, 10);
}

internal sealed class CardMatch
{
    public Placed?[] Board { get; private init; } = new Placed?[9];

    public CardSign?[] Tiles { get; init; } = new CardSign?[9];

    public CardDef?[][] Hands { get; private init; } = { new CardDef?[CardDeck.Hand], new CardDef?[CardDeck.Hand] };

    public bool[] Boost { get; private init; } = { true, true };

    public bool Same { get; init; }

    public bool Plus { get; init; }

    public int Turn { get; set; }

    public int Empty => Board.Count(b => b == null);

    public bool Over => Empty == 0;

    public CardMatch Clone() => new()
    {
        Board = (Placed?[])Board.Clone(),
        Tiles = Tiles,
        Hands = new[] { (CardDef?[])Hands[0].Clone(), (CardDef?[])Hands[1].Clone() },
        Boost = (bool[])Boost.Clone(),
        Same = Same,
        Plus = Plus,
        Turn = Turn,
    };

    public static int Next(int cell, int d) => d switch
    {
        0 => cell >= 3 ? cell - 3 : -1,
        1 => cell % 3 < 2 ? cell + 1 : -1,
        2 => cell < 6 ? cell + 3 : -1,
        _ => cell % 3 > 0 ? cell - 1 : -1,
    };

    public int ExtraAt(CardDef card, int cell, bool boost) => (Tiles[cell] is { } s ? s == card.Sign ? 1 : -1 : 0) + (boost ? 1 : 0);

    public bool Can(CardMove m) => m.Cell is >= 0 and < 9 && Board[m.Cell] == null && m.Slot is >= 0 and < CardDeck.Hand && Hands[Turn][m.Slot] != null && (!m.Boost || Boost[Turn]);

    public IEnumerable<CardMove> Moves()
    {
        for (var s = 0; s < CardDeck.Hand; s++)
        {
            if (Hands[Turn][s] == null)
                continue;
            for (var c = 0; c < 9; c++)
            {
                if (Board[c] != null)
                    continue;
                yield return new CardMove(s, c, false);
                if (Boost[Turn])
                    yield return new CardMove(s, c, true);
            }
        }
    }

    public List<CardFlip> Play(CardMove m)
    {
        var side = Turn;
        var card = Hands[side][m.Slot]!;
        Hands[side][m.Slot] = null;
        if (m.Boost)
            Boost[side] = false;
        var me = new Placed(card, side, ExtraAt(card, m.Cell, m.Boost));
        Board[m.Cell] = me;
        var flips = new List<CardFlip>();
        void Turned(int cell, FlipKind kind, int wave)
        {
            Board[cell] = Board[cell]!.Value with { Owner = side };
            flips.Add(new CardFlip(cell, kind, wave));
        }

        if (Same || Plus)
        {
            var near = Enumerable.Range(0, 4).Select(d => (D: d, Cell: Next(m.Cell, d))).Where(n => n.Cell >= 0 && Board[n.Cell] != null)
                .Select(n => (n.Cell, Mine: me.Side(n.D), His: Board[n.Cell]!.Value.Side((n.D + 2) % 4), Board[n.Cell]!.Value.Owner)).ToList();
            var same = Same ? near.Where(n => n.Mine == n.His).ToList() : new();
            var plus = Plus ? near.GroupBy(n => n.Mine + n.His).Where(g => g.Count() >= 2).SelectMany(g => g).ToList() : new();
            if (same.Count >= 2)
            {
                foreach (var n in same.Where(n => n.Owner != side))
                    Turned(n.Cell, FlipKind.Same, 0);
            }

            foreach (var n in plus.Where(n => Board[n.Cell]!.Value.Owner != side))
                Turned(n.Cell, FlipKind.Plus, 0);
        }

        var chain = new Queue<(int Cell, int Wave)>(flips.Select(f => (f.Cell, 0)));
        for (var d = 0; d < 4; d++)
        {
            var n = Next(m.Cell, d);
            if (n >= 0 && Board[n] is { } other && other.Owner != side && me.Side(d) > other.Side((d + 2) % 4))
                Turned(n, FlipKind.Beat, 0);
        }

        while (chain.Count > 0)
        {
            var (cell, wave) = chain.Dequeue();
            var from = Board[cell]!.Value;
            for (var d = 0; d < 4; d++)
            {
                var n = Next(cell, d);
                if (n < 0 || Board[n] is not { } other || other.Owner == side || from.Side(d) <= other.Side((d + 2) % 4))
                    continue;
                Turned(n, FlipKind.Combo, wave + 1);
                chain.Enqueue((n, wave + 1));
            }
        }

        Turn = 1 - side;
        return flips;
    }

    public int Score(int side) => Board.Count(b => b is { } p && p.Owner == side) + Hands[side].Count(c => c != null);
}

internal static class CardBrain
{
    public static CardDef[] Choose(CardDef[] offer, GameDifficulty level, Random rng)
    {
        var all = CardDeck.Hands(offer);
        return level switch
        {
            GameDifficulty.Easy => all[rng.Next(all.Count)],
            GameDifficulty.Hard => all.OrderByDescending(h => h.Sum(Worth)).First(),
            _ => all[rng.Next(Math.Max(1, all.Count / 3))],
        };
    }

    private static float Worth(CardDef c) => (c.N * c.N) + (c.E * c.E) + (c.S * c.S) + (c.W * c.W);

    public static CardMove Pick(CardMatch m, GameDifficulty level, Random rng)
    {
        var side = m.Turn;
        var noise = level switch { GameDifficulty.Easy => 2.6f, GameDifficulty.Normal => 1.3f, _ => 0.4f };
        var deep = level switch { GameDifficulty.Easy => false, GameDifficulty.Normal => rng.NextDouble() < 0.6, _ => true };
        var end = m.Empty <= (level switch { GameDifficulty.Easy => 0, GameDifficulty.Normal => 1, _ => 3 });
        var best = default(CardMove);
        var top = float.MinValue;
        foreach (var move in m.Moves())
        {
            var next = m.Clone();
            next.Play(move);
            float value = next.Score(side) - next.Score(1 - side);
            if (end)
                value = -Search(next, -99, 99);
            else if (deep && !next.Over)
                value -= Reply(next);
            else
                value -= Exposed(next, move.Cell) * 0.35f;

            value += ((float)rng.NextDouble() * noise) - (move.Boost ? 0.45f : 0);
            if (value <= top)
                continue;
            (best, top) = (move, value);
        }

        return best;
    }

    private static float Reply(CardMatch m)
    {
        var side = m.Turn;
        var top = float.MinValue;
        foreach (var move in m.Moves())
        {
            var next = m.Clone();
            next.Play(move);
            top = Math.Max(top, next.Score(side) - next.Score(1 - side));
        }

        var before = m.Score(side) - m.Score(1 - side);
        return (top - before) * 0.8f;
    }

    private static float Exposed(CardMatch m, int cell)
    {
        var p = m.Board[cell]!.Value;
        var weak = 0f;
        for (var d = 0; d < 4; d++)
        {
            var n = CardMatch.Next(cell, d);
            if (n >= 0 && m.Board[n] == null)
                weak += (10 - p.Side(d)) / 10f;
        }

        return weak;
    }

    private static float Search(CardMatch m, float a, float b)
    {
        var side = m.Turn;
        if (m.Over)
            return m.Score(side) - m.Score(1 - side);
        foreach (var move in m.Moves())
        {
            var next = m.Clone();
            next.Play(move);
            a = Math.Max(a, -Search(next, -b, -a));
            if (a >= b)
                break;
        }

        return a;
    }
}
