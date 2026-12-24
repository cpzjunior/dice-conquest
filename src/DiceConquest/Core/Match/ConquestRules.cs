using System;
using DiceConquest.Core.Map;

namespace DiceConquest.Core.Match;

/// <summary>
/// Numbers of the game. They are deliberately small: there are no reinforcement cards or
/// growing bonuses, and both the reinforcements and the garrisons have a ceiling, so a match
/// is decided by where the dice are and not by who piled up more of them.
/// </summary>
public sealed record ConquestRules
{
    /// <summary>Most dice in an open territory.</summary>
    public int MaxDice { get; init; } = 6;

    /// <summary>
    /// Most dice in a fortified city. It must be below <see cref="MaxDice"/>: attacking a city
    /// takes more dice than it holds, so a full city would otherwise be impossible to conquer.
    /// </summary>
    public int CityMaxDice { get; init; } = 4;

    /// <summary>Territories that give one reinforcement die.</summary>
    public int TerritoriesPerReinforcement { get; init; } = 2;

    /// <summary>
    /// Fewest reinforcements per turn. With 2, a player with a single territory received as much
    /// as one with five, and simulated matches dragged on for dozens of rounds.
    /// </summary>
    public int MinReinforcements { get; init; } = 1;

    /// <summary>Most reinforcements per turn, no matter how large the domain.</summary>
    public int MaxReinforcements { get; init; } = 5;

    /// <summary>Defense points of each wall level.</summary>
    public int WallBonus { get; init; } = 2;

    /// <summary>Average dice per territory when the match starts.</summary>
    public int StartingDice { get; init; } = 2;

    /// <summary>Extra dice for the human player at the start (gentle early stages).</summary>
    public int PlayerExtraDice { get; init; }

    /// <summary>Most dice a territory can hold.</summary>
    /// <param name="territory">Which territory.</param>
    public int Capacity(Territory territory) => territory.IsCity ? CityMaxDice : MaxDice;

    /// <summary>Points added to the defender's sum.</summary>
    /// <param name="territory">Attacked territory.</param>
    public int DefenseBonus(Territory territory) =>
        TerrainInfo.DefenseBonus(territory.Terrain) + territory.WallLevel * WallBonus;

    /// <summary>Reinforcements for a number of territories.</summary>
    /// <param name="territories">Territories owned.</param>
    public int Reinforcements(int territories) =>
        Math.Clamp(territories / TerritoriesPerReinforcement, MinReinforcements, MaxReinforcements);
}
