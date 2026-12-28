using System;
using System.Collections.Generic;
using System.Numerics;

namespace PocketMog.Pet;

public sealed class TownPoint
{
    public float X { get; set; }

    public float Y { get; set; }

    public bool Done { get; set; }

    public Vector2 At => new(X, Y);
}

public enum ErrandKind
{
    Parcel,

    Lost,

    Gather,

    Gossip,

    Chick,

    Trail,

    Repair,

    Hide,

    Hot,

    Swap,
}

public enum ErrandState
{
    Offered,
    Active,

    Ready,
    Done,
}

public sealed class ErrandData
{
    public string Neighbor { get; set; } = string.Empty;

    public ErrandKind Kind { get; set; }

    public ErrandState State { get; set; }

    public List<string> To { get; set; } = new();

    public string Item { get; set; } = string.Empty;

    public int Need { get; set; } = 1;

    public int Got { get; set; }

    public List<TownPoint> Spots { get; set; } = new();

    public long Until { get; set; }

    public bool Cold { get; set; }
}

public sealed class TownStory
{
    public int Chapter { get; set; } = 1;

    public bool Active { get; set; }

    public int Step { get; set; }

    public int Format { get; set; }

    public Dictionary<int, int> Picks { get; set; } = new();

    public long From { get; set; }

    public List<TownPoint> Spots { get; set; } = new();

    public List<string> Met { get; set; } = new();
}

public sealed class TownData
{
    [System.Text.Json.Serialization.JsonExtensionData]
    public System.Collections.Generic.Dictionary<string, System.Text.Json.JsonElement>? Unknown { get; set; }

    public Dictionary<string, int> Bond { get; set; } = new();

    public Dictionary<string, int> Hearts { get; set; } = new();

    public int BondScale { get; set; }

    public HashSet<string> FriendGifts { get; set; } = new();

    public Dictionary<string, int> CraftToday { get; set; } = new();

    public string? Day { get; set; }

    public Dictionary<string, int> TalksToday { get; set; } = new();

    public HashSet<string> GiftsToday { get; set; } = new();

    public HashSet<string> DoneToday { get; set; } = new();

    public HashSet<string> Heard { get; set; } = new();

    public List<ErrandData> Errands { get; set; } = new();

    public List<string> Parcels { get; set; } = new();

    public int ParcelsToday { get; set; }

    public List<TownPickup> Pickups { get; set; } = new();

    public Dictionary<string, int> Pocket { get; set; } = new();

    public HashSet<string> Works { get; set; } = new();

    public Dictionary<string, TownStory> Stories { get; set; } = new();

    public TownCase? Case { get; set; }

    public int Cases { get; set; }

    public int CaseNext { get; set; }

    public HashSet<string> Donated { get; set; } = new();

    public HashSet<string> Honor { get; set; } = new();

    public HashSet<string> Sets { get; set; } = new();

    public int QuizStep { get; set; }

    public int QuizHits { get; set; }

    public bool ContractOn { get; set; }

    public string? ContractDay { get; set; }

    public long ContractFrom { get; set; }

    public int Shards { get; set; }

    public HashSet<string> Looks { get; set; } = new();

    public int SmithBatch { get; set; }

    public List<SmithWare> SmithStock { get; set; } = new();

    public int Whetstones { get; set; }

    public int Talks { get; set; }

    public int Gifts { get; set; }

    public int ErrandsDone { get; set; }

    public int Fixed { get; set; }

    public int ParcelsDone { get; set; }

    public int QuizRight { get; set; }

    public int Concerts { get; set; }

    public int ConcertBest { get; set; }

    public int Plates { get; set; }

    public int Contracts { get; set; }

    public int Bottles { get; set; }

    public int Stars { get; set; }

    public int Picked { get; set; }

    public string? OutDay { get; set; }

    public List<TownPoint> Digs { get; set; } = new();

    public List<TownPoint> Fluffs { get; set; } = new();

    public int Castle { get; set; }

    public int DugTotal { get; set; }

    public int FluffTotal { get; set; }

    public int Echoes { get; set; }

    public HashSet<string> Sky { get; set; } = new();

    public HashSet<string> Club { get; set; } = new();

    public Dictionary<string, int> OutStars { get; set; } = new();

    public int OutGames { get; set; }

    public float Soaked { get; set; }

    public DateTime? NapAt { get; set; }

    public DateTime? MassageAt { get; set; }

    public int Soaks { get; set; }

    public int Naps { get; set; }

    public int Massages { get; set; }

    public int Picnics { get; set; }

    public int Fires { get; set; }

    public int Tempered { get; set; }

    public int Fused { get; set; }

    public HashSet<string> Visited { get; set; } = new();

    public float X { get; set; } = 1790;

    public float Y { get; set; } = 800;
}

public sealed class TownPickup
{
    public string Kind { get; set; } = string.Empty;

    public float X { get; set; }

    public float Y { get; set; }

    public bool Taken { get; set; }

    public Vector2 At => new(X, Y);
}
