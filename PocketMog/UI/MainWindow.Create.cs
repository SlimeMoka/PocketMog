using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using PocketMog.Game;
using PocketMog.Localization;
using PocketMog.Pet;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

/// <summary>Pantalla de creación del moogle y editor de cara (también se usa en el armario).</summary>
public sealed partial class MainWindow
{
    private string draftName = string.Empty;
    private BodyType draftBody;
    private EarType draftEars;
    private PomShape draftPom;
    private string draftFur = "fur_white";
    private string draftPomColor = "pom_red";
    private string draftWings = "wing_purple";
    private float draftWingSize = 1f;
    private VoiceType draftVoice;
    private FaceData draftFace = new();

    /// <summary>Editando el aspecto con una Poción de fantasía (la pantalla de creación, pero sin perder nada).</summary>
    private bool fantasia;

    /// <summary>Abre el editor de aspecto (el probador): se prueba gratis; para aplicar hace falta una Poción de fantasía.</summary>
    public void StartFantasia()
    {
        if (!Sim.Pet.Created)
            return;
        games.Stop();
        LoadDraftFromPet();
        fantasia = true;
        IsOpen = true;
        BringToFront();
    }

    private void LoadDraftFromPet()
    {
        var p = Sim.Pet;
        draftName = p.Name;
        draftBody = p.Body;
        draftEars = p.Ears;
        draftPom = p.PomShape;
        draftFur = Sim.SkinOf(SkinPart.Fur);
        draftPomColor = Sim.SkinOf(SkinPart.Pom);
        draftWings = Sim.SkinOf(SkinPart.Wings);
        draftWingSize = p.WingSize;
        draftVoice = p.Voice;
        draftFace = p.Face.Clone();
    }

    public void ResetDraft()
    {
        draftName = string.Empty;
        draftBody = BodyType.Round;
        draftEars = EarType.Pointy;
        draftPom = PomShape.Round;
        draftFur = Catalog.DefaultSkin(SkinPart.Fur);
        draftPomColor = Catalog.DefaultSkin(SkinPart.Pom);
        draftWings = Catalog.DefaultSkin(SkinPart.Wings);
        draftWingSize = 1f;
        draftVoice = VoiceType.Classic;
        draftFace = new FaceData();
    }

    private MogLook DraftLook => new(Stage.Child, Form.None, draftFur, draftPomColor, draftWings, "hat_none", "acc_none")
    {
        Body = draftBody,
        Ears = draftEars,
        PomShape = draftPom,
        WingSize = draftWingSize,
        Face = draftFace,
    };

    private System.Collections.Generic.List<Game.SaveStore.Backup>? createBackups;
    private double createBackupsAt;
    private bool recoverSure;
    private DateTime recoverUntil;

    /// <summary>
    /// Al crear un moogle: si hay una copia con un moogle de este personaje (por ejemplo, porque una versión
    /// no pudo leer la partida), se ofrece recuperarlo con un botón.
    /// </summary>
    private void DrawRecoverNotice()
    {
        if (createBackups == null || ImGui.GetTime() > createBackupsAt)
        {
            createBackups = Service.Backups();
            createBackupsAt = ImGui.GetTime() + 5;
        }

        var best = createBackups.FirstOrDefault(b => b.Created);
        if (best == null)
            return;
        ImGui.Spacing();
        ImGui.TextColored(Gold, Loc.T(Service.LoadFailed ? "create.recover_failed" : "create.recover", best.Name ?? "?", best.When.ToString("dd/MM/yyyy HH:mm")));
        if (SmallButton(recoverSure && DateTime.UtcNow < recoverUntil ? Loc.T("set.backup_sure") : Loc.T("create.recover_button", best.Name ?? "?")))
        {
            if (recoverSure && DateTime.UtcNow < recoverUntil)
            {
                recoverSure = false;
                createBackups = null;
                if (!Service.RestoreBackup(best.Path))
                {
                    message = Loc.T("set.backup_fail");
                    messageUntil = DateTime.UtcNow.AddSeconds(5);
                }
            }
            else
            {
                recoverSure = true;
                recoverUntil = DateTime.UtcNow.AddSeconds(5);
            }
        }

        ImGui.SameLine();
        if (SmallButton(Loc.T("create.recover_more")))
            plugin.OpenSettings();
    }

