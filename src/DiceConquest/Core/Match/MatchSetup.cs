using System;
using System.Collections.Generic;
using System.Linq;
using DiceConquest.Core.Ai;
using DiceConquest.Core.Events;
using DiceConquest.Core.Map;

namespace DiceConquest.Core.Match;

/// <summary>Everything needed to start a match, campaign or quick play.</summary>
/// <param name="Map">Recipe of the board.</param>
/// <param name="Rules">Numbers of the game.</param>
/// <param name="Rivals">The computer players, one to three.</param>
/// <param name="PlayerShare">Extra territories for the human player at the start (can be negative).</param>
public sealed record MatchSetup(MapRecipe Map, ConquestRules Rules, IReadOnlyList<AiProfile> Rivals, int PlayerShare = 0)
{
    /// <summary>Creates the match: the board and the starting position depend only on the recipe, the rolls on the seed.</summary>
    /// <param name="rollSeed">Seed of the dice.</param>
    /// <param name="events">Where the match reports what happens.</param>
    /// <param name="endsWhenHumanIsOut">See <see cref="ConquestMatch.EndsWhenHumanIsOut"/>.</param>
    public ConquestMatch Create(int rollSeed, IEventBus events, bool endsWhenHumanIsOut = true)
    {
        var map = MapGenerator.Generate(Map);
        var random = new Random(Map.Seed);
        var owners = Share(map, Rivals.Count + 1, PlayerShare, random);
        var dice = Garrison(map, owners, random);
        return new ConquestMatch(map, Rules, owners, dice, new Random(rollSeed), events) { EndsWhenHumanIsOut = endsWhenHumanIsOut };
    }

    /// <summary>
    /// Splits the map into one compact domain per player. Each starts far from the others and
    /// they take turns annexing a neighbor, so nobody is born scattered or surrounded.
    /// </summary>
    private static int[] Share(WorldMap map, int players, int playerShare, Random random)
    {
        var count = map.Territories.Count;
        var owners = Enumerable.Repeat(-1, count).ToArray();
        var capitals = new List<int> { random.Next(count) };

        // The first pick is only a reference point: the capitals are the territories farthest from it.
        capitals[0] = Farthest(map, capitals);
        while (capitals.Count < players)
        {
            capitals.Add(Farthest(map, capitals));
        }

        // The human gets a random corner: always the same one would make every map feel alike.
        var shuffled = capitals.ToArray();
        random.Shuffle(shuffled);
        for (var player = 0; player < players; player++)
        {
            owners[shuffled[player]] = player;
        }

        var quota = Quotas(count, players, playerShare);
        var sizes = Enumerable.Repeat(1, players).ToArray();
        for (var assigned = players; assigned < count; assigned++)
        {
            // Whoever is farthest behind the quota and can still grow goes next.
            var (player, territory) = Enumerable.Range(0, players)
                .OrderBy(p => sizes[p] / (float)quota[p])
                .Select(p => (Player: p, Territory: Annex(map, owners, p, map.Territories[shuffled[p]])))
                .First(option => option.Territory >= 0);
            owners[territory] = player;
            sizes[player]++;
        }

        return owners;
    }

    private static int[] Quotas(int count, int players, int playerShare)
    {
        var quota = Enumerable.Repeat(Math.Max(1, (count - playerShare) / players), players).ToArray();
        quota[ConquestMatch.Human] = Math.Max(1, quota[ConquestMatch.Human] + playerShare);
        return quota;
    }

    private static int Farthest(WorldMap map, List<int> from) => Enumerable.Range(0, map.Territories.Count)
        .OrderByDescending(id => from.Min(other => System.Numerics.Vector2.Distance(map.Territories[id].Anchor, map.Territories[other].Anchor)))
        .First();

    /// <summary>Free territory next to the domain, the closest to its capital; -1 if it is enclosed.</summary>
    private static int Annex(WorldMap map, int[] owners, int player, Territory capital) => map.Territories
        .Where(territory => owners[territory.Id] < 0 && territory.Neighbors.Any(id => owners[id] == player))
        .OrderBy(territory => System.Numerics.Vector2.Distance(territory.Anchor, capital.Anchor))
        .Select(territory => territory.Id)
        .DefaultIfEmpty(-1)
        .First();

    /// <summary>One die everywhere, then the rest at random until each player reaches the average.</summary>
    private int[] Garrison(WorldMap map, int[] owners, Random random)
    {
        var dice = Enumerable.Repeat(1, owners.Length).ToArray();
        for (var player = 0; player <= Rivals.Count; player++)
        {
            var own = Enumerable.Range(0, owners.Length).Where(id => owners[id] == player).ToArray();
            var extra = own.Length * (Rules.StartingDice - 1) + (player == ConquestMatch.Human ? Rules.PlayerExtraDice : 0);
            for (var i = 0; i < extra; i++)
            {
                var open = own.Where(id => dice[id] < Rules.Capacity(map.Territories[id])).ToArray();
                if (open.Length == 0)
                {
                    break;
                }

                dice[open[random.Next(open.Length)]]++;
            }
        }

        return dice;
    }
}
