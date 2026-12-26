using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DiceConquest.Audio;
using DiceConquest.Core.Ai;
using DiceConquest.Core.Events;
using DiceConquest.Core.Map;
using DiceConquest.Core.Match;
using DiceConquest.Core.Stages;
using DiceConquest.Localization;
using DiceConquest.Rendering;
using DiceConquest.Scenes;
using DiceConquest.Settings;
using Xunit;

namespace DiceConquest.Tests;

public class EventBusTests
{
    private sealed record Ping(int Value);

    [Fact]
    public void Subscribers_receive_events_until_disposed()
    {
        var bus = new EventBus();
        var received = new List<int>();
        var subscription = bus.Subscribe<Ping>(ping => received.Add(ping.Value));

        bus.Publish(new Ping(1));
        subscription.Dispose();
        bus.Publish(new Ping(2));

        Assert.Equal(new[] { 1 }, received);
    }

    [Fact]
    public void Publishing_without_subscribers_is_a_no_op()
    {
        new EventBus().Publish(new Ping(1));
    }
}

public class LocalizationTests
{
    private static string LangFile(string code) => Path.Combine(AppContext.BaseDirectory, "Lang", $"{code}.json");

    private static IReadOnlyDictionary<string, string> Table(string code)
    {
        using var stream = File.OpenRead(LangFile(code));
        return Localizer.ParseTable(stream);
    }

    private static Localizer LoadLocalizer(string code) =>
        Localizer.Load(language => File.OpenRead(LangFile(language)), code);

    /// <summary>The sprite fonts contain Basic Latin and Latin-1 only (see Content/Fonts/*.spritefont).</summary>
    private static bool IsSupportedByFont(char character) =>
        character is >= ' ' and <= '~' or >= '\u00A0' and <= '\u00FF';

    [Fact]
    public void Every_language_has_exactly_the_same_keys_as_english()
    {
        var englishKeys = Table(LanguageCatalog.English.Code).Keys.OrderBy(k => k).ToArray();

        foreach (var language in LanguageCatalog.All)
        {
            Assert.Equal(englishKeys, Table(language.Code).Keys.OrderBy(k => k).ToArray());
        }
    }

    [Fact]
    public void Placeholders_match_in_every_language()
    {
        var english = Table(LanguageCatalog.English.Code);
        foreach (var language in LanguageCatalog.All)
        {
            var table = Table(language.Code);
            foreach (var (key, text) in english)
            {
                Assert.True(Placeholders(text) == Placeholders(table[key]), $"{language.Code}: '{key}' has different placeholders.");
            }
        }
    }

    [Fact]
    public void Every_key_built_from_game_data_exists()
    {
        // Many keys are built at runtime from enum names (e.g. $"stage.{stage}"), so a typo or
        // a new enum value would only show up as [missing.key] on screen. This test lists them all.
        var keys = new List<string>();
        keys.AddRange(Enum.GetValues<StageId>().SelectMany(stage => new[] { $"stage.{stage}", $"stage.{stage}.description" }));
        keys.AddRange(Enum.GetValues<AiStyle>().Select(style => $"style.{style}"));
        keys.AddRange(Enum.GetValues<AiSkill>().Select(skill => $"skill.{skill}"));
        keys.AddRange(Enum.GetValues<Terrain>().Select(terrain => $"terrain.{terrain}"));
        keys.AddRange(Enum.GetValues<MapSize>().Select(size => $"size.{size}"));
        keys.AddRange(Enum.GetValues<BattleSpeed>().Select(speed => $"speed.{speed}"));
        keys.AddRange(Enum.GetValues<ThemeId>().Select(theme => $"theme.{theme}"));
        keys.AddRange(Enum.GetValues<AttackCheck>().Where(check => check != AttackCheck.Allowed).Select(check => $"check.{check}"));
        keys.AddRange(Enumerable.Range(1, HelpScene.Rules).Select(rule => $"help.{rule}"));
        keys.AddRange(new[] { "capture.screenshotSaved", "capture.recordingStarted", "capture.videoSaved", "capture.ffmpegMissing", "capture.failed" });

        var table = Table(LanguageCatalog.English.Code);
        var missing = keys.Where(key => !table.ContainsKey(key)).ToArray();

        Assert.True(missing.Length == 0, "Missing keys: " + string.Join(", ", missing));
    }

