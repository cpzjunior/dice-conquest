using DiceConquest.Core.Match;
using DiceConquest.Input;
using DiceConquest.Rendering;
using Microsoft.Xna.Framework;
using Xunit;

namespace DiceConquest.Tests;

public class TouchCommandTests
{
    [Fact]
    public void The_first_tap_shows_the_odds_and_the_second_attacks()
    {
        var match = TestMatch.Row(new[] { 0, 1 }, new[] { 3, 1 });
        match.Execute(new BeginAttacks());
        var finger = new MouseCommander();

        Assert.Null(finger.Tap(match, 0));
        Assert.Null(finger.Tap(match, 1));
        Assert.Equal(1, finger.Aimed);
        Assert.Equal(new Attack(0, 1), finger.Tap(match, 1));
        Assert.Equal(MouseCommander.None, finger.Aimed);
    }

    [Fact]
    public void Tapping_the_sea_forgets_the_target()
    {
        var match = TestMatch.Row(new[] { 0, 1 }, new[] { 3, 1 });
        match.Execute(new BeginAttacks());
        var finger = new MouseCommander();
        finger.Tap(match, 0);
        finger.Tap(match, 1);

        Assert.Null(finger.Tap(match, MouseCommander.None));

        Assert.Equal((MouseCommander.None, MouseCommander.None), (finger.Selected, finger.Aimed));
    }

    [Fact]
    public void Undo_takes_back_only_dice_that_are_still_there()
    {
        var match = TestMatch.Row(new[] { 0, 1 }, new[] { 1, 1 });
        var finger = new MouseCommander();
        Assert.False(finger.CanUndo(match));
        Assert.Null(finger.Undo(match));

        match.Execute(finger.Tap(match, 0)!);
        Assert.True(finger.CanUndo(match));
        Assert.Equal(new TakeBackDie(0), finger.Undo(match));
        match.Execute(new TakeBackDie(0));

        Assert.False(finger.CanUndo(match));
        Assert.Null(finger.Undo(match));
    }
}

public class TouchMenuButtonTests
{
    /// <summary>The widest menus (the career) go from here to 1280 minus here.</summary>
    private const float RowsStart = 210f;

    [Theory]
    [InlineData(0f, -60f, MenuButton.Up)]
    [InlineData(20f, 60f, MenuButton.Down)]
    [InlineData(-90f, 10f, MenuButton.Left)]
    [InlineData(40f, -30f, MenuButton.Right)]
    public void The_side_of_the_pad_gives_the_direction(float x, float y, MenuButton expected) =>
        Assert.Equal(expected, TouchLayout.MenuButtonAt(TouchLayout.MenuPad + new Vector2(x, y)));

    [Fact]
    public void The_middle_of_the_pad_and_the_rows_are_not_buttons()
    {
        Assert.Null(TouchLayout.MenuButtonAt(TouchLayout.MenuPad));
        for (var y = 0f; y < 720f; y += 4f)
        {
            Assert.Null(TouchLayout.MenuButtonAt(new Vector2(RowsStart, y)));
            Assert.Null(TouchLayout.MenuButtonAt(new Vector2(1280f - RowsStart, y)));
        }
    }

    [Fact]
    public void A_button_counts_once_per_press()
    {
        Assert.Equal(MenuButton.Confirm, TouchLayout.PressedMenuButton(new[] { new TouchPoint(1, true, TouchLayout.MenuConfirm) }));
        Assert.Equal(MenuButton.Back, TouchLayout.PressedMenuButton(new[] { new TouchPoint(1, true, TouchLayout.MenuBack) }));
        Assert.Null(TouchLayout.PressedMenuButton(new[] { new TouchPoint(1, false, TouchLayout.MenuConfirm) }));
    }

    [Fact]
    public void Lowered_buttons_are_pressed_where_they_are_drawn()
    {
        var lowered = new[] { new TouchPoint(1, true, TouchLayout.MenuPad + new Vector2(0f, 60f + TouchLayout.LowMenuShift)) };

        Assert.Equal(MenuButton.Down, TouchLayout.PressedMenuButton(lowered, TouchLayout.LowMenuShift));
        Assert.True(TouchLayout.MenuPad.Y + TouchLayout.LowMenuShift + TouchLayout.MenuPadRadius <= 720f);
        Assert.True(TouchLayout.MenuConfirm.Y + TouchLayout.LowMenuShift + TouchLayout.MenuConfirmRadius <= 720f);
    }
}
