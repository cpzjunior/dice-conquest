| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 1. Architecture

The game is one project split into folders, with one rule above all: **`Core/` does not know
MonoGame**. The rules of the war run without a window, so they can be tested, simulated and read
on their own.

```text
Scenes, UI, Rendering, Input, Audio, Localization, Settings
                          |
                          v
        Core (map, battle, match, AI, stages, simulation)
```

A business application would call `Core` the domain and the other folders the infrastructure.

## A decision is a command

There are five things a player can do, and each one is a small record in
`Core/Match/TurnCommand.cs`:

```csharp
match.Execute(new PlaceDie(territory));
match.Execute(new Attack(from, to));   // false if the rules do not allow it
```

`MouseCommander` turns clicks into commands and `AiPlayer` turns evaluations into commands. Both
go through `ConquestMatch.Execute`, the only method that changes the match. The computer cannot
cheat, because it has no other door.

## The match reports, the scene reacts

`ConquestMatch` publishes events (`TurnStarted`, `DiePlaced`, `BattleFought`,
`PlayerEliminated`, `MatchEnded`) on an `EventBus`. `MatchScene` subscribes in `Enter`, plays
sounds, updates the drawing and unsubscribes in `Exit`. The match never asks for a sound.

## Time belongs to the scene

The rules are instantaneous: an attack is resolved in one call. The suspense is presentation.
`MatchScene` holds the `Attack` command while the dice show changing faces, and only then runs
it. That is why the battle speed option cannot affect a result.

## Randomness has a seed

| What | Seed | Consequence |
|---|---|---|
| Map and starting position | `MapRecipe.Seed` | A campaign stage is always the same board |
| Dice | New in each match | Replaying a stage is never the same war |
| Mistakes of the computer | Derived from the dice seed | A test can replay a whole match |

## Screens

- `SceneManager` is a state machine: one scene at a time, switched at the start of the next
  update.
- `DiceConquestGame` is the composition root: it creates every service once and hands them to
  the scenes through `GameServices`.
- `Renderer` draws on a 1280x720 virtual screen and stretches it to the window with black bars.
- `MapLayout` is the only place that converts between map and screen positions.

## One game, several platforms

`Platform/IGamePlatform.cs` lists everything that changes between systems: where the saves go,
whether the game can quit, whether it runs in a window, whether a finger is the usual control.
Scenes ask it questions ("can I quit?") and never check which system they run on.

| Project | Platform class | Saves | Left out |
|---|---|---|---|
| `src/DiceConquest` | `DesktopPlatform` | Files | — |
| `src/DiceConquest.Web` | `WebPlatform` | The browser's `localStorage` | Captures, "Quit" |
| `src/DiceConquest.Android` | `AndroidPlatform` | Files of the app | Captures, window options |

The web and Android projects include the source files of the desktop project, instead of
referencing a library, because each one compiles against a different MonoGame package.

## Why matches use only the mouse

Every decision is "this territory" or "that button". Pointing does that directly; a cursor moved
with keys would only imitate it. Menus are different: they are
lists, and a list is easy to walk with keys, so they accept WASD, the arrows and Enter too.

Both devices share one highlighted row. The mouse takes it only when it moves, clicks or
scrolls (`Menu.Update`); otherwise a resting cursor would undo every key press.

A finger points too, so a tap is a click, with two differences. It cannot hover to read the odds, so
`MouseCommander.Tap` needs two taps to attack: the first shows them. And it has no right button, so
`MouseCommander.Undo` takes the last die back. In the menus a finger only selects a row, because rows
are too thin to hit safely; large buttons do the rest (`Rendering/TouchLayout.cs`).

Next: [2. Rules and battle](../02-rules-and-battle/README.md) · Back to the [README](../../README.md)
