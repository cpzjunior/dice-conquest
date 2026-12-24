using System;
using System.Collections.Generic;
using System.Linq;

namespace DiceConquest.Core.Stages;

/// <summary>The best a player has done on one stage.</summary>
public sealed class StageRecord
{
    /// <summary>Most stars earned in a victory (0 to 3).</summary>
    public int Stars { get; set; }

    /// <summary>Fewest rounds of a victory; 0 if never won.</summary>
    public int BestRounds { get; set; }

    /// <summary>Victories.</summary>
    public int Wins { get; set; }

    /// <summary>Matches finished.</summary>
    public int Attempts { get; set; }
}

/// <summary>What a finished match changed in the campaign.</summary>
/// <param name="Stars">Stars of this match.</param>
/// <param name="NewBest">True if it beat the previous best number of rounds.</param>
/// <param name="Unlocked">Stage opened by this victory, if any.</param>
public sealed record CampaignUpdate(int Stars, bool NewBest, StageId? Unlocked);

/// <summary>
/// The campaign progress, saved as JSON. Winning a stage opens the next one; stars are only
/// for pride, so nobody has to repeat a stage to see the end.
/// </summary>
public sealed class CampaignProgress
{
    /// <summary>Records per stage; a missing entry means never played.</summary>
    public Dictionary<StageId, StageRecord> Records { get; set; } = new();

    /// <summary>Sum of the best stars of every stage.</summary>
    public int TotalStars => Records.Values.Sum(record => record.Stars);

    /// <summary>Record of a stage (an empty one if never played).</summary>
    /// <param name="stage">Which stage.</param>
    public StageRecord RecordOf(StageId stage) => Records.TryGetValue(stage, out var record) ? record : new StageRecord();

    /// <summary>True if the stage can be played: the first one, or after winning the previous one.</summary>
    /// <param name="stage">Which stage.</param>
    public bool IsUnlocked(StageId stage) => stage == 0 || RecordOf(stage - 1).Wins > 0;

    /// <summary>Stores the result of a match and reports what changed.</summary>
    /// <param name="stage">Stage played.</param>
    /// <param name="won">True if the player conquered the map.</param>
    /// <param name="rounds">Rounds played.</param>
    public CampaignUpdate Record(StageId stage, bool won, int rounds)
    {
        if (!Records.TryGetValue(stage, out var record))
        {
            Records[stage] = record = new StageRecord();
        }

        record.Attempts++;
        if (!won)
        {
            return new CampaignUpdate(0, false, null);
        }

        var stars = StageCatalog.Get(stage).StarsFor(rounds);
        var newBest = record.Wins > 0 && rounds < record.BestRounds;
        var unlocked = record.Wins == 0 ? StageCatalog.Next(stage) : null;
        record.Wins++;
        record.Stars = Math.Max(record.Stars, stars);
        record.BestRounds = record.BestRounds == 0 ? rounds : Math.Min(record.BestRounds, rounds);
        return new CampaignUpdate(stars, newBest, unlocked);
    }

    /// <summary>Fixes values that may have been hand-edited or saved by an older version.</summary>
    public void Sanitize()
    {
        Records = (Records ?? new Dictionary<StageId, StageRecord>())
            .Where(pair => Enum.IsDefined(pair.Key) && pair.Value is not null)
            .ToDictionary(pair => pair.Key, pair => pair.Value);

        foreach (var record in Records.Values)
        {
            record.Stars = Math.Clamp(record.Stars, 0, StageCatalog.StarsPerStage);
            record.BestRounds = Math.Max(0, record.BestRounds);
            record.Wins = Math.Max(0, record.Wins);
            record.Attempts = Math.Max(record.Wins, record.Attempts);
        }
    }
}