    [Fact]
    public void Every_displayed_text_fits_the_font_character_set()
    {
        var texts = LanguageCatalog.All.SelectMany(language => Table(language.Code).Values)
            .Concat(LanguageCatalog.All.Select(language => language.NativeName))
            .Append(GameInfo.Title);

        foreach (var text in texts)
        {
            var unsupported = text.Where(c => !IsSupportedByFont(c)).ToArray();
            Assert.True(unsupported.Length == 0, $"'{text}' has unsupported characters: {new string(unsupported)}");
        }
    }

    [Fact]
    public void Translates_and_switches_language_at_runtime()
    {
        var localizer = LoadLocalizer("en");
        Assert.Equal("Quick play", localizer.Get("menu.quickPlay"));

        localizer.SetLanguage("pt-BR");

        Assert.Equal("Jogo rápido", localizer.Get("menu.quickPlay"));
        Assert.Equal("Rodada 3", localizer.Format("hud.round", 3));
        Assert.Equal("Elige tu idioma", localizer.GetIn("es", "language.choose"));
    }

    [Fact]
    public void Unknown_key_is_shown_in_brackets()
    {
        Assert.Equal("[nope]", LoadLocalizer("en").Get("nope"));
    }

    [Fact]
    public void Unknown_language_falls_back_to_english()
    {
        Assert.Equal(LanguageCatalog.English, LoadLocalizer("xx").Current);
    }

    [Fact]
    public void Every_key_used_in_the_code_exists()
    {
        // Reads the literal keys from the source, so a typo fails here and not on screen.
        var table = Table(LanguageCatalog.English.Code);
        var source = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "DiceConquest"));
        var missing = Directory.EnumerateFiles(Path.Combine(source, "Scenes"), "*.cs")
            .SelectMany(file => Regex.Matches(File.ReadAllText(file), @"[Tt]ext\.(?:Get|Format)\(""([\w.]+)""").Select(match => match.Groups[1].Value))
            .Where(key => !table.ContainsKey(key))
            .ToArray();

        Assert.Empty(missing);
    }

    [Fact]
    public void Long_texts_fit_their_place_in_every_language()
    {
        foreach (var language in LanguageCatalog.All)
        {
            var text = LoadLocalizer(language.Code);
            foreach (var stage in Enum.GetValues<StageId>())
            {
                var lines = Lines(text.Get($"stage.{stage}.description"), CampaignScene.PanelTextWidth, CampaignScene.DescriptionScale);
                Assert.True(lines <= CampaignScene.MaxDescriptionLines, $"{language.Code}: {stage} has {lines} lines.");
                Assert.True(Lines(text.Get($"stage.{stage}"), CampaignScene.PanelTextWidth, CampaignScene.NameScale) == 1, $"{language.Code}: the name of {stage} wraps.");
            }

            foreach (var key in new[] { "turn.reinforce.help", "turn.placed.help", "turn.attack.help", "turn.nothing.help", "turn.reinforce.help.touch", "turn.placed.help.touch", "turn.attack.help.touch" })
            {
                var lines = Lines(text.Get(key), MatchHud.HintWidth, MatchHud.HintScale);
                Assert.True(lines <= MatchHud.MaxHintLines, $"{language.Code}: {key} has {lines} lines.");
            }

            foreach (var label in new[] { text.Get("turn.begin"), text.Get("turn.end"), text.Format("turn.skip", 5) })
            {
                Assert.True(Lines(label, MatchHud.ButtonTextWidth, MatchHud.ButtonScale) <= 2, $"{language.Code}: '{label}' does not fit the button.");
            }

            foreach (var key in new[] { "menu.hint", "menu.hint.touch", "options.visualEffects.help" })
            {
                Assert.True(Lines(text.Get(key), GameInfo.VirtualWidth - 40f, 0.7f) == 1, $"{language.Code}: {key} is wider than the screen.");
            }

            var rules = Enumerable.Range(1, HelpScene.Rules).Sum(rule => Lines(text.Get($"help.{rule}"), HelpScene.TextWidth, HelpScene.TextScale));
            rules += new[] { 2, 3 }.Sum(rule => Math.Max(0, HelpLines(text, $"help.{rule}.touch") - HelpLines(text, $"help.{rule}")));
            Assert.True(HelpScene.ContentHeight(rules, UiLineSpacing) <= HelpScene.AvailableHeight, $"{language.Code}: the rules need {rules} lines.");
        }
    }

    [Fact]
    public void Help_screen_quotes_the_real_rules()
    {
        // The rules screen has numbers written in the texts; if a rule changes, they must too.
        var rules = new ConquestRules();
        var text = LoadLocalizer("en");

        Assert.Contains($"1 die for every {rules.TerritoriesPerReinforcement} territories, from {rules.MinReinforcements} to {rules.MaxReinforcements}", text.Get("help.2"));
        Assert.Contains($"1 die for every {rules.TerritoriesPerReinforcement} territories, from {rules.MinReinforcements} to {rules.MaxReinforcements}", text.Get("help.2.touch"));
        Assert.Contains($"forest +{TerrainInfo.DefenseBonus(Terrain.Forest)}, hills +{TerrainInfo.DefenseBonus(Terrain.Hills)}, mountain +{TerrainInfo.DefenseBonus(Terrain.Mountain)}", text.Get("help.6"));
        Assert.Contains($"+{rules.WallBonus} per level", text.Get("help.7"));
        Assert.Contains($"up to {rules.MaxDice} dice and a city up to {rules.CityMaxDice}", text.Get("help.8"));
    }

    /// <summary>Width of every character of the UI font at scale 1: Anonymous Pro is monospaced.</summary>
    private const float UiCharacterWidth = 20f;

    /// <summary>Height of a line of the UI font at scale 1.</summary>
    private const float UiLineSpacing = 37f;

    private static int Lines(string text, float width, float scale) =>
        Renderer.WrapLines(text, width, line => line.Length * UiCharacterWidth * scale).Count;

    private static int HelpLines(Localizer text, string key) => Lines(text.Get(key), HelpScene.TextWidth, HelpScene.TextScale);

    private static string Placeholders(string text) =>
        string.Join(",", Regex.Matches(text, @"\{\d+\}").Select(match => match.Value).OrderBy(value => value));
}

