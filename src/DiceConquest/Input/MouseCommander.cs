using System.Collections.Generic;
using DiceConquest.Core.Match;

namespace DiceConquest.Input;

/// <summary>
/// Turns clicks on territories into commands. It remembers the attacking territory, which is
/// not a rule of the game but only half of a decision: "attack" needs two clicks.
/// </summary>
public sealed class MouseCommander
{
    /// <summary>No territory.</summary>
    public const int None = -1;

    /// <summary>Territory chosen to attack, or <see cref="None"/>.</summary>
    public int Selected { get; private set; } = None;

    /// <summary>With a finger, the target whose odds are on the screen, or -1. Another tap attacks it.</summary>
    public int Aimed { get; private set; } = None;

    private readonly List<int> _placements = new();

    /// <summary>Forgets the selection.</summary>
    public void Clear() => Selected = Aimed = None;

    /// <summary>Left click on a territory.</summary>
    /// <param name="match">Current match, on the human player's turn.</param>
    /// <param name="territory">Clicked territory, or <see cref="None"/> for the sea.</param>
    /// <returns>The command to run, or null if the click only changed the selection.</returns>
    public TurnCommand? Click(ConquestMatch match, int territory)
    {
        if (territory < 0)
        {
            Clear();
            return null;
        }

        var isOwn = match.OwnerOf(territory) == match.CurrentPlayer;
        if (match.Phase == TurnPhase.Reinforce && match.Reserve > 0)
        {
            if (!isOwn)
            {
                return null;
            }

            if (match.CanPlace(territory))
            {
                _placements.Add(territory);
            }

            return new PlaceDie(territory);
        }

        if (isOwn)
        {
            Selected = territory != Selected && match.DiceIn(territory) > 1 ? territory : None;

            // With every die placed, choosing an attacker is a clear sign that placing is over.
            return Selected != None && match.Phase == TurnPhase.Reinforce ? new BeginAttacks() : null;
        }

        return Selected != None && match.Phase == TurnPhase.Attack && match.CheckAttack(Selected, territory) == AttackCheck.Allowed
            ? new Attack(Selected, territory)
            : null;
    }

    /// <summary>Right click: takes a die back while placing, or cancels the selection.</summary>
    /// <param name="match">Current match, on the human player's turn.</param>
    /// <param name="territory">Clicked territory, or <see cref="None"/>.</param>
    public TurnCommand? RightClick(ConquestMatch match, int territory)
    {
        Clear();
        return territory >= 0 && match.Phase == TurnPhase.Reinforce && match.PlacedIn(territory) > 0 ? new TakeBackDie(territory) : null;
    }

    /// <summary>After a battle, keeps the winning dice selected so an advance takes one click per step.</summary>
    /// <param name="match">Current match.</param>
    /// <param name="target">Territory that was attacked.</param>
    public void FollowBattle(ConquestMatch match, int target)
    {
        Aimed = None;
        Selected = match.OwnerOf(target) == match.CurrentPlayer && match.DiceIn(target) > 1 ? target : None;
    }

    /// <summary>
    /// A tap on the map. A finger cannot hover to read the odds, so the first tap on a rival
    /// shows them and the second one attacks. Everything else works like a click.
    /// </summary>
    /// <param name="match">The match.</param>
    /// <param name="territory">Tapped territory, or a negative number for the sea.</param>
    public TurnCommand? Tap(ConquestMatch match, int territory)
    {
        var isTarget = territory >= 0 && Selected != None && match.OwnerOf(territory) != match.CurrentPlayer;
        if (isTarget && territory != Aimed)
        {
            Aimed = territory;
            return null;
        }

        Aimed = None;
        return Click(match, territory);
    }

    /// <summary>Forgets the dice placed in the previous turn.</summary>
    public void StartTurn()
    {
        Clear();
        _placements.Clear();
    }

    /// <summary>True if there is a die to take back.</summary>
    /// <param name="match">The match.</param>
    public bool CanUndo(ConquestMatch match) =>
        match.Phase == TurnPhase.Reinforce && _placements.Exists(territory => match.PlacedIn(territory) > 0);

    /// <summary>Takes back the last die that is still where the player put it (the finger's right click).</summary>
    /// <param name="match">The match.</param>
    public TurnCommand? Undo(ConquestMatch match)
    {
        Clear();
        while (match.Phase == TurnPhase.Reinforce && _placements.Count > 0)
        {
            var territory = _placements[^1];
            _placements.RemoveAt(_placements.Count - 1);
            if (match.PlacedIn(territory) > 0)
            {
                return new TakeBackDie(territory);
            }
        }

        return null;
    }
}
