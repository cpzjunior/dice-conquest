using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using DiceConquest.Audio;
using DiceConquest.Core.Ai;
using DiceConquest.Core.Battle;
using DiceConquest.Core.Events;
using DiceConquest.Core.Match;
using DiceConquest.Core.Stages;
using DiceConquest.Input;
using DiceConquest.Rendering;
using DiceConquest.Settings;
using DiceConquest.UI;

namespace DiceConquest.Scenes;

/// <summary>What to play and where to go afterwards.</summary>
/// <param name="Setup">Map, rules and rivals.</param>
/// <param name="Stage">Campaign stage, or null in quick play.</param>
/// <param name="ReturnTo">Scene shown when leaving.</param>
public sealed record MatchRequest(MatchSetup Setup, StageId? Stage, IScene ReturnTo);

/// <summary>
/// A match on screen. It turns clicks into commands, gives the computer players time to be
/// followed, and shows the rolls. No rule lives here: see <see cref="ConquestMatch"/>.
/// </summary>
public sealed class MatchScene : Scene
{
    private const float RollSeconds = 0.55f;
    private const float ResultSeconds = 0.75f;
    private const float PlaceSeconds = 0.16f;
    private const float ThinkSeconds = 0.35f;
    private const float EndSeconds = 1.6f;
    private const float FastFactor = 0.4f;

    /// <summary>The tooltip covers the neighbors, so it waits until the mouse rests.</summary>
    private const float TooltipSeconds = 0.4f;

    private static readonly Rectangle TurnButton = new(996, 622, 264, 72);

    private readonly MatchRequest _request;
    private readonly EventBus _events = new();
    private readonly ConquestMatch _match;
    private readonly AiPlayer[] _rivals;
    private readonly MapArt _art;
    private readonly MatchHud _hud;
    private readonly MouseCommander _mouse = new();
    private readonly Menu _pauseMenu;
    private readonly List<IDisposable> _subscriptions = new();
    private readonly List<int> _marked = new();

    private bool _started;
    private bool _paused;
    private Attack? _rolling;
    private BattleResult? _lastBattle;
    private int[] _attackFaces = Array.Empty<int>();
    private int[] _defenseFaces = Array.Empty<int>();
    private float _rollTimer;
    private float _faceTimer;
    private float _wait;
    private float _endTimer;
    private bool _ended;
    private bool _won;
    private int _hovered = MouseCommander.None;
    private int _popping = MouseCommander.None;
    private float _pop;
    private float _time;
    private float _restSeconds;
    private int _attacks;
    private int _conquests;

    /// <summary>Creates the match with new random dice.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="request">What to play.</param>
    public MatchScene(GameServices services, MatchRequest request)
        : base(services)
    {
        _request = request;
        var seed = GameServices.NewSeed();
        _match = request.Setup.Create(seed, _events);
        _rivals = request.Setup.Rivals.Select((profile, index) => new AiPlayer(profile, new Random(unchecked(seed + index + 1)))).ToArray();
        _art = new MapArt(_match.Map);
        _art.Refresh(_match);
        _hud = new MatchHud(services, request, _match);
        _pauseMenu = new Menu { Top = 270f, OnBack = Resume }
            .Add(new ButtonItem(() => Text.Get("pause.resume"), Resume))
            .Add(new ButtonItem(() => Text.Get("pause.restart"), () => Services.Scenes.Switch(new MatchScene(Services, _request))))
            .Add(new ButtonItem(() => Text.Get("menu.help"), () => Services.Scenes.Switch(new HelpScene(Services, this))))
            .Add(new ButtonItem(() => Text.Get("menu.options"), () => Services.Scenes.Switch(new OptionsScene(Services, this))))
            .Add(new ButtonItem(() => Text.Get("pause.quit"), () => Services.Scenes.Switch(_request.ReturnTo)));
    }

    /// <inheritdoc />
    public override bool PlaysMenuMusic => _paused;

    private bool IsHumanTurn => _match.CurrentPlayer == ConquestMatch.Human;

    private float SpeedFactor => Services.Settings.Speed == BattleSpeed.Fast ? FastFactor : 1f;

