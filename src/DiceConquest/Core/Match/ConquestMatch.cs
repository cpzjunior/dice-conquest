using System;
using System.Collections.Generic;
using System.Linq;
using DiceConquest.Core.Battle;
using DiceConquest.Core.Events;
using DiceConquest.Core.Map;

namespace DiceConquest.Core.Match;

/// <summary>The two halves of a turn.</summary>
public enum TurnPhase
{
    /// <summary>Placing the new dice.</summary>
    Reinforce,

    /// <summary>Attacking neighbors.</summary>
    Attack,
}

/// <summary>Why an attack is allowed or not. The interface turns each value into a help text.</summary>
public enum AttackCheck
{
    /// <summary>The attack is valid.</summary>
    Allowed,

    /// <summary>The origin is not the current player's, or the target is.</summary>
    WrongOwner,

    /// <summary>The territories do not touch.</summary>
    NotAdjacent,

    /// <summary>One die must stay behind, so attacking takes at least two.</summary>
    TooFewDice,

    /// <summary>A fortified city only falls to more dice than it holds.</summary>
    WallsNeedMoreDice,
}

/// <summary>
/// A match: who owns each territory, how many dice are there and whose turn it is. This class
/// is the only place where the rules are applied; everything else asks or sends commands.
/// </summary>
public sealed class ConquestMatch
{
    /// <summary>The human player always has number 0 and plays first.</summary>
    public const int Human = 0;

    private readonly int[] _owners;
    private readonly int[] _dice;
    private readonly int[] _placed;
    private readonly Random _random;
    private readonly IEventBus _events;

    /// <summary>Starts a match from a given position.</summary>
    /// <param name="map">The board.</param>
    /// <param name="rules">Numbers of the game.</param>
    /// <param name="owners">Owner of each territory.</param>
    /// <param name="dice">Dice in each territory.</param>
    /// <param name="random">Source of every roll; seed it to replay a match.</param>
    /// <param name="events">Where the match reports what happens.</param>
    public ConquestMatch(WorldMap map, ConquestRules rules, IReadOnlyList<int> owners, IReadOnlyList<int> dice, Random random, IEventBus events)
    {
        if (owners.Count != map.Territories.Count || dice.Count != map.Territories.Count)
        {
            throw new ArgumentException("Every territory needs an owner and dice.");
        }

        Map = map;
        Rules = rules;
        _owners = owners.ToArray();
        _dice = dice.ToArray();
        _placed = new int[owners.Count];
        _random = random;
        _events = events;
        PlayerCount = owners.Max() + 1;
    }

    /// <summary>The board.</summary>
    public WorldMap Map { get; }

    /// <summary>Numbers of the game.</summary>
    public ConquestRules Rules { get; }

    /// <summary>Players at the start, eliminated ones included.</summary>
    public int PlayerCount { get; }

    /// <summary>Whose turn it is.</summary>
    public int CurrentPlayer { get; private set; }

    /// <summary>Which half of the turn.</summary>
    public TurnPhase Phase { get; private set; }

    /// <summary>Reinforcement dice still to place.</summary>
    public int Reserve { get; private set; }

    /// <summary>Round number, from 1. A round is one turn of every player.</summary>
    public int Round { get; private set; } = 1;

    /// <summary>True once the match is decided.</summary>
    public bool IsOver { get; private set; }

    /// <summary>Owner of the whole map, or null. When the human player is eliminated there is no winner yet.</summary>
    public int? Winner { get; private set; }

    /// <summary>
    /// True (default) to stop when the human player is out. Simulations between computers turn
    /// it off to play until someone owns the map.
    /// </summary>
    public bool EndsWhenHumanIsOut { get; init; } = true;

    /// <summary>Gives the first player the reinforcements. Call it once, after subscribing to the events.</summary>
    public void Start() => StartTurn();

    /// <summary>Owner of a territory.</summary>
    /// <param name="territory">Territory id.</param>
    public int OwnerOf(int territory) => _owners[territory];

    /// <summary>Dice in a territory.</summary>
    /// <param name="territory">Territory id.</param>
    public int DiceIn(int territory) => _dice[territory];

    /// <summary>Dice placed in a territory this turn.</summary>
    /// <param name="territory">Territory id.</param>
    public int PlacedIn(int territory) => _placed[territory];

    /// <summary>Ids of the territories of a player.</summary>
    /// <param name="player">Player number.</param>
    public IEnumerable<int> TerritoriesOf(int player) => Enumerable.Range(0, _owners.Length).Where(id => _owners[id] == player);

    /// <summary>How many territories a player owns.</summary>
    /// <param name="player">Player number.</param>
    public int CountTerritories(int player) => _owners.Count(owner => owner == player);

    /// <summary>All dice of a player on the map.</summary>
    /// <param name="player">Player number.</param>
    public int CountDice(int player) => TerritoriesOf(player).Sum(id => _dice[id]);

    /// <summary>True if the player still owns something.</summary>
    /// <param name="player">Player number.</param>
    public bool IsAlive(int player) => _owners.Contains(player);

    /// <summary>True if the current player can put a die there.</summary>
    /// <param name="territory">Territory id.</param>
    public bool CanPlace(int territory) =>
        !IsOver && Phase == TurnPhase.Reinforce && Reserve > 0
        && _owners[territory] == CurrentPlayer && _dice[territory] < Rules.Capacity(Map.Territories[territory]);

