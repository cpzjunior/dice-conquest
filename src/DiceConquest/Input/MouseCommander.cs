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

    /// <summary>Forgets the selection.</summary>
    public void Clear() => Selected = None;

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
            return isOwn ? new PlaceDie(territory) : null;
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
    public void FollowBattle(ConquestMatch match, int target) =>
        Selected = match.OwnerOf(target) == match.CurrentPlayer && match.DiceIn(target) > 1 ? target : None;
}