    private void DrawCreate()
    {
        ImGui.SetWindowFontScale(1.35f);
        ImGui.TextColored(Gold, fantasia ? Loc.T(Sim.Profile.FantasiaPotions > 0 ? "fantasia.title" : "fantasia.try_title", Sim.Profile.FantasiaPotions) : Loc.T("create.title"));
        ImGui.SetWindowFontScale(1f);
        ImGui.SameLine(Math.Max(ImGui.GetCursorPosX() + 10, ImGui.GetWindowContentRegionMax().X - (ImGui.GetFrameHeight() * 2) - ImGui.GetStyle().ItemSpacing.X - 4));
        GuideButton();
        ImGui.SameLine();
        if (IconOnly(FontAwesomeIcon.Cog, "createsettings", Loc.T("tab.settings")))
            plugin.OpenSettings();
        ImGui.TextColored(Dim, fantasia ? Loc.T(Sim.Profile.FantasiaPotions > 0 ? "fantasia.intro" : "fantasia.try_intro", PetSim.FantasiaPrice) : Loc.T("create.intro"));
        if (!fantasia)
            DrawRecoverNotice();
        ImGui.Separator();

        var look = DraftLook;
        var previewW = 300 * S;

        // Izquierda: vista previa y botones (siempre a la vista).
        using (var left = ImRaii.Child("##createleft", new Vector2(previewW, 0), false, ImGuiWindowFlags.NoScrollbar))
        {
            if (left)
            {
                using var wrapLeft = ImRaii.TextWrapPos(0);
                DrawPreviewColumn(look, previewW);
            }
        }

        ImGui.SameLine(0, 14 * S);

        // Derecha: todas las opciones, con barra si no caben.
        using var right = ImRaii.Child("##createright", Vector2.Zero, false);
        if (!right)
            return;
        using var wrapText = ImRaii.TextWrapPos(0);
        ImGui.SetScrollX(0);

        Section(Loc.T("create.name"), FontAwesomeIcon.Signature);
        ImGui.SetNextItemWidth(220 * S);
        ImGui.InputTextWithHint("##draftname", Loc.T("create.name_hint"), ref draftName, 20);
        ImGui.SameLine();
        if (DiceButton("dicename", Loc.T("create.dice_name")))
            draftName = MogNames.Random(rng);

        var tile = 46 * S;
        Section(Loc.T("create.body"), FontAwesomeIcon.Paw);
        var flow = new Flow(tile);
        foreach (var b in Enum.GetValues<BodyType>())
        {
            flow.Next();
            if (MogTile("##body" + b, look with { Body = b }, tile, draftBody == b, Time, tooltip: Loc.T("body." + b)))
                SetBody(b);
        }

        Section(Loc.T("create.ears"), FontAwesomeIcon.Cat);
        flow = new Flow(tile);
        foreach (var e in Enum.GetValues<EarType>())
        {
            flow.Next();
            if (MogTile("##ears" + e, look with { Ears = e }, tile, draftEars == e, Time, MogZoom.Head, tooltip: Loc.T("ears." + e)))
                draftEars = e;
        }

        Section(Loc.T("create.pom"), FontAwesomeIcon.Circle);
        flow = new Flow(tile);
        foreach (var p in Enum.GetValues<PomShape>())
        {
            flow.Next();
            using var id = ImRaii.PushId("pomshape" + p);
            if (PomTile(p, tile, draftPom == p))
                draftPom = p;
            if (ImGui.IsItemHovered())
                ImGui.SetTooltip(Loc.T("pomshape." + p));
        }

        Section(Loc.T("part.Fur"), FontAwesomeIcon.Palette);
        draftFur = SkinRow(SkinPart.Fur, draftFur, look);
        Section(Loc.T("create.pomcolor"), FontAwesomeIcon.Palette);
        draftPomColor = SkinRow(SkinPart.Pom, draftPomColor, look);
        Section(Loc.T("part.Wings"), FontAwesomeIcon.Feather);
        draftWings = SkinRow(SkinPart.Wings, draftWings, look);
        ImGui.SetNextItemWidth(220 * S);
        ImGui.SliderFloat(Loc.T("create.wing_size"), ref draftWingSize, 0.6f, 1.6f, "×%.2f");

        Section(Loc.T("part.Face"), FontAwesomeIcon.Smile);
        FaceEditor(draftFace, look);

        if (fantasia)
            return;

        Section(Loc.T("set.voice"), FontAwesomeIcon.Microphone);
        var voice = (int)draftVoice;
        var names = SettingsWindow.VoiceNames();
        ImGui.SetNextItemWidth(220 * S);
        if (ImGui.Combo("##draftvoice", ref voice, names, names.Length))
        {
            draftVoice = (VoiceType)voice;
            Service.Sounds.Preview(draftVoice);
        }

        ImGui.SameLine();
        if (IconOnly(FontAwesomeIcon.Play, "draftvoicetest", Loc.T("set.test")))
            Service.Sounds.Preview(draftVoice);
        ImGui.TextColored(Dim, Loc.T("voice." + draftVoice + ".desc"));
        ImGui.Spacing();
        ImGui.TextColored(Dim, Loc.T("create.personality_note"));
        ImGui.Spacing();
    }

