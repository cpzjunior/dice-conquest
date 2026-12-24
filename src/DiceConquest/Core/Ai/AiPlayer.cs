using System;
using System.Linq;
using DiceConquest.Core.Match;

namespace DiceConquest.Core.Ai;

/// <summary>Someone who decides the next command of the current player.</summary>
public interface IPlayerController
{
    /// <summary>Chooses the next command.</summary>
    /// <param name="match">The match; read it, never change it.</param>
    TurnCommand Decide(ConquestMatch match);
}

/// <summary>
/// The computer player: gives every option a score and takes the best. It sees exactly what a
/// person sees (owners, dice and odds) and never knows the next roll.
/// </summary>
public sealed class AiPlayer : IPlayerController
{
    /// <summary>
    /// How much the accepted odds drop when the attacking territory is full. Waiting gains
    /// nothing there, and without this two full borders would stare at each other forever.
    /// </summary>
    private const double FullStackCourage = 0.35;

    /// <summary>Round after which every computer player starts to lose its patience.</summary>
    private const int PatienceRounds = 15;

    /// <summary>
    /// How much the accepted odds drop per round after that. The game has no round limit, so
    /// two very careful players need a reason to stop waiting for each other.
    /// </summary>
    private const double ImpatiencePerRound = 0.02;

    private readonly AiProfile _profile;
    private readonly Random _random;
    private int _attacksThisTurn;

    /// <summary>Creates the player.</summary>
    /// <param name="profile">How it thinks.</param>
    /// <param name="random">Source of its mistakes.</param>
    public AiPlayer(AiProfile profile, Random random)
    {
        _profile = profile;
        _random = random;
    }

    /// <inheritdoc />
    public TurnCommand Decide(ConquestMatch match)
    {
        if (match.Phase == TurnPhase.Reinforce)
        {
            _attacksThisTurn = 0;
            return BestPlacement(match) is { } territory ? new PlaceDie(territory) : new BeginAttacks();
        }

        // Late in the match even a shy player attacks more often: one attack per turn is fewer
        // dice than the reinforcements bring, and two of them would fight forever.
        var attacks = _profile.AttacksPerTurn + LateRounds(match) / 5;
        if (_attacksThisTurn < attacks && BestAttack(match) is { } attack)
        {
            _attacksThisTurn++;
            return attack;
        }

        return new EndTurn();
    }

    /// <summary>The border territory where one more die helps most, or null if no die is useful.</summary>
    private int? BestPlacement(ConquestMatch match)
    {
        int? best = null;
        var bestScore = double.MinValue;
        foreach (var id in match.TerritoriesOf(match.CurrentPlayer).Where(match.CanPlace))
        {
            var enemies = match.Map.Territories[id].Neighbors.Where(other => match.OwnerOf(other) != match.CurrentPlayer).ToArray();
            if (enemies.Length == 0)
            {
                continue;
            }

            var chance = enemies.Max(enemy => match.Odds(id, enemy, extraDice: 1) + TargetValue(match, enemy) * 0.3);
            var threat = enemies.Where(enemy => match.DiceIn(enemy) > 1).Select(enemy => match.Odds(enemy, id)).DefaultIfEmpty(0).Max();
            var score = _profile.Offense * chance + _profile.Defense * threat + Error();
            if (match.Map.Territories[id].IsCity)
            {
                score += _profile.CityLove;
            }

            if (score > bestScore)
            {
                best = id;
                bestScore = score;
            }
        }

        return best;
    }

    /// <summary>The attack with the best mix of odds and reward, or null if none is good enough.</summary>
    private Attack? BestAttack(ConquestMatch match)
    {
        Attack? best = null;
        var bestScore = double.MinValue;
        var impatience = LateRounds(match) * ImpatiencePerRound;
        foreach (var from in match.TerritoriesOf(match.CurrentPlayer).Where(id => match.DiceIn(id) > 1))
        {
            var isFull = match.DiceIn(from) >= match.Rules.Capacity(match.Map.Territories[from]);
            foreach (var to in match.Map.Territories[from].Neighbors.Where(id => match.CheckAttack(from, id) == AttackCheck.Allowed))
            {
                // The error also blurs the odds it believes in, so weak players take bad fights.
                var odds = match.Odds(from, to) + Error() * 0.4;
                if (odds < _profile.MinOdds - impatience - (isFull ? FullStackCourage : 0))
                {
                    continue;
                }

                var score = odds + TargetValue(match, to) + Error();
                if (score > bestScore)
                {
                    best = new Attack(from, to);
                    bestScore = score;
                }
            }
        }

        return best;
    }

    /// <summary>Reward of taking a territory, besides the territory itself.</summary>
    private double TargetValue(ConquestMatch match, int territory)
    {
        var value = match.Map.Territories[territory].IsCity ? _profile.CityLove : 0;
        return value + _profile.Predator / match.CountTerritories(match.OwnerOf(territory));
    }

    private static int LateRounds(ConquestMatch match) => Math.Max(0, match.Round - PatienceRounds);

    private double Error() => (_random.NextDouble() - 0.5) * 2 * _profile.Noise;
}
