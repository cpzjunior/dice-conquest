# DC-02 Rules and battle

Numbers live in `ConquestRules`: reinforcements = clamp(territories / 2, 1, 5), unused dice lost; capacity 6, city 4; wall bonus 2 per level; terrain bonus in `TerrainInfo` (0, 1, 2, 3). Victory only by owning every territory; defeat when the human owns none.

Battle: all dice of both sides, sums compared, strictly greater wins. Conquest moves dice minus 1, capped by the target's capacity, with the excess staying at the origin. A repelled attack leaves 1 die at the origin and removes 1 from the defender (minimum 1). `BattleOdds.AttackerWins(a, d, bonus)` is exact: 3v2 77.9%, 3v3 45.4%, 4v3 74.3%, 4v3+2 58.6%, 6v6+3 27.9%, 6v4+2 79.5%, 6v4+6 53.6%.

Anti-escalation: no cards, no growing bonuses, caps on reinforcements and garrisons; simulated averages at the end of matches are 1.4 to 2.5 dice per territory. Anti-deadlock invariants, all required because there is no round limit: attrition of the defender; `CityMaxDice < MaxDice`; `MapGenerator.KeepsLandOpen` (non-city land connected and adjacent to every city); minimum reinforcement 1 instead of 2 (2 gave one-territory players parity and matches of more than 200 rounds); AI impatience after round 15.

`HexGrid`: pointy-top, odd rows shifted, side k between corners k and k+1. `MapGenerator` grows compact regions next to existing land and retries with derived seeds; output is a pure function of `MapRecipe`.
