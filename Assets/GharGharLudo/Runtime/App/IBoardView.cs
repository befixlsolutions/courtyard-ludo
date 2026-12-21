using System;
using System.Collections;
using System.Collections.Generic;
using GharGharLudo.Core;

namespace GharGharLudo
{
    /// <summary>
    /// What the match driver needs from a board, so the flat 2D board and the 3D family board are interchangeable.
    /// Views only show the state; they never decide anything about the rules.
    /// </summary>
    public interface IBoardView
    {
        /// <summary>Places every piece where the state says, without animation.</summary>
        void Show(MatchState s);

        /// <summary>Marks the pieces the current player may move. An empty list clears all marks.</summary>
        void SetHighlights(int player, IList<int> pieces);

        /// <summary>Lets the view emphasise whose turn it is.</summary>
        void SetCurrentPlayer(int player);

        /// <summary>Shows the die landing with <paramref name="value"/> on top, alongside the dice tray (the 2D board has nothing to add).</summary>
        IEnumerator ShowRoll(MatchState s, int player, int value);

        /// <summary>Animates a move that the rules have already applied: steps along the path, then sends captured pieces home.</summary>
        IEnumerator PlayMove(MatchState s, MoveOutcome m);

        /// <summary>Plays a short, skippable character moment on one piece. Never blocks the match.</summary>
        void PlayReaction(Reaction r);

        /// <summary>Raised at the moment a goti is cut (the attacker lands on it), so the HUD's banner hits with it.</summary>
        event Action<MatchState, MoveOutcome> CutLanded;

        /// <summary>Raised when a player taps a highlighted piece: (player, piece).</summary>
        event Action<int, int> PieceTapped;
    }
}
