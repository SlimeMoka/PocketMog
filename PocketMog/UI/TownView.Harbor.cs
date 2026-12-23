using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>El puerto en la calle: por dónde anda el marinero según la hora, la enfermera en su caracola y lo que hay para usar.</summary>
public sealed partial class TownView
{
    private const float SailorPace = 62;

    private readonly Walker sailor = new() { Def = OrderCatalog.Sailor, Look = LookOf(OrderCatalog.Sailor), Face = 1, Stay = new TownStay("work"), At = SailorSpots["dock"] };
    private readonly Walker nurse = new() { Def = OrderCatalog.Nurse, Look = LookOf(OrderCatalog.Nurse), In = "conch", Face = 1, Stay = new TownStay("work", "conch"), RoomAt = TownRooms.Get("conch").Host };

    private bool HarborOpen => Town.Has("bridge");

    /// <summary>Los sitios del marinero.</summary>
    private static Dictionary<string, Vector2> SailorSpots => new()
    {
        ["dock"] = new(5004, 836),
        ["yard"] = new(5108, 690),
        ["rack"] = new(4990, 560),
        ["fire"] = new(4590, 636),
    };

    /// <summary>Dónde le toca estar a esa hora: de mañana pesca en el muelle, luego trabaja en la grada, recoge y por la noche, al fuego.</summary>
    private static string SailorSpot => ScenePainter.Hour switch
    {
        >= 6 and < 12 => "dock",
        >= 12 and < 17 => "yard",
        >= 17 and < 20 => "rack",
        _ => "fire",
    };

    private string? sailorAt;
    private int sailorSaid = -1;

    private void MoveHarbor(float dt)
    {
        nurse.Was = nurse.Here;
        sailor.Was = sailor.Here;
        sailor.In = Inside == "cabin" ? "cabin" : null;
        sailor.RoomAt = TownRooms.Get("cabin").Host;
        if (!HarborOpen)
            return;
        var works = Town.Data.Works;
        var spot = SailorSpot;
        if (sailorAt == null || Stale || Vector2.Distance(sailor.At, at) > 1200 || Inside != null)
        {
            // Si no se le está viendo, ya está donde le toca.
            sailorAt = spot;
            sailor.At = TownMap.Nearest(SailorSpots[spot], works);
            sailor.Path.Clear();
        }
        else if (sailorAt != spot && Talk.With != sailor.Def.Id)
        {
            sailorAt = spot;
            sailor.Path.Clear();
            sailor.Path.AddRange(TownMap.Path(sailor.At, SailorSpots[spot], works));
        }

        var near = Inside == null ? Vector2.Distance(sailor.At, at) : Inside == "cabin" ? 0 : 9999;
        sailor.Moving = false;
        if (sailor.In == null && sailor.Path.Count > 0 && Talk.With != sailor.Def.Id && near > 54)
        {
            var d = sailor.Path[0] - sailor.At;
            var go = SailorPace * dt;
            sailor.Moving = true;
            if (MathF.Abs(d.X) > 2)
                sailor.Face = MathF.Sign(d.X);
            if (d.Length() <= go)
            {
                sailor.At = sailor.Path[0];
                sailor.Path.RemoveAt(0);
            }
            else
            {
                sailor.At += Vector2.Normalize(d) * go;
            }
        }
        else if (near < 260 && MathF.Abs(at.X - sailor.Here.X) > 5)
        {
            sailor.Face = MathF.Sign(at.X - sailor.Here.X);
        }

        if (Inside == "conch" && MathF.Abs(at.X - nurse.RoomAt.X) > 5)
            nurse.Face = MathF.Sign(at.X - nurse.RoomAt.X);
        sailor.Gait.Update(dt, Pace(sailor.Was, sailor.Here, dt));

        // De vez en cuando suelta algo al verte pasar.
        if (near < 250 && Inside == null && !Talk.Open && fade <= 0 && t - sailor.LineAt > 24 && t > 3)
        {
            var k = rng.Next(TownText.SailorCries);
            sailorSaid = k == sailorSaid ? (k + 1) % TownText.SailorCries : k;
            (sailor.Line, sailor.LineAt) = (Localization.Loc.T("sea.cry." + sailorSaid), t);
        }
    }

