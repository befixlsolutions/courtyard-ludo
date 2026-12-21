using UnityEngine;

namespace GharGharLudo
{
    /// <summary>Creates the board view for the chosen style. Both views share the same rules, match driver and HUD.</summary>
    public static class BoardFactory
    {
        public static IBoardView Create(BoardStyle style, RectTransform boardArea)
        {
            if (style == BoardStyle.Family3D) return Board3DView.Create(boardArea);
            return Board2DView.Create(boardArea);
        }
    }
}
