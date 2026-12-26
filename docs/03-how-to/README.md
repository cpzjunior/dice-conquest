| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 3. How-to recipes

Step-by-step guides for the most common changes, with the files each one touches.

## Add a screen (scene)

1. Create `Scenes/MyScene.cs`, deriving from `Scene`.
2. Build a `Menu` in the constructor and receive the scene to return to.
3. Implement `Update` (calling `_menu.Update(Input, Services.Audio)`) and `Draw`.
4. Open it from another scene: `Services.Scenes.Switch(new MyScene(Services, this));`

```csharp
/// <summary>Example screen with a single button.</summary>
public sealed class MyScene : Scene
{
    private readonly Menu _menu;

    /// <summary>Builds the menu.</summary>
    public MyScene(GameServices services, IScene back)
        : base(services)
    {
        _menu = new Menu { OnBack = () => Services.Scenes.Switch(back) }
            .Add(new ButtonItem(() => Text.Get("options.back"), () => Services.Scenes.Switch(back)));
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds) => _menu.Update(Input, Services.Audio);

    /// <inheritdoc />
    public override void Draw(Renderer renderer) => _menu.Draw(renderer);
}
```

The switch happens at the start of the next update (`SceneManager`), so a scene can ask for
a switch in the middle of its own `Update` safely.

## Add a translated text

All texts live in **one** place: the table in `scripts/generate-texts.cs`, with the five
languages side by side.

1. Add a line: `("my.key", "English", "Português", "Español", "Italiano", "Deutsch"),`.
2. Run `dotnet run scripts/generate-texts.cs` from the repository root. It rewrites
   `src/DiceConquest/Content/Lang/*.json`.
3. Use it: `Text.Get("my.key")`, or `Text.Format("my.key", value)` for `{0}` placeholders.
4. Run `dotnet test`. It fails if a language misses a key, if placeholders differ between
   languages, if a key built from game data is missing (for example `stage.{StageId}` for a new
   stage) or if a text uses a character the fonts cannot draw (only Latin-1 is included).

Keep texts short: menu rows have a fixed width. Long texts (descriptions, rules) are drawn
with `Renderer.DrawWrapped`, which breaks them into lines.

## Add a language

1. Add a column to the table in `scripts/generate-texts.cs` and its code to `codes`.
2. Register it in `Localization/LanguageCatalog.cs` (`All` and, optionally, `FromCulture`).
3. If the language needs characters beyond Latin-1, add a `CharacterRegion` to the
   `.spritefont` files in `Content/Fonts/` and use a font that contains them.

## Add an option

1. Add the property to `Settings/GameSettings.cs` and clamp it in `Sanitize`.
2. Add a method to `Scenes/GameServices.cs` that changes, applies and saves it.
3. Add a row to `Scenes/OptionsScene.cs` (`ChoiceItem`, `SliderItem` or `ButtonItem`).
4. Add the label to the text table and regenerate.

<table>
<tr>
<td align="center"><img src="../media/images/screenshot-20261224-194633.png" alt="Options"><br><sub>Options</sub></td>
</tr>
</table>

## Add a campaign stage

A stage is data in `Core/Stages/StageCatalog.cs`:

1. Add a value to `StageId`, in campaign order.
2. Add its line to `StageCatalog.All`: the map recipe, the rules (changed with `with`), the extra
   territories of the player, the rounds for two and three stars, and the rivals.
3. Add the texts `stage.{Id}` and `stage.{Id}.description`.
4. Measure it (next recipe) and try other map seeds until the difficulty fits its place.

`MapTests` and `CampaignTests` check the new map without any change.

## Tune the difficulty

`BalanceSimulator` plays whole matches with a computer in your chair. From a test or a small
console project that references the game:

```csharp
var setup = StageCatalog.Get(StageId.IronRing).Setup;
var report = BalanceSimulator.Measure(setup, AiProfile.Create(AiStyle.Opportunist, AiSkill.Normal), runs: 300);
Console.WriteLine($"{report.WinRate:P0}, median {report.WinRoundsAt(0.5)} rounds, {report.Unfinished} unfinished");
```

The knobs, from strong to gentle: the map seed, the skill of the rivals, how many there are,
`PlayerExtraDice`. `Unfinished` must always be zero: the game has no round limit, so an unfinished
simulation is a stalemate in the rules. Update the table of
[chapter 4](../04-campaign/README.md) afterwards.

## Add a terrain

1. Add a value to `Terrain` and its bonus to `TerrainInfo.DefenseBonus`.
2. Add a count to `MapRecipe` and place it in `MapGenerator.Build`.
3. Draw it in `MapArt.AddTerrain`.
4. Add the text `terrain.{Name}` and mention it in `help.6`.
5. Measure the campaign again: the generator consumes random numbers in a different order, so
   every map changes.

## Add a personality

1. Add a value to `AiStyle` and its line to the table in `AiProfile`.
2. Add the text `style.{Name}`.
3. Use it in a stage. Quick play picks from all styles by itself.

## Add a sound effect

1. Add a value to `SoundCue` and synthesize it in the `AudioService` constructor.
2. Play it in an event handler of `MatchScene`: `Services.Audio.Play(SoundCue.MyCue);`

## Change the icon

Change the shapes in `scripts/make-icon.cs` and run `dotnet run scripts/make-icon.cs` from the
repository root. It rewrites `src/DiceConquest/Icon.ico` and `Icon.bmp`.

## Capture screenshots and video

Both work in Debug and Release builds. Screenshots go to `Pictures/Dice Conquest/` and
videos to `Videos/Dice Conquest/` (or the home folder, where those folders do not exist).

