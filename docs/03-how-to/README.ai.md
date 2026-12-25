# DC-03 How-to recipes

* Scene: derive from `Scene`, build a `Menu`, open with `Services.Scenes.Switch`.
* Text: add a line with all five languages to `scripts/generate-texts.cs`, run `dotnet run scripts/generate-texts.cs`, use `Text.Get` or `Text.Format`; never edit the JSON files. Tests check keys (including literal keys found in `Scenes/*.cs`), placeholders, Latin-1 and that long texts fit.
* Option: property in `GameSettings` plus `Sanitize`, method in `GameServices`, row in `OptionsScene`, text.
* Stage: value in `StageId`, entry in `StageCatalog.All`, texts `stage.{Id}` and `stage.{Id}.description`, then measure and pick a map seed.
* Balance: `BalanceSimulator.Measure(setup, profile, runs)`; `Unfinished` must be zero. Update the table in `docs/04-campaign` in all formats.
* Terrain: `Terrain`, `TerrainInfo`, `MapRecipe`, `MapGenerator.Build`, `MapArt.AddTerrain`, texts. Any generator change alters every map, so measure the campaign again.
* AI personality: `AiStyle` plus a line in `AiProfile`, text `style.{Name}`.
* Sound: `SoundCue` plus synthesis in `AudioService`, played from `MatchScene` event handlers.
* Icon: `dotnet run scripts/make-icon.cs`.
* Capture (`Rendering/FrameCapture.cs`): F2 PNG to `Pictures/Dice Conquest/`, F3 silent 60 fps MP4 to `Videos/Dice Conquest/` through ffmpeg on the PATH; messages and the red dot are drawn outside the captured frame.
* Release: equal versions in `DiceConquest.csproj` and `GameInfo.Version`, then `./scripts/publish.ps1` (PowerShell 7.4+, copied unchanged from the skill): tests, then one self-contained package per runtime (Windows `.zip`, Linux and macOS `.tar.gz`, each x64 and ARM64) in `artifacts/release/<version>/`. Tag `v<version>`. `-Web` and `-Android` need platform projects that do not exist yet.
