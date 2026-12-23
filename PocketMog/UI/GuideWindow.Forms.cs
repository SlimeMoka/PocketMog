using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using PocketMog.Localization;
using PocketMog.Pet;
using static PocketMog.UI.UiKit;

namespace PocketMog.UI;

/// <summary>
/// Guía > Todas las formas: cada etapa, cada forma adulta y la segunda evolución, con su dibujo, cómo se consigue y qué da.
/// Los bonus y los premios salen del código y del catálogo, así que si cambian, la tabla cambia sola.
/// </summary>
public sealed partial class GuideWindow
{
    /// <summary>Etapas antes de adulto: etapa, forma y logro que dan al llegar.</summary>
    private static readonly (Stage Stage, Form Form, string? Achievement)[] YoungForms =
    {
        (Stage.Egg, Form.None, null),
        (Stage.Baby, Form.None, "hatch"),
        (Stage.Child, Form.None, "child"),
        (Stage.Teen, Form.TeenGood, "teen"),
        (Stage.Teen, Form.TeenGrumpy, "teen"),
    };

    private static readonly Form[] AdultForms = Enum.GetValues<Form>().Where(f => f is not (Form.None or Form.TeenGood or Form.TeenGrumpy)).ToArray();

    private static readonly Role[] Roles = Enum.GetValues<Role>();

    private void FormsTables()
    {
        var look = FormBaseLook();
        PersonalityTable(look);

        ImGui.Spacing();
        ImGui.TextColored(Gold, Loc.T("guide.forms.young"));
        using (var table = ImRaii.Table("##young", 3, FormsTableFlags))
        {
            if (table)
            {
                FormsHeader();
                foreach (var (stage, form, achievement) in YoungForms)
                {
                    var id = form == Form.None ? stage.ToString() : form.ToString();
                    var now = form == Form.None
                        ? Sim.Pet.Created && (stage == Stage.Egg || Sim.Pet.Stage >= stage || Sim.Profile.Flags.Contains("stage_" + stage))
                        : (Sim.Pet.Created && Sim.Pet.Form == form) || Sim.Profile.Flags.Contains("form_" + form);
                    FormRow(look with { Stage = stage, Form = form }, form == Form.None ? Loc.T("stage." + stage) : FormText.Name(form), now, Loc.T("guide.forms.how." + id));
                    ImGui.TextWrapped(Loc.T("guide.forms.gives." + stage));
                    Rewards(achievement);
                }
            }
        }

        ImGui.Spacing();
        ImGui.TextColored(Gold, Loc.T("guide.forms.adult", AdultForms.Length));
        ImGui.TextWrapped(Loc.T("guide.forms.adult_note"));
        using (var table = ImRaii.Table("##adult", 3, FormsTableFlags))
        {
            if (table)
            {
                FormsHeader();
                foreach (var form in AdultForms)
                {
                    FormRow(look with { Form = form }, FormText.Name(form), Sim.Profile.FormsRaised.Contains(form), Loc.T("guide.forms.how." + form));
                    using (ImRaii.PushColor(ImGuiCol.Text, BonusColor))
                        ImGui.TextWrapped(FormBonusText(form));
                    Rewards("form_" + form.ToString().ToLowerInvariant());
                }
            }
        }

        Rewards("forms_all", "guide.forms.all_reward");

        ImGui.Spacing();
        ImGui.TextColored(Gold, Loc.T("guide.forms.ascended"));
        ImGui.TextWrapped(Loc.T("guide.forms.ascended_note", PetSim.AscendDays, (int)PetSim.AscendLove, (int)PetSim.AscendQuality));
        var size = FormPicture;
        var flow = new Flow(size.X);
        foreach (var form in AdultForms)
        {
            flow.Next();
            DrawForm(look with { Form = form, Ascended = true });
            if (ImGui.IsItemHovered())
                WrapTip(FormText.Name(form, true));
        }
    }

    /// <summary>
    /// Las seis personalidades: cómo es cada una, y en verde y en rojo lo bueno y lo malo que tiene.
    /// Los números están en PetSim (PersonalityFactor, StageHunger, MealJoy, PlayJoy, Love, Caress y Decay): si cambian ahí, hay que cambiar los textos.
    /// </summary>
    private void PersonalityTable(MogLook look)
    {
        ImGui.Spacing();
        ImGui.TextColored(Gold, Loc.T("guide.pers.title"));
        ImGui.TextWrapped(Loc.T("guide.pers.note"));
        using var table = ImRaii.Table("##pers", 3, FormsTableFlags);
        if (!table)
            return;
        ImGui.TableSetupColumn("##pic", ImGuiTableColumnFlags.WidthFixed, FormPicture.X);
        ImGui.TableSetupColumn(Loc.T("guide.pers.col_like"), ImGuiTableColumnFlags.WidthStretch, 1f);
        ImGui.TableSetupColumn(Loc.T("guide.pers.col_effect"), ImGuiTableColumnFlags.WidthStretch, 1.3f);
        ImGui.TableHeadersRow();
        foreach (var who in Enum.GetValues<Personality>())
        {
            var mine = Sim.Pet.Created && Sim.Pet.Personality == who;
            ImGui.TableNextRow();
            ImGui.TableNextColumn();
            DrawForm(look, who);
            ImGui.TableNextColumn();
            ImGui.TextColored(mine ? Good : Gold, Loc.T("pers." + who));
            if (mine)
                ImGui.TextColored(Good, Loc.T("guide.pers.mine"));
            ImGui.TextWrapped(Loc.T("guide.pers.like." + who));
            ImGui.TableNextColumn();
            Effect(Loc.T("guide.pers.good." + who), Good);
            Effect(Loc.T("guide.pers.bad." + who), Bad);
        }

        static void Effect(string text, Vector4 color)
        {
            // Los que empiezan por «Sin» (o «No» en inglés) no son un efecto: van apagados.
            using (ImRaii.PushColor(ImGuiCol.Text, text[0] is '+' or '-' ? color : Dim))
                ImGui.TextWrapped(text);
        }
    }