    /// <inheritdoc />
    public override void Enter()
    {
        _subscriptions.Add(_events.Subscribe<TurnStarted>(OnTurnStarted));
        _subscriptions.Add(_events.Subscribe<DiePlaced>(OnDiePlaced));
        _subscriptions.Add(_events.Subscribe<BattleFought>(OnBattleFought));
        _subscriptions.Add(_events.Subscribe<PlayerEliminated>(_ => Services.Audio.Play(SoundCue.Eliminated)));
        _subscriptions.Add(_events.Subscribe<MatchEnded>(OnMatchEnded));

        // Enter also runs when coming back from the options, but the match starts only once.
        if (!_started)
        {
            _started = true;
            _match.Start();
        }
    }

    /// <inheritdoc />
    public override void Exit()
    {
        _subscriptions.ForEach(subscription => subscription.Dispose());
        _subscriptions.Clear();
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        if (_paused)
        {
            _pauseMenu.Update(Input, Services.Audio);
            return;
        }

        _time += deltaSeconds;
        _pop = MathF.Max(0f, _pop - deltaSeconds * 5f);
        _hovered = MapLayout.TerritoryAt(_match.Map, Input.MousePosition);
        _restSeconds = Input.MouseMoved || Input.LeftClicked ? 0f : _restSeconds + deltaSeconds;

        if (_ended)
        {
            UpdateEnding(deltaSeconds);
            return;
        }

        if (Input.Back || Tapped(TouchLayout.IsOnPause))
        {
            Pause();
            return;
        }

        if (GameInfo.IsDebugBuild && (Input.DebugForceWin || Input.DebugForceLoss))
        {
            _rolling = null;
            _match.ForceWinner(Input.DebugForceWin ? ConquestMatch.Human : 1);
            return;
        }

        if (_rolling is not null)
        {
            UpdateRoll(deltaSeconds);
        }
        else if (IsHumanTurn)
        {
            UpdateHuman();
        }
        else
        {
            UpdateRival(deltaSeconds);
        }
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        var pulse = 0.5f + 0.5f * MathF.Sin(_time * 5f);
        CollectMarked();
        _art.DrawGround(renderer, _ended ? MouseCommander.None : Pointed(), _rolling?.From ?? _mouse.Selected, _marked, pulse);
        _art.DrawGarrisons(renderer, _match, _popping, _pop);
        _hud.DrawPlayers(renderer);
        _hud.DrawBottomBar(renderer);
        _hud.DrawBattle(renderer, _rolling, _lastBattle, _attackFaces, _defenseFaces);

        if (IsHumanTurn && !_ended)
        {
            _hud.DrawTurn(renderer, TurnButton, TurnButton.Contains(Input.MousePosition.ToPoint()), pulse, _rolling is null && !AnyAttackPossible());
        }
        else if (!_ended)
        {
            _hud.DrawRivalTurn(renderer);
        }

        // With an attacker chosen, the odds of a target matter at once.
        var isTarget = _hovered >= 0 && _mouse.Selected != MouseCommander.None && _match.OwnerOf(_hovered) != ConquestMatch.Human;
        var asksForOdds = Input.UsingTouch ? _hovered == _mouse.Aimed : isTarget;
        var rests = _restSeconds >= TooltipSeconds && (!Input.UsingTouch || Input.Touches.Count > 0);
        if (_hovered >= 0 && _rolling is null && !_paused && !_ended && (asksForOdds || rests))
        {
            _hud.DrawTooltip(renderer, Input.MousePosition, _hovered, IsHumanTurn ? _mouse.Selected : MouseCommander.None, above: Input.UsingTouch);
        }

        DrawTouchControls(renderer);

        if (GameInfo.IsDebugBuild)
        {
            renderer.DrawText(renderer.UiFont, Text.Get("debug.hint"), new Vector2(1262f, 700f), renderer.Theme.TextDim * 0.7f, TextAlign.Right, 0.45f);
        }

        if (_paused)
        {
            ScreenDrawing.Dim(renderer, 0.72f);
            renderer.DrawText(renderer.TitleFont, Text.Get("pause.title"), new Vector2(640f, 130f), Color.White, TextAlign.Center);
            renderer.FillRect(340f, 250f, 600f, 320f, renderer.Theme.Panel);
            _pauseMenu.Draw(renderer);
        }
    }

