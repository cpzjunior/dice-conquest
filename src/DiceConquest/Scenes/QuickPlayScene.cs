using System;
using System.Globalization;
using DiceConquest.Core.Ai;
using DiceConquest.Rendering;
using DiceConquest.Settings;
using DiceConquest.UI;

namespace DiceConquest.Scenes;

/// <summary>Quick play: a single match on a generated map. The choices are remembered.</summary>
public sealed class QuickPlayScene : Scene
{
    private readonly IScene _back;
    private readonly Menu _menu;

    /// <summary>Builds the menu.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="back">Scene to go back to.</param>
    public QuickPlayScene(GameServices services, IScene back)
        : base(services)
    {
        _back = back;
        var quick = services.Settings.QuickPlay;
        _menu = new Menu { Top = 170f, Width = 860f, TextScale = 0.88f, OnBack = GoBack }
            .Add(new ChoiceItem<MapSize>(() => Text.Get("quick.size"), Enum.GetValues<MapSize>(), () => quick.Size, value => Change(() => quick.Size = value), size => Text.Get($"size.{size}")))
            .Add(new SliderItem(() => Text.Get("quick.rivals"), () => quick.Rivals, value => Change(() => quick.Rivals = value), 1, 1, QuickPlaySettings.MaxRivals, Number))
            .Add(new ChoiceItem<AiSkill>(() => Text.Get("quick.skill"), Enum.GetValues<AiSkill>(), () => quick.Skill, value => Change(() => quick.Skill = value), skill => Text.Get($"skill.{skill}")))
            .Add(new SliderItem(() => Text.Get("quick.map"), () => quick.MapNumber, value => Change(() => quick.MapNumber = value), 1, 1, QuickPlaySettings.MaxMapNumber, Number))
            .Add(new ButtonItem(() => Text.Get("quick.randomMap"), () => Change(() => quick.MapNumber = Random.Shared.Next(1, QuickPlaySettings.MaxMapNumber + 1))))
            .Add(new ButtonItem(() => Text.Get("quick.start"), Start))
            .Add(new ButtonItem(() => Text.Get("options.back"), GoBack));
        _menu.Select(5);
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        Services.Backdrop.Update(deltaSeconds);
        _menu.Update(Input, Services.Audio);
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer);
        ScreenDrawing.DrawTitle(renderer, Text.Get("menu.quickPlay"), 46f);
        _menu.Draw(renderer);
        renderer.DrawWrapped(renderer.UiFont, Text.Get("quick.help"), 640f, 596f, 1000f, renderer.Theme.TextDim, 0.66f);
        ScreenDrawing.DrawFooter(renderer, Services.Hint("menu.hint"));
    }

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>Applies a change and saves it, so the choices survive a restart.</summary>
    private void Change(Action change)
    {
        change();
        Services.SaveSettings();
    }

    private void Start() =>
        Services.Scenes.Switch(new MatchScene(Services, new MatchRequest(Services.Settings.QuickPlay.ToSetup(), null, this)));

    private void GoBack() => Services.Scenes.Switch(_back);
}
