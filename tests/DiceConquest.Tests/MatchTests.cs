using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using DiceConquest.Core.Battle;
using DiceConquest.Core.Events;
using DiceConquest.Core.Map;
using DiceConquest.Core.Match;
using DiceConquest.Input;
using Xunit;

namespace DiceConquest.Tests;

/// <summary>A row of territories, 0 - 1 - 2 - ..., the simplest map to reason about.</summary>
internal static class TestMatch
{
    public static ConquestMatch Row(int[] owners, int[] dice, Terrain[]? terrain = null, int[]? walls = null, int seed = 1, IEventBus? events = null)
    {
        var territories = owners.Select((_, id) => new Territory(
            id,
            terrain?[id] ?? Terrain.Plains,
            walls?[id] ?? 0,
            new[] { new HexCell(id, 0) },
            Vector2.Zero,
            new[] { id - 1, id + 1 }.Where(other => other >= 0 && other < owners.Length).ToArray())).ToArray();
        var match = new ConquestMatch(new WorldMap(territories), new ConquestRules(), owners, dice, new Random(seed), events ?? new EventBus());
        match.Start();
        return match;
    }

    /// <summary>Plays the first attack with different seeds until it ends as wanted.</summary>
    public static (ConquestMatch Match, BattleResult Result) Fight(bool conquered, int[] owners, int[] dice, Terrain[]? terrain = null, int[]? walls = null)
    {
        for (var seed = 0; seed < 5000; seed++)
        {
            var events = new EventBus();
            BattleResult? result = null;
            events.Subscribe<BattleFought>(battle => result = battle.Result);
            var match = Row(owners, dice, terrain, walls, seed, events);
            match.Execute(new BeginAttacks());
            Assert.True(match.Execute(new Attack(0, 1)));
            if (result!.Conquered == conquered)
            {
                return (match, result);
            }
        }

        throw new InvalidOperationException("No seed gives that outcome.");
    }
}

public class ReinforcementTests
{
    [Theory]
    [InlineData(1, 1)]
    [InlineData(3, 1)]
    [InlineData(4, 2)]
    [InlineData(10, 5)]
    [InlineData(26, 5)]
    public void Reinforcements_grow_slowly_and_have_a_ceiling(int territories, int expected)
    {
        Assert.Equal(expected, new ConquestRules().Reinforcements(territories));
    }

    [Fact]
    public void Dice_are_placed_only_in_own_territories_with_room()
    {
        var match = TestMatch.Row(new[] { 0, 0, 0, 0, 1 }, new[] { 1, 6, 4, 1, 1 }, walls: new[] { 0, 0, 1, 0, 0 });

        Assert.Equal(2, match.Reserve);
        Assert.False(match.Execute(new PlaceDie(4)));
        Assert.False(match.Execute(new PlaceDie(1)));
        Assert.False(match.Execute(new PlaceDie(2)));
        Assert.True(match.Execute(new PlaceDie(0)));
        Assert.True(match.Execute(new PlaceDie(0)));
        Assert.False(match.Execute(new PlaceDie(3)));
        Assert.Equal(3, match.DiceIn(0));
    }

    [Fact]
    public void A_placed_die_can_be_taken_back_but_not_an_old_one()
    {
        var match = TestMatch.Row(new[] { 0, 1 }, new[] { 2, 1 });

        Assert.False(match.Execute(new TakeBackDie(0)));
        match.Execute(new PlaceDie(0));
        Assert.True(match.Execute(new TakeBackDie(0)));
        Assert.False(match.Execute(new TakeBackDie(0)));
        Assert.Equal((2, 1), (match.DiceIn(0), match.Reserve));
    }

    [Fact]
    public void Dice_not_placed_are_lost()
    {
        var match = TestMatch.Row(new[] { 0, 0, 0, 0, 1 }, new[] { 1, 1, 1, 1, 1 });
        match.Execute(new BeginAttacks());

        Assert.Equal(0, match.Reserve);
        match.Execute(new EndTurn());
        match.Execute(new BeginAttacks());
        match.Execute(new EndTurn());
        Assert.Equal((0, 2, 2), (match.CurrentPlayer, match.Reserve, match.Round));
    }
}

public class BattleTests
{
    [Fact]
    public void Winning_moves_all_dice_but_one()
    {
        var (match, _) = TestMatch.Fight(true, new[] { 0, 1, 1 }, new[] { 5, 2, 2 });

        Assert.Equal((0, 1, 4), (match.OwnerOf(1), match.DiceIn(0), match.DiceIn(1)));
    }

