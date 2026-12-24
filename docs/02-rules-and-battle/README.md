| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 2. Rules and battle

Every number of this chapter lives in `Core/Match/ConquestRules.cs`.

## A turn

1. **Reinforce.** You receive 1 die for every 2 territories, never fewer than 1 or more than 5.
   Dice not placed are lost.
2. **Attack**, as often as you like, and end the turn.

You win when the whole map is yours, and lose when you have no territories. Nothing else ends a
match.

## A battle

Both sides roll all their dice. The defender adds the terrain and the walls. The attacker needs a
**greater** sum: a tie holds the position.

Example: 4 dice attack 3 dice on hills. The attacker rolls 5, 4, 2, 4 = 15. The defender rolls
6, 3, 4 = 13, plus 2 = 15. It is a tie, and the hill stands.

| Outcome | Origin | Target |
|---|---|---|
| Conquered | Keeps 1 die | Receives the rest, up to its limit |
| Repelled | Keeps 1 die | Loses 1 die, but never the last |

## The odds are counted, not guessed

With few dice, there is no need to simulate. `BattleOdds` builds the probability of each sum, one
die at a time, and adds up the cases where the attacker is ahead:

```csharp
for (var face = 1; face <= Sides; face++)
{
    next[sum + face] += distribution[sum] / Sides;
}
```

| Attack | Defense | Chance |
|---|---|---|
| 3 dice | 2 on plains | 77.9% |
| 3 dice | 3 on plains | 45.4% |
| 4 dice | 3 on plains | 74.3% |
| 4 dice | 3 on hills | 58.6% |
| 6 dice | 6 on a mountain | 27.9% |
| 6 dice | 4 in a city, level 1 | 79.5% |
| 6 dice | 4 in a city, level 3 | 53.6% |

One extra die is worth much more than one point of terrain. That is the heart of the strategy:
concentrating forces beats spreading them.

The first two images show the same attack: 3 dice against 1 in a city with level 2 walls. The +4
of the walls lowers the chance to 76%, and the attack succeeds by 10 to 7.

<table>
<tr>
<td align="center"><img src="../media/images/screenshot-20261224-194652.png" alt="The odds against a walled city"><br><sub>The odds against a walled city</sub></td>
<td align="center"><img src="../media/images/screenshot-20261224-194656.png" alt="A walled city falls"><br><sub>A walled city falls</sub></td>
<td align="center"><img src="../media/images/screenshot-20261224-194659.png" alt="Six dice against four on plains"><br><sub>Six dice against four on plains</sub></td>
</tr>
</table>

## Keeping armies small

In many conquest games the armies grow until each battle takes minutes. Here nothing escalates:

- There are no cards, no combos and no bonus that grows with time.
- Reinforcements stop at 5, even with 20 territories.
- A territory holds 6 dice and a city 4.
- Unused dice are not saved.

In 300 simulated matches per stage and player level, a territory ended with **1.4 to 2.5 dice**
on average.

## No round limit, no stalemate

A match that only ends with the whole map needs rules that cannot lock:

- **A failed attack still costs the defender 1 die**, so insisting works.
- **The city limit (4) is below the open limit (6).** Attacking a city takes more dice than it
  holds. If both limits were equal, a full city could never be attacked.
- **Every city touches open land, and the open land is connected.** Two neighboring cities cannot
  attack each other when both are full, so a city surrounded only by cities would be safe
  forever. `MapGenerator.KeepsLandOpen` forbids it.
- **At least 1 reinforcement, not 2.** With 2, a player with one territory received as much as
  one with five, and small maps took more than 200 rounds.
- **Computer players lose their patience** after round 15 ([chapter 4](../04-campaign/README.md)).

The first two came from reasoning; the others came from simulations that did not end.

## Hexagons

A square has four neighbors across its sides and four more at its corners, and every game must
decide what the corners mean. A hexagon has six equal neighbors. `HexGrid` shifts the odd rows by
half a cell, and finds the cell under the mouse by looking for the nearest center.

## Growing a map

`MapGenerator` places the first territory in the middle. Each new one starts on a free cell that
touches the land, so the map is always connected without any repair. Compact shapes are preferred,
because dice need room and players need something easy to click. If the growth gets stuck, it
starts again with the next random sequence, and the result is still a pure function of the
recipe.

Previous: [1. Architecture](../01-architecture/README.md) · Next: [3. How-to recipes](../03-how-to/README.md)
