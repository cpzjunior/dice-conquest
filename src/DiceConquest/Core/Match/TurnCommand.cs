namespace DiceConquest.Core.Match;

/// <summary>
/// A decision of a player. The mouse and the AI produce the same commands and
/// <see cref="ConquestMatch.Execute"/> checks them all, so the AI cannot cheat.
/// </summary>
public abstract record TurnCommand;

/// <summary>Puts one reinforcement die in an own territory.</summary>
/// <param name="Territory">Where.</param>
public sealed record PlaceDie(int Territory) : TurnCommand;

/// <summary>Takes back a die placed this turn, before the attacks begin.</summary>
/// <param name="Territory">From where.</param>
public sealed record TakeBackDie(int Territory) : TurnCommand;

/// <summary>Ends the reinforcements; dice not placed are lost.</summary>
public sealed record BeginAttacks : TurnCommand;

/// <summary>Attacks a neighbor.</summary>
/// <param name="From">Own territory.</param>
/// <param name="To">Enemy territory.</param>
public sealed record Attack(int From, int To) : TurnCommand;

/// <summary>Passes the turn to the next player.</summary>
public sealed record EndTurn : TurnCommand;
