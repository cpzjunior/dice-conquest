using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using DiceConquest.Audio;
using DiceConquest.Core.Stages;
using DiceConquest.Rendering;
using DiceConquest.UI;

namespace DiceConquest.Scenes;

/// <summary>Numbers of a finished match.</summary>
/// <param name="Won">True if the player conquered the whole map.</param>
/// <param name="Rounds">Rounds played.</param>
/// <param name="Attacks">Attacks made by the player.</param>
/// <param name="Conquests">How many of them succeeded.</param>
public sealed record MatchSummary(bool Won, int Rounds, int Attacks, int Conquests);

/// <summary>After a match: outcome, numbers, stars and what was unlocked.</summary>
public sealed class ResultScene : Scene
{
    private const float StarInterval = 0.45f;

    private readonly MatchRequest _request;
    private readonly MatchSummary _summary;
    private readonly CampaignUpdate? _update;
    private readonly Menu _menu;
    private float _time;
    private int _starsShown;

    /// <summary>Records the result and builds the screen.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="request">What was played.</param>
    /// <param name="summary">How it went.</param>
    public ResultScene(GameServices services, MatchRequest request, MatchSummary summary)
        : base(services)
    {
        _request = request;
        _summary = summary;
        if (request.Stage is { } stage)
        {
            _update = services.Campaign.Record(stage, summary.Won, summary.Rounds);
            services.SaveCampaign();
        }

        _menu = new Menu { Top = 500f, Width = 760f, RowHeight = 54f, TextScale = 0.85f, OnBack = GoBack };
        if (summary.Won && request.Stage is { } played && StageCatalog.Next(played) is { } next)
        {
            _menu.Add(new ButtonItem(
                () => Text.Format("result.next", Text.Get($"stage.{next}")),
                () => Services.Scenes.Switch(new MatchScene(Services, request with { Setup = StageCatalog.Get(next).Setup, Stage = next }))));
        }

        _menu.Add(new ButtonItem(() => Text.Get("result.retry"), () => Services.Scenes.Switch(new MatchScene(Services, _request))))
            .Add(new ButtonItem(() => Text.Get("options.back"), GoBack));
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        _time += deltaSeconds;
        Services.Backdrop.Update(deltaSeconds);

        var due = Math.Min(_update?.Stars ?? 0, (int)(_time / StarInterval));
        if (due > _starsShown)
        {
            _starsShown = due;
            Services.Audio.Play(SoundCue.Star, pitch: 0.15f * _starsShown);
        }

        _menu.Update(Input, Services.Audio);
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer);
        var theme = renderer.Theme;
        renderer.DrawText(renderer.TitleFont, Text.Get(_summary.Won ? "result.victory" : "result.defeat"), new Vector2(640f, 60f), _summary.Won ? theme.Good : theme.Bad, TextAlign.Center);
        renderer.DrawWrapped(renderer.UiFont, Text.Get(_summary.Won ? "result.victory.text" : "result.defeat.text"), 640f, 160f, 1000f, theme.Text, 0.75f);
        if (_update is not null)
        {
            ScreenDrawing.DrawStarRow(renderer, new Vector2(640f - 90f, 256f), _starsShown, StageCatalog.StarsPerStage, 30f, 90f);
        }

        var lines = new List<string>
        {
            Text.Format("result.rounds", _summary.Rounds),
            Text.Format("result.attacks", _summary.Conquests, _summary.Attacks),
        };
        if (_update?.NewBest == true)
        {
            lines.Add(Text.Get("result.newBest"));
        }

        if (_update?.Unlocked is { } unlocked)
        {
            lines.Add(Text.Format("result.unlocked", Text.Get($"stage.{unlocked}")));
        }

        for (var i = 0; i < lines.Count; i++)
        {
            renderer.DrawText(renderer.UiFont, lines[i], new Vector2(640f, 320f + i * 38f), i < 2 ? theme.Text : theme.Accent, TextAlign.Center, 0.8f);
        }

        _menu.Draw(renderer);
    }

    private void GoBack() => Services.Scenes.Switch(_request.ReturnTo);
}