    /// <summary>Checks an attack of the current player without making it.</summary>
    /// <param name="from">Attacking territory.</param>
    /// <param name="to">Attacked territory.</param>
    public AttackCheck CheckAttack(int from, int to)
    {
        if (_owners[from] != CurrentPlayer || _owners[to] == CurrentPlayer)
        {
            return AttackCheck.WrongOwner;
        }

        if (!Map.AreAdjacent(from, to))
        {
            return AttackCheck.NotAdjacent;
        }

        if (_dice[from] < 2)
        {
            return AttackCheck.TooFewDice;
        }

        return Map.Territories[to].IsCity && _dice[from] <= _dice[to] ? AttackCheck.WallsNeedMoreDice : AttackCheck.Allowed;
    }

    /// <summary>Chance of the attacker, from 0 to 1, with the dice there now.</summary>
    /// <param name="from">Attacking territory.</param>
    /// <param name="to">Attacked territory.</param>
    /// <param name="extraDice">Extra attacking dice, to answer "what if I reinforce?".</param>
    public double Odds(int from, int to, int extraDice = 0) =>
        BattleOdds.AttackerWins(_dice[from] + extraDice, _dice[to], Rules.DefenseBonus(Map.Territories[to]));

    /// <summary>Runs a command of the current player. Invalid commands change nothing.</summary>
    /// <param name="command">What to do.</param>
    /// <returns>True if the command was valid.</returns>
    public bool Execute(TurnCommand command)
    {
        if (IsOver)
        {
            return false;
        }

        switch (command)
        {
            case PlaceDie place when CanPlace(place.Territory):
                Reserve--;
                _dice[place.Territory]++;
                _placed[place.Territory]++;
                _events.Publish(new DiePlaced(CurrentPlayer, place.Territory, _dice[place.Territory]));
                return true;

            case TakeBackDie back when Phase == TurnPhase.Reinforce && _placed[back.Territory] > 0:
                Reserve++;
                _dice[back.Territory]--;
                _placed[back.Territory]--;
                return true;

            case BeginAttacks when Phase == TurnPhase.Reinforce:
                // Unused dice are lost on purpose: a saved reserve would grow without limit.
                Reserve = 0;
                Array.Clear(_placed);
                Phase = TurnPhase.Attack;
                return true;

            case Attack attack when Phase == TurnPhase.Attack && CheckAttack(attack.From, attack.To) == AttackCheck.Allowed:
                Resolve(attack);
                return true;

            case EndTurn when Phase == TurnPhase.Attack:
                PassTurn();
                return true;

            default:
                return false;
        }
    }

    /// <summary>Debug only: gives the whole map to a player through the normal ending.</summary>
    /// <param name="player">Who wins.</param>
    public void ForceWinner(int player)
    {
        if (!IsOver)
        {
            Array.Fill(_owners, player);
            CheckEnd();
        }
    }

    private void Resolve(Attack attack)
    {
        var target = Map.Territories[attack.To];
        var result = new BattleResult(
            attack.From, attack.To, CurrentPlayer, _owners[attack.To],
            Roll(_dice[attack.From]), Roll(_dice[attack.To]), Rules.DefenseBonus(target));

        if (result.Conquered)
        {
            // One die stays to hold the origin; what does not fit in a small city stays too.
            var moved = Math.Min(_dice[attack.From] - 1, Rules.Capacity(target));
            _dice[attack.From] -= moved;
            _dice[attack.To] = moved;
            _owners[attack.To] = CurrentPlayer;
        }
        else
        {
            // Even a failed attack wears the defender down, so no position holds forever.
            _dice[attack.From] = 1;
            _dice[attack.To] = Math.Max(1, _dice[attack.To] - 1);
        }

        _events.Publish(new BattleFought(result));
        if (result.Conquered && !IsAlive(result.Defender))
        {
            _events.Publish(new PlayerEliminated(result.Defender, result.Attacker));
        }

        CheckEnd();
    }

    private int[] Roll(int count)
    {
        var faces = new int[count];
        for (var i = 0; i < count; i++)
        {
            faces[i] = _random.Next(1, BattleOdds.Sides + 1);
        }

        return faces;
    }

    private void CheckEnd()
    {
        if (Array.TrueForAll(_owners, owner => owner == _owners[0]))
        {
            Winner = _owners[0];
        }
        else if (!EndsWhenHumanIsOut || IsAlive(Human))
        {
            return;
        }

        IsOver = true;
        _events.Publish(new MatchEnded(Winner == Human, Round));
    }

    private void PassTurn()
    {
        do
        {
            CurrentPlayer++;
            if (CurrentPlayer == PlayerCount)
            {
                CurrentPlayer = 0;
                Round++;
            }
        }
        while (!IsAlive(CurrentPlayer));

        StartTurn();
    }

    private void StartTurn()
    {
        Phase = TurnPhase.Reinforce;
        Reserve = Rules.Reinforcements(CountTerritories(CurrentPlayer));
        Array.Clear(_placed);
        _events.Publish(new TurnStarted(CurrentPlayer, Reserve, Round));
    }
}
