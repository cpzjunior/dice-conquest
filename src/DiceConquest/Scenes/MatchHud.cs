using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Xna.Framework;
using DiceConquest.Core.Battle;
using DiceConquest.Core.Match;
using DiceConquest.Core.Stages;
using DiceConquest.Input;
using DiceConquest.Localization;
using DiceConquest.Rendering;

namespace DiceConquest.Scenes;

/// <summary>Everything around the map: players, instructions, battle dice, turn button and tooltip.</summary>
public sealed class MatchHud
{
    /// <summary>Width of the instructions at the bottom left.</summary>
    internal const float HintWidth = 370f;

    /// <summary>Text size of the instructions.</summary>
    internal const float HintScale = 0.54f;

    /// <summary>Most lines of an instruction.</summary>
    internal const int MaxHintLines = 3;

    /// <summary>Room for the text of the turn button.</summary>
    internal const float ButtonTextWidth = 244f;

    /// <summary>Text size of the turn button.</summary>
    internal const float ButtonScale = 0.7f;

    private const float BattleCenter = 694f;
    private const float DieSize = 31f;
    private const float DieStep = 35f;

    private readonly GameServices _services;
    private readonly Localizer _text;
    private readonly MatchRequest _request;
    private readonly ConquestMatch _match;

    /// <summary>Creates the HUD of a match.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="request">What is being played.</param>
    /// <param name="match">The match to show.</param>
    public MatchHud(GameServices services, MatchRequest request, ConquestMatch match)
    {
        _services = services;
        _text = services.Localizer;
        _request = request;
        _match = match;
    }

    /// <summary>Draws the top bar: each player with territories and dice, then the round.</summary>
    /// <param name="renderer">Where to draw.</param>
    public void DrawPlayers(Renderer renderer)
    {
        var theme = renderer.Theme;
        var font = renderer.UiFont;
        renderer.FillRect(0f, 0f, renderer.Width, MapLayout.TopBar, theme.Panel);
        renderer.FillRect(0f, MapLayout.TopBar - 2f, renderer.Width, 2f, theme.Line);

        for (var player = 0; player < _match.PlayerCount; player++)
        {
            var x = 14f + player * 262f;
            var alive = _match.IsAlive(player);
            if (player == _match.CurrentPlayer && !_match.IsOver)
            {
                renderer.FillRect(x - 6f, 4f, 254f, MapLayout.TopBar - 10f, PlayerColors.Of(player) * 0.28f);
                renderer.FillRect(x - 6f, MapLayout.TopBar - 8f, 254f, 4f, PlayerColors.Of(player));
            }

            var color = alive ? theme.Text : theme.TextDim * 0.6f;
            DiceArt.Draw(renderer, new Vector2(x + 18f, 27f), 30f, Math.Min(6, player + 1), alive ? PlayerColors.Of(player) : theme.Line, Color.White);
            renderer.DrawText(font, NameOf(player), new Vector2(x + 42f, 5f), color, TextAlign.Left, 0.6f);
            var numbers = alive
                ? _text.Format("hud.numbers", _match.CountTerritories(player), _match.CountDice(player))
                : _text.Get("hud.out");
            renderer.DrawText(font, numbers, new Vector2(x + 42f, 27f), alive ? theme.TextDim : color, TextAlign.Left, 0.5f);
        }

        renderer.DrawText(font, _text.Format("hud.round", _match.Round), new Vector2(1262f, 5f), theme.Text, TextAlign.Right, 0.66f);
        if (_request.Stage is { } stage)
        {
            // The stars a victory in this round would give: they go out as rounds pass.
            ScreenDrawing.DrawStarRow(renderer, new Vector2(1206f, 40f), StageCatalog.Get(stage).StarsFor(_match.Round), StageCatalog.StarsPerStage, 9f);
        }
    }

    /// <summary>Draws the background of the bottom bar.</summary>
    /// <param name="renderer">Where to draw.</param>
    public void DrawBottomBar(Renderer renderer)
    {
        renderer.FillRect(0f, MapLayout.BottomBar, renderer.Width, renderer.Height - MapLayout.BottomBar, renderer.Theme.Panel);
        renderer.FillRect(0f, MapLayout.BottomBar, renderer.Width, 2f, renderer.Theme.Line);
    }

