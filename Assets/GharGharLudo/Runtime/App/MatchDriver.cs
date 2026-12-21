using System;
using System.Collections;
using System.Collections.Generic;
using GharGharLudo.Core;
using UnityEngine;

namespace GharGharLudo
{
    /// <summary>
    /// Runs a match: asks for rolls, lets humans pick pieces, plays computer turns, and hands each result to the board view.
    /// All decisions come from LudoRules and LudoAi; this class only paces them.
    /// </summary>
    public sealed class MatchDriver : MonoBehaviour
    {
        MatchState _s;
        IBoardView _view;
        MatchHud _hud;
        BoardStyle _style;
        DeterministicRandom _aiRng;
        bool _rollRequested;
        int _tapped = -1;
        bool _waitingForPiece;
        int _lastHuman = -1;

        public bool Paused { get; set; }
        public MatchState State => _s;
        public Action<MatchState> Finished;
        /// <summary>Raised after every move, for reactions in later phases (the 3D family board listens to this).</summary>
        public event Action<MatchState, MoveOutcome> Moved;
        /// <summary>Raised after every roll has been shown.</summary>
        public event Action<MatchState, RollOutcome> Rolled;

        public void Begin(MatchState s, IBoardView view, MatchHud hud, BoardStyle style)
        {
            _s = s;
            _view = view;
            _hud = hud;
            _style = style;
            _aiRng = new DeterministicRandom((ulong)DateTime.Now.Ticks);
            _view.PieceTapped += OnPieceTapped;
            _view.CutLanded += OnCutLanded;
            _hud.Dice.Tapped += () => _rollRequested = true;
            // On the 3D board the table die makes the clacks; the tray's die rolls along silently.
            _hud.Dice.Quiet = style == BoardStyle.Family3D;
            StartCoroutine(Loop());
        }

        void OnDestroy()
        {
            if (_view != null) { _view.PieceTapped -= OnPieceTapped; _view.CutLanded -= OnCutLanded; }
        }

        void OnCutLanded(MatchState s, MoveOutcome m) => _hud.ShowCutBanner(s, m);

        void OnPieceTapped(int player, int piece)
        {
            if (!_waitingForPiece || Paused || player != _s.Current) return;
            if (LudoRules.LegalPieces(_s).Contains(piece)) _tapped = piece;
        }

        int HumanCount
        {
            get { int n = 0; foreach (var p in _s.Players) if (!p.IsComputer) n++; return n; }
        }

        IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds) { if (!Paused) t += Time.deltaTime; yield return null; }
        }

        IEnumerator Loop()
        {
            _view.Show(_s);
            _hud.RefreshChips(_s);
            if (_s.Phase == Phase.AwaitMove) _hud.Dice.Show(_s.Roll);
            yield return null;

            while (_s.Phase != Phase.GameOver)
            {
                var p = _s.CurrentPlayer;
                var color = Palette.Player(p.Color);
                _view.SetCurrentPlayer(_s.Current);

                if (_s.Phase == Phase.AwaitRoll)
                {
                    _hud.SetTurn(_s, TurnTitle(p), p.IsComputer ? "Thinking" : PassHint(p) ?? "Tap the dice to roll");
                    SoundBank.Fx(Sfx.TurnChime, 0.5f);
                    if (p.IsComputer)
                    {
                        _hud.Dice.SetCanRoll(false, color);
                        yield return Wait(GameSettings.ThinkTime);
                    }
                    else
                    {
                        _rollRequested = false;
                        _hud.Dice.SetCanRoll(true, color);
                        while (!_rollRequested || Paused) yield return null;
                        _hud.Dice.SetCanRoll(false, color);
                        _lastHuman = _s.Current;
                    }

                    int roller = _s.Current;
                    var r = LudoRules.Roll(_s);
                    var boardRoll = StartCoroutine(_view.ShowRoll(_s, roller, r.Value));
                    yield return _hud.Dice.Roll(r.Value, Core.DiceTumble.SeedFor(_s));
                    yield return boardRoll;
                    _hud.RefreshChips(_s);
                    Rolled?.Invoke(_s, r);

                    if (r.ThreeSixes)
                    {
                        _hud.Toast("Three 6s in a row, so the turn passes");
                        SoundBank.Fx(Sfx.NoMove);
                        yield return Wait(1.1f);
                        Save();
                        continue;
                    }
                    if (r.NoMove)
                    {
                        _hud.Toast(r.RollAgain ? "No piece can move, but a 6 rolls again" : NoMoveText(p, r.Value));
                        if (!r.RollAgain) SoundBank.Fx(Sfx.NoMove, 0.7f);
                        yield return Wait(r.RollAgain ? 0.7f : 0.9f);
                        Save();
                        continue;
                    }
                }

                // Choose a piece.
                var legal = LudoRules.LegalPieces(_s);
                int piece;
                if (p.IsComputer)
                {
                    yield return Wait(GameSettings.ThinkTime * 0.6f);
                    piece = LudoAi.ChoosePiece(_s, p.Level, _aiRng);
                }
                else if (GameSettings.AutoMoveSingle && DistinctSquares(p, legal) == 1)
                {
                    yield return Wait(0.2f);
                    piece = legal[0];
                }
                else
                {
                    _hud.SetSub($"Pick a piece to move {_s.Roll}");
                    _view.SetHighlights(_s.Current, legal);
                    _tapped = -1;
                    _waitingForPiece = true;
                    while (_tapped < 0) yield return null;
                    _waitingForPiece = false;
                    piece = _tapped;
                    _view.SetHighlights(-1, null);
                }

                // Apply once, animate once: taps are ignored until the next roll, so an animation can't trigger a second move.
                _waitingForPiece = false;
                _tapped = -1;
                var m = LudoRules.ApplyMove(_s, piece);
                yield return _view.PlayMove(_s, m);
                _hud.RefreshChips(_s);
                Moved?.Invoke(_s, m);

                string msg = MoveText(m);
                if (msg != null) _hud.Toast(msg);
                if (m.PlayerFinished && m.PlaceEarned == 1) SoundBank.Fx(Sfx.Win, 0.8f);
                yield return Wait(m.Captures.Count > 0 ? 0.45f : m.PlayerFinished ? 0.8f : 0.15f);
                Save();
            }

            GameSettings.ClearMatch();
            _view.SetHighlights(-1, null);
            _hud.RefreshChips(_s);
            _hud.SetTurn(_s, _s.Players[_s.Winner].Name + (_s.Players[_s.Winner].Name == "You" ? " win!" : " wins!"), "Match over");
            SoundBank.Fx(Sfx.Win);
            yield return Wait(1.4f);
            Finished?.Invoke(_s);
        }

        void Save() => GameSettings.SaveMatch(_s, _style);

        string TurnTitle(PlayerState p)
        {
            if (p.IsComputer) return p.Name + " is playing";
            if (HumanCount == 1) return "Your turn";
            return p.Name + "'s turn";
        }

        string PassHint(PlayerState p)
        {
            // In pass and play, remind people to hand the phone over when the human changes.
            if (HumanCount < 2 || _lastHuman < 0 || _lastHuman == _s.Current) return null;
            return "Pass the phone to " + p.Name + ", then tap the dice";
        }

        string NoMoveText(PlayerState p, int roll)
        {
            bool allBase = true;
            foreach (var pos in p.Pieces) if (pos != Board.Base && pos < Board.Home) { allBase = false; break; }
            if (allBase) return _s.Rules.Entry == EntryRule.OneOrSix ? "Needs a 1 or a 6 to come out" : "Needs a 6 to come out";
            return "No piece can move " + roll;
        }

        string MoveText(MoveOutcome m)
        {
            var me = _s.Players[m.Player];
            var parts = new List<string>();
            // A cut has its own GOTI CUT! banner (with "Roll again" on it), so the toast stays quiet about it.
            bool cut = m.Captures.Count > 0;
            if (m.LaneUnlocked) parts.Add("Home lane open");
            if (m.PlayerFinished) parts.Add(me.Name + (m.PlaceEarned == 1 ? " finished first" : $" finished {Ordinal(m.PlaceEarned)}"));
            else if (m.ReachedHome) parts.Add("A piece reached home");
            if (m.ExtraRoll && !m.PlayerFinished && !cut) parts.Add("Roll again");
            return parts.Count == 0 ? null : string.Join(". ", parts);
        }

        static string Ordinal(int n) => n == 1 ? "1st" : n == 2 ? "2nd" : n == 3 ? "3rd" : n + "th";

        static int DistinctSquares(PlayerState p, List<int> legal)
        {
            var seen = new HashSet<int>();
            foreach (int k in legal) seen.Add(p.Pieces[k]);
            return seen.Count;
        }
    }
}
