| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 4. Campaign and balance

## Ten stages, one idea at a time

A stage is a line of data: a map recipe, rules, rivals and star goals. The order teaches the game:
dice and odds, then forests, hills, walls, two rivals, mountains, many cities, three rivals, the
highest walls and, at last, everything together.

Winning a stage opens the next one. Stars only reward speed and are never required, so nobody has
to repeat a stage to see the end.

<table>
<tr>
<td align="center"><img src="../media/images/screenshot-20261224-194637.png" alt="Campaign"><br><sub>Campaign</sub></td>
</tr>
</table>

## How the computer thinks

`AiPlayer` gives every option a score and takes the best. It knows what you know: owners, dice and
odds, never the next roll.

- **Placing a die:** how much it improves the best attack from there, plus how threatened that
  border is.
- **Attacking:** the odds, plus the value of the target, if the odds reach its minimum.

A **style** changes the weights: the cautious one demands 68% and guards its borders, the
aggressive one accepts 46%, the opportunist hunts players with few territories, and the builder
loves cities. A **skill** changes the noise added to every score and the attacks per turn. Noise
is a good way to play badly: a novice makes plausible mistakes instead of silly ones.

Two rules keep long wars moving:

- A full territory accepts much worse odds, because waiting gains nothing.
- After round 15, everybody accepts worse odds and attacks more, a little more each round.

## Balance by simulation

`BalanceSimulator` played 300 matches per stage with three computer players in the human's chair:
a beginner (cautious, easy), an average player (opportunist, normal) and an expert (opportunist,
hard). The table shows victories and, in parentheses, the median rounds of a victory.

| Stage | Territories | Beginner | Average | Expert | Rounds for 3 / 2 stars |
|---|---|---|---|---|---|
| 1. Green Valley | 9 | 100% (6) | 100% (5) | 100% (5) | 4 / 8 |
| 2. Old Forest | 10 | 99% (7) | 100% (5) | 100% (5) | 5 / 8 |
| 3. Windy Hills | 12 | 87% (8) | 99% (3) | 100% (3) | 4 / 7 |
| 4. The First Wall | 13 | 81% (9) | 99% (4) | 99% (3) | 4 / 8 |
| 5. Two Crowns | 15 | 71% (13) | 89% (7) | 93% (6) | 7 / 11 |
| 6. The High Pass | 16 | 22% (18) | 93% (5) | 97% (4) | 5 / 9 |
| 7. The Iron Ring | 18 | 30% (14) | 80% (8) | 74% (8) | 8 / 12 |
| 8. Broken Coast | 20 | 26% (22) | 62% (8) | 74% (7) | 8 / 14 |
| 9. The Stone Crown | 22 | 19% (22) | 53% (11) | 58% (9) | 10 / 16 |
| 10. The High Roller's Throne | 26 | 18% (28) | 52% (13) | 56% (11) | 12 / 20 |

How to read it:

- The first stage is really easy, and the last is close to a coin toss for a good player.
- The beginner suffers at The High Pass: a player who only accepts good odds waits too long in
  front of mountains. People tend to be less stubborn than that.
- Rolls matter. The expert is not always ahead of the average player, because both choose well
  enough and the dice do the rest.
- These are computers, not people. The table compares stages; it does not predict your result.

Every match of the table ended, and so did 5,400 quick play matches with all sizes, difficulty
levels and numbers of rivals. The longest took 75 rounds. `BalanceTests` repeats a small version
of this on every test run.

## Stages on video

> **Note:** the videos have no sound. MonoGame does not expose the mixed audio output, so the
> game's recorder (F3) captures only the picture.

<table>
<tr>
<td align="center"><a href="../media/videos/video-20261224-193528.mp4"><img src="../media/images/video-20261224-193528.png" alt="Green Valley: conquered in 2 rounds"></a><br><sub>▶ Green Valley: conquered in 2 rounds</sub></td>
<td align="center"><a href="../media/videos/video-20261224-193741.mp4"><img src="../media/images/video-20261224-193741.png" alt="The First Wall: conquered in 2 rounds"></a><br><sub>▶ The First Wall: conquered in 2 rounds</sub></td>
<td align="center"><a href="../media/videos/video-20261224-194132.mp4"><img src="../media/images/video-20261224-194132.png" alt="The Iron Ring: two rivals, 5 rounds"></a><br><sub>▶ The Iron Ring: two rivals, 5 rounds</sub></td>
</tr>
</table>

## Debug mode

In Debug builds (the default of `dotnet run`), **F9** conquers the map and **F10** loses the match,
through the normal ending. It is the quick way to visit the later stages.

Previous: [3. How-to recipes](../03-how-to/README.md) · Next: [5. Audio](../05-audio/README.md)