    /// <summary>Draws what the human should do and the button that ends the phase.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="button">Area of the button.</param>
    /// <param name="hovered">True if the mouse is over it.</param>
    /// <param name="pulse">0 to 1, for the "click me" animation.</param>
    /// <param name="nothingLeft">True if no attack is possible, so the button calls attention.</param>
    public void DrawTurn(Renderer renderer, Rectangle button, bool hovered, float pulse, bool nothingLeft)
    {
        var placing = _match.Phase == TurnPhase.Reinforce;
        if (placing)
        {
            DrawInstruction(renderer, _text.Format("turn.reinforce", _match.Reserve), _services.Hint(_match.Reserve > 0 ? "turn.reinforce.help" : "turn.placed.help"));
        }
        else
        {
            DrawInstruction(renderer, _text.Get("turn.attack"), nothingLeft ? _text.Get("turn.nothing.help") : _services.Hint("turn.attack.help"));
        }

        var callsAttention = nothingLeft || (placing && _match.Reserve == 0);
        var fill = Color.Lerp(renderer.Theme.Accent, Color.White, hovered ? 0.35f : callsAttention ? pulse * 0.4f : 0f);
        renderer.FillRect(button, fill);
        renderer.DrawRectOutline(button, new Color(18, 22, 32), 3);
        var label = !placing ? _text.Get("turn.end")
            : _match.Reserve > 0 ? _text.Format("turn.skip", _match.Reserve)
            : _text.Get("turn.begin");
        var height = Renderer.WrapLines(renderer.UiFont, label, ButtonTextWidth, ButtonScale).Count * renderer.UiFont.LineSpacing * ButtonScale;
        renderer.DrawWrapped(renderer.UiFont, label, button.Center.X, button.Center.Y - height / 2f, ButtonTextWidth, new Color(18, 22, 32), ButtonScale);
    }

    /// <summary>Tells whose turn it is while a computer plays.</summary>
    /// <param name="renderer">Where to draw.</param>
    public void DrawRivalTurn(Renderer renderer) =>
        DrawInstruction(renderer, _text.Format("turn.rival", NameOf(_match.CurrentPlayer)), string.Empty);

    /// <summary>Draws both sides of the battle in progress, or of the last one.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="rolling">Attack whose dice are still rolling, if any.</param>
    /// <param name="last">Last resolved battle, if any.</param>
    /// <param name="attackFaces">Faces of the attacker.</param>
    /// <param name="defenseFaces">Faces of the defender.</param>
    public void DrawBattle(Renderer renderer, Attack? rolling, BattleResult? last, IReadOnlyList<int> attackFaces, IReadOnlyList<int> defenseFaces)
    {
        int attacker, defender, bonus;
        if (rolling is not null)
        {
            attacker = _match.OwnerOf(rolling.From);
            defender = _match.OwnerOf(rolling.To);
            bonus = _match.Rules.DefenseBonus(_match.Map.Territories[rolling.To]);
        }
        else if (last is not null)
        {
            (attacker, defender, bonus) = (last.Attacker, last.Defender, last.DefenseBonus);
        }
        else
        {
            return;
        }

        var theme = renderer.Theme;
        const float y = 634f;
        for (var i = 0; i < attackFaces.Count; i++)
        {
            DrawDie(renderer, new Vector2(BattleCenter - 84f - i * DieStep, y), attackFaces[i], attacker);
        }

        for (var i = 0; i < defenseFaces.Count; i++)
        {
            DrawDie(renderer, new Vector2(BattleCenter + 84f + i * DieStep, y), defenseFaces[i], defender);
        }

        if (bonus > 0)
        {
            renderer.DrawTextCentered(renderer.UiFont, Invariant($"+{bonus}"), new Vector2(BattleCenter + 90f + defenseFaces.Count * DieStep, y), theme.Accent, 0.72f);
        }

        renderer.DrawTextCentered(renderer.UiFont, "x", new Vector2(BattleCenter, y - 2f), theme.TextDim, 0.7f);
        if (last is null || rolling is not null)
        {
            return;
        }

        renderer.DrawTextCentered(renderer.UiFont, Invariant($"{last.AttackTotal}"), new Vector2(BattleCenter - 38f, y), last.Conquered ? theme.Good : theme.TextDim, 1.05f);
        renderer.DrawTextCentered(renderer.UiFont, Invariant($"{last.DefenseTotal}"), new Vector2(BattleCenter + 38f, y), last.Conquered ? theme.TextDim : theme.Good, 1.05f);
        var tie = last.AttackTotal == last.DefenseTotal;
        var key = last.Conquered ? "battle.conquered" : tie ? "battle.tie" : "battle.repelled";
        renderer.DrawTextCentered(renderer.UiFont, _text.Get(key), new Vector2(BattleCenter, 684f), last.Conquered ? theme.Good : theme.Bad, 0.62f);
    }

