using System.Collections;
using System.Collections.Generic;
using GharGharLudo.Core;
using UnityEngine;

namespace GharGharLudo
{
    /// <summary>
    /// Plays character reactions after rolls and moves: the piece's motion on the board, its voice and a caption.
    /// Runs beside the match and never delays it, honouring the Full / Short / Off setting.
    /// </summary>
    public sealed class ReactionDirector : MonoBehaviour
    {
        MatchDriver _driver;
        IBoardView _view;
        MatchHud _hud;
        BoardStyle _style;

        public void Attach(MatchDriver driver, IBoardView view, MatchHud hud, BoardStyle style)
        {
            _driver = driver;
            _view = view;
            _hud = hud;
            _style = style;
            driver.Moved += OnMoved;
            driver.Rolled += OnRolled;
        }

        void OnDestroy()
        {
            if (_driver == null) return;
            _driver.Moved -= OnMoved;
            _driver.Rolled -= OnRolled;
        }

        void OnMoved(MatchState s, MoveOutcome m) => Play(s, ReactionPlanner.ForMove(s, m, GameSettings.Reactions));
        void OnRolled(MatchState s, RollOutcome r) => Play(s, ReactionPlanner.ForRoll(s, r, GameSettings.Reactions));

        void Play(MatchState s, List<Reaction> list)
        {
            if (list.Count == 0) return;
            StopAllCoroutines();
            StartCoroutine(Sequence(s, list));
        }

        IEnumerator Sequence(MatchState s, List<Reaction> list)
        {
            bool full = GameSettings.Reactions == ReactionLevel.Full;
            foreach (var r in list)
            {
                _view.PlayReaction(r);
                if (SoundBank.Instance != null) SoundBank.Instance.PlayVoice(r.Character, r.Type, full);
                // On the flat board the pieces have no faces, so name the player as well as the character.
                string who = ReactionPlanner.CharacterName(r.Character);
                if (_style == BoardStyle.Flat2D) who = s.Players[r.Player].Name + "'s " + who;
                _hud.Caption(who, r.Caption, Palette.Player(s.Players[r.Player].Color), r.Seconds);
                // The big family moments (six, caught, home, win) also play over the board, with their own effect.
                // A cut already has its GOTI CUT! banner over the board, so the caught moment shows as the caption only.
                if (MomentView.IsMoment(r.Type) && r.Type != ReactionType.Captured && (full || r.Type != ReactionType.RolledSix))
                    _hud.PlayMoment(r, s.Players[r.Player].Color, full);
                yield return new WaitForSeconds(r.Seconds * 0.85f);
            }
        }
    }
}