public class JsonFileStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "dice-conquest-tests-" + Guid.NewGuid());

    private string FilePath(string name) => Path.Combine(_directory, name);

    private FileSaves Storage() => new(new SaveFolder(_directory, IsTemporary: false));

    private JsonFileStore<GameSettings> SettingsStore() =>
        new(Storage(), "settings.json", settings => settings.Sanitize(LanguageCatalog.Codes));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public void Missing_file_returns_defaults_without_language()
    {
        var settings = SettingsStore().Load();

        Assert.Null(settings.Language);
        Assert.Equal(80, settings.MasterVolume);
        Assert.Equal(BattleSpeed.Normal, settings.Speed);
    }

    [Fact]
    public void Settings_round_trip()
    {
        var store = SettingsStore();
        var original = new GameSettings
        {
            Language = "de",
            MasterVolume = 30,
            MusicVolume = 10,
            Speed = BattleSpeed.Fast,
            Theme = ThemeId.Paper,
            VisualEffects = false,
        };
        original.QuickPlay.MapNumber = 77;
        original.QuickPlay.Skill = AiSkill.Hard;
        original.QuickPlay.Size = MapSize.Large;
        store.Save(original);

        var loaded = store.Load();

        Assert.Equal("de", loaded.Language);
        Assert.Equal(30, loaded.MasterVolume);
        Assert.Equal(10, loaded.MusicVolume);
        Assert.Equal(BattleSpeed.Fast, loaded.Speed);
        Assert.Equal(ThemeId.Paper, loaded.Theme);
        Assert.False(loaded.VisualEffects);
        Assert.Equal(77, loaded.QuickPlay.MapNumber);
        Assert.Equal(AiSkill.Hard, loaded.QuickPlay.Skill);
        Assert.Equal(MapSize.Large, loaded.QuickPlay.Size);
    }

    [Fact]
    public void Corrupted_file_falls_back_to_defaults()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(FilePath("settings.json"), "{ not json");

        Assert.Equal(80, SettingsStore().Load().SfxVolume);
    }

    [Fact]
    public void Out_of_range_values_are_sanitized()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(
            FilePath("settings.json"),
            """{ "Language": "klingon", "MasterVolume": 400, "SfxVolume": -3, "QuickPlay": { "Rivals": 99 } }""");

        var settings = SettingsStore().Load();

        Assert.Null(settings.Language);
        Assert.Equal(100, settings.MasterVolume);
        Assert.Equal(0, settings.SfxVolume);
        Assert.Equal(QuickPlaySettings.MaxRivals, settings.QuickPlay.Rivals);
    }

    [Fact]
    public void Saves_of_version_1_1_still_load()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(FilePath("settings.json"), """
            {
              "Language": "pt-BR", "MasterVolume": 80, "MusicVolume": 60, "SfxVolume": 80, "Speed": "Fast",
              "Fullscreen": true, "Theme": "Sunset", "VisualEffects": true,
              "QuickPlay": { "Size": "Large", "Rivals": 3, "Skill": "Hard", "MapNumber": 42 }
            }
            """);
        File.WriteAllText(FilePath("campaign.json"), """
            { "Records": { "GreenValley": { "Stars": 3, "BestRounds": 5, "Wins": 2, "Attempts": 4 } }, "TotalStars": 3 }
            """);

        var settings = SettingsStore().Load();
        var campaign = new JsonFileStore<CampaignProgress>(Storage(), "campaign.json", progress => progress.Sanitize()).Load();

        Assert.Equal(BattleSpeed.Fast, settings.Speed);
        Assert.Equal(ThemeId.Sunset, settings.Theme);
        Assert.Equal(MapSize.Large, settings.QuickPlay.Size);
        Assert.Equal(42, settings.QuickPlay.MapNumber);
        Assert.Equal(3, campaign.TotalStars);
        Assert.True(campaign.IsUnlocked(StageId.OldForest));
    }

    [Fact]
    public void Campaign_round_trip()
    {
        var store = new JsonFileStore<CampaignProgress>(Storage(), "campaign.json", campaign => campaign.Sanitize());
        var campaign = new CampaignProgress();
        campaign.Record(StageId.GreenValley, won: true, rounds: 4);
        store.Save(campaign);

        var loaded = store.Load();

        Assert.Equal(4, loaded.RecordOf(StageId.GreenValley).BestRounds);
        Assert.True(loaded.IsUnlocked(StageId.OldForest));
    }
}