    private void DrawPreviewColumn(MogLook look, float width)
    {
        var previewSize = new Vector2(width, 330 * S);
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(previewSize);
        var dl = ImGui.GetWindowDrawList();
        dl.PushClipRect(pos, pos + previewSize, true);
        ScenePainter.Background(dl, pos, pos + previewSize, Sim.Profile.Background, Time);
        var pose = MogPose.Neutral;
        pose.Bob = MathF.Sin(Time * 2) * 1.5f;
        pose.Wing = MathF.Sin(Time * 3) * 0.2f;
        pose.Sway = MathF.Sin(Time * 1.6f) * 0.25f;
        pose.Eyes = (Time % 3.7f) < 0.13f ? Eyes.Closed : Eyes.Open;
        MogPainter.Draw(new Vg(dl, pos + new Vector2(previewSize.X / 2, previewSize.Y * 0.88f), 1.8f * S), look, pose, Time);
        dl.PopClipRect();
        dl.AddRect(pos, pos + previewSize, Vg.Col(0, 0, 0, 120), 4, ImDrawFlags.None, 1);

        ImGui.Spacing();
        var full = new Vector2(width, 30 * S);
        if (IconButton(FontAwesomeIcon.Dice, Loc.T("create.random"), full))
            RandomizeDraft();
        if (IconButton(FontAwesomeIcon.Undo, Loc.T("create.reset"), full))
        {
            if (fantasia)
                LoadDraftFromPet();
            else
                ResetDraft();
        }
        ImGui.Spacing();
        var locked = LockedInDraft();
        DrawLockedList(locked);
        if (fantasia)
        {
            var potions = Sim.Profile.FantasiaPotions;
            var canPay = potions > 0 || Sim.Profile.Nuts >= PetSim.FantasiaPrice;
            using (ImRaii.Disabled(locked.Count > 0 || !canPay))
            using (ImRaii.PushColor(ImGuiCol.Button, new Vector4(0.45f, 0.3f, 0.6f, 1)))
            using (ImRaii.PushColor(ImGuiCol.ButtonHovered, new Vector4(0.55f, 0.38f, 0.72f, 1)))
            {
                var label = potions > 0 ? Loc.T("fantasia.apply") : Loc.T("fantasia.apply_buy", PetSim.FantasiaPrice);
                if (IconButton(FontAwesomeIcon.Flask, label, new Vector2(width, 40 * S)))
                {
                    // Sin poción: se compra en el momento (el probador es gratis; aplicar, no).
                    if (potions > 0 || Sim.BuyFantasia() == ActionResult.Ok)
                    {
                        if (Sim.ApplyFantasia(draftName, draftBody, draftEars, draftPom, draftFur, draftPomColor, draftWings, draftWingSize, draftFace))
                        {
                            fantasia = false;
                            Service.Animator.Play(Anim.Hatch, 1.5f);
                            Service.Sounds.Play(SoundCue.Evolve);
                            Service.Save();
                            Show(ActionResult.Ok, Loc.T("fantasia.done", Sim.Pet.Name));
                        }
                    }
                }
            }

            if (!canPay)
                ImGui.TextColored(Bad, Loc.T("fantasia.need", PetSim.FantasiaPrice));
            if (IconButton(FontAwesomeIcon.Times, Loc.T("fantasia.cancel"), full))
                fantasia = false;
            return;
        }

        using (ImRaii.Disabled(locked.Count > 0))
        using (ImRaii.PushColor(ImGuiCol.Button, new Vector4(0.25f, 0.55f, 0.3f, 1)))
        using (ImRaii.PushColor(ImGuiCol.ButtonHovered, new Vector4(0.32f, 0.65f, 0.38f, 1)))
        {
            if (IconButton(FontAwesomeIcon.Egg, Loc.T("create.go"), new Vector2(width, 40 * S)))
            {
                Sim.Create(draftName, draftBody, draftEars, draftPom, draftFur, draftPomColor, draftWings, draftWingSize, draftVoice, draftFace);
                Service.Animator.Play(Anim.Hatch, 1.5f);
                Service.Sounds.Preview(draftVoice);
                Service.Save();
            }
        }
    }

