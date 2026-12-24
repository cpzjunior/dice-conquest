using System;
using System.Collections.Generic;
using System.Linq;
using DiceConquest.Core.Ai;
using DiceConquest.Core.Events;
using DiceConquest.Core.Match;

namespace DiceConquest.Core.Simulation;

/// <summary>Summary of many simulated matches.</summary>
/// <param name="Runs">Matches played.</param>
/// <param name="Wins">Matches won by the simulated human.</param>
/// <param name="Unfinished">Matches stopped by the safety limit; must be zero.</param>
/// <param name="WinRounds">Rounds of each victory, sorted.</param>
/// <param name="LongestRounds">Rounds of the longest match.</param>
/// <param name="AverageDice">Average dice per territory at the end of the matches.</param>
public sealed record BalanceReport(int Runs, int Wins, int Unfinished, IReadOnlyList<int> WinRounds, int LongestRounds, double AverageDice)
{
    /// <summary>Victories, from 0 to 1.</summary>
    public double WinRate => Wins / (double)Runs;

    /// <summary>Rounds within which a share of the victories happened.</summary>
    /// <param name="share">From 0 to 1; 0.5 is the median.</param>
    public int WinRoundsAt(double share) => WinRounds.Count == 0 ? 0 : WinRounds[(int)((WinRounds.Count - 1) * share)];
}

/// <summary>
/// Plays whole matches without a window, with a computer in the human's chair. Hundreds of
/// matches take seconds, which turns "is this stage fair?" into a measurement.
/// </summary>
public static class BalanceSimulator
{
    /// <summary>
    /// Safety limit of the simulation. The game has no round limit, so a match that gets here
    /// reveals a stalemate in the rules.
    /// </summary>
    public const int RoundLimit = 400;

    /// <summary>Plays a setup many times.</summary>
    /// <param name="setup">What to play.</param>
    /// <param name="human">Profile that replaces the human player.</param>
    /// <param name="runs">How many matches.</param>
    /// <param name="playToTheEnd">True to continue after the human is out, until someone owns the map.</param>
    public static BalanceReport Measure(MatchSetup setup, AiProfile human, int runs, bool playToTheEnd = false)
    {
        var rounds = new List<int>();
        var unfinished = 0;
        var longest = 0;
        var dice = 0d;
        for (var seed = 0; seed < runs; seed++)
        {
            var match = Play(setup, human, seed, playToTheEnd);
            longest = Math.Max(longest, match.Round);
            dice += Enumerable.Range(0, match.Map.Territories.Count).Average(match.DiceIn);
            if (!match.IsOver)
            {
                unfinished++;
            }
            else if (match.Winner == ConquestMatch.Human)
            {
                rounds.Add(match.Round);
            }
        }

        rounds.Sort();
        return new BalanceReport(runs, rounds.Count, unfinished, rounds, longest, dice / runs);
    }

    /// <summary>Plays one match and returns it finished (or stopped by the limit).</summary>
    /// <param name="setup">What to play.</param>
    /// <param name="human">Profile that replaces the human player.</param>
    /// <param name="seed">Seed of the rolls and of the mistakes.</param>
    /// <param name="playToTheEnd">True to continue after the human is out.</param>
    public static ConquestMatch Play(MatchSetup setup, AiProfile human, int seed, bool playToTheEnd = false)
    {
        var match = setup.Create(seed, new EventBus(), endsWhenHumanIsOut: !playToTheEnd);
        var players = setup.Rivals.Prepend(human)
            .Select((profile, index) => new AiPlayer(profile, new Random(seed * 31 + index)))
            .ToArray();
        match.Start();
        while (!match.IsOver && match.Round <= RoundLimit)
        {
            var command = players[match.CurrentPlayer].Decide(match);
            if (!match.Execute(command))
            {
                throw new InvalidOperationException($"The computer chose an invalid command: {command}.");
            }
        }

        return match;
    }
}