- **F2** saves a PNG of the 1280x720 virtual screen, without the letterbox bars, whatever
  the window size.
- **F3** starts and stops an MP4 recording (H.264, 60 fps). A blinking red dot shows on the
  window while recording; it is not in the video.

A short message at the bottom of the window confirms that each capture was saved, or
explains a failure (ffmpeg not found, file not saved). Like the red dot, it is drawn on the
window only and never appears in screenshots or videos.

Recording needs [ffmpeg](https://ffmpeg.org) on the `PATH` (on Windows:
`winget install Gyan.FFmpeg`, then reopen the terminal or the IDE). Without it, F3 only shows
a message.

How it works (`Rendering/FrameCapture.cs`): after `Renderer.EndFrame`, the frame still sits
in the renderer's `RenderTarget2D`. The screenshot calls `SaveAsPng` on it; the recorder
copies it with `GetData` and writes the raw pixels to the standard input of an `ffmpeg`
process, which encodes them. Things to know:

- The video is silent: MonoGame does not expose the mixed audio. Use
  [OBS Studio](https://obsproject.com) when a trailer needs sound.
- Reading the GPU every frame costs a few milliseconds, and the game waits if ffmpeg falls
  behind. Frames are never dropped, but a slow machine plays slower while recording.
- Closing the game stops the recording and still leaves a playable file. Stopping the game
  with the debugger's Stop button kills it and can leave a broken file: stop with F3 first.

A screenshot (F2) and a video (F3) made this way:

<table>
<tr>
<td align="center"><img src="../media/images/screenshot-20261224-194624.png" alt="Main menu"><br><sub>Main menu</sub></td>
<td align="center"><a href="../media/videos/video-20261224-193528.mp4"><img src="../media/images/video-20261224-193528.png" alt="Green Valley: conquered in 2 rounds"></a><br><sub>▶ Green Valley: conquered in 2 rounds</sub></td>
</tr>
</table>

## Build the browser and Android versions

Both compile the same source files as the desktop game; each project only adds an entry point
and one platform class. They are not in the solution, because they need extra tools and the
desktop game does not.

### Browser

**Uses:** the project `src/DiceConquest.Web`, .NET compiled to WebAssembly, and a preview of
MonoGame, the first with web support.

**Install**, only once (`dotnet-serve` is a small web server for testing):

```bash
dotnet workload restore src/DiceConquest.Web/DiceConquest.Web.csproj
dotnet tool install -g dotnet-serve
```

**Build and test:**

```bash
dotnet publish src/DiceConquest.Web -c Release -o artifacts/web
dotnet serve -d artifacts/web/wwwroot -p 8080
```

Open `http://localhost:8080`. Opening `index.html` from the disk does not work. To publish, send
the content of `artifacts/web/wwwroot` to itch.io or GitHub Pages as it is. Saves stay in the
player's browser.

### Android

**Uses:** the project `src/DiceConquest.Android`, the stable MonoGame, the Android SDK and a JDK.
Visual Studio is not required.

**Install**, only once. The second command downloads the Android SDK and the JDK to `C:\android`
and accepts the Android licenses; the last two tell the build where they are. On Linux and macOS,
change the folders and set the two variables in your shell.

```powershell
dotnet workload install android
dotnet build src/DiceConquest.Android -t:InstallAndroidDependencies -f net10.0-android "-p:AndroidSdkDirectory=C:\android\sdk" "-p:JavaSdkDirectory=C:\android\jdk" -p:AcceptAndroidSDKLicenses=True
[Environment]::SetEnvironmentVariable('ANDROID_HOME', 'C:\android\sdk', 'User')
[Environment]::SetEnvironmentVariable('JAVA_HOME', 'C:\android\jdk', 'User')
```

Open a new terminal afterwards. If you use Visual Studio, its ".NET Multi-platform App UI
development" workload replaces this step.

**Build and test**, with a phone connected (USB debugging on) or an emulator open:

```bash
dotnet build src/DiceConquest.Android -t:Run
```

To get an `.apk` to copy to the phone, use `./scripts/publish.ps1 -Android`
([Publish a release](#publish-a-release)).

To support another system, implement `Platform/IGamePlatform.cs` in a new project like these.

## Publish a release

`scripts/publish.ps1` builds the packages players download. It runs on PowerShell 7.4+
(Windows, Linux or macOS):

1. Change the version in **two** places: `<Version>` in `DiceConquest.csproj` and
   `GameInfo.Version` (shown on the menu). The script stops if they disagree.
2. Run `./scripts/publish.ps1` from the repository root. It runs the tests, publishes a
   self-contained Release build per system (players do not need .NET) and packs each one into
   `artifacts/release/<version>/`.
3. Create the `v<version>` tag (for example `v1.1.0`) on GitHub and attach the packages to the release.

The default is every desktop system MonoGame supports: Windows, Linux and macOS, each for x64
and ARM64. Choose fewer with `-Runtimes win-x64, linux-x64`. Release builds do not include the
debug keys (F9/F10). Windows packages are `.zip`; Linux and macOS ones are `.tar.gz`, which
keeps the permission to run the game. The macOS build is not notarized by Apple, so on the
first launch the player has to allow it in the system's privacy and security settings.

The script comes from the skill and finds the project, the name and the version by itself.
`-Web` adds the browser version as a `.zip` and `-Android` adds an `.apk`, signed with the
debug key of the computer that builds it: a phone only updates the game if the new `.apk` has
the same key.

Previous: [2. Rules and battle](../02-rules-and-battle/README.md) · Next: [4. Campaign and balance](../04-campaign/README.md)
