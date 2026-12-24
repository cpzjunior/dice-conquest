using System.Collections.Generic;
using System.Linq;

namespace DiceConquest.Core.Battle;

/// <summary>Everything that happened in one attack, enough to draw it and to test it.</summary>
/// <param name="From">Attacking territory.</param>
/// <param name="To">Attacked territory.</param>
/// <param name="Attacker">Player who attacked.</param>
/// <param name="Defender">Player who owned the target before the battle.</param>
/// <param name="AttackRolls">Faces rolled by the attacker.</param>
/// <param name="DefenseRolls">Faces rolled by the defender.</param>
/// <param name="DefenseBonus">Points from terrain and walls.</param>
public sealed record BattleResult(
    int From,
    int To,
    int Attacker,
    int Defender,
    IReadOnlyList<int> AttackRolls,
    IReadOnlyList<int> DefenseRolls,
    int DefenseBonus)
{
    /// <summary>Total of the attacker.</summary>
    public int AttackTotal => AttackRolls.Sum();

    /// <summary>Total of the defender, bonus included.</summary>
    public int DefenseTotal => DefenseRolls.Sum() + DefenseBonus;

    /// <summary>True if the territory was taken. A tie favors the defender.</summary>
    public bool Conquered => AttackTotal > DefenseTotal;
}
