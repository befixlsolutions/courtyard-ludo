using System;
using System.Collections;
using GharGharLudo.Core;
using UnityEngine;
using UnityEngine.UI;

namespace GharGharLudo
{
    /// <summary>
    /// The in-match screen around the board, in Courtyard Ludo's festive style: brass buttons and wordmark on top,
    /// a ribbon with whose turn it is, a framed avatar and name plate for each player beside their corner, the dice
    /// in a wooden tray next to whoever is rolling, and a shelf below with the latest line and the recent rolls.
    /// It lays itself out separately for portrait and landscape (blueprint 13.2 and 13.3).
    /// </summary>
    public sealed class MatchHud : MonoBehaviour
    {
        sealed class Plate
        {
            public RectTransform Root, Avatar;
            public Image Glow, Bg, AvatarGlow;
            public Text Name, Status;
        }

        public RectTransform BoardArea { get; private set; }
        public DiceView2D Dice { get; private set; }
        public event Action PauseTapped;

        RectTransform _root, _top, _ribbon, _tray, _shelf, _rolls, _momentLayer;
        Text _title, _toast, _caption, _captionWho, _hint, _hintSub;
        Image _toastBg, _captionBg;
        float _captionUntil, _toastUntil;
        Plate[] _plates;
        Image[] _history = new Image[5];
        Text[] _historyText = new Text[5];
        Vector2 _lastSize;
        MatchState _state;

        const float PlateH = 128, AvatarSize = 140, TraySize = 150;

        /// <summary>The 3D board in landscape fills the whole screen, with the players in its corners (see LayoutImmersive).</summary>
        bool _immersive;

        public static MatchHud Create(RectTransform parent, MatchState s, BoardStyle style = BoardStyle.Flat2D)
        {
            var rt = Ui.Rect("MatchHud", parent);
            rt.Fill();
            var h = rt.gameObject.AddComponent<MatchHud>();
            h._immersive = style == BoardStyle.Family3D;
            h.Build(rt, s);
            return h;
        }