    /// <summary>El gesto del dibujo de cada personalidad.</summary>
    private static void PersonalityPose(ref MogPose pose, Personality who, float time)
    {
        switch (who)
        {
            case Personality.Sleepy:
                pose.Eyes = Eyes.Closed;
                pose.Mouth = Mouth.Ooh;
                pose.HeadTilt = 0.1f + (MathF.Sin(time * 1.2f) * 0.04f);
                break;
            case Personality.Glutton:
                pose.Eyes = Eyes.Happy;
                pose.Mouth = Mouth.Tongue;
                break;
            case Personality.Playful:
                pose.Eyes = Eyes.Star;
                pose.Mouth = Mouth.Grin;
                pose.Bob = -MathF.Abs(MathF.Sin(time * 4)) * 4;
                break;
            case Personality.Shy:
                pose.Eyes = Eyes.Half;
                pose.Mouth = Mouth.Wavy;
                pose.Blush = 1;
                pose.LookX = -1;
                break;
            case Personality.Tidy:
                pose.Eyes = Eyes.Open;
                pose.Mouth = Mouth.Smirk;
                break;
            default:
                pose.Eyes = Eyes.Happy;
                pose.Mouth = Mouth.Open;
                break;
        }
    }

    private static Vector2 FormPicture => new Vector2(58, 70) * S;

    /// <summary>Tu moogle de adulto, sin ropa ni accesorios (así se ve lo que lleva cada forma).</summary>
    private MogLook FormBaseLook()
        => Sim.Pet.Created
            ? plugin.Service.Look() with
            {
                Stage = Stage.Adult, Form = Form.Classic, Hat = "hat_none", Accessory = "acc_none", Outfit = "outfit_none",
                Ascended = false, PlainForm = false, Sick = false, Injury = 0, HatchProgress = 0,
            }
            : MogLook.Default;

    private const ImGuiTableFlags FormsTableFlags = ImGuiTableFlags.RowBg | ImGuiTableFlags.BordersInnerH | ImGuiTableFlags.SizingStretchProp;

    private static void FormsHeader()
    {
        ImGui.TableSetupColumn("##pic", ImGuiTableColumnFlags.WidthFixed, FormPicture.X);
        ImGui.TableSetupColumn(Loc.T("guide.forms.col_how"), ImGuiTableColumnFlags.WidthStretch, 1.3f);
        ImGui.TableSetupColumn(Loc.T("guide.forms.col_gives"), ImGuiTableColumnFlags.WidthStretch, 1f);
        ImGui.TableHeadersRow();
    }

    /// <summary>Una fila: dibujo, nombre (en verde si ya la has tenido) y cómo se consigue. Deja el cursor en la columna de lo que da.</summary>
    private static void FormRow(MogLook look, string name, bool mine, string how)
    {
        ImGui.TableNextRow();
        ImGui.TableNextColumn();
        DrawForm(look);
        ImGui.TableNextColumn();
        ImGui.TextColored(mine ? Good : Gold, name);
        ImGui.TextWrapped(how);
        ImGui.TableNextColumn();
    }

    private static void DrawForm(MogLook look, Personality? who = null)
    {
        var size = FormPicture;
        var pos = ImGui.GetCursorScreenPos();
        ImGui.Dummy(size);
        if (!ImGui.IsItemVisible())
            return;
        var dl = ImGui.GetWindowDrawList();
        UiKit.Slot(dl, pos, pos + size, true);
        var time = (float)ImGui.GetTime();
        var pose = MogPose.Neutral;
        pose.Sway = MathF.Sin(time + (int)look.Form) * 0.2f;
        if (who is { } like)
            PersonalityPose(ref pose, like, time);
        dl.PushClipRect(pos, pos + size, true);
        MogPainter.Draw(new Vg(dl, pos + new Vector2(size.X / 2, size.Y - (5 * S)), 0.46f * S), look, pose, time);
        dl.PopClipRect();
    }

    /// <summary>El bonus de una forma adulta en aventura: el del rol que mejora, o el de todos si es en todos.</summary>
    private static string FormBonusText(Form form)
    {
        var bonus = Roles.Select(r => (Role: r, Value: AdventureCatalog.FormBonus(form, r))).Where(b => b.Value > 0).ToList();
        if (bonus.Count == Roles.Length)
            return Loc.T("guide.forms.bonus_all", $"{bonus[0].Value * 100:0}");
        return string.Join("\n", bonus.Select(b => Loc.T("guide.forms.bonus", $"{b.Value * 100:0}", Loc.T("adv.role." + b.Role))));
    }

    /// <summary>Lo que regala el logro de esa forma (títulos, ropa, fondos...).</summary>
    private void Rewards(string? achievement, string key = "guide.forms.reward")
    {
        if (achievement == null)
            return;
        var name = Sim.Pet.Created ? Sim.Pet.Name : "Mog";
        var rewards = Catalog.RewardsOf(achievement).Select(r => r.Kind == ItemKind.Title ? Loc.T("guide.forms.reward_title", Loc.T(r.NameKey, name)) : Loc.T(r.NameKey)).ToList();
        if (rewards.Count == 0)
            return;
        using (ImRaii.PushColor(ImGuiCol.Text, Dim))
            ImGui.TextWrapped(Loc.T(key, string.Join(", ", rewards)));
    }
}
