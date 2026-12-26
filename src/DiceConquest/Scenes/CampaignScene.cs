using System;
using System.Linq;
using Microsoft.Xna.Framework;
using DiceConquest.Core.Stages;
using DiceConquest.Rendering;
using DiceConquest.UI;

namespace DiceConquest.Scenes;

/// <summary>
/// The campaign: one row per stage with its stars, a panel describing the highlighted one and
/// the reset option.
/// </summary>
public sealed class CampaignScene : Scene
{
    /// <summary>Widest line of the stage panel.</summary>
    internal const float PanelTextWidth = 390f;

    /// <summary>Text size of the stage name.</summary>
    internal const float NameScale = 0.78f;

    /// <summary>Text size of a stage description.</summary>
    internal const float DescriptionScale = 0.64f;

    /// <summary>Most lines a description may have.</summary>
    internal const int MaxDescriptionLines = 8;

    private const float MenuTop = 112f;
    private const float RowHeight = 45f;
    private const float ConfirmSeconds = 3f;

    private readonly IScene _back;
    private readonly Menu _menu;
    private float _resetConfirm;

    /// <summary>Builds the stage list.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="back">Scene to go back to.</param>
    public CampaignScene(GameServices services, IScene back)
        : base(services)
    {
        _back = back;
        _menu = new Menu { CenterX = 400f, Top = MenuTop, Width = 660f, RowHeight = RowHeight, TextScale = 0.72f, OnBack = GoBack };
        foreach (var stage in StageCatalog.All)
        {
            var id = stage.Id;
            _menu.Add(new ButtonItem(
                () => $"{(int)id + 1}. {Text.Get($"stage.{id}")}",
                () => Open(id),
                () => Services.Campaign.IsUnlocked(id) ? string.Empty : Text.Get("campaign.locked"),
                () => Services.Campaign.IsUnlocked(id)));
        }

        _menu.Add(new ButtonItem(() => _resetConfirm > 0f ? Services.Hint("campaign.resetConfirm") : Text.Get("campaign.reset"), Reset))
            .Add(new ButtonItem(() => Text.Get("options.back"), GoBack));
        SelectNewestStage();
    }

    /// <inheritdoc />
    public override void Enter() => SelectNewestStage();

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        _resetConfirm = MathF.Max(0f, _resetConfirm - deltaSeconds);
        Services.Backdrop.Update(deltaSeconds);

        // Everything moves to the middle with a finger, to leave the sides to its buttons.
        var touch = Input.UsingTouch;
        _menu.CenterX = touch ? 446f : 400f;
        _menu.Width = touch ? 472f : 660f;
        _menu.TextScale = touch ? 0.62f : 0.72f;
        _menu.Update(Input, Services.Audio);
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer);
        ScreenDrawing.DrawTitle(renderer, Text.Get("campaign.title"), 26f);
        _menu.Draw(renderer);
        for (var i = 0; i < StageCatalog.All.Count; i++)
        {
            var id = StageCatalog.All[i].Id;
            if (Services.Campaign.IsUnlocked(id))
            {
                // Drawn, because the fonts have no star character.
                ScreenDrawing.DrawStarRow(renderer, new Vector2(_menu.CenterX + _menu.Width / 2f - 80f, MenuTop + i * RowHeight + (RowHeight - 8f) / 2f), Services.Campaign.RecordOf(id).Stars, StageCatalog.StarsPerStage, 11f);
            }
        }

        DrawPanel(renderer);
    }

    private void DrawPanel(Renderer renderer)
    {
        var theme = renderer.Theme;
        var font = renderer.UiFont;
        var panel = Input.UsingTouch ? new Rectangle(696, 112, 374, 532) : new Rectangle(790, 112, 440, 532);
        renderer.FillRect(panel, theme.Panel * 0.88f);
        renderer.DrawRectOutline(panel, theme.Line);
        var center = panel.Center.X;

        // The same lines in a narrower panel, so the texts shrink with it.
        var fit = panel.Width / 440f;

        var index = _menu.SelectedIndex;
        if (index >= StageCatalog.All.Count)
        {
            var key = index == StageCatalog.All.Count ? "campaign.reset.help" : "campaign.help";
            renderer.DrawWrapped(font, Text.Get(key), center, 150f, PanelTextWidth * fit, theme.TextDim, DescriptionScale * fit);
            return;
        }

        var stage = StageCatalog.All[index];
        renderer.DrawWrapped(font, Text.Get($"stage.{stage.Id}"), center, 132f, PanelTextWidth * fit, theme.Accent, NameScale * fit);
        renderer.DrawWrapped(font, Text.Get($"stage.{stage.Id}.description"), center, 184f, PanelTextWidth * fit, theme.Text, DescriptionScale * fit);

        renderer.DrawText(font, Text.Format("campaign.territories", stage.Setup.Map.Territories), new Vector2(center, 392f), theme.TextDim, TextAlign.Center, 0.62f);
        for (var i = 0; i < stage.Setup.Rivals.Count; i++)
        {
            var y = 424f + i * 28f;
            var name = Text.Get($"style.{stage.Setup.Rivals[i].Style}");
            var width = renderer.MeasureWidth(font, name, 0.62f);
            renderer.FillCircle(new Vector2(center - width / 2f - 16f, y + 12f), 8f, PlayerColors.Of(i + 1));
            renderer.DrawText(font, name, new Vector2(center, y), theme.Text, TextAlign.Center, 0.62f);
        }

        DrawGoal(renderer, center, 526f, 3, stage.ThreeStarRounds);
        DrawGoal(renderer, center, 556f, 2, stage.TwoStarRounds);
        var record = Services.Campaign.RecordOf(stage.Id);
        if (record.Wins > 0)
        {
            renderer.DrawText(font, Text.Format("campaign.best", record.BestRounds), new Vector2(center, 598f), theme.Good, TextAlign.Center, 0.62f);
        }
    }

    /// <summary>One line such as "(three stars) up to 7 rounds".</summary>
    private void DrawGoal(Renderer renderer, float center, float y, int stars, int rounds)
    {
        var text = Text.Format("campaign.goal", rounds);
        var width = renderer.MeasureWidth(renderer.UiFont, text, 0.62f);
        ScreenDrawing.DrawStarRow(renderer, new Vector2(center - width / 2f - 42f, y + 12f), stars, StageCatalog.StarsPerStage, 9f);
        renderer.DrawText(renderer.UiFont, text, new Vector2(center + 32f, y), renderer.Theme.TextDim, TextAlign.Center, 0.62f);
    }

    /// <summary>Highlights the last open stage, where the player most likely wants to go.</summary>
    private void SelectNewestStage() =>
        _menu.Select((int)StageCatalog.All.Last(stage => Services.Campaign.IsUnlocked(stage.Id)).Id);

    private void Open(StageId id) =>
        Services.Scenes.Switch(new MatchScene(Services, new MatchRequest(StageCatalog.Get(id).Setup, id, this)));

    /// <summary>The first click asks for confirmation; the second, within a few seconds, erases.</summary>
    private void Reset()
    {
        if (_resetConfirm <= 0f)
        {
            _resetConfirm = ConfirmSeconds;
            return;
        }

        _resetConfirm = 0f;
        Services.ResetCampaign();
        SelectNewestStage();
    }

    private void GoBack() => Services.Scenes.Switch(_back);
}
