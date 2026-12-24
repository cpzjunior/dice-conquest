using System.Collections.Generic;

namespace DiceConquest.Core.Ai;

/// <summary>Personality of a computer player.</summary>
public enum AiStyle
{
    /// <summary>Only attacks with good odds and guards its borders.</summary>
    Cautious,

    /// <summary>Attacks often, even with poor odds.</summary>
    Aggressive,

    /// <summary>Looks for the weakest neighbor and the last territories of a dying rival.</summary>
    Opportunist,

    /// <summary>Loves cities: takes them, fills them and waits behind the walls.</summary>
    Builder,
}

/// <summary>How well a computer player plays, whatever its style.</summary>
public enum AiSkill
{
    /// <summary>Makes many mistakes and stops early.</summary>
    Novice,

    /// <summary>Some mistakes.</summary>
    Easy,

    /// <summary>A fair opponent.</summary>
    Normal,

    /// <summary>Few mistakes.</summary>
    Hard,
}

/// <summary>
/// The numbers behind a style and a skill. A new personality is a new line in
/// <see cref="Create"/>, not a new <c>if</c> in the player.
/// </summary>
/// <param name="Style">Personality, used for its name.</param>
/// <param name="MinOdds">Lowest chance of winning it accepts.</param>
/// <param name="Offense">Weight of attack chances when placing dice.</param>
/// <param name="Defense">Weight of threatened borders when placing dice.</param>
/// <param name="CityLove">Extra value of cities.</param>
/// <param name="Predator">Extra value of players with few territories left.</param>
/// <param name="Noise">Random error added to every evaluation: the source of its mistakes.</param>
/// <param name="AttacksPerTurn">Most attacks in one turn.</param>
public sealed record AiProfile(
    AiStyle Style,
    double MinOdds,
    double Offense,
    double Defense,
    double CityLove,
    double Predator,
    double Noise,
    int AttacksPerTurn)
{
    private static readonly IReadOnlyDictionary<AiStyle, AiProfile> Styles = new Dictionary<AiStyle, AiProfile>
    {
        [AiStyle.Cautious] = new(AiStyle.Cautious, 0.68, 0.7, 0.9, 0.05, 0.1, 0, 99),
        [AiStyle.Aggressive] = new(AiStyle.Aggressive, 0.46, 1.2, 0.2, 0.05, 0.1, 0, 99),
        [AiStyle.Opportunist] = new(AiStyle.Opportunist, 0.58, 1.0, 0.4, 0.1, 0.45, 0, 99),
        [AiStyle.Builder] = new(AiStyle.Builder, 0.6, 0.8, 0.7, 0.4, 0.1, 0, 99),
    };

    /// <summary>Combines a personality and a level.</summary>
    /// <param name="style">Personality.</param>
    /// <param name="skill">Level.</param>
    public static AiProfile Create(AiStyle style, AiSkill skill)
    {
        var profile = Styles[style];
        return skill switch
        {
            AiSkill.Novice => profile with { Noise = 0.9, AttacksPerTurn = 1, MinOdds = profile.MinOdds + 0.12 },
            AiSkill.Easy => profile with { Noise = 0.5, AttacksPerTurn = 2 },
            AiSkill.Normal => profile with { Noise = 0.22, AttacksPerTurn = 4 },
            _ => profile with { Noise = 0.04 },
        };
    }
}