        void Build(RectTransform root, MatchState s)
        {
            _root = root;
            _state = s;

            // Top bar: pause, wordmark, settings (both buttons open the pause card, which has settings).
            _top = Ui.Rect("Top", root);
            var pause = Ui.RoundButton(_top, "pause", () => PauseTapped?.Invoke(), "II");
            pause.GetComponent<RectTransform>().Box(new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(118, 126));
            var gear = Ui.RoundButton(_top, "gear", () => PauseTapped?.Invoke(), "...");
            gear.GetComponent<RectTransform>().Box(new Vector2(1, 0.5f), new Vector2(1, 0.5f), Vector2.zero, new Vector2(118, 126));
            if (Art.Has("ui/logo_small"))
            {
                var logo = Ui.Picture(_top, "ui/logo_small", "Logo");
                logo.rectTransform.Place(0, 0, 1, 1, 140, 10, 140, 10);
            }
            else
            {
                var t = Ui.FitLabel(_top, "Courtyard Ludo", 56, Palette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
                t.rectTransform.Place(0, 0, 1, 1, 140, 0, 140, 0);
            }

            // Ribbon with whose turn it is.
            var ribbon = Ui.Panel(root, Palette.Maroon, "Ribbon");
            ribbon.UseArt("ui/ribbon");
            _ribbon = ribbon.rectTransform;
            _title = Ui.FitLabel(_ribbon, "", 44, Palette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            _title.rectTransform.Place(0, 0, 1, 1, 110, 22, 110, 26);
            _title.Outlined(new Color(0.16f, 0.03f, 0.07f), 2.5f);

            BoardArea = Ui.Rect("BoardArea", root);

            _plates = new Plate[s.Players.Length];
            for (int i = 0; i < s.Players.Length; i++) _plates[i] = MakePlate(root, s.Players[i]);

            // Dice tray: moves beside whoever is rolling.
            _tray = Ui.Rect("Tray", root);
            var glow = Ui.Picture(_tray, "fx/glow", "Glow");
            glow.preserveAspect = false;
            glow.color = new Color(1f, 0.82f, 0.3f, 0.55f);
            glow.rectTransform.Place(-0.45f, -0.45f, 1.45f, 1.45f);
            var tray = Ui.Picture(_tray, "ui/tray", "Wood");
            tray.rectTransform.Fill();
            if (tray.sprite == null) { tray.enabled = true; tray.sprite = Sprites.Rounded; tray.type = Image.Type.Sliced; tray.color = Palette.WoodDark; }
            Dice = DiceView2D.Create(_tray);
            Dice.GetComponent<RectTransform>().Place(0.16f, 0.18f, 0.84f, 0.86f);

            // Shelf: the latest line (a speech bubble for a character, otherwise a hint) and the recent rolls.
            var shelf = Ui.Card(root, false, "Shelf");
            _shelf = shelf.rectTransform;
            _hint = Ui.FitLabel(_shelf, "", 36, Palette.Cream, TextAnchor.LowerLeft, FontStyle.Bold);
            _hint.rectTransform.Place(0, 0.5f, 0.6f, 1, 44, 4, 10, 36);
            _hintSub = Ui.FitLabel(_shelf, "", 30, Palette.Muted, TextAnchor.UpperLeft);
            _hintSub.rectTransform.Place(0, 0, 0.6f, 0.5f, 44, 36, 10, 4);

            var bubble = Ui.Panel(_shelf, Palette.Cream, "Bubble");
            bubble.UseArt("ui/bubble");
            _captionBg = bubble;
            bubble.rectTransform.Place(0, 0, 0.6f, 1, 26, 30, 10, 30);
            _captionWho = Ui.FitLabel(bubble.transform, "", 30, Palette.Maroon, TextAnchor.LowerLeft, FontStyle.Bold);
            _captionWho.rectTransform.Place(0, 0.55f, 1, 1, 30, 0, 20, 12);
            _caption = Ui.FitLabel(bubble.transform, "", 44, Palette.Maroon, TextAnchor.UpperLeft, FontStyle.Bold);
            _caption.rectTransform.Place(0, 0, 1, 0.58f, 30, 12, 20, 0);
            bubble.gameObject.SetActive(false);

            _rolls = Ui.Rect("RecentRolls", _shelf);
            _rolls.Place(0.6f, 0, 1, 1, 0, 30, 30, 30);
            var cap = Ui.Label(_rolls, "Recent rolls", 28, Palette.Muted, TextAnchor.LowerCenter, FontStyle.Bold);
            cap.rectTransform.Place(0, 0.55f, 1, 1);
            for (int i = 0; i < _history.Length; i++)
            {
                float x0 = i / (float)_history.Length;
                var img = Ui.Icon(_rolls, null, Color.white, "Roll");
                img.rectTransform.Place(x0, 0.08f, x0 + 1f / _history.Length, 0.55f, 4, 0, 4, 0);
                _history[i] = img;
                _historyText[i] = Ui.Label(img.transform, "", 36, Palette.Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
                _historyText[i].rectTransform.Fill();
            }

            // Short notices (no move, three sixes) float over the bottom of the board.
            _toastBg = Ui.Panel(root, new Color(0.12f, 0.02f, 0.06f, 0.88f), "Toast");
            _toastBg.raycastTarget = false;
            _toast = Ui.FitLabel(_toastBg.transform, "", 38, Palette.Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
            _toast.rectTransform.Place(0, 0, 1, 1, 24, 6, 24, 6);
            _toastBg.gameObject.SetActive(false);

            // Family moments play above everything else.
            _momentLayer = Ui.Rect("Moments", root);
        }

        Plate MakePlate(RectTransform root, PlayerState p)
        {
            var c = new Plate();
            c.Root = Ui.Rect("Plate", root);
            c.Glow = Ui.Panel(c.Root, Palette.Gold, "Glow");
            c.Glow.UseArt("ui/plate_glow");
            c.Bg = Ui.Panel(c.Root, Palette.NavyPanel, "Bg");
            c.Bg.UseArt("ui/plate");
            c.Name = Ui.FitLabel(c.Root, p.Name, 38, Palette.Cream, TextAnchor.LowerLeft, FontStyle.Bold);
            c.Status = Ui.FitLabel(c.Root, "", 28, Palette.Muted, TextAnchor.UpperLeft);

            c.Avatar = Ui.Rect("Avatar", root);
            c.AvatarGlow = Ui.Picture(c.Avatar, "fx/glow", "Glow");
            c.AvatarGlow.preserveAspect = false;
            c.AvatarGlow.color = new Color(1f, 0.82f, 0.3f, 0.7f);
            c.AvatarGlow.rectTransform.Place(-0.5f, -0.5f, 1.5f, 1.5f);
            int k = (int)p.Color;
            var disc = Ui.Picture(c.Avatar, "ui/avatar_" + k, "Disc");
            if (disc.sprite == null) { disc.enabled = true; disc.sprite = Sprites.Circle; disc.color = Palette.Player(p.Color); }
            disc.rectTransform.Fill();
            if (!p.IsComputer && p.Name == "You" && Art.Has("ui/icon_person"))
            {
                var icon = Ui.Picture(c.Avatar, "ui/icon_person", "Person");
                icon.rectTransform.Place(0.2f, 0.2f, 0.8f, 0.8f);
            }
            else
            {
                var initial = Ui.FitLabel(c.Avatar, AvatarLetters(p.Name), 64, Palette.Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
                initial.rectTransform.Place(0.15f, 0.15f, 0.85f, 0.85f);
                initial.Outlined(new Color(0, 0, 0, 0.5f), 2f);
            }
            var ring = Ui.Picture(c.Avatar, "ui/avatar_ring", "Ring");
            ring.rectTransform.Fill();
            // The colour's glyph on a small badge, so colour is never the only clue.
            var badge = Ui.Picture(c.Avatar, "ui/badge_" + k, "Badge");
            if (badge.sprite == null) { badge.enabled = true; badge.sprite = Sprites.GlyphSprite(Sprites.GlyphFor(p.Color)); badge.color = Palette.OnPlayer(p.Color); }
            badge.rectTransform.Place(0.66f, 0.0f, 1.02f, 0.36f);
            return c;
        }

        /// <summary>One letter for a one-word name ("Meera" -> "M"), two for more ("Player 2" -> "P2").</summary>
        public static string AvatarLetters(string name)
        {
            if (string.IsNullOrEmpty(name)) return "?";
            var parts = name.Trim().Split(' ');
            if (parts.Length >= 2 && parts[1].Length > 0) return (parts[0].Substring(0, 1) + parts[1].Substring(0, 1)).ToUpperInvariant();
            return name.Trim().Substring(0, 1).ToUpperInvariant();
        }

        // ---------------- state ----------------

        public void SetTurn(MatchState s, string title, string sub)
        {
            _state = s;
            _title.text = title.ToUpperInvariant();
            SetSub(sub);
            RefreshChips(s);
            _lastSize = Vector2.zero; // the tray moves to the new player
        }

        public void SetSub(string sub)
        {
            _hint.text = _state != null && _state.Phase == Phase.GameOver ? "Match over" : HintTitle(sub);
            _hintSub.text = sub;
        }

        static string HintTitle(string sub)
        {
            if (string.IsNullOrEmpty(sub)) return "";
            if (sub.StartsWith("Pick a piece")) return "Tap a glowing piece";
            if (sub.StartsWith("Tap the dice")) return "Your roll";
            if (sub.StartsWith("Thinking")) return "Thinking...";
            return "Your turn";
        }

        public void RefreshChips(MatchState s)
        {
            for (int i = 0; i < _plates.Length; i++)
            {
                var p = s.Players[i];
                var c = _plates[i];
                bool active = i == s.Current && s.Phase != Phase.GameOver;
                c.Glow.gameObject.SetActive(active);
                c.AvatarGlow.gameObject.SetActive(active);
                if (c.Bg.sprite == null) c.Bg.color = active ? Palette.NavyLight : Palette.NavyPanel;
                string place = p.Place == 1 ? "Winner" : p.Place == 2 ? "2nd place" : p.Place == 3 ? "3rd place" : p.Place == 4 ? "4th place" : null;
                c.Status.text = place ?? $"{p.PiecesHome}/{s.Rules.PiecesToFinish} home" + (p.Captures > 0 ? $"  \u00b7  {p.Captures} capture{(p.Captures == 1 ? "" : "s")}" : "");
            }
            // The last few values rolled in the match, as little dice in the chosen look.
            int n = _history.Length, start = Math.Max(0, s.RollHistory.Count - n);
            string theme = GameSettings.DiceTheme;
            for (int i = 0; i < n; i++)
            {
                int idx = start + i;
                bool has = idx < s.RollHistory.Count;
                int v = has ? s.RollHistory[idx] : 0;
                var face = has ? Art.Get("dice/" + theme + "_" + v) : null;
                _history[i].sprite = face;
                _history[i].enabled = face != null;
                _historyText[i].text = has && face == null ? v.ToString() : "";
                _historyText[i].color = v == 6 ? Palette.Gold : Palette.Cream;
            }
        }

        /// <summary>A short line about what just happened (capture, roll again, no move). Never covers the dice.</summary>
        public void Toast(string text, float seconds = 1.6f)
        {
            _toast.text = text;
            _toastBg.gameObject.SetActive(true);
            _toastUntil = Time.unscaledTime + seconds;
        }

        /// <summary>Shows what a character says in a speech bubble, so sound is never the only cue.</summary>
        public void Caption(string speaker, string line, Color playerColor, float seconds)
        {
            _captionWho.text = speaker;
            _captionWho.color = Color.Lerp(playerColor, Color.black, 0.15f);
            _caption.text = line;
            _captionBg.gameObject.SetActive(true);
            _hint.enabled = _hintSub.enabled = false;
            _captionUntil = Time.unscaledTime + Mathf.Max(1.4f, seconds + 0.8f);
        }

        /// <summary>A family moment (six, caught, home, win) played above the board for a second or two.</summary>
        public void PlayMoment(Reaction r, PlayerColor color, bool full)
        {
            if (!gameObject.activeInHierarchy) return;
            // Only one moment at a time; a new one replaces the old.
            foreach (Transform child in _momentLayer) Destroy(child.gameObject);
            var m = MomentView.Create(_momentLayer, r, color, full);
            if (m != null) StartCoroutine(m.Play());
        }

        /// <summary>GOTI CUT! over the board, in time with the hit. Never blocks taps; a new banner or moment replaces it.</summary>
        public void ShowCutBanner(MatchState s, MoveOutcome m)
        {
            if (!gameObject.activeInHierarchy || m.Captures.Count == 0) return;
            foreach (Transform child in _momentLayer) Destroy(child.gameObject);
            var b = CutBanner.Create(_momentLayer, s, m);
            StartCoroutine(b.Play());
        }

        void Update()
        {
            if (_toastBg.gameObject.activeSelf && Time.unscaledTime > _toastUntil) _toastBg.gameObject.SetActive(false);
            if (_captionBg.gameObject.activeSelf && Time.unscaledTime > _captionUntil)
            {
                _captionBg.gameObject.SetActive(false);
                _hint.enabled = _hintSub.enabled = true;
            }
            var size = _root.rect.size;
            if (size != _lastSize && size.x > 1 && size.y > 1) { _lastSize = size; Layout(size); }
        }

        // ---------------- layout ----------------

        static readonly Vector2 Origin = Vector2.zero;

        static void Put(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = Origin;
            rt.pivot = Origin;
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        void Layout(Vector2 size)
        {
            float W = size.x, H = size.y;
            bool portrait = W <= H * 0.9f;
            int current = _state != null ? _state.Current : 0;
            if (!portrait && _immersive) { LayoutImmersive(W, H, current); return; }
            if (portrait)
            {
                const float top = 150, ribbon = 96, gap = 14, shelfMin = 250;
                // The painted 2D board's teak frame sits outside the playfield; leave room for it.
                float f = Art.Board2DFrame;
                float board = Mathf.Min((W - 40) / (1 + 2 * f), (H - top - ribbon - 2 * (PlateH + gap) - shelfMin - 30) / (1 + 2 * f));
                board = Mathf.Max(board, 300);
                float framePx = board * f;
                float y = H - top;
                Put(_top, 24, y, W - 48, top - 16);
                y -= ribbon;
                Put(_ribbon, W / 2 - 330, y, 660, ribbon + 10);
                y -= PlateH + gap / 2;
                float topRow = y;
                float bx = (W - board) / 2;
                y -= gap + framePx + board;
                Put(BoardArea, bx, y, board, board);
                y -= gap + framePx + PlateH;
                float bottomRow = y;
                for (int i = 0; i < _plates.Length; i++)
                {
                    var col = _state.Players[i].Color;
                    bool isTop = col == PlayerColor.Red || col == PlayerColor.Green;
                    bool left = col == PlayerColor.Red || col == PlayerColor.Blue;
                    PlacePlate(i, isTop ? topRow : bottomRow, left, W, i == current);
                }
                Put(_shelf, 20, 14, W - 40, Mathf.Max(shelfMin, y - 30));
                Put(_toastBg.rectTransform, bx + board * 0.1f, BoardArea.anchoredPosition.y + 30, board * 0.8f, 90);
                Put(_momentLayer, bx, BoardArea.anchoredPosition.y, board, board);
            }
            else
            {
                float f = Art.Board2DFrame;
                float board = Mathf.Min(H - 60, W * 0.56f) / (1 + 2 * f);
                float bx = 40 + board * f, by = (H - board) / 2;
                Put(BoardArea, bx, by, board, board);
                float px = bx + board * (1 + f) + 40, pw = W - px - 30;
                float y = H - 20;
                Put(_top, px, y - 130, pw, 130);
                y -= 140;
                Put(_ribbon, px, y - 100, pw, 106);
                y -= 110;
                const float rowH = 118;
                for (int i = 0; i < _plates.Length; i++)
                {
                    y -= rowH;
                    var p = _plates[i];
                    Put(p.Avatar, px, y, rowH - 8, rowH - 8);
                    Put(p.Root, px + rowH - 30, y + 8, pw - rowH - 30 - TraySize - 20, rowH - 24);
                    p.Name.rectTransform.Place(0, 0.48f, 1, 1, 44, 0, 12, 6);
                    p.Status.rectTransform.Place(0, 0, 1, 0.5f, 44, 6, 12, 0);
                    p.Glow.rectTransform.Place(0, 0, 1, 1, -6, -6, -6, -6);
                    p.Bg.rectTransform.Fill();
                    if (i == current) Put(_tray, px + pw - TraySize, y - (TraySize - rowH) / 2, TraySize, TraySize);
                }
                Put(_shelf, px, 20, pw, Mathf.Max(220, y - 40));
                Put(_toastBg.rectTransform, bx + board * 0.1f, by + 30, board * 0.8f, 90);
                Put(_momentLayer, bx, by, board, board);
            }
        }

        /// <summary>
        /// The 3D board played sideways: the board fills the screen behind everything; each player sits in the corner of
        /// their own yard (red top left, green top right, yellow bottom right, blue bottom left), with the dice tray beside
        /// whoever is rolling. The pause bar is a small strip at the top left, the turn ribbon at the top centre, and the
        /// latest line and recent rolls on the left side, over the garden, clear of the board.
        /// </summary>
        void LayoutImmersive(float W, float H, int current)
        {
            // The board reaches the screen's edges, under any notch or rounded corner; only the buttons and plates keep
            // inside the safe area. The HUD's own rect is the safe area, so the board is pushed out by its insets.
            var sa = Screen.safeArea;
            float k = sa.width > 0 ? W / sa.width : 1f;
            float inL = sa.xMin * k, inR = (Screen.width - sa.xMax) * k, inB = sa.yMin * k, inT = (Screen.height - sa.yMax) * k;
            Put(BoardArea, -inL, -inB, W + inL + inR, H + inB + inT);
            const float m = 18;
            Put(_top, m, H - 112 - m, 560, 112);
            Put(_ribbon, W / 2 - 280, H - 92 - 6, 560, 98);
            float topRow = H - 112 - m - 14 - PlateH, bottomRow = m;
            for (int i = 0; i < _plates.Length; i++)
            {
                var col = _state.Players[i].Color;
                bool isTop = col == PlayerColor.Red || col == PlayerColor.Green;
                bool left = col == PlayerColor.Red || col == PlayerColor.Blue;
                float y = isTop ? (left ? topRow : H - PlateH - m) : bottomRow;
                PlacePlate(i, y, left, W, i == current);
            }
            // Over the garden on the left, between the two left-hand players.
            float shelfW = Mathf.Min(520, W * 0.24f), shelfH = Mathf.Min(260, H * 0.3f);
            Put(_shelf, m, (H - shelfH) / 2, shelfW, shelfH);
            Put(_toastBg.rectTransform, W / 2 - 380, H * 0.1f, 760, 90);
            // Family moments and the goti-cut banner are drawn for a square board: centre a square on the screen.
            Put(_momentLayer, (W - H) / 2, 0, H, H);
        }

        /// <summary>Portrait: avatar at the board's edge, name plate beside it, and the dice tray inside of the plate when it's this player's turn.</summary>
        void PlacePlate(int i, float y, bool left, float W, bool current)
        {
            var p = _plates[i];
            float plateW = 300;
            float ax = left ? 18 : W - 18 - AvatarSize;
            Put(p.Avatar, ax, y + (PlateH - AvatarSize) / 2, AvatarSize, AvatarSize);
            float px = left ? ax + AvatarSize - 34 : ax - plateW + 34;
            Put(p.Root, px, y + 10, plateW, PlateH - 20);
            p.Glow.rectTransform.Place(0, 0, 1, 1, -6, -6, -6, -6);
            p.Bg.rectTransform.Fill();
            float padIn = 48, padOut = 16;
            var align = left ? TextAnchor.LowerLeft : TextAnchor.LowerRight;
            p.Name.alignment = align;
            p.Status.alignment = left ? TextAnchor.UpperLeft : TextAnchor.UpperRight;
            p.Name.rectTransform.Place(0, 0.46f, 1, 1, left ? padIn : padOut, 0, left ? padOut : padIn, 6);
            p.Status.rectTransform.Place(0, 0, 1, 0.5f, left ? padIn : padOut, 8, left ? padOut : padIn, 0);
            if (current)
            {
                float tx = left ? px + plateW + 18 : px - 18 - TraySize;
                Put(_tray, tx, y + (PlateH - TraySize) / 2, TraySize, TraySize);
            }
        }
    }

    /// <summary>
    /// One family moment over the board: the character's portrait, a big headline, their line, and a small effect
    /// (golden burst for a six, a puff and a tear when caught, marigold petals at home, fireworks for the win).
    /// Purely cosmetic: it never blocks taps and never holds up the turn.
    /// </summary>
    public sealed class MomentView : MonoBehaviour
    {
        Reaction _r;
        bool _full;
        RectTransform _rt, _portrait, _burst;
        CanvasGroup _group;
        readonly System.Collections.Generic.List<RectTransform> _bits = new System.Collections.Generic.List<RectTransform>();
        readonly System.Collections.Generic.List<Vector2> _vel = new System.Collections.Generic.List<Vector2>();

        public static bool IsMoment(ReactionType t) =>
            t == ReactionType.RolledSix || t == ReactionType.Captured || t == ReactionType.ReachedHome || t == ReactionType.Finished;

        public static MomentView Create(RectTransform layer, Reaction r, PlayerColor color, bool full)
        {
            if (!IsMoment(r.Type)) return null;
            string portrait = Art.Portrait(r.Character, r.Type == ReactionType.Captured);
            if (!Art.Has(portrait)) return null;
            var rt = Ui.Rect("Moment", layer);
            rt.Fill();
            var m = rt.gameObject.AddComponent<MomentView>();
            m._r = r; m._full = full; m._rt = rt;
            m._group = rt.gameObject.AddComponent<CanvasGroup>();
            m._group.blocksRaycasts = false;
            m._group.interactable = false;
            m.Build(color);
            return m;
        }

        void Build(PlayerColor color)
        {
            var shade = Ui.Picture(_rt, "fx/glow", "Shade");
            shade.preserveAspect = false;
            shade.color = new Color(0.08f, 0.01f, 0.04f, 0.6f);
            shade.rectTransform.Place(-0.1f, -0.1f, 1.1f, 1.1f);

            var t = _r.Type;
            if (t == ReactionType.RolledSix || t == ReactionType.Finished)
            {
                var burst = Ui.Picture(_rt, "fx/sunburst", "Burst");
                burst.rectTransform.Place(0.05f, 0.1f, 0.95f, 1.0f);
                _burst = burst.rectTransform;
            }
            else if (t == ReactionType.Captured)
            {
                var blue = Ui.Picture(_rt, "fx/glow", "Cold");
                blue.preserveAspect = false;
                blue.color = new Color(0.44f, 0.66f, 0.86f, 0.45f);
                blue.rectTransform.Place(0.15f, 0.15f, 0.85f, 0.85f);
            }
            else
            {
                var warm = Ui.Picture(_rt, "fx/glow", "Warm");
                warm.preserveAspect = false;
                warm.color = new Color(1f, 0.7f, 0.12f, 0.5f);
                warm.rectTransform.Place(0.1f, 0.1f, 0.9f, 0.9f);
            }

            var portrait = Ui.Picture(_rt, Art.Portrait(_r.Character, t == ReactionType.Captured), "Portrait");
            bool small = _r.Character == "little-one";
            portrait.rectTransform.Place(small ? 0.24f : 0.18f, 0.16f, small ? 0.76f : 0.82f, small ? 0.66f : 0.8f);
            _portrait = portrait.rectTransform;

            // Effects that sit on top of the portrait.
            if (t == ReactionType.Captured)
            {
                var puff = Ui.Picture(_rt, "fx/puff", "Puff");
                puff.rectTransform.Place(0.58f, 0.14f, 0.9f, 0.36f);
                if (_r.Character == "little-one")
                {
                    var tear = Ui.Picture(_rt, "fx/tear", "Tear");
                    tear.rectTransform.Place(0.39f, 0.42f, 0.44f, 0.5f);
                    _bits.Add(tear.rectTransform); _vel.Add(new Vector2(0, -0.05f));
                }
            }
            else
            {
                string bit = t == ReactionType.ReachedHome ? "fx/petal" : t == ReactionType.Finished ? "fx/confetti" : "fx/sparkle";
                int count = _full ? (t == ReactionType.RolledSix ? 8 : 22) : 6;
                var rnd = new System.Random(_r.Player * 31 + _r.Piece * 7 + (int)t);
                Color[] confetti = { Palette.Ruby, Palette.Forest, Palette.Amber, Palette.Azure, Palette.Gold, Palette.Cream };
                for (int i = 0; i < count; i++)
                {
                    var img = Ui.Picture(_rt, bit, "Bit");
                    float x = (float)rnd.NextDouble(), y = 0.35f + (float)rnd.NextDouble() * 0.6f, s = 0.035f + (float)rnd.NextDouble() * 0.025f;
                    img.rectTransform.Place(x - s, y - s, x + s, y + s);
                    img.rectTransform.localRotation = Quaternion.Euler(0, 0, (float)rnd.NextDouble() * 360f);
                    if (t == ReactionType.Finished) img.color = confetti[i % confetti.Length];
                    if (t == ReactionType.RolledSix) img.color = new Color(1f, 0.85f, 0.35f);
                    _bits.Add(img.rectTransform);
                    _vel.Add(t == ReactionType.RolledSix ? Vector2.zero : new Vector2(((float)rnd.NextDouble() - 0.5f) * 0.08f, -0.12f - (float)rnd.NextDouble() * 0.12f));
                }
                if (t == ReactionType.Finished)
                {
                    foreach (var (x, y, c) in new[] { (0.25f, 0.8f, Palette.Gold), (0.75f, 0.72f, Palette.Ruby) })
                    {
                        var fw = Ui.Picture(_rt, "fx/firework", "Firework");
                        fw.color = c;
                        fw.rectTransform.Place(x - 0.17f, y - 0.17f, x + 0.17f, y + 0.17f);
                        _bits.Add(fw.rectTransform); _vel.Add(Vector2.zero);
                    }
                }
            }

            var head = Ui.FitLabel(_rt, Headline(_r), 96, Palette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            head.rectTransform.Place(0.04f, 0.8f, 0.96f, 0.97f);
            head.Outlined(new Color(0.16f, 0.03f, 0.07f), 4f);

            var bubble = Ui.Panel(_rt, Palette.Cream, "Bubble");
            bubble.UseArt("ui/bubble");
            bubble.rectTransform.Place(0.1f, 0.03f, 0.9f, 0.15f);
            var said = Ui.FitLabel(bubble.transform, _r.Caption, 46, Palette.Maroon, TextAnchor.MiddleCenter, FontStyle.Bold);
            said.rectTransform.Place(0, 0, 1, 1, 30, 10, 30, 10);
        }

        /// <summary>The big word over each moment.</summary>
        public static string Headline(Reaction r)
        {
            switch (r.Type)
            {
                case ReactionType.RolledSix: return r.Character == "dadaji" ? "CHHAKKA!" : r.Character == "little-one" ? "OOH, SIX!" : "SIX!";
                case ReactionType.Captured: return r.Character == "little-one" ? "UH-OH!" : "CAUGHT!";
                case ReactionType.ReachedHome: return "HOME!";
                default: return "ALL HOME!";
            }
        }

        public IEnumerator Play()
        {
            float d = Mathf.Max(_full ? 1.6f : 1.0f, Mathf.Min(_r.Seconds, 2.4f));
            bool still = GameSettings.ReducedMotion;
            float t = 0f;
            var basePos = new System.Collections.Generic.List<Vector2>();
            foreach (var b in _bits) basePos.Add((b.anchorMin + b.anchorMax) * 0.5f);
            while (t < d)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / d);
                // Fade in fast, hold, fade out at the end.
                _group.alpha = Mathf.Clamp01(Mathf.Min(u / 0.12f, (1f - u) / 0.2f));
                if (!still)
                {
                    float pop = u < 0.15f ? Mathf.SmoothStep(0.7f, 1.06f, u / 0.15f) : Mathf.Lerp(1.06f, 1f, Mathf.Clamp01((u - 0.15f) / 0.15f));
                    _portrait.localScale = new Vector3(pop, pop, 1);
                    if (_burst != null) _burst.localRotation = Quaternion.Euler(0, 0, -t * 30f);
                    for (int i = 0; i < _bits.Count; i++)
                    {
                        var p = basePos[i] + _vel[i] * t * 3f;
                        var half = (_bits[i].anchorMax - _bits[i].anchorMin) * 0.5f;
                        _bits[i].anchorMin = new Vector2(p.x - half.x, p.y - half.y);
                        _bits[i].anchorMax = new Vector2(p.x + half.x, p.y + half.y);
                        if (_vel[i] == Vector2.zero)
                        {
                            float s = 0.6f + 0.5f * Mathf.Abs(Mathf.Sin(t * 6f + i));
                            _bits[i].localScale = new Vector3(s, s, 1);
                        }
                    }
                }
                yield return null;
            }
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// The GOTI CUT! banner: rays in the cutter's colour, a ribbon that slams in with the headline, the cutter's piece
    /// knocking the cut piece aside, a line saying who cut whom, and a shower of sparks. Plays for about a second and a half.
    /// </summary>
    public sealed class CutBanner : MonoBehaviour
    {
        RectTransform _rt, _ribbon, _rays, _shine, _attacker, _victim, _line;
        CanvasGroup _group;
        float _cy;
        Text _head;
        readonly System.Collections.Generic.List<(RectTransform rt, Vector2 vel)> _bits = new System.Collections.Generic.List<(RectTransform, Vector2)>();

        public static CutBanner Create(RectTransform layer, MatchState s, MoveOutcome m)
        {
            var rt = Ui.Rect("GotiCut", layer);
            rt.Fill();
            var b = rt.gameObject.AddComponent<CutBanner>();
            b._rt = rt;
            b._group = rt.gameObject.AddComponent<CanvasGroup>();
            b._group.blocksRaycasts = false;
            b._group.interactable = false;
            b.Build(s, m);
            return b;
        }

        void Build(MatchState s, MoveOutcome m)
        {
            var me = s.Players[m.Player];
            var victim = s.Players[m.Captures[0].Player];
            Color mine = Palette.Player(me.Color);

            // The banner sits in the half of the board away from the cut square, so the hit and the run home stay in view.
            float cy = 0.74f;
            if (m.CaptureCell >= 0 && Board.TrackPoint(m.CaptureCell).Y < 7.5) cy = 0.3f;
            _cy = cy;

            var shade = Ui.Picture(_rt, "fx/glow", "Shade");
            shade.preserveAspect = false;
            shade.color = new Color(0.08f, 0.01f, 0.04f, 0.55f);
            shade.rectTransform.Place(-0.15f, cy - 0.3f, 1.15f, cy + 0.26f);

            var rays = Ui.Picture(_rt, "fx/sunburst", "Rays");
            rays.color = Color.Lerp(mine, Color.white, 0.35f);
            rays.rectTransform.Place(0.12f, cy - 0.38f, 0.88f, cy + 0.38f);
            _rays = rays.rectTransform;

            var ribbon = Ui.Panel(_rt, Palette.Maroon, "Ribbon");
            ribbon.UseArt("ui/ribbon", 0.9f);
            ribbon.rectTransform.Place(0.03f, cy - 0.11f, 0.97f, cy + 0.11f);
            _ribbon = ribbon.rectTransform;
            _head = Ui.FitLabel(ribbon.transform, CaptureTiming.Headline(m.Captures.Count), 120, Palette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            _head.rectTransform.Place(0, 0, 1, 1, 120, 26, 120, 14);
            _head.Outlined(new Color(0.16f, 0.03f, 0.07f), 5f);
            var shine = Ui.Picture(ribbon.transform, "fx/glow", "Shine");
            shine.preserveAspect = false;
            shine.color = new Color(1f, 1f, 0.9f, 0.55f);
            shine.rectTransform.Place(-0.2f, 0.05f, -0.05f, 0.95f);
            _shine = shine.rectTransform;

            // The cutter's goti knocking the cut one aside, at the two ends of the ribbon.
            _attacker = PieceIcon((int)me.Color, 0.0f, cy - 0.08f, 0.2f, cy + 0.16f).rectTransform;
            _victim = PieceIcon((int)victim.Color, 0.8f, cy - 0.1f, 0.98f, cy + 0.08f).rectTransform;
            var hit = Ui.Picture(_rt, "fx/impact", "Hit");
            hit.color = new Color(1f, 0.9f, 0.5f, 0.9f);
            hit.rectTransform.Place(0.76f, cy - 0.12f, 1.0f, cy + 0.12f);

            string who = me.Name == "You" ? "You" : me.Name;
            string whom = m.Captures.Count > 1 ? m.Captures.Count + " gotis" : (victim.Name == "You" ? "your goti" : victim.Name + "'s goti");
            string line = $"{who} cut {whom}" + (m.ExtraRoll ? " · Roll again" : "");
            var pill = Ui.Panel(_rt, new Color(0.16f, 0.03f, 0.07f, 0.88f), "Line");
            pill.UseArt("ui/track", 0.6f);
            pill.rectTransform.Place(0.12f, cy - 0.23f, 0.88f, cy - 0.13f);
            _line = pill.rectTransform;
            var lt = Ui.FitLabel(pill.transform, line, 46, Palette.Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
            lt.rectTransform.Place(0, 0, 1, 1, 30, 8, 30, 8);

            if (!GameSettings.ReducedMotion)
            {
                Color[] cols = { mine, Palette.Gold, Palette.Cream, Color.Lerp(mine, Color.white, 0.5f) };
                for (int i = 0; i < 18; i++)
                {
                    var img = Ui.Picture(_rt, i % 3 == 0 ? "fx/confetti" : "fx/sparkle", "Bit");
                    img.color = cols[i % cols.Length];
                    float x = 0.5f + (i % 2 == 0 ? -0.05f : 0.05f), y = cy, sz = 0.025f + (i % 4) * 0.006f;
                    img.rectTransform.Place(x - sz, y - sz, x + sz, y + sz);
                    float ang = (i / 18f) * Mathf.PI * 2f;
                    _bits.Add((img.rectTransform, new Vector2(Mathf.Cos(ang) * (0.35f + (i % 5) * 0.05f), Mathf.Sin(ang) * 0.3f + 0.25f)));
                }
            }
        }

        Image PieceIcon(int color, float x0, float y0, float x1, float y1)
        {
            var img = Art.Has("board/piece_" + color) ? Ui.Picture(_rt, "board/piece_" + color, "Piece") : Ui.Icon(_rt, Sprites.Circle, Palette.Player((Core.PlayerColor)color), "Piece");
            img.preserveAspect = true;
            img.rectTransform.Place(x0, y0, x1, y1);
            return img;
        }

        static float Elastic(float u) => u >= 1f ? 1f : 1f - Mathf.Exp(-7f * u) * Mathf.Cos(u * 14f);

        public IEnumerator Play()
        {
            SoundBank.Fx(Sfx.CutSting, 0.85f);
            bool still = GameSettings.ReducedMotion;
            float d = CaptureTiming.BannerHold, t = 0f;
            var bitStart = new System.Collections.Generic.List<Vector2>();
            foreach (var (rt, _) in _bits) bitStart.Add((rt.anchorMin + rt.anchorMax) * 0.5f);
            while (t < d)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / d);
                _group.alpha = Mathf.Clamp01(Mathf.Min(t / 0.06f, (1f - u) / 0.15f));
                if (!still)
                {
                    // The ribbon slams in big and settles; the headline tilts back level.
                    float slam = t < 0.22f ? Mathf.Lerp(2.3f, 1f, Elastic(t / 0.22f)) : 1f;
                    float exit = u > 0.85f ? 1f + (u - 0.85f) * 0.8f : 1f;
                    _ribbon.localScale = new Vector3(slam * exit, slam * exit, 1);
                    _ribbon.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-9f, -2.5f, Mathf.Clamp01(t / 0.3f)));
                    _rays.localRotation = Quaternion.Euler(0, 0, -t * 40f);
                    float rs = Mathf.SmoothStep(0.3f, 1f, Mathf.Clamp01(t / 0.25f));
                    _rays.localScale = new Vector3(rs, rs, 1);
                    // A shine sweeps across the ribbon once it has landed.
                    float sw = Mathf.Clamp01((t - 0.3f) / 0.45f);
                    _shine.anchorMin = new Vector2(Mathf.Lerp(-0.2f, 1.05f, sw), 0.05f);
                    _shine.anchorMax = new Vector2(Mathf.Lerp(-0.05f, 1.2f, sw), 0.95f);
                    // The cutter's goti swings in from the left and knocks the other spinning off to the right.
                    float a = Mathf.Clamp01(t / 0.18f);
                    _attacker.localPosition = new Vector3(Mathf.Lerp(-220f, 0f, a * a), 0, 0);
                    _attacker.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(30f, 0f, a));
                    float k = Mathf.Clamp01((t - 0.12f) / 0.5f);
                    _victim.localPosition = new Vector3(k * 60f, -k * k * 40f, 0);
                    _victim.localRotation = Quaternion.Euler(0, 0, -k * 200f);
                    float ls = t < 0.3f ? 0f : Mathf.SmoothStep(0.6f, 1f, Mathf.Clamp01((t - 0.3f) / 0.15f));
                    _line.localScale = new Vector3(ls, ls, 1);
                    for (int i = 0; i < _bits.Count; i++)
                    {
                        var (rt, vel) = _bits[i];
                        var p = bitStart[i] + vel * t - new Vector2(0, 0.35f * t * t);
                        var half = (rt.anchorMax - rt.anchorMin) * 0.5f;
                        rt.anchorMin = p - half; rt.anchorMax = p + half;
                        rt.localRotation = Quaternion.Euler(0, 0, t * 360f * (i % 2 == 0 ? 1 : -1));
                    }
                }
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
