using System;
using System.Collections.Generic;

namespace DiceConquest.Core.Battle;

/// <summary>
/// Exact chance of winning a battle. No simulation is needed: there are few dice, so the
/// distribution of their sum can be counted.
/// </summary>
public static class BattleOdds
{
    /// <summary>Sides of a die.</summary>
    public const int Sides = 6;

    private static readonly Dictionary<(int, int, int), double> Cache = new();

    /// <summary>Chance (0 to 1) that the attacker's sum is greater than the defender's sum plus the bonus.</summary>
    /// <param name="attackers">Attacking dice.</param>
    /// <param name="defenders">Defending dice.</param>
    /// <param name="defenseBonus">Terrain and walls.</param>
    public static double AttackerWins(int attackers, int defenders, int defenseBonus)
    {
        var key = (attackers, defenders, defenseBonus);
        lock (Cache)
        {
            if (!Cache.TryGetValue(key, out var odds))
            {
                Cache[key] = odds = Calculate(attackers, defenders, defenseBonus);
            }

            return odds;
        }
    }

    /// <summary>Probability of each sum of some dice; the index is the sum.</summary>
    /// <param name="dice">How many dice.</param>
    public static double[] SumDistribution(int dice)
    {
        var distribution = new[] { 1d };
        for (var i = 0; i < dice; i++)
        {
            // Adding a die: every old sum spreads evenly over the six next ones.
            var next = new double[distribution.Length + Sides];
            for (var sum = 0; sum < distribution.Length; sum++)
            {
                for (var face = 1; face <= Sides; face++)
                {
                    next[sum + face] += distribution[sum] / Sides;
                }
            }

            distribution = next;
        }

        return distribution;
    }

    private static double Calculate(int attackers, int defenders, int defenseBonus)
    {
        var attack = SumDistribution(attackers);
        var defense = SumDistribution(defenders);
        var odds = 0d;
        for (var a = 0; a < attack.Length; a++)
        {
            for (var d = 0; d < defense.Length && d + defenseBonus < a; d++)
            {
                odds += attack[a] * defense[d];
            }
        }

        return Math.Clamp(odds, 0d, 1d);
    }
}
