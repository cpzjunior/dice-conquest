Contribute only changes that improve Dice Conquest's gameplay, correctness, clarity, accessibility or value as a didactic codebase.

Preserve the project's purpose: a small, fully documented MonoGame dice conquest game that people learn from by reading its code and docs.

When editing:

* Keep `Core/` free of MonoGame references; communicate between systems through `EventBus` events.
* Document every public member with `/// <summary>` (CS1591 is an error), write every `using` explicitly, and keep the build free of warnings.
* Run `dotnet build` and `dotnet test`; add or update tests in `tests/` for changes in `Core/`.
* Write code comments in English that explain why, not only what.
* Keep rules in `Core/Match/ConquestMatch.cs`, numbers in `ConquestRules.cs`, and cover changes with `MatchTests` and `MapTests`; keep stages and AI personalities as data.
* Preserve the design limits: victory is always the whole map; no cards or mechanics that make troop counts escalate; the game must stay fully playable with the mouse alone (menus also accept the keyboard).
* Add every new UI text to the table in `scripts/generate-texts.cs` with all five languages (en, pt-BR, es, it, de), then run `dotnet run scripts/generate-texts.cs`; never edit `src/DiceConquest/Content/Lang/*.json` by hand. Use Latin-1 characters only and short strings that fit fixed-width menu rows.
* Add stage names and descriptions to every language; tests check enum-derived keys, matching placeholders and that long texts fit.
* Keep documentation in sync across `.md`, `.pt-BR.md` and `.ai.md`; if a translation is not possible, update English and state it in the pull request. Documentation must not mention or compare with other games.
* Back balance changes with `BalanceSimulator` results rather than intuition, and update the results table in `docs/04-campaign`.
* Add no images, sounds, music or fonts without redistribution rights; art stays primitive and audio stays synthesized by code.
* Keep `<Version>` in the csproj and `GameInfo.Version` equal when preparing a release (`scripts/publish.ps1` checks this).

For significant changes (new modes, stages or architecture changes), open an issue first and check consistency with the docs in `docs/`.

Contributions are distributed under the MIT License. The maintainer has final editorial authority.
