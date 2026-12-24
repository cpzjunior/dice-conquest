using DiceConquest.Core.Battle;

namespace DiceConquest.Core.Events;

/// <summary>A player's turn begins.</summary>
/// <param name="Player">Who plays.</param>
/// <param name="Reinforcements">Dice to place.</param>
/// <param name="Round">Round number, from 1.</param>
public readonly record struct TurnStarted(int Player, int Reinforcements, int Round);

/// <summary>A reinforcement die was placed.</summary>
/// <param name="Player">Who placed it.</param>
/// <param name="Territory">Where.</param>
/// <param name="Dice">Dice there now.</param>
public readonly record struct DiePlaced(int Player, int Territory, int Dice);

/// <summary>An attack was resolved.</summary>
/// <param name="Result">Rolls and outcome.</param>
public readonly record struct BattleFought(BattleResult Result);

/// <summary>A player lost the last territory.</summary>
/// <param name="Player">Who is out.</param>
/// <param name="By">Who took it.</param>
public readonly record struct PlayerEliminated(int Player, int By);

/// <summary>The match is over: someone owns the whole map, or the human player is out.</summary>
/// <param name="HumanWon">True if the human player conquered everything.</param>
/// <param name="Rounds">Rounds played.</param>
public readonly record struct MatchEnded(bool HumanWon, int Rounds);
