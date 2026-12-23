using System;
using System.Collections.Generic;
using System.Numerics;

namespace PocketMog.Pet;

/// <summary>Un punto del pueblo que se guarda en la partida.</summary>
public sealed class TownPoint
{
    public float X { get; set; }

    public float Y { get; set; }

    /// <summary>Ya se ha recogido lo que había.</summary>
    public bool Done { get; set; }

    public Vector2 At => new(X, Y);
}

public enum ErrandKind
{
    /// <summary>Llevar un paquete a otro vecino.</summary>
    Parcel,

    /// <summary>Buscar algo que ha perdido.</summary>
    Lost,

    /// <summary>Recoger varias cosas del pueblo.</summary>
    Gather,

    /// <summary>Dar un recado a dos vecinos.</summary>
    Gossip,

    /// <summary>Alcanzar a un pollito de Paissa que se ha escapado.</summary>
    Chick,

    /// <summary>Seguir unas huellas hasta lo que se han llevado.</summary>
    Trail,

    /// <summary>Arreglar algo roto del pueblo con ramas o piedras.</summary>
    Repair,

    /// <summary>Encontrar a los pequeños, que juegan al escondite.</summary>
    Hide,

    /// <summary>Llevar algo caliente antes de que se enfríe.</summary>
    Hot,

    /// <summary>Cambiar cosas del bolsillo por algo que tiene otro vecino.</summary>
    Swap,
}

public enum ErrandState
{
    Offered,
    Active,

    /// <summary>Hecho: falta volver a contárselo.</summary>
    Ready,
    Done,
}

/// <summary>Un recado de un vecino (tres cada día).</summary>
public sealed class ErrandData
{
    public string Neighbor { get; set; } = string.Empty;

    public ErrandKind Kind { get; set; }

    public ErrandState State { get; set; }

    /// <summary>A quién hay que ir a ver.</summary>
    public List<string> To { get; set; } = new();

    /// <summary>Lo que hay que recoger, o cuál de sus cosas ha perdido (0-3).</summary>
    public string Item { get; set; } = string.Empty;

    public int Need { get; set; } = 1;

    public int Got { get; set; }

    /// <summary>Dónde está lo que hay que recoger.</summary>
    public List<TownPoint> Spots { get; set; } = new();

    /// <summary>Cuándo se enfría lo que lleva (segundos desde 1970) y si ha llegado frío.</summary>
    public long Until { get; set; }

    public bool Cold { get; set; }
}

/// <summary>Por dónde va la historia de un vecino.</summary>
public sealed class TownStory
{
    /// <summary>Capítulo que toca (1 a 4; 5: terminada).</summary>
    public int Chapter { get; set; } = 1;

    public bool Active { get; set; }

    /// <summary>Paso del capítulo por el que va (desde 0).</summary>
    public int Step { get; set; }

    /// <summary>0: se guardó cuando los capítulos tenían un solo paso.</summary>
    public int Format { get; set; }

    /// <summary>Lo que decidió al final de cada capítulo (0 o 1).</summary>
    public Dictionary<int, int> Picks { get; set; } = new();

    /// <summary>Lo que llevaba el contador al empezar el paso.</summary>
    public long From { get; set; }

    public List<TownPoint> Spots { get; set; } = new();

    /// <summary>Vecinos con los que ya ha hablado para este capítulo.</summary>
    public List<string> Met { get; set; } = new();
}

/// <summary>Todo lo del pueblo que se guarda.</summary>
public sealed class TownData
{
    /// <summary>Cariño con cada vecino, en puntos (ver <see cref="TownCatalog.HeartAt"/>).</summary>
    public Dictionary<string, int> Bond { get; set; } = new();

    /// <summary>Corazones ya celebrados con cada vecino.</summary>
    public Dictionary<string, int> Hearts { get; set; } = new();

    /// <summary>Medida del cariño: 0, la de cinco corazones; 2, la de diez.</summary>
    public int BondScale { get; set; }

    /// <summary>Vecinos que ya han hecho su regalo de buenos amigos.</summary>
    public HashSet<string> FriendGifts { get; set; } = new();

    /// <summary>Cariño ganado hoy en la fragua y el museo, que tiene tope.</summary>
    public Dictionary<string, int> CraftToday { get; set; } = new();

    public string? Day { get; set; }

    /// <summary>Vecinos con los que ha hablado hoy, charlas de hoy con cada uno y a quién le ha regalado algo.</summary>
    public Dictionary<string, int> TalksToday { get; set; } = new();

    public HashSet<string> GiftsToday { get; set; } = new();

    /// <summary>Cosas de una vez al día ya hechas: plato, concierto, botella, estrellas...</summary>
    public HashSet<string> DoneToday { get; set; } = new();

