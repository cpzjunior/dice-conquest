using System;
using System.Collections.Generic;
using System.Linq;
using DiceConquest.Core.Ai;
using DiceConquest.Core.Map;
using DiceConquest.Core.Match;

namespace DiceConquest.Core.Stages;

/// <summary>The campaign, in order.</summary>
public enum StageId
{
    /// <summary>Learn to place dice and attack.</summary>
    GreenValley,

    /// <summary>Forests.</summary>
    OldForest,

    /// <summary>Hills.</summary>
    WindyHills,

    /// <summary>The first fortified city.</summary>
    FirstWall,

    /// <summary>Two rivals at once.</summary>
    TwoCrowns,

    /// <summary>Mountains.</summary>
    HighPass,

    /// <summary>Many cities and a rival that loves them.</summary>
    IronRing,

    /// <summary>Three rivals.</summary>
    BrokenCoast,

    /// <summary>The strongest walls.</summary>
    StoneCrown,

    /// <summary>Everything together.</summary>
    HighRollersThrone,
}

/// <summary>A campaign stage: pure data.</summary>
/// <param name="Id">Which stage.</param>
/// <param name="Setup">Map, rules and rivals.</param>
/// <param name="TwoStarRounds">Win within these rounds for two stars.</param>
/// <param name="ThreeStarRounds">Win within these rounds for three stars.</param>
public sealed record StageDefinition(StageId Id, MatchSetup Setup, int TwoStarRounds, int ThreeStarRounds)
{
    /// <summary>Stars of a victory, by its rounds: conquering the map is always worth one.</summary>
    /// <param name="rounds">Rounds it took.</param>
    public int StarsFor(int rounds) => rounds <= ThreeStarRounds ? 3 : rounds <= TwoStarRounds ? 2 : 1;
}

/// <summary>All stages. A new one is a new entry here, plus its texts.</summary>
public static class StageCatalog
{
    /// <summary>Stars in one stage.</summary>
    public const int StarsPerStage = 3;

    private static readonly ConquestRules Rules = new();

    /// <summary>Every stage, in campaign order.</summary>
    public static IReadOnlyList<StageDefinition> All { get; } = new[]
    {
        Stage(StageId.GreenValley, new MapRecipe(1, 9), Rules with { PlayerExtraDice = 1 }, 0, 8, 4,
            (AiStyle.Cautious, AiSkill.Novice)),
        Stage(StageId.OldForest, new MapRecipe(202, 10, Forests: 4), Rules with { PlayerExtraDice = 2 }, 1, 8, 5,
            (AiStyle.Aggressive, AiSkill.Novice)),
        Stage(StageId.WindyHills, new MapRecipe(421, 12, Forests: 2, Hills: 4), Rules with { PlayerExtraDice = 1 }, 0, 7, 4,
            (AiStyle.Opportunist, AiSkill.Easy)),
        Stage(StageId.FirstWall, new MapRecipe(608, 13, Forests: 3, Hills: 2, Cities: 2), Rules, 0, 8, 4,
            (AiStyle.Builder, AiSkill.Easy)),
        Stage(StageId.TwoCrowns, new MapRecipe(884, 15, Forests: 4, Hills: 2, Cities: 1), Rules with { PlayerExtraDice = 1 }, 0, 11, 7,
            (AiStyle.Aggressive, AiSkill.Easy), (AiStyle.Cautious, AiSkill.Easy)),
        Stage(StageId.HighPass, new MapRecipe(1002, 16, Forests: 3, Hills: 3, Mountains: 3), Rules, -1, 9, 5,
            (AiStyle.Cautious, AiSkill.Normal)),
        Stage(StageId.IronRing, new MapRecipe(1248, 18, Forests: 3, Hills: 3, Mountains: 1, Cities: 5, MaxWallLevel: 2), Rules, 0, 12, 8,
            (AiStyle.Builder, AiSkill.Normal), (AiStyle.Opportunist, AiSkill.Easy)),
        Stage(StageId.BrokenCoast, new MapRecipe(1434, 20, Forests: 4, Hills: 3, Mountains: 2, Cities: 2, MaxWallLevel: 2), Rules with { PlayerExtraDice = 2 }, 0, 14, 8,
            (AiStyle.Aggressive, AiSkill.Normal), (AiStyle.Opportunist, AiSkill.Normal), (AiStyle.Cautious, AiSkill.Easy)),
        Stage(StageId.StoneCrown, new MapRecipe(1661, 22, Forests: 4, Hills: 4, Mountains: 2, Cities: 6, MaxWallLevel: 3), Rules, 0, 16, 10,
            (AiStyle.Builder, AiSkill.Hard), (AiStyle.Cautious, AiSkill.Normal)),
        Stage(StageId.HighRollersThrone, new MapRecipe(1815, 26, Forests: 5, Hills: 5, Mountains: 3, Cities: 5, MaxWallLevel: 3), Rules, 0, 20, 12,
            (AiStyle.Aggressive, AiSkill.Hard), (AiStyle.Opportunist, AiSkill.Hard), (AiStyle.Builder, AiSkill.Hard)),
    };

    /// <summary>All stars of the campaign.</summary>
    public static int MaxStars => All.Count * StarsPerStage;

    /// <summary>Finds a stage.</summary>
    /// <param name="id">Which stage.</param>
    public static StageDefinition Get(StageId id) => All.First(stage => stage.Id == id);

    /// <summary>The stage after another, or null after the last.</summary>
    /// <param name="id">Which stage.</param>
    public static StageId? Next(StageId id) => Enum.IsDefined(id + 1) ? id + 1 : null;

    private static StageDefinition Stage(StageId id, MapRecipe map, ConquestRules rules, int playerShare, int twoStars, int threeStars, params (AiStyle Style, AiSkill Skill)[] rivals) =>
        new(id, new MatchSetup(map, rules, rivals.Select(rival => AiProfile.Create(rival.Style, rival.Skill)).ToArray(), playerShare), twoStars, threeStars);
}
