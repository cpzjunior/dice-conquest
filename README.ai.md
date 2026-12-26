# AI Index

Machine-oriented semantic index for retrieval agents.

## About the Project

Dice Conquest is a single-player, turn-based territory conquest game resolved with dice sums, written in C# with MonoGame (DesktopGL, .NET 10) and played with the mouse. It is a didactic game built with the skill create-didactic-monogame (https://github.com/cpzjunior/skills/tree/main/game-development/create-didactic-monogame): code is fully documented and docs explain decisions.

It implements the concept "Dice Conquest: The High Roller's War": https://github.com/cpzjunior/project-ideas/tree/main/game-concepts/beginner/dice-conquest-the-high-rollers-war

## Project Facts

* Build and run: `dotnet run --project src/DiceConquest`. Tests: `dotnet test`. Solution: `DiceConquest.sln` (game in `src/DiceConquest`, xUnit in `tests/DiceConquest.Tests`).
* Build rules (`Directory.Build.props`): net10.0, nullable, implicit usings off, warnings as errors; the game generates XML documentation, so every public member needs `/// <summary>` (CS1591).
* Layer rule: `Core/` is pure C# (System.Numerics) and never references MonoGame.
* Victory: owning the whole map, always. No round limit, no percentage goal. The match also ends when the human (player 0) has no territories.
* Turn (`Core/Match/ConquestMatch.cs`): `TurnPhase.Reinforce` then `TurnPhase.Attack`. All decisions are `TurnCommand` records (PlaceDie, TakeBackDie, BeginAttacks, Attack, EndTurn) validated by `ConquestMatch.Execute`, for mouse and AI alike.
* Numbers (`Core/Match/ConquestRules.cs`): 1 reinforcement per 2 territories clamped to 1..5; unused dice are lost; capacity 6, city 4; average 2 starting dice per territory. There are deliberately no cards, no connected-group bonus and no growing reinforcements: troop counts must not escalate.
* Battle: both sides roll all dice; attacker wins if sum > defender sum + bonus (tie defends). Bonus: forest 1, hills 2, mountain 3, wall 2 per level (1..3); cities are always on plains. Attacking needs 2+ dice, and strictly more dice than a city holds. Win: dice minus 1 move in (capped by capacity). Loss: origin keeps 1, defender loses 1 (minimum 1).
* Odds are exact (`Core/Battle/BattleOdds.cs`, sum distributions by convolution, cached).
* Map (`Core/Map`): 36x18 pointy-top hex grid, odd rows shifted; `MapGenerator` is a pure function of `MapRecipe`. Invariants: map connected; non-city land connected; every city touches non-city land (otherwise a full city would be impossible to attack). Changing the generator changes every campaign map, so balance must be measured again.
* AI (`Core/Ai`): `AiProfile` = style (Cautious, Aggressive, Opportunist, Builder) x skill (Novice, Easy, Normal, Hard); `AiPlayer` scores options with noise; it lowers its standards when a stack is full and after round 15, which prevents endless AI wars.
* Campaign (`Core/Stages`): 10 stages; winning opens the next; stars by rounds. Balance results in `docs/04-campaign`; `BalanceTests` guards the curve; `BalanceSimulator.RoundLimit` is only a simulation safety stop.
* Input: matches are mouse only (`Input/MouseCommander.cs`); menus (`UI/Menu.cs`) accept mouse and keyboard (WASD or arrows, Enter or Space); no key is required. Shortcuts: Esc, F2 (PNG), F3 (MP4, needs ffmpeg on the PATH), Debug F9/F10 (win/lose). No gamepad.
* Rendering: 1280x720 virtual screen with letterboxing; `Rendering/MapLayout.cs` is the only map/screen conversion; `MapArt` caches triangles and refreshes them when an owner changes.
* Texts: table in `scripts/generate-texts.cs` generates `src/DiceConquest/Content/Lang/{en,pt-BR,es,it,de}.json`; Latin-1 only; tests check keys, placeholders and fit. Icon: `scripts/make-icon.cs`.
* Saves: `settings.json` and `campaign.json` in the folder chosen by `SaveFolder.Find` (application data, else home, else temporary with an on-screen warning), sanitized on load.
* Media: screenshots (PNG, 1280x720, F2, Release build) and video covers (`video-*.png`, stills with the same base name as the video) in `docs/media/images/`; silent gameplay videos (MP4, H.264, 1280x720, 60 fps, F3, Debug build, so the F9/F10 hint shows) in `docs/media/videos/`. The UI in them is in English. They are shown in the README and chapters 2 to 4.
* Videos: `video-20261224-193528` Green Valley won in 2 rounds; `video-20261224-193741` The First Wall won in 2 rounds; `video-20261224-194132` The Iron Ring won in 5 rounds. The campaign progress in the screenshots is a prepared save, not a recorded playthrough.
* Platforms: desktop (`src/DiceConquest`), browser (`src/DiceConquest.Web`) and Android (`src/DiceConquest.Android`) share the source files; differences are behind `Platform/IGamePlatform.cs`. The last two are not in the solution and need .NET workloads. With touch, menus draw a directional pad, a confirm and a back button (`Rendering/TouchLayout.cs`, `UI/Menu.cs`) and a tap only selects a row; a second tap activates it. `IGamePlatform.Quit` closes the game (Android asks first and ends its process, because MonoGame's `Exit` only sends it to the background).
* Releases: `scripts/publish.ps1` (PowerShell 7.4+) checks that `<Version>` equals `GameInfo.Version`, runs the tests and writes one self-contained package per runtime (Windows `.zip`, Linux and macOS `.tar.gz`, each x64 and ARM64) to `artifacts/release/<version>/`.
* License: MIT (`LICENSE`). Rules for agents: `CONTRIBUTING.ai.md`.

## Content Index

DC-01 slug: architecture topics: layering, pure-core, command-pattern, event-bus, strategy-pattern, scene-state-machine, composition-root, seeded-randomness, records thesis: the Core applies every rule and knows nothing about the screen; mouse and AI send the same validated commands; scenes react to events.
source: docs/01-architecture/README.ai.md

DC-02 slug: rules-and-battle topics: turn-phases, dice-sums, probability, convolution, attrition, troop-caps, deadlock, hex-grid, procedural-map, connectivity thesis: small caps and attrition keep armies small without round limits; odds are counted, not simulated; the generator guarantees that every map can be conquered.
source: docs/02-rules-and-battle/README.ai.md

DC-03 slug: how-to topics: add-scene, add-translation, add-option, add-stage, add-terrain, add-personality, tune-balance, add-sound, icon, screenshot, video, publish thesis: common changes are recipes over few known files.
source: docs/03-how-to/README.ai.md

DC-04 slug: campaign topics: stages-as-data, stars, unlocks, ai-evaluation, noise, impatience, balance-simulation, results thesis: ten stages tuned by simulating 300 matches per stage and player level.
source: docs/04-campaign/README.ai.md

DC-05 slug: audio topics: synthesis, oscillator, envelope, pcm, music-as-data, pentatonic, comfort-rules thesis: sounds and the menu march are generated at startup and guarded by tests.
source: docs/05-audio/README.ai.md
