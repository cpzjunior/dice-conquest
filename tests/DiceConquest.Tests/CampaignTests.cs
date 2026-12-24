using System;
using System.Collections.Generic;
using System.Linq;
using DiceConquest.Core.Ai;
using DiceConquest.Core.Events;
using DiceConquest.Core.Match;
using DiceConquest.Core.Simulation;
using DiceConquest.Core.Stages;
using DiceConquest.Settings;
using Xunit;

namespace DiceConquest.Tests;

public class CampaignTests
{
    [Fact]
    public void The_catalog_has_every_stage_in_order()
    {
        Assert.Equal(Enum.GetValues<StageId>(), StageCatalog.All.Select(stage => stage.Id));
        Assert.All(StageCatalog.All, stage => Assert.True(stage.ThreeStarRounds < stage.TwoStarRounds));
        Assert.Null(StageCatalog.Next(StageId.HighRollersThrone));
    }

    [Fact]
    public void Winning_opens_the_next_stage_and_losing_does_not()
    {
        var campaign = new CampaignProgress();
        Assert.True(campaign.IsUnlocked(StageId.GreenValley));

        campaign.Record(StageId.GreenValley, won: false, rounds: 3);
        Assert.False(campaign.IsUnlocked(StageId.OldForest));

        var update = campaign.Record(StageId.GreenValley, won: true, rounds: 99);
        Assert.Equal((1, StageId.OldForest), (update.Stars, update.Unlocked));
        Assert.True(campaign.IsUnlocked(StageId.OldForest));
        Assert.False(campaign.IsUnlocked(StageId.WindyHills));
    }

    [Fact]
    public void Only_better_results_change_the_record()
    {
        var stage = StageCatalog.Get(StageId.GreenValley);
        var campaign = new CampaignProgress();
        campaign.Record(stage.Id, true, stage.ThreeStarRounds);
        var worse = campaign.Record(stage.Id, true, 50);
        var better = campaign.Record(stage.Id, true, 1);

        Assert.Equal((false, true, null), (worse.NewBest, better.NewBest, better.Unlocked));
        Assert.Equal((3, 1, 3), (campaign.TotalStars, campaign.RecordOf(stage.Id).BestRounds, campaign.RecordOf(stage.Id).Wins));
    }

    [Fact]
    public void Broken_saves_are_repaired()
    {
        var campaign = new CampaignProgress
        {
            Records = new Dictionary<StageId, StageRecord>
            {
                [StageId.GreenValley] = new() { Stars = 9, BestRounds = -1, Wins = 2 },
                [(StageId)77] = new(),
            },
        };
        campaign.Sanitize();

        Assert.Equal(3, campaign.TotalStars);
        Assert.Equal(2, Assert.Single(campaign.Records).Value.Attempts);
    }

    [Fact]
    public void Everybody_starts_with_a_compact_domain_and_dice_within_the_limits()
    {
        foreach (var stage in StageCatalog.All)
        {
            var match = stage.Setup.Create(1, new EventBus());
            Assert.Equal(stage.Setup.Rivals.Count + 1, match.PlayerCount);
            for (var player = 0; player < match.PlayerCount; player++)
            {
                Assert.InRange(match.CountTerritories(player), 3, match.Map.Territories.Count - 3);
            }

            Assert.All(match.Map.Territories, t => Assert.InRange(match.DiceIn(t.Id), 1, match.Rules.Capacity(t)));
        }
    }
}

public class AiTests
{
    [Fact]
    public void The_same_seed_replays_the_same_match()
    {
        var setup = StageCatalog.Get(StageId.TwoCrowns).Setup;
        var human = AiProfile.Create(AiStyle.Opportunist, AiSkill.Normal);
        var first = BalanceSimulator.Play(setup, human, 5);
        var second = BalanceSimulator.Play(setup, human, 5);

        Assert.Equal((first.Round, first.Winner), (second.Round, second.Winner));
    }

    [Fact]
    public void A_hard_player_takes_a_sure_victory()
    {
        var match = TestMatch.Row(new[] { 0, 1 }, new[] { 6, 1 });
        var ai = new AiPlayer(AiProfile.Create(AiStyle.Cautious, AiSkill.Hard), new Random(1));

        Assert.Equal(new BeginAttacks(), ai.Decide(match));
        match.Execute(new BeginAttacks());
        Assert.Equal(new Attack(0, 1), ai.Decide(match));
    }

    [Fact]
    public void A_cautious_player_refuses_a_bad_fight()
    {
        var match = TestMatch.Row(new[] { 0, 1 }, new[] { 2, 5 });
        var ai = new AiPlayer(AiProfile.Create(AiStyle.Cautious, AiSkill.Hard), new Random(1));
        match.Execute(new BeginAttacks());

        Assert.Equal(new EndTurn(), ai.Decide(match));
    }

    [Fact]
    public void Reinforcements_go_to_the_border()
    {
        var match = TestMatch.Row(new[] { 0, 0, 0, 1 }, new[] { 1, 1, 1, 3 });
        var ai = new AiPlayer(AiProfile.Create(AiStyle.Aggressive, AiSkill.Novice), new Random(1));

        Assert.Equal(new PlaceDie(2), ai.Decide(match));
    }
}

/// <summary>
/// Guards the balance with short simulations. The margins are wide on purpose: they catch a
/// broken curve, not a bad day of the dice. The measured numbers are in docs/04-campaign.
/// </summary>
public class BalanceTests
{
    private const int Runs = 40;

    private static readonly AiProfile Beginner = AiProfile.Create(AiStyle.Cautious, AiSkill.Easy);
    private static readonly AiProfile Average = AiProfile.Create(AiStyle.Opportunist, AiSkill.Normal);

    [Fact]
    public void The_first_stage_is_really_easy()
    {
        var report = BalanceSimulator.Measure(StageCatalog.Get(StageId.GreenValley).Setup, Beginner, Runs);

        Assert.True(report.WinRate >= 0.95, $"{report.WinRate:P0}");
    }

    [Fact]
    public void The_last_stage_is_hard_but_possible()
    {
        var setup = StageCatalog.Get(StageId.HighRollersThrone).Setup;

        Assert.InRange(BalanceSimulator.Measure(setup, Average, Runs).WinRate, 0.25, 0.75);
        Assert.True(BalanceSimulator.Measure(setup, Beginner, Runs).WinRate <= 0.35);
    }

    [Fact]
    public void Matches_always_end_with_someone_owning_the_map_and_armies_stay_small()
    {
        foreach (var size in Enum.GetValues<MapSize>())
        {
            foreach (var skill in Enum.GetValues<AiSkill>())
            {
                for (var rivals = 1; rivals <= QuickPlaySettings.MaxRivals; rivals++)
                {
                    var setup = new QuickPlaySettings { Size = size, Skill = skill, Rivals = rivals, MapNumber = 83 }.ToSetup();
                    var report = BalanceSimulator.Measure(setup, AiProfile.Create(AiStyle.Cautious, skill), runs: 6, playToTheEnd: true);

                    Assert.Equal(0, report.Unfinished);
                    Assert.True(report.AverageDice < 5, $"{report.AverageDice:F1} dice per territory");
                }
            }
        }
    }
}
