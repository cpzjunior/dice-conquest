using System;
using System.Collections.Generic;
using System.Linq;
using DiceConquest.Core.Ai;
using DiceConquest.Core.Map;
using DiceConquest.Core.Match;

namespace DiceConquest.Settings;

/// <summary>Size of a quick play map.</summary>
public enum MapSize
{
    /// <summary>12 territories.</summary>
    Small,

    /// <summary>18 territories.</summary>
    Medium,

    /// <summary>26 territories.</summary>
    Large,
}

/// <summary>Choices of the quick play screen, remembered between sessions.</summary>
public sealed class QuickPlaySettings
{
    /// <summary>Most rivals.</summary>
    public const int MaxRivals = 3;

    /// <summary>Highest map number.</summary>
    public const int MaxMapNumber = 9999;

    /// <summary>Map size.</summary>
    public MapSize Size { get; set; } = MapSize.Medium;

    /// <summary>How many computer players.</summary>
    public int Rivals { get; set; } = 1;

    /// <summary>How well they play.</summary>
    public AiSkill Skill { get; set; } = AiSkill.Easy;

    /// <summary>Seed of the map: the same number always gives the same map.</summary>
    public int MapNumber { get; set; } = 1;

    /// <summary>Turns the choices into a match.</summary>
    public MatchSetup ToSetup()
    {
        var territories = Size switch
        {
            MapSize.Small => 12,
            MapSize.Large => 26,
            _ => 18,
        };
        var recipe = new MapRecipe(
            MapNumber,
            territories,
            Forests: territories / 5,
            Hills: territories / 6,
            Mountains: territories / 10,
            Cities: territories / 6,
            MaxWallLevel: Size == MapSize.Small ? 2 : 3);

        // The map number also picks the personalities, so replaying a number is the same challenge.
        var styles = Enum.GetValues<AiStyle>();
        new Random(MapNumber).Shuffle(styles);
        IReadOnlyList<AiProfile> rivals = styles.Take(Rivals).Select(style => AiProfile.Create(style, Skill)).ToArray();
        return new MatchSetup(recipe, new ConquestRules(), rivals);
    }

    /// <summary>Brings every value back into its valid range.</summary>
    public void Sanitize()
    {
        Size = Enum.IsDefined(Size) ? Size : MapSize.Medium;
        Skill = Enum.IsDefined(Skill) ? Skill : AiSkill.Easy;
        Rivals = Math.Clamp(Rivals, 1, MaxRivals);
        MapNumber = Math.Clamp(MapNumber, 1, MaxMapNumber);
    }
}