    /// <summary>El cuerpo de moogle de Eorzea viene con su conjunto (orejitas, alas moradas, pelo y ojos) para que se parezca.</summary>
    private void SetBody(BodyType body)
    {
        if (body == BodyType.Eorzean && draftBody != body)
        {
            draftEars = EarType.Tiny;
            draftWings = Sim.Has("wing_eorzea") ? "wing_eorzea" : draftWings;
            draftFur = Sim.Has("fur_eorzea") ? "fur_eorzea" : draftFur;
            draftFace.Eyes = EyeStyle.Eorzean;
            draftWingSize = Math.Max(draftWingSize, 1.15f);
        }

        draftBody = body;
    }

    /// <summary>Opciones de cara. Devuelve si algo ha cambiado.</summary>
    private bool FaceEditor(FaceData face, MogLook look)
    {
        var changed = false;
        var tile = 54 * S;
        look = look with { Face = face };

        void Row<T>(string titleKey, string prefix, T current, Func<FaceData, T, FaceData> apply, Action<T> set, MogZoom zoom = MogZoom.Face)
            where T : struct, Enum
        {
            ImGui.TextColored(Dim, Loc.T(titleKey));
            var flow = new Flow(tile);
            foreach (var v in Enum.GetValues<T>())
            {
                flow.Next();
                var preview = apply(face.Clone(), v);
                if (MogTile($"##{prefix}{v}", look with { Face = preview }, tile, current.Equals(v), Time, zoom, tooltip: Loc.T($"{prefix}.{v}")))
                {
                    set(v);
                    changed = true;
                }
            }
        }

        Row("face.eyes", "eyes", face.Eyes, (f, v) => { f.Eyes = v; return f; }, v => face.Eyes = v);
        Row("face.mouth", "mouth", face.Mouth, (f, v) => { f.Mouth = v; return f; }, v => face.Mouth = v);
        Row("face.brows", "brows", face.Brows, (f, v) => { f.Brows = v; return f; }, v => face.Brows = v, MogZoom.Top);
        Row("face.mark", "mark", face.Mark, (f, v) => { f.Mark = v; return f; }, v => face.Mark = v);
        Row("face.tuft", "tuft", face.Tuft, (f, v) => { f.Tuft = v; return f; }, v => face.Tuft = v, MogZoom.Top);

        void Colors(string titleKey, int kind, int count, int current, Action<int> set, int noneIndex = -1)
        {
            ImGui.TextColored(Dim, Loc.T(titleKey));
            var sw = 30 * S;
            for (var i = 0; i < count; i++)
            {
                if (i > 0)
                    ImGui.SameLine();
                if (Swatch($"##sw{kind}_{i}", MogPainter.FaceSwatch(kind, i), sw, current == i, none: i == noneIndex))
                {
                    set(i);
                    changed = true;
                }
            }
        }

        Colors("face.eyecolor", 0, FaceData.EyeColors, face.EyeColor, i => face.EyeColor = i);
        Colors("face.nosecolor", 1, FaceData.NoseColors, face.NoseColor, i => face.NoseColor = i);
        Colors("face.blush", 2, FaceData.BlushColors, face.BlushColor, i => face.BlushColor = i, FaceData.BlushColors - 1);
        if (IconButton(FontAwesomeIcon.Dice, Loc.T("face.random")))
        {
            var r = FaceData.Random(rng);
            face.Eyes = r.Eyes;
            face.Mouth = r.Mouth;
            face.Brows = r.Brows;
            face.Mark = r.Mark;
            face.Tuft = r.Tuft;
            face.EyeColor = r.EyeColor;
            face.NoseColor = r.NoseColor;
            face.BlushColor = r.BlushColor;
            changed = true;
        }

        return changed;
    }

    private bool PomTile(PomShape shape, float size, bool selected)
    {
        var pos = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton("##pt", new Vector2(size));
        var hovered = ImGui.IsItemHovered();
        var dl = ImGui.GetWindowDrawList();
        var max = pos + new Vector2(size);
        dl.AddRectFilled(pos, max, hovered ? Vg.Col(255, 255, 255, 40) : Vg.Col(255, 255, 255, 18), 6 * S);
        dl.PushClipRect(pos, max, true);
        MogPainter.DrawPom(new Vg(dl, pos + new Vector2(size / 2), size / 40f), shape, MogPainter.PomColor(draftPomColor, Time), Vector2.Zero, 12, MogPainter.Line, Time);
        dl.PopClipRect();
        if (selected)
            dl.AddRect(pos, max, Vg.Col(255, 210, 80), 6 * S, ImDrawFlags.None, 2.5f * S);
        return clicked;
    }

