using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.Pet;

namespace PocketMog.UI;

public sealed partial class GardenView
{
    private float bx = -1;
    private float bWander;
    private float bWanderAt;
    private float bLastX;
    private float bIdleUntil;
    private bool bFlip;

    private float bBasket;

    private float bWater;
    private int bWaterPlot = -1;

    private readonly Queue<GardenEvent> butlerPops = new();

    private const float ButlerScale = 1.95f;

    private const float ButlerFeetY = FeetY - 7;

    private const float ButlerCanSide = (20 * ButlerScale) + 34;

    private const float ButlerPetCooldown = 10f;

    private float bSingUntil;
    private float bPetReady;
    private int bLastSong = -1;

    private bool ButlerHovered;

    private bool ButlerReady;

    public static bool ButlerSinging { get; private set; }

    private void OnButlerEvent(GardenEvent e)
    {
        if (e.Kind is GardenEventKind.ButlerHarvested or GardenEventKind.ButlerWatered or GardenEventKind.ButlerCleaned && e.Plot >= 0 && butlerPops.Count < 12)
            butlerPops.Enqueue(e);
    }

    private void DrawButler(Vg v, GardenSim garden, float width, float dt, float t, Vector2 mouse, bool canHover)
    {
        ButlerHovered = false;
        ButlerReady = t >= bPetReady;
        ButlerSinging = t < bSingUntil;
        if (!garden.Data.Butler)
            return;
        if (bx < 0)
            bx = bWander = width * 0.25f;

        var going = garden.ButlerTarget >= 0;

        if (plugin.Service.Sim.Pet.Sleeping && !going && bWater <= 0 && bBasket <= 0 && butlerPops.Count == 0)
        {
            bLastX = bx;
            return;
        }

        if (going)
        {
            var (c, _, _, _) = PlotRect(garden.ButlerTarget, width);
            var to = c.X + (garden.ButlerWatering ? ButlerCanSide : 0);
            bx += (to - bx) * Math.Min(1, dt / Math.Max(0.05f, garden.ButlerWalkLeft));
        }
        else if (bWater > 0)
        {
        }
        else if (t < bSingUntil)
        {
        }
        else
        {
            if (t > bWanderAt)
            {
                bWander = width * (0.15f + ((float)rng.NextDouble() * 0.7f));
                bWanderAt = t + 7 + ((float)rng.NextDouble() * 6);

                bIdleUntil = t + (Math.Abs(bWander - bx) / 24) + 2 + ((float)rng.NextDouble() * 4);
            }

            var d = bWander - bx;
            var step = 24 * dt;
            bx += Math.Abs(d) > step ? Math.Sign(d) * step : d;
        }

        while (butlerPops.TryDequeue(out var e))
        {
            var (c, _, _, k) = PlotRect(e.Plot, width);
            if (e.Kind == GardenEventKind.ButlerWatered)
            {
                bWater = 1.4f;
                bWaterPlot = e.Plot;
                pops.Add(new Pop(PopKind.Text, new Vector2(c.X, c.Y - (50 * k)), new Vector2(0, -20), 1.6f)
                {
                    Text = Loc.T("butler.saved_pop"),
                    Col = Vg.Col(150, 205, 255),
                });
                continue;
            }

            if (e.Kind == GardenEventKind.ButlerCleaned)
            {
                bWater = 0.9f;
                bWaterPlot = -1;
                for (var i = 0; i < 6; i++)
                    pops.Add(new Pop(PopKind.Sparkle, new Vector2(c.X + rng.Next(-20, 20), c.Y - (20 * k)), new Vector2(rng.Next(-40, 40), -50 - rng.Next(30)), 1f) { Col = Vg.Col(150, 230, 120) });
                pops.Add(new Pop(PopKind.Text, new Vector2(c.X, c.Y - (50 * k)), new Vector2(0, -20), 1.6f)
                {
                    Text = Loc.T("butler.clean_pop"),
                    Col = Vg.Col(160, 235, 130),
                });
                continue;
            }

            for (var i = 0; i < Math.Max(1, Math.Min(3, e.Amount)); i++)
            {
                var vel = new Vector2((bx - c.X + ((i - 1) * 10)) * 1.2f, -110 - (i * 15));
                pops.Add(new Pop(PopKind.Crop, new Vector2(c.X, c.Y - (14 * k)), vel, 0.9f) { Crop = e.Crop });
            }

            pops.Add(new Pop(PopKind.Text, new Vector2(c.X, c.Y - (50 * k)), new Vector2(0, -20), 1.5f)
            {
                Text = e.Quality == CropQuality.Normal ? $"+{e.Amount}" : $"+{e.Amount} {Loc.T("garden.q" + (int)e.Quality)}",
                Col = GardenPainter.QualityColor(e.Quality),
            });
            bBasket = 1.6f;
        }

        var moved = bx - bLastX;
        bLastX = bx;
        if (Math.Abs(moved) > 0.01f)
            bFlip = moved < 0;
        if (bWater > 0 && bWaterPlot >= 0)
            bFlip = true;
        bBasket = Math.Max(0, bBasket - dt);
        bWater = Math.Max(0, bWater - dt);

        var watering = bWater > 0 && bWaterPlot >= 0;
        var can = new Vector2(-24, -21);
        if (watering && PlotRect(bWaterPlot, width).Center.Y < FeetY)
            can.Y -= 26 / ButlerScale;
        var tilt = -0.45f + (MathF.Sin(t * 4) * 0.05f);
        var pose = bBasket > 0 ? PaissaPainter.Pose.Harvest
            : watering ? PaissaPainter.Pose.Water
            : bWater > 0 ? PaissaPainter.Pose.Lens
            : Math.Abs(moved) > 0.01f ? PaissaPainter.Pose.Walk
            : t < bSingUntil ? PaissaPainter.Pose.Love
            : t < bIdleUntil ? PaissaPainter.Pose.Idle
            : PaissaPainter.Pose.Sing;
        var me = At(v, bx, ButlerFeetY, ButlerScale);
        PaissaPainter.Draw(me, pose, t, bFlip, bBasket > 0 ? 3 : 0, watering ? can : null, tilt, garden.Data.ButlerSkin);
        if (bWater > 0.2f && watering && rng.NextDouble() < dt * 30)
            WaterDrop((me.At(can, 0, 0.667f).P(GardenPainter.CanRose(tilt)) - v.Origin) / v.Scale, bWaterPlot, width);

        var body = new Vector2(bx, ButlerFeetY - (27 * ButlerScale));
        var rel = (mouse - body) / new Vector2(18 * ButlerScale, 24 * ButlerScale);
        ButlerHovered = canHover && rel.LengthSquared() < 1;
        if (ButlerHovered && ButlerReady)
            v.Ellipse(body.X, body.Y, 21 * ButlerScale, 27 * ButlerScale, 0, Vg.Col(255, 235, 150, 120), 1.6f);
    }

    private void ButlerWaitTip(float t) => UiKit.WrapTip(Loc.T("butler.pet_wait", (int)MathF.Ceiling(Math.Max(1, bPetReady - t))));

    private void ButlerPetting(bool clicked, float t)
    {
        ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        UiKit.WrapTip(Loc.T("butler.pet_tip"));
        if (!clicked)
            return;

        var song = rng.Next(PaissaSong.Versions - 1);
        if (song >= bLastSong && bLastSong >= 0)
            song++;
        bLastSong = song;
        plugin.Service.Sounds.PlayPaissa(song);
        bSingUntil = t + PaissaSong.VersionLength(song) + 0.4f;
        bPetReady = t + ButlerPetCooldown;
        var head = new Vector2(bx, ButlerFeetY - (52 * ButlerScale));
        for (var i = 0; i < 6; i++)
            pops.Add(new Pop(PopKind.Sparkle, head + new Vector2(rng.Next(-30, 30), rng.Next(0, 30)), new Vector2(rng.Next(-15, 15), -35), 1.3f) { Col = i % 2 == 0 ? Vg.Col(255, 140, 170) : Vg.Col(255, 220, 110) });
        plugin.Service.ButlerPetted();
        plugin.Service.Sim.Touch();
    }
}
