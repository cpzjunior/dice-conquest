using System.Globalization;
using Microsoft.Xna.Framework;
using DiceConquest.Core.Stages;
using DiceConquest.Rendering;
using DiceConquest.UI;

namespace DiceConquest.Scenes;

/// <summary>Title screen.</summary>
public sealed class MainMenuScene : Scene
{
    private readonly Menu _menu;

    /// <summary>Builds the menu.</summary>
    /// <param name="services">Shared game services.</param>
    public MainMenuScene(GameServices services)
        : base(services)
    {
        _menu = new Menu { Top = 300f }
            .Add(new ButtonItem(() => Text.Get("menu.campaign"), () => Services.Scenes.Switch(new CampaignScene(Services, this))))
            .Add(new ButtonItem(() => Text.Get("menu.quickPlay"), () => Services.Scenes.Switch(new QuickPlayScene(Services, this))))
            .Add(new ButtonItem(() => Text.Get("menu.help"), () => Services.Scenes.Switch(new HelpScene(Services, this))))
            .Add(new ButtonItem(() => Text.Get("menu.options"), () => Services.Scenes.Switch(new OptionsScene(Services, this))))
            .Add(new ButtonItem(() => Text.Get("menu.quit"), Services.Quit));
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
        var theme = renderer.Theme;
        renderer.DrawText(renderer.TitleFont, GameInfo.Title, new Vector2(640f, 110f), theme.Text, TextAlign.Center);
        renderer.DrawText(renderer.UiFont, Text.Get("menu.subtitle"), new Vector2(640f, 205f), theme.Accent, TextAlign.Center);
        _menu.Draw(renderer);

        ScreenDrawing.DrawStar(renderer, new Vector2(40f, 40f), 14f, theme.Accent);
        renderer.DrawText(renderer.UiFont, string.Create(CultureInfo.InvariantCulture, $"{Services.Campaign.TotalStars}/{StageCatalog.MaxStars}"), new Vector2(62f, 26f), theme.Text, TextAlign.Left, 0.8f);
        ScreenDrawing.DrawFooter(renderer, Text.Get("menu.hint"));
        renderer.DrawText(renderer.UiFont, GameInfo.Version, new Vector2(1260f, 695f), theme.TextDim * 0.6f, TextAlign.Right, 0.55f);
    }
}