    /// <summary>Describes the territory under the mouse and, with an attacker selected, the odds.</summary>
    /// <param name="renderer">Where to draw.</param>
    /// <param name="mouse">Mouse position.</param>
    /// <param name="territory">Territory under the mouse.</param>
    /// <param name="selected">Attacking territory, or -1.</param>
    /// <param name="above">True to draw it above the position, where a finger does not hide it.</param>
    public void DrawTooltip(Renderer renderer, Vector2 mouse, int territory, int selected, bool above)
    {
        var theme = renderer.Theme;
        var data = _match.Map.Territories[territory];
        var lines = new List<(string Text, Color Color)>
        {
            (data.IsCity ? _text.Format("tip.city", data.WallLevel) : _text.Get($"terrain.{data.Terrain}"), theme.Text),
            (_text.Format("tip.defense", _match.Rules.DefenseBonus(data), _match.Rules.Capacity(data)), theme.TextDim),
        };
        if (selected != MouseCommander.None && _match.OwnerOf(territory) != ConquestMatch.Human)
        {
            var check = _match.CheckAttack(selected, territory);
            if (check == AttackCheck.Allowed)
            {
                var odds = _match.Odds(selected, territory);
                lines.Add((_text.Format("tip.odds", Percent(odds)), odds >= 0.5 ? theme.Good : theme.Bad));
            }
            else
            {
                lines.Add((_text.Get($"check.{check}"), theme.Bad));
            }
        }

        const float scale = 0.56f;
        var width = lines.Max(line => renderer.MeasureWidth(renderer.UiFont, line.Text, scale)) + 24f;
        var lineHeight = renderer.UiFont.LineSpacing * scale;
        var height = lines.Count * lineHeight + 16f;

        // Beside the cursor, flipped near the edges so it never leaves the screen.
        var x = mouse.X + 22f + width > renderer.Width ? mouse.X - 14f - width : mouse.X + 22f;
        var y = MathF.Min(mouse.Y + 18f, MapLayout.BottomBar - height - 4f);
        if (above)
        {
            x = Math.Clamp(mouse.X - width / 2f, 4f, renderer.Width - width - 4f);
            y = mouse.Y - height - 56f;
            if (y < MapLayout.TopBar + 4f)
            {
                // No room above: beside the finger.
                y = MapLayout.TopBar + 4f;
                x = mouse.X + 60f + width > renderer.Width ? mouse.X - 60f - width : mouse.X + 60f;
            }
        }

        renderer.FillRect(x - 2f, y - 2f, width + 4f, height + 4f, theme.Line);
        renderer.FillRect(x, y, width, height, theme.Panel);
        for (var i = 0; i < lines.Count; i++)
        {
            renderer.DrawText(renderer.UiFont, lines[i].Text, new Vector2(x + 12f, y + 8f + i * lineHeight), lines[i].Color, TextAlign.Left, scale);
        }
    }

    /// <summary>
    /// Whole percentage of a chance. Only certainty shows 0 or 100: "100%" followed by a
    /// defeat would look like a bug.
    /// </summary>
    /// <param name="odds">From 0 to 1.</param>
    internal static int Percent(double odds) => odds switch
    {
        <= 0d => 0,
        >= 1d => 100,
        _ => Math.Clamp((int)Math.Round(odds * 100d), 1, 99),
    };

    private void DrawInstruction(Renderer renderer, string title, string help)
    {
        renderer.DrawText(renderer.UiFont, title, new Vector2(20f, 606f), renderer.Theme.Accent, TextAlign.Left, 0.7f);
        var y = 638f;
        foreach (var line in Renderer.WrapLines(renderer.UiFont, help, HintWidth, HintScale))
        {
            renderer.DrawText(renderer.UiFont, line, new Vector2(20f, y), renderer.Theme.Text, TextAlign.Left, HintScale);
            y += renderer.UiFont.LineSpacing * HintScale;
        }
    }

    private static void DrawDie(Renderer renderer, Vector2 center, int face, int player) =>
        DiceArt.Draw(renderer, center, DieSize, face, PlayerColors.Of(player), Color.White);

    private string NameOf(int player) =>
        _text.Get(player == ConquestMatch.Human ? "player.you" : $"style.{_request.Setup.Rivals[player - 1].Style}");

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
