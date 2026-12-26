| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# Dice Conquest: The High Roller’s War

A turn-based war of dice. Gather your forces, read the odds, take the hills before your rival
does and break the walls of the last city: only the whole map counts as a victory. Built with
MonoGame (C#/.NET) and played with the mouse.

This is a **didactic game**, built with the skill
[create-didactic-monogame](https://github.com/cpzjunior/skills/tree/main/game-development/create-didactic-monogame):
the code is fully documented, and the [documentation](#learn-from-the-code) explains how and
why it is built this way.

## Features

- **Dice battles with exact odds:** both sides roll all their dice and compare the sums. The
  chance of winning is shown before you attack.
- **Terrain and walls:** forests, hills and mountains help the defender. Fortified cities add
  more, and only fall to more dice than they hold.
- **Small armies:** few reinforcements, a limit of dice per territory and no cards. The match is
  decided by where the dice are, not by who piled up more.
- **One victory condition:** conquer the entire map. There is no round limit.
- **Campaign:** 10 stages, each adding one idea, with up to three stars for winning quickly.
- **Quick play:** three map sizes, one to three rivals, four difficulty levels and 9999
  numbered maps.
- **Four personalities:** cautious, aggressive, opportunist and builder.
- **Options:** 5 languages (English, Português, Español, Italiano, Deutsch), volumes, battle
  speed, fullscreen, 4 color themes and a switch for motion effects.
- **No asset files:** art is primitive shapes, and sounds and music are synthesized in code.

## Screenshots

<table>
<tr>
<td align="center"><img src="docs/media/images/screenshot-20261224-194624.png" alt="Main menu"><br><sub>Main menu</sub></td>
<td align="center"><img src="docs/media/images/screenshot-20261224-194637.png" alt="Campaign"><br><sub>Campaign</sub></td>
<td align="center"><img src="docs/media/images/screenshot-20261224-194656.png" alt="A walled city falls"><br><sub>A walled city falls</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/images/screenshot-20261224-194652.png" alt="The odds against a walled city"><br><sub>The odds against a walled city</sub></td>
<td align="center"><img src="docs/media/images/screenshot-20261224-194627.png" alt="Quick play"><br><sub>Quick play</sub></td>
<td align="center"><img src="docs/media/images/screenshot-20261224-194630.png" alt="How to play"><br><sub>How to play</sub></td>
</tr>
</table>

## Videos

> **Note:** the videos have no sound. MonoGame does not expose the mixed audio output, so the
> game's recorder (F3) captures only the picture.

Click an image to open the video.

<table>
<tr>
<td align="center"><a href="docs/media/videos/video-20261224-193528.mp4"><img src="docs/media/images/video-20261224-193528.png" alt="Green Valley: conquered in 2 rounds"></a><br><sub>▶ Green Valley: conquered in 2 rounds</sub></td>
<td align="center"><a href="docs/media/videos/video-20261224-193741.mp4"><img src="docs/media/images/video-20261224-193741.png" alt="The First Wall: conquered in 2 rounds"></a><br><sub>▶ The First Wall: conquered in 2 rounds</sub></td>
<td align="center"><a href="docs/media/videos/video-20261224-194132.mp4"><img src="docs/media/images/video-20261224-194132.png" alt="The Iron Ring: two rivals, 5 rounds"></a><br><sub>▶ The Iron Ring: two rivals, 5 rounds</sub></td>
</tr>
</table>

## Requirements

The desktop game only needs the [.NET 10 SDK](https://dotnet.microsoft.com/download). The other
versions are optional:

| Version | Project | MonoGame | Install besides .NET |
|---|---|---|---|
| Desktop (Windows, Linux, macOS) | `src/DiceConquest` | DesktopGL 3.8.6.1 | Nothing |
| Browser | `src/DiceConquest.Web` | WebGL2 3.8.7-preview.1 (a preview) | `wasm-tools` workload |
| Android 9 or newer | `src/DiceConquest.Android` | Android 3.8.6.1 | `android` workload, Android SDK and a JDK |

The commands are in [Build the browser and Android versions](docs/03-how-to/README.md#build-the-browser-and-android-versions).

## Run

```bash
dotnet run --project src/DiceConquest
dotnet test
```

The first build restores the MonoGame content tools (`.config/dotnet-tools.json`) and builds
the fonts.

## How to play

| Action | Mouse | Touch |
|---|---|---|
| Place a reinforcement die | Left click on your territory | Tap your territory |
| Take a die back | Right click, before attacking | The -1 button, before attacking |
| Attack | Left click on your territory, then on an outlined neighbor | Tap your territory, then a neighbor twice: the first tap shows the odds |
| Cancel the selection | Right click, or click the sea | Tap the sea |
| End the phase or the turn | The yellow button | The yellow button |

1. Your turn starts with 1 die for every 2 territories, from 1 to 5. Dice not placed are lost.
2. Attack as often as you like, from any territory with 2 or more dice.
3. If you win, the dice move in and 1 stays behind. If you lose, you keep 1 die and the
   defender loses 1. A tie goes to the defender.

| Defense | Bonus |
|---|---|
| Plains | 0 |
| Forest | +1 |
| Hills | +2 |
| Mountain | +3 |
| City wall | +2 per level (1 to 3) |

A territory holds up to 6 dice and a city up to 4. The same rules are in the game, under
**How to play**.

Menus also work with the keyboard: **W/S** or the arrows change the row, **A/D** or the arrows
change a value, and **Enter** or **Space** confirms. The match itself uses only the mouse or a
finger. On a phone, the menus have a directional pad, an **OK** and an **X** (back) on the screen,
and the match has a pause button.

Keyboard shortcuts, never required: **Esc** pauses or goes back, **F2** saves a screenshot and
**F3** records a video ([details](docs/03-how-to/README.md#capture-screenshots-and-video)).
In Debug builds, **F9** wins and **F10** loses the match at once.

## Learn from the code

| Chapter | What you will learn |
|---|---|
| [1. Architecture](docs/01-architecture/README.md) | Layers, commands, events, seeded randomness |
| [2. Rules and battle](docs/02-rules-and-battle/README.md) | Turns, exact probabilities, small armies, hexagons and map generation |
| [3. How-to recipes](docs/03-how-to/README.md) | Add a text, a stage, a terrain, a personality; capture; publish |
| [4. Campaign and balance](docs/04-campaign/README.md) | Stages as data, the computer players, balance by simulation |
| [5. Audio](docs/05-audio/README.md) | How sounds and music are synthesized without files |

Rules enforced by the build: warnings are errors, no implicit usings, nullable reference types
and **mandatory XML documentation** for every public member.

## Release

`scripts/publish.ps1` runs the tests and builds a self-contained package per system in
`artifacts/release/<version>/` ([details](docs/03-how-to/README.md#publish-a-release)).

## Contributing and license

Contributions are welcome: see [CONTRIBUTING](CONTRIBUTING.md). The code is under the
[MIT License](LICENSE).

## Credits

Original concept: [Dice Conquest: The High Roller's War](https://github.com/cpzjunior/project-ideas/tree/main/game-concepts/beginner/dice-conquest-the-high-rollers-war),
from the [project-ideas](https://github.com/cpzjunior/project-ideas) repository.

Fonts: [Archivo Black](https://github.com/Omnibus-Type/ArchivoBlack) and Anonymous Pro
(Mark Simonson), both under the SIL Open Font License (see `src/DiceConquest/Content/Fonts`).
Music and sound effects: original, generated by the game's code.