    private void RandomizeDraft()
    {
        draftName = MogNames.Random(rng);
        draftBody = RandomEnum<BodyType>();
        draftEars = RandomEnum<EarType>();
        draftPom = RandomEnum<PomShape>();
        draftFur = RandomOwned(SkinPart.Fur);
        draftPomColor = RandomOwned(SkinPart.Pom);
        draftWings = RandomOwned(SkinPart.Wings);
        draftWingSize = MathF.Round(0.7f + ((float)rng.NextDouble() * 0.8f), 2);
        draftVoice = RandomEnum<VoiceType>();
        draftFace = FaceData.Random(rng);
        if (draftBody == BodyType.Eorzean && rng.Next(2) == 0)
        {
            draftBody = BodyType.Round;
            SetBody(BodyType.Eorzean);
        }

        Service.Sounds.Preview(draftVoice);
    }

    private T RandomEnum<T>()
        where T : struct, Enum
    {
        var values = Enum.GetValues<T>();
        return values[rng.Next(values.Length)];
    }

    private string RandomOwned(SkinPart part)
    {
        var owned = Catalog.SkinsFor(part).Where(s => Sim.Has(s.Id)).ToList();
        return owned.Count == 0 ? Catalog.DefaultSkin(part) : owned[rng.Next(owned.Count)].Id;
    }

    /// <summary>
    /// Fila de skins de una parte, con su dibujo dentro de cada cuadro. Salen también las que no tienes
    /// (oscurecidas, con candado) para probarlas antes de comprarlas o conseguirlas.
    /// </summary>
    private string SkinRow(SkinPart part, string current, MogLook look)
    {
        var size = 46 * S;
        var flow = new Flow(size);
        foreach (var skin in Catalog.SkinsFor(part).Concat(Finds(ItemKind.Skin, part)))
        {
            flow.Next();
            using var id = ImRaii.PushId("create" + skin.Id);
            var owned = Sim.Has(skin.Id);
            var pos = ImGui.GetCursorScreenPos();
            if (Bars.ItemIcon(skin.Id, size, Time, dim: !owned, buttonId: "##s", look: look, selected: current == skin.Id))
                current = skin.Id;
            if (!owned)
            {
                var v = new Vg(ImGui.GetWindowDrawList(), pos + new Vector2(size - (9 * S), 10 * S), S);
                GardenPainter.Lock(v, 0, 0, Vg.Col(255, 230, 150));
            }

            if (ImGui.IsItemHovered())
                ImGui.SetTooltip(owned ? Loc.T(skin.NameKey) : $"{Loc.T(skin.NameKey)}\n{HowToGet(skin)}\n{Loc.T("create.try_tip")}");
        }

        return current;
    }

    /// <summary>Lo del diseño que aún no tienes (pelaje, color de pompón, alas).</summary>
    private System.Collections.Generic.List<ItemDef> LockedInDraft()
        => new[] { draftFur, draftPomColor, draftWings }.Where(id => !Sim.Has(id)).Select(Catalog.Get).OfType<ItemDef>().ToList();

    /// <summary>Cómo se consigue algo: precio, logro o solo encontrándolo.</summary>
    private static string HowToGet(ItemDef item)
        => item.Found ? Loc.T("find.only")
            : item.AdvPlace != null ? Loc.T("adv.furn_only", Loc.T("adv.place." + item.AdvPlace))
            : item.Collector ? Loc.T("shop.collector")
            : item.Achievement != null ? Loc.T("shop.locked", AchievementName(item.Achievement))
            : Loc.T("create.price", item.Price);

    /// <summary>Lo que falta para poder aplicar el diseño, con botón de comprar si se vende.</summary>
    private void DrawLockedList(System.Collections.Generic.List<ItemDef> locked)
    {
        if (locked.Count == 0)
            return;
        ImGui.TextColored(new Vector4(1f, 0.8f, 0.5f, 1), Loc.T("create.locked_title"));
        foreach (var item in locked)
        {
            using var id = ImRaii.PushId("lk" + item.Id);
            ImGui.Bullet();
            ImGui.SameLine();
            ImGui.TextUnformatted(Loc.T(item.NameKey));
            if (!item.Found && item.Achievement == null && !item.Collector && item.AdvPlace == null)
            {
                ImGui.SameLine();
                NutIcon();
                ImGui.SameLine();
                ImGui.TextColored(Sim.Profile.Nuts >= item.Price ? Gold : Bad, item.Price.ToString());
                ImGui.SameLine();
                if (SmallButton(Loc.T("shop.buy")))
                    Show(Sim.Buy(item.Id), Loc.T("shop.bought", Loc.T(item.NameKey)));
            }
            else
            {
                ImGui.TextColored(Dim, "   " + HowToGet(item));
            }
        }

        ImGui.Spacing();
    }
}