    private void Resume() => _paused = false;

    /// <summary>Opens the pause menu, unless the match is over or already paused.</summary>
    public void Pause()
    {
        if (_paused || _ended)
        {
            return;
        }

        _paused = true;
        Services.Audio.Play(SoundCue.MenuBack);
    }

    /// <summary>True on the frame a finger goes down on a button.</summary>
    /// <param name="isOnButton">Tells if a position is on the button.</param>
    private bool Tapped(Func<Vector2, bool> isOnButton) =>
        Input.Touches.Any(touch => touch.Started && isOnButton(touch.Position));

    /// <summary>The territory to light up: under the mouse, or the target a finger has chosen.</summary>
    private int Pointed() => !Input.UsingTouch || Input.Touches.Count > 0 ? _hovered : _mouse.Aimed;

    /// <summary>The pause button and, while there are dice to take back, the undo button.</summary>
    private void DrawTouchControls(Renderer renderer)
    {
        if (!Input.UsingTouch || _ended)
        {
            return;
        }

        var theme = renderer.Theme;
        renderer.FillCircle(TouchLayout.Pause, TouchLayout.PauseRadius, theme.Panel);
        renderer.FillRect(TouchLayout.Pause.X - 12f, TouchLayout.Pause.Y - 13f, 8f, 26f, theme.Text);
        renderer.FillRect(TouchLayout.Pause.X + 4f, TouchLayout.Pause.Y - 13f, 8f, 26f, theme.Text);

        if (IsHumanTurn && _mouse.CanUndo(_match))
        {
            renderer.FillCircle(TouchLayout.Undo, TouchLayout.UndoRadius, theme.Accent);
            renderer.FillCircle(TouchLayout.Undo, TouchLayout.UndoRadius - 4f, theme.Panel);
            renderer.DrawTextCentered(renderer.UiFont, "-1", TouchLayout.Undo - new Vector2(16f, 2f), theme.Text, 0.9f);
            DiceArt.Draw(renderer, TouchLayout.Undo + new Vector2(18f, 0f), 26f, 1, PlayerColors.Of(ConquestMatch.Human), Color.White);
        }
    }

    private void UpdateHuman()
    {
        if (Input.RightClicked)
        {
            Run(_mouse.RightClick(_match, _hovered));
        }

        if (!Input.LeftClicked)
        {
            return;
        }

        if (Tapped(TouchLayout.IsOnUndo) && _mouse.CanUndo(_match))
        {
            Services.Audio.Play(SoundCue.MenuBack);
            Run(_mouse.Undo(_match));
            return;
        }

        if (TurnButton.Contains(Input.MousePosition.ToPoint()))
        {
            Services.Audio.Play(SoundCue.MenuConfirm);
            _mouse.Clear();
            Run(_match.Phase == TurnPhase.Reinforce ? new BeginAttacks() : new EndTurn());
            return;
        }

        var before = _mouse.Selected;
        var aimed = _mouse.Aimed;
        Run(Input.UsingTouch ? _mouse.Tap(_match, _hovered) : _mouse.Click(_match, _hovered));
        if (_mouse.Aimed != aimed && _mouse.Aimed != MouseCommander.None)
        {
            Services.Audio.Play(SoundCue.Select);
        }

        if (_mouse.Selected != before && _mouse.Selected != MouseCommander.None)
        {
            Services.Audio.Play(SoundCue.Select);
        }
    }

    private void UpdateRival(float deltaSeconds)
    {
        _wait -= deltaSeconds;
        if (_wait > 0f)
        {
            return;
        }

        var command = _rivals[_match.CurrentPlayer - 1].Decide(_match);
        _wait = (command is PlaceDie ? PlaceSeconds : ThinkSeconds) * SpeedFactor;
        Run(command);
    }

    /// <summary>Runs a command. An attack waits for the rolling animation before it is resolved.</summary>
    private void Run(TurnCommand? command)
    {
        if (command is null)
        {
            return;
        }

        if (command is Attack attack)
        {
            _rolling = attack;
            _lastBattle = null;
            _rollTimer = RollSeconds * SpeedFactor;
            _faceTimer = 0f;
            _attackFaces = new int[_match.DiceIn(attack.From)];
            _defenseFaces = new int[_match.DiceIn(attack.To)];
            return;
        }

        _match.Execute(command);
    }

