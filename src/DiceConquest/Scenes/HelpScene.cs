using Microsoft.Xna.Framework;
using DiceConquest.Rendering;
using DiceConquest.UI;

namespace DiceConquest.Scenes;

/// <summary>The rules on one screen. Reachable from the main menu and from the pause menu.</summary>
public sealed class HelpScene : Scene
{
    /// <summary>How many rules are listed (texts <c>help.1</c> to <c>help.8</c>).</summary>
    internal const int Rules = 8;

    /// <summary>Widest line of a rule.</summary>
    internal const float TextWidth = 1040f;

    /// <summary>Text size of the rules.</summary>
    internal const float TextScale = 0.66f;

    private const float FirstLine = 118f;
    private const float Gap = 13f;

    private readonly Menu _menu;
    private readonly IScene _returnTo;

    /// <summary>Builds the screen.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="returnTo">Scene to go back to.</param>
    public HelpScene(GameServices services, IScene returnTo)
        : base(services)
    {
        _returnTo = returnTo;
        _menu = new Menu { Top = 650f, Width = 320f, RowHeight = 54f, TextScale = 0.85f, OnBack = GoBack, HasButtons = false }
            .Add(new ButtonItem(() => Text.Get("options.back"), GoBack));
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        Services.Backdrop.Update(deltaSeconds);
        if (Input.UsingTouch && Input.LeftClicked)
        {
            // The rules fill the screen and there is only one thing to do: any tap goes back.
            GoBack();
            return;
        }

        _menu.Update(Input, Services.Audio);
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        Services.Backdrop.Draw(renderer);
        ScreenDrawing.DrawTitle(renderer, Text.Get("menu.help"), 26f);
        renderer.FillRect(60f, FirstLine - 16f, 1160f, 540f, renderer.Theme.Panel * 0.88f);

        var y = FirstLine;
        for (var i = 1; i <= Rules; i++)
        {
            DiceArt.Draw(renderer, new Vector2(96f, y + 14f), 26f, 1 + (i - 1) % 6, renderer.Theme.Accent, renderer.Theme.Panel);
            foreach (var line in Renderer.WrapLines(renderer.UiFont, RuleText(i), TextWidth, TextScale))
            {
                renderer.DrawText(renderer.UiFont, line, new Vector2(126f, y), renderer.Theme.Text, TextAlign.Left, TextScale);
                y += renderer.UiFont.LineSpacing * TextScale;
            }

            y += Gap;
        }

        _menu.Draw(renderer);
    }

    /// <summary>Rules 2 and 3 say how to give orders, so they change with the device.</summary>
    private string RuleText(int rule) => rule is 2 or 3 ? Services.Hint($"help.{rule}") : Text.Get($"help.{rule}");

    private void GoBack() => Services.Scenes.Switch(_returnTo);

    /// <summary>Height of the rules for a number of wrapped lines; the tests check it in every language.</summary>
    /// <param name="lines">Lines after wrapping.</param>
    /// <param name="lineSpacing">Line height of the font at scale 1.</param>
    internal static float ContentHeight(int lines, float lineSpacing) => lines * lineSpacing * TextScale + Rules * Gap;

    /// <summary>Room for the rules inside the panel.</summary>
    internal const float AvailableHeight = 516f;
}