    [Fact]
    public void Dice_that_do_not_fit_in_a_city_stay_behind()
    {
        var (match, _) = TestMatch.Fight(true, new[] { 0, 1, 1 }, new[] { 6, 1, 1 }, walls: new[] { 0, 1, 0 });

        Assert.Equal((2, 4), (match.DiceIn(0), match.DiceIn(1)));
    }

    [Fact]
    public void Losing_leaves_one_die_and_wears_the_defender_down()
    {
        var (match, _) = TestMatch.Fight(false, new[] { 0, 1, 1 }, new[] { 3, 4, 2 });

        Assert.Equal((1, 1, 3), (match.OwnerOf(1), match.DiceIn(0), match.DiceIn(1)));
    }

    [Fact]
    public void The_defender_always_keeps_one_die()
    {
        var (match, _) = TestMatch.Fight(false, new[] { 0, 1, 1 }, new[] { 2, 1, 2 });

        Assert.Equal(1, match.DiceIn(1));
    }

    [Fact]
    public void A_tie_favors_the_defender()
    {
        Assert.False(new BattleResult(0, 1, 0, 1, new[] { 6, 1 }, new[] { 5 }, 2).Conquered);
        Assert.True(new BattleResult(0, 1, 0, 1, new[] { 6, 2 }, new[] { 5 }, 2).Conquered);
    }

    [Fact]
    public void Terrain_and_walls_add_to_the_defense()
    {
        var match = TestMatch.Row(
            new[] { 0, 1, 1, 1, 1 }, new[] { 2, 1, 1, 1, 1 },
            new[] { Terrain.Plains, Terrain.Forest, Terrain.Hills, Terrain.Mountain, Terrain.Plains },
            new[] { 0, 0, 0, 0, 3 });

        Assert.Equal(new[] { 0, 1, 2, 3, 6 }, match.Map.Territories.Select(match.Rules.DefenseBonus));
    }

    [Fact]
    public void Attacks_are_checked()
    {
        var match = TestMatch.Row(new[] { 0, 0, 1, 1, 0 }, new[] { 3, 3, 3, 1, 1 }, walls: new[] { 0, 0, 1, 0, 0 });

        Assert.Equal(AttackCheck.WrongOwner, match.CheckAttack(0, 1));
        Assert.Equal(AttackCheck.WrongOwner, match.CheckAttack(2, 1));
        Assert.Equal(AttackCheck.NotAdjacent, match.CheckAttack(0, 2));
        Assert.Equal(AttackCheck.TooFewDice, match.CheckAttack(4, 3));
        Assert.Equal(AttackCheck.WallsNeedMoreDice, match.CheckAttack(1, 2));
        match.Execute(new PlaceDie(1));
        Assert.Equal(AttackCheck.Allowed, match.CheckAttack(1, 2));
        Assert.False(match.Execute(new Attack(1, 2)));
        match.Execute(new BeginAttacks());
        Assert.True(match.Execute(new Attack(1, 2)));
    }

    [Fact]
    public void A_full_city_can_always_be_attacked()
    {
        var rules = new ConquestRules();

        Assert.True(rules.MaxDice > rules.CityMaxDice);
        Assert.True(BattleOdds.AttackerWins(rules.MaxDice, rules.CityMaxDice, 3 * rules.WallBonus) > 0.3);
    }

    [Fact]
    public void Odds_match_the_hand_calculation_and_the_real_rolls()
    {
        // One die against one: 15 of the 36 combinations are strictly greater.
        Assert.Equal(15d / 36d, BattleOdds.AttackerWins(1, 1, 0), 9);
        Assert.Equal(0d, BattleOdds.AttackerWins(1, 1, 5), 9);
        Assert.Equal(1d, BattleOdds.SumDistribution(6).Sum(), 9);

        const int battles = 6000;
        var wins = 0;
        for (var seed = 0; seed < battles; seed++)
        {
            var match = TestMatch.Row(new[] { 0, 1, 1 }, new[] { 4, 3, 1 }, new[] { Terrain.Plains, Terrain.Hills, Terrain.Plains }, seed: seed);
            match.Execute(new BeginAttacks());
            match.Execute(new Attack(0, 1));
            wins += match.OwnerOf(1) == 0 ? 1 : 0;
        }

        Assert.InRange(wins / (double)battles, BattleOdds.AttackerWins(4, 3, 2) - 0.03, BattleOdds.AttackerWins(4, 3, 2) + 0.03);
    }
}

