using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.Pet;

namespace PocketMog.UI;

/// <summary>
/// El mayordomo Paissa en la escena del huerto: se pasea por el camino y canta;
/// cuando algo madura va a la parcela y lo recoge con su cesta (la cosecha la hace el huerto, esto solo lo enseña).
/// </summary>
public sealed partial class GardenView
{
    /// <summary>Dónde está el Paissa (x de la escena) y adónde se pasea cuando no tiene trabajo.</summary>
    private float bx = -1;
    private float bWander;
    private float bWanderAt;
    private float bLastX;
    private float bIdleUntil;
    private bool bFlip;

    /// <summary>Segundos que le quedan enseñando la cesta llena tras recoger.</summary>
    private float bBasket;

    /// <summary>Segundos que le quedan regando (riego de urgencia) y qué parcela.</summary>
    private float bWater;
    private int bWaterPlot = -1;

    /// <summary>Cosechas del Paissa que faltan por enseñar (se enseñan al dibujar, que es cuando se sabe el ancho).</summary>
    private readonly Queue<GardenEvent> butlerPops = new();

    /// <summary>Tamaño del Paissa en la escena: un poco más alto que un moogle adulto.</summary>
    private const float ButlerScale = 1.95f;

    /// <summary>Por dónde pisa: un poco más atrás que el moogle. Los adornos que estén más adelante se pintan encima de él.</summary>
    private const float ButlerFeetY = FeetY - 7;

    /// <summary>Dónde se pone respecto a la parcela para regarla: a su derecha.</summary>
    private const float ButlerCanSide = (20 * ButlerScale) + 34;

    /// <summary>Segundos que hay que esperar entre caricia y caricia (descansa la voz).</summary>
    private const float ButlerPetCooldown = 10f;

    /// <summary>Hasta cuándo canta por una caricia, desde cuándo se le puede volver a acariciar y el último canto (para no repetirlo).</summary>
    private float bSingUntil;
    private float bPetReady;
    private int bLastSong = -1;

    /// <summary>El ratón está encima del Paissa (se calcula al dibujarlo).</summary>
    private bool ButlerHovered;

    /// <summary>Se le puede acariciar ya (han pasado los 10 s desde la última vez).</summary>
    private bool ButlerReady;

    /// <summary>El Paissa está cantando ahora (para que el sonido de sus cosechas no corte la canción).</summary>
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

        // Con la luz apagada y sin faena, está en casa, durmiendo con el moogle.
        if (plugin.Service.Sim.Pet.Sleeping && !going && bWater <= 0 && bBasket <= 0 && butlerPops.Count == 0)
        {
            bLastX = bx;
            return;
        }

        if (going)
        {
            // Llega a la parcela justo cuando el huerto la recoge.
            var (c, _, _, _) = PlotRect(garden.ButlerTarget, width);
            var to = c.X + (garden.ButlerWatering ? ButlerCanSide : 0);
            bx += (to - bx) * Math.Min(1, dt / Math.Max(0.05f, garden.ButlerWalkLeft));
        }
        else if (bWater > 0)
        {
            // Está regando: no se mueve hasta acabar.
        }
        else if (t < bSingUntil)
        {
            // Le han acariciado: se queda quieto cantando.
        }
        else
        {
            // Sin trabajo: se pasea despacio a un sitio del camino, se para y canta un rato.
            if (t > bWanderAt)
            {
                bWander = width * (0.15f + ((float)rng.NextDouble() * 0.7f));
                bWanderAt = t + 7 + ((float)rng.NextDouble() * 6);

                // Al llegar descansa un poco antes de ponerse a cantar.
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
                // Riego de urgencia: saca la regadera un momento y avisa de que la ha salvado.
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
                // Lupa: espanta los bichos de la parcela (salen volando unas chispas verdes).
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

        // Riega hacia la izquierda, encima de la parcela (las de atrás, con la regadera en alto).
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

        // Zona para acariciarlo: el cuerpo (un óvalo, sin las patas ni la punta de la cabeza).
        var body = new Vector2(bx, ButlerFeetY - (27 * ButlerScale));
        var rel = (mouse - body) / new Vector2(18 * ButlerScale, 24 * ButlerScale);
        ButlerHovered = canHover && rel.LengthSquared() < 1;
        if (ButlerHovered && ButlerReady)
            v.Ellipse(body.X, body.Y, 21 * ButlerScale, 27 * ButlerScale, 0, Vg.Col(255, 235, 150, 120), 1.6f);
    }

    /// <summary>Mientras descansa la voz: solo un aviso con los segundos que faltan (el clic sigue a lo que haya detrás).</summary>
    private void ButlerWaitTip(float t) => UiKit.WrapTip(Loc.T("butler.pet_wait", (int)MathF.Ceiling(Math.Max(1, bPetReady - t))));

    /// <summary>
    /// El ratón sobre el Paissa: al hacer clic canta una de sus 12 canciones (al azar, sin repetir la última),
    /// salen chispitas y no se le puede volver a acariciar hasta pasados 10 segundos.
    /// </summary>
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