    /// <summary>Shows changing faces, then asks the match for the real result.</summary>
    private void UpdateRoll(float deltaSeconds)
    {
        _faceTimer -= deltaSeconds;
        if (_faceTimer <= 0f)
        {
            // Changed here and not in Draw: a new face every frame would be only a blur.
            _faceTimer = 0.07f;
            Shuffle(_attackFaces);
            Shuffle(_defenseFaces);
            Services.Audio.Play(SoundCue.Roll, pitch: Random.Shared.NextSingle() * 0.4f - 0.2f);
        }

        _rollTimer -= deltaSeconds;
        if (_rollTimer <= 0f && _rolling is { } attack)
        {
            _rolling = null;
            _match.Execute(attack);
        }
    }

    private static void Shuffle(int[] faces)
    {
        for (var i = 0; i < faces.Length; i++)
        {
            faces[i] = Random.Shared.Next(1, BattleOdds.Sides + 1);
        }
    }

    private void UpdateEnding(float deltaSeconds)
    {
        _endTimer -= deltaSeconds;
        if (_endTimer <= 0f)
        {
            Services.Scenes.Switch(new ResultScene(Services, _request, new MatchSummary(_won, _match.Round, _attacks, _conquests)));
        }
    }

    /// <summary>Outlines what the human can click now.</summary>
    private void CollectMarked()
    {
        _marked.Clear();
        if (_rolling is { } rolling)
        {
            _marked.Add(rolling.To);
            return;
        }

        if (!IsHumanTurn || _ended)
        {
            return;
        }

        if (_match.Phase == TurnPhase.Reinforce && _match.Reserve > 0)
        {
            _marked.AddRange(_match.TerritoriesOf(ConquestMatch.Human).Where(_match.CanPlace));
        }
        else if (_mouse.Selected != MouseCommander.None)
        {
            _marked.AddRange(Targets(_mouse.Selected));
        }
        else
        {
            _marked.AddRange(_match.TerritoriesOf(ConquestMatch.Human).Where(id => Targets(id).Any()));
        }
    }

    private IEnumerable<int> Targets(int from) =>
        _match.Map.Territories[from].Neighbors.Where(to => _match.CheckAttack(from, to) == AttackCheck.Allowed);

    private bool AnyAttackPossible() =>
        _match.Phase == TurnPhase.Reinforce || _match.TerritoriesOf(ConquestMatch.Human).Any(id => Targets(id).Any());

    private void OnTurnStarted(TurnStarted turn)
    {
        _mouse.StartTurn();
        _wait = ThinkSeconds * SpeedFactor;
        if (turn.Player == ConquestMatch.Human)
        {
            Services.Audio.Play(SoundCue.YourTurn);
        }
    }

    private void OnDiePlaced(DiePlaced placed)
    {
        Pop(placed.Territory);
        Services.Audio.Play(SoundCue.Place, pitch: placed.Dice * 0.08f);
    }

    private void OnBattleFought(BattleFought battle)
    {
        var result = battle.Result;
        _lastBattle = result;
        _attackFaces = result.AttackRolls.ToArray();
        _defenseFaces = result.DefenseRolls.ToArray();
        _wait = ResultSeconds * SpeedFactor;
        Pop(result.To);
        Services.Audio.Play(result.Conquered ? SoundCue.Conquer : SoundCue.Repelled);
        if (result.Conquered)
        {
            _art.Refresh(_match);
        }

        if (result.Attacker == ConquestMatch.Human)
        {
            _attacks++;
            _conquests += result.Conquered ? 1 : 0;
            _mouse.FollowBattle(_match, result.To);
        }
    }

    private void OnMatchEnded(MatchEnded ended)
    {
        _ended = true;
        _won = ended.HumanWon;
        _endTimer = EndSeconds;
        _mouse.Clear();
        _art.Refresh(_match);
        Services.Audio.Play(_won ? SoundCue.Victory : SoundCue.Defeat);
    }

    private void Pop(int territory)
    {
        // Growing dice are a motion effect, so the option turns them off too.
        _popping = territory;
        _pop = Services.Settings.VisualEffects ? 1f : 0f;
    }
}