public class EndingTests
{
    [Fact]
    public void Only_the_whole_map_is_a_victory()
    {
        var (almost, _) = TestMatch.Fight(true, new[] { 0, 1, 1 }, new[] { 6, 1, 1 });
        Assert.False(almost.IsOver);

        var (done, _) = TestMatch.Fight(true, new[] { 0, 1 }, new[] { 6, 1 });
        Assert.Equal((true, 0), (done.IsOver, done.Winner));
        Assert.False(done.Execute(new EndTurn()));
    }

    [Fact]
    public void Losing_the_last_territory_ends_the_match()
    {
        for (var seed = 0; seed < 100; seed++)
        {
            var events = new EventBus();
            var ended = new List<MatchEnded>();
            events.Subscribe<MatchEnded>(ended.Add);
            var match = TestMatch.Row(new[] { 0, 1, 2 }, new[] { 1, 6, 1 }, seed: seed, events: events);
            match.Execute(new BeginAttacks());
            match.Execute(new EndTurn());
            match.Execute(new BeginAttacks());
            match.Execute(new Attack(1, 0));

            Assert.True(match.IsOver);
            Assert.False(Assert.Single(ended).HumanWon);
            Assert.Null(match.Winner);
        }
    }

    [Fact]
    public void Eliminated_players_are_skipped()
    {
        var (match, _) = TestMatch.Fight(true, new[] { 0, 1, 2 }, new[] { 6, 1, 1 });
        match.Execute(new EndTurn());

        Assert.Equal(2, match.CurrentPlayer);
    }

    [Fact]
    public void Debug_keys_end_through_the_normal_event()
    {
        foreach (var winner in new[] { 0, 1 })
        {
            var events = new EventBus();
            MatchEnded? ended = null;
            events.Subscribe<MatchEnded>(e => ended = e);
            TestMatch.Row(new[] { 0, 1 }, new[] { 1, 1 }, events: events).ForceWinner(winner);

            Assert.Equal(winner == 0, ended?.HumanWon);
        }
    }
}

public class MouseCommanderTests
{
    [Fact]
    public void Clicks_place_dice_then_select_then_attack()
    {
        var match = TestMatch.Row(new[] { 0, 1, 1 }, new[] { 2, 1, 1 });
        var mouse = new MouseCommander();

        Assert.Null(mouse.Click(match, 1));
        Assert.Equal(new PlaceDie(0), mouse.Click(match, 0));
        match.Execute(new PlaceDie(0));
        Assert.Equal(new BeginAttacks(), mouse.Click(match, 0));
        match.Execute(new BeginAttacks());
        Assert.Equal(0, mouse.Selected);
        Assert.Null(mouse.Click(match, 2));
        Assert.Equal(new Attack(0, 1), mouse.Click(match, 1));
    }

    [Fact]
    public void The_sea_the_same_territory_and_the_right_button_cancel()
    {
        var match = TestMatch.Row(new[] { 0, 1 }, new[] { 3, 1 });
        match.Execute(new BeginAttacks());
        var mouse = new MouseCommander();
        foreach (var cancel in new Action[] { () => mouse.Click(match, 0), () => mouse.Click(match, MouseCommander.None), () => mouse.RightClick(match, 1) })
        {
            mouse.Click(match, 0);
            Assert.Equal(0, mouse.Selected);
            cancel();
            Assert.Equal(MouseCommander.None, mouse.Selected);
        }
    }

    [Fact]
    public void Right_click_takes_back_a_placed_die()
    {
        var match = TestMatch.Row(new[] { 0, 1 }, new[] { 1, 1 });
        var mouse = new MouseCommander();

        Assert.Null(mouse.RightClick(match, 0));
        match.Execute(new PlaceDie(0));
        Assert.Equal(new TakeBackDie(0), mouse.RightClick(match, 0));
    }

    [Fact]
    public void The_selection_follows_the_conquering_dice()
    {
        var (match, _) = TestMatch.Fight(true, new[] { 0, 1, 1 }, new[] { 6, 1, 1 });
        var mouse = new MouseCommander();
        mouse.FollowBattle(match, 1);

        Assert.Equal(1, mouse.Selected);
    }
}