    private IEnumerable<Thing> HarborThings()
    {
        if (!HarborOpen)
            yield break;
        var works = Town.Data.Works;
        Vector2 By(Vector2 p, float x, float y) => TownMap.Nearest(p + new Vector2(x, y), works);
        yield return NeighborThing(sailor);
        if (Sim.Sea.Ready)
            yield return new Thing("boat", "boat", TownMap.Boat, 74, 120, new Vector2(TownMap.Dock.Y - 16, 880));
        yield return new Thing("cradle", "cradle", TownMap.Cradle, 74, Sim.Sea.Ready ? 50 : 110, By(TownMap.Cradle, -88, 30));
        yield return new Thing("seaboard", "seaboard", TownMap.Board, 34, 84, By(TownMap.Board, 0, 32));
        yield return new Thing("basket", "basket", TownMap.Basket, 28, 48, By(TownMap.Basket, 0, 30));
        yield return new Thing("harborfire", "fire", TownMap.Fire, 28, 44, By(TownMap.Fire, 34, 24));
        yield return new Thing("lighthouse", "lighthouse", TownMap.Lighthouse, 46, 220, By(TownMap.Lighthouse, 0, 58));
    }

    private void DrawHarbor(ImDrawListPtr dl, TownCam cam, Action<float, float, float, float, Action> add)
    {
        if (!HarborOpen)
            return;
        var sea = Sim.Sea;
        var (built, look) = (sea.Data.Built, sea.Look);
        add(TownMap.Lighthouse.X, TownMap.Lighthouse.Y, 120, 330, () => ScenePainter.HarborLight(dl, cam, TownMap.Lighthouse, t));
        add(TownMap.Rack.X, TownMap.Rack.Y, 80, 110, () => ScenePainter.FishRack(dl, cam, TownMap.Rack, t));
        add(TownMap.Crates.X, TownMap.Crates.Y, 80, 90, () => ScenePainter.HarborCrates(dl, cam, TownMap.Crates, t));
        add(TownMap.Fire.X, TownMap.Fire.Y, 110, 110, () => ScenePainter.HarborFire(dl, cam, TownMap.Fire, t));
        add(TownMap.Board.X, TownMap.Board.Y, 60, 110, () => ScenePainter.HarborBoard(dl, cam, TownMap.Board, sea.Ready ? sea.Requests : null, t));
        add(TownMap.Basket.X, TownMap.Basket.Y, 50, 70, () => ScenePainter.HarborBasket(dl, cam, TownMap.Basket, sea.BasketReady, t));
        add(TownMap.Cradle.X, TownMap.Cradle.Y, 130, 170, () => ScenePainter.Slipway(dl, cam, TownMap.Cradle, built, look, t));
        if (sea.Ready)
            add(TownMap.Boat.X, TownMap.Boat.Y, 120, 170, () => ScenePainter.Moored(dl, cam, TownMap.Boat, look, t));
        if (sailor.In == null)
            add(sailor.At.X, sailor.At.Y, 40, 110, () => DrawWalker(dl, cam, sailor));
    }

    /// <summary>El aviso del marinero o lo que va diciendo.</summary>
    private void HarborSays(ImDrawListPtr dl, TownCam cam)
    {
        if (!HarborOpen || sailor.In != null)
            return;
        var p = sailor.At - new Vector2(0, 104);
        if (Talk.With != sailor.Def.Id && Town.Mark(sailor.Def.Id) is { } mark && cam.Sees(p.X, p.Y, 20, 20))
            Mark(dl, cam.ToScreen(p + new Vector2(0, MathF.Sin(t * 3) * 3)), cam.Scale, mark);
        if (!Talk.Open && sailor.Line != null && t - sailor.LineAt is > 0 and < 4.4f && cam.Sees(sailor.At.X, sailor.At.Y, 30, 90))
            RoomView.SpeechBubble(dl, cam.ToScreen(sailor.At - new Vector2(0, 88)), sailor.Line, cam.Min, cam.Max, Math.Clamp(cam.Scale, 0.8f, 1.1f) * ImGuiHelpers.GlobalScale);
    }

    /// <summary>La enfermera, que es una Paissa con su cofia.</summary>
    private void DrawNurse(ImDrawListPtr dl, TownCam cam, Vector2 where, bool talking)
    {
        var v = new Vg(dl, cam.ToScreen(where), cam.Scale * 1.22f);
        PaissaPainter.Nurse(v, talking && Talk.Speaking && !Talk.Mine, t, nurse.Face < 0);
    }
}