    /// <summary>Charlas que ya ha oído («pukla:c01»).</summary>
    public HashSet<string> Heard { get; set; } = new();

    public List<ErrandData> Errands { get; set; } = new();

    /// <summary>Paquetes de la Oficina de Correos que lleva encima y los que ha repartido hoy.</summary>
    public List<string> Parcels { get; set; } = new();

    public int ParcelsToday { get; set; }

    /// <summary>Lo que hay hoy por el suelo.</summary>
    public List<TownPickup> Pickups { get; set; } = new();

    /// <summary>Lo recogido por el pueblo: ramas, piedras, flores, conchas y plumas.</summary>
    public Dictionary<string, int> Pocket { get; set; } = new();

    public HashSet<string> Works { get; set; } = new();

    public Dictionary<string, TownStory> Stories { get; set; } = new();

    /// <summary>El misterio de ahora, los resueltos y el día desde el que puede haber otro.</summary>
    public TownCase? Case { get; set; }

    public int Cases { get; set; }

    public int CaseNext { get; set; }

    /// <summary>Piezas donadas al museo («fish:id», «bug:id», «tr:id», «crop:id») y las que tienen placa de honor.</summary>
    public HashSet<string> Donated { get; set; } = new();

    public HashSet<string> Honor { get; set; } = new();

    /// <summary>Colecciones cobradas.</summary>
    public HashSet<string> Sets { get; set; } = new();

    /// <summary>Preguntas del día respondidas y acertadas.</summary>
    public int QuizStep { get; set; }

    public int QuizHits { get; set; }

    /// <summary>Contrato del día de Mogtaro.</summary>
    public bool ContractOn { get; set; }

    public string? ContractDay { get; set; }

    public long ContractFrom { get; set; }

    /// <summary>Esquirlas de metal para la fragua.</summary>
    public int Shards { get; set; }

    /// <summary>Aspectos aprendidos en la fragua («base|rareza»).</summary>
    public HashSet<string> Looks { get; set; } = new();

    /// <summary>Tanda del género de Mogferro (cambia cada tres días), lo que hay en su estantería y las piedras de afilar compradas.</summary>
    public int SmithBatch { get; set; }

    public List<SmithWare> SmithStock { get; set; } = new();

    public int Whetstones { get; set; }

    // Totales.
    public int Talks { get; set; }

    public int Gifts { get; set; }

    public int ErrandsDone { get; set; }

    /// <summary>Cosas del pueblo que ha arreglado.</summary>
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

    // ---------------- La playa, la colina y el Gran Árbol ----------------

    /// <summary>Burbujas en la arena y dientes de león de hoy.</summary>
    public string? OutDay { get; set; }

    public List<TownPoint> Digs { get; set; } = new();

    public List<TownPoint> Fluffs { get; set; } = new();

    /// <summary>Pisos del castillo de arena.</summary>
    public int Castle { get; set; }

    public int DugTotal { get; set; }

    public int FluffTotal { get; set; }

    /// <summary>Días que ha gritado desde el mirador.</summary>
    public int Echoes { get; set; }

    /// <summary>Constelaciones del atlas, tesoros del club y las mejores estrellas de cada juego de fuera.</summary>
    public HashSet<string> Sky { get; set; } = new();

    public HashSet<string> Club { get; set; } = new();

    public Dictionary<string, int> OutStars { get; set; } = new();

    public int OutGames { get; set; }

    // ---------------- Los descansos ----------------

    /// <summary>Energía que han dado hoy las termas; cuándo fue la última siesta en la hamaca y el último masaje.</summary>
    public float Soaked { get; set; }

    public DateTime? NapAt { get; set; }

    public DateTime? MassageAt { get; set; }

    public int Soaks { get; set; }

    public int Naps { get; set; }

    public int Massages { get; set; }

    /// <summary>Pícnics en el huerto y hogueras en la playa, en total. Lo de hoy va en DoneToday.</summary>
    public int Picnics { get; set; }

    public int Fires { get; set; }

    public int Tempered { get; set; }

    public int Fused { get; set; }

    /// <summary>Casas y negocios que ha visitado.</summary>
    public HashSet<string> Visited { get; set; } = new();

    /// <summary>Dónde se quedó.</summary>
    public float X { get; set; } = 1790;

    public float Y { get; set; } = 800;
}

/// <summary>Algo que hay hoy por el suelo del pueblo.</summary>
public sealed class TownPickup
{
    public string Kind { get; set; } = string.Empty;

    public float X { get; set; }

    public float Y { get; set; }

    public bool Taken { get; set; }

    public Vector2 At => new(X, Y);
}
