# DC-04 Campaign and balance

Ten stages in `StageCatalog.All`, each introducing one idea; winning opens the next stage, stars (1 for winning, 2 and 3 by rounds) are never required. `CampaignProgress` keeps best stars, best rounds, wins and attempts.

`AiPlayer` scores placements (attack improvement, border threat, city love) and attacks (odds plus target value above `MinOdds`), adding noise by skill. Styles: Cautious 0.68, Aggressive 0.46, Opportunist 0.58, Builder 0.60 minimum odds. A full stack accepts odds 0.35 lower; after round 15 accepted odds drop 0.02 per round and one more attack per turn is allowed every 5 rounds.

Results: 300 matches per stage and profile, win rate and median rounds of a victory. Beginner = Cautious/Easy, average = Opportunist/Normal, expert = Opportunist/Hard.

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

All those matches ended, plus 5,400 quick play matches (longest 75 rounds). `BalanceTests` guards the first and last stages, termination and average dice below 5 per territory. The beginner's dip at HighPass is a property of the cautious profile. Debug keys: F9 wins, F10 loses.