public class SaveFolderTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "dice-conquest-folders-" + Guid.NewGuid());

    private string Place(string name) => Path.Combine(_root, name);

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public void The_first_place_that_works_is_used_and_nothing_is_left_behind()
    {
        var folder = SaveFolder.Choose(new[] { () => Place("first"), () => Place("second") }, Place("temporary"));

        Assert.Equal(new SaveFolder(Path.Combine(Place("first"), SaveFolder.FolderName), IsTemporary: false), folder);
        Assert.Empty(Directory.GetFileSystemEntries(folder.FullPath));
        Assert.False(Directory.Exists(Place("second")));
    }

    [Fact]
    public void Empty_failing_and_unusable_places_are_skipped()
    {
        Directory.CreateDirectory(_root);
        File.WriteAllText(Place("file"), "a file cannot hold a folder");

        var folder = SaveFolder.Choose(
            new Func<string>[]
            {
                () => string.Empty,
                () => throw new UnauthorizedAccessException(),
                () => throw new IOException(),
                () => Place("file"),
                () => Place("home"),
            },
            Place("temporary"));

        Assert.False(folder.IsTemporary);
        Assert.StartsWith(Place("home"), folder.FullPath, StringComparison.Ordinal);
    }

    [Fact]
    public void Without_any_place_saves_are_temporary_but_still_work()
    {
        var folder = SaveFolder.Choose(new[] { () => string.Empty }, Place("temporary"));
        var store = new JsonFileStore<GameSettings>(new FileSaves(folder), "settings.json");

        store.Save(new GameSettings { MusicVolume = 10 });

        Assert.True(folder.IsTemporary);
        Assert.Equal(10, store.Load().MusicVolume);
    }
}

public class ToneGeneratorTests
{
    [Fact]
    public void Generates_16_bit_mono_pcm_of_the_requested_length()
    {
        var buffer = ToneGenerator.Generate(440f, 440f, 0.1f);

        Assert.Equal((int)(ToneGenerator.SampleRate * 0.1f) * 2, buffer.Length);
    }

    [Fact]
    public void Samples_stay_within_the_requested_amplitude()
    {
        var buffer = ToneGenerator.Generate(300f, 900f, 0.2f, Waveform.Triangle, amplitude: 0.5f);

        for (var i = 0; i < buffer.Length; i += 2)
        {
            var sample = (short)(buffer[i] | (buffer[i + 1] << 8));
            Assert.InRange(Math.Abs((int)sample), 0, (int)(short.MaxValue * 0.5f) + 1);
        }
    }
}
