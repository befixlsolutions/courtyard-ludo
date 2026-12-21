using System;
using System.Collections;
using System.Collections.Generic;
using GharGharLudo.Core;
using UnityEngine;
using UnityEngine.UI;

namespace GharGharLudo
{
    /// <summary>
    /// The flat board: a classic cross-shaped Ludo board drawn with uGUI inside a square RectTransform.
    /// Every element is anchored by board-grid fractions, so the board scales to any screen without layout code.
    /// </summary>
    public sealed class Board2DView : MonoBehaviour, IBoardView
    {
        sealed class Token
        {
            public int Player, Piece;
            public RectTransform Root;
            public Image Body, Rim, Glyph, Halo;
            public Button Button;
            public GridPoint Point;      // where it is drawn now (before stack offsets)
            public int ShownPos;         // route position the view shows
            public bool Highlighted;
        }

        public event Action<int, int> PieceTapped;

        RectTransform _board, _pieces;
        readonly List<Token> _tokens = new List<Token>();
        MatchState _state;
        int _current = -1;
        Image[] _baseGlow = new Image[4];

        const float G = Board.GridSize;
        const float TokenSize = 0.86f;

        public static Board2DView Create(RectTransform parent)
        {
            var rt = Ui.Rect("Board2D", parent);
            rt.Fill();
            var v = rt.gameObject.AddComponent<Board2DView>();
            v.Build(rt);
            return v;
        }

        // ---------------- anchoring helpers ----------------

        /// <summary>Anchors a rect to a box on the board grid: centre (cx, cy) in cell units, y down; size in cells.</summary>
        static RectTransform At(RectTransform rt, double cx, double cy, double w, double h)
        {
            rt.anchorMin = new Vector2((float)((cx - w / 2) / G), (float)(1 - (cy + h / 2) / G));
            rt.anchorMax = new Vector2((float)((cx + w / 2) / G), (float)(1 - (cy - h / 2) / G));
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        static Image Cell(Transform parent, double cx, double cy, double w, double h, Color c, Sprite sprite = null, string name = "Cell")
        {
            var rt = Ui.Rect(name, parent);
            At(rt, cx, cy, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = c;
            img.raycastTarget = false;
            if (sprite != null) { img.sprite = sprite; if (sprite == Sprites.RoundedSmall || sprite == Sprites.Rounded) img.type = Image.Type.Sliced; else img.preserveAspect = true; }
            return img;
        }

        // ---------------- build ----------------

        void Build(RectTransform root)
        {
            if (Art.Has("board/board2d")) { BuildPainted(root); return; }
            // Wooden frame around the board.
            var frame = Ui.Panel(root, Palette.Wood, "Frame");
            frame.rectTransform.Place(0, 0, 1, 1, -14, -14, -14, -14);
            frame.raycastTarget = false;
            var frameInner = Ui.Panel(root, Palette.WoodDark, "FrameInner");
            frameInner.rectTransform.Place(0, 0, 1, 1, -4, -4, -4, -4);
            frameInner.raycastTarget = false;

            _board = Ui.Rect("Board", root);
            _board.Fill();
            var bg = _board.gameObject.AddComponent<Image>();
            bg.color = Palette.CreamDark;
            bg.raycastTarget = false;

            // Bases: four 6x6 corners.
            for (int c = 0; c < 4; c++)
            {
                var col = (PlayerColor)c;
                var centre = Board.BaseCentre(col);
                Cell(_board, centre.X, centre.Y, 6, 6, Palette.Player(col), null, "Base");
                _baseGlow[c] = Cell(_board, centre.X, centre.Y, 5.9, 5.9, new Color(1, 1, 1, 0), Sprites.Rounded, "BaseGlow");
                Cell(_board, centre.X, centre.Y, 4.2, 4.2, Palette.Cream, Sprites.Rounded, "Yard");
                for (int k = 0; k < 4; k++)
                {
                    var p = Board.BaseSlot(col, k);
                    Cell(_board, p.X, p.Y, 1.25, 1.25, Palette.PlayerLight(col), Sprites.Circle, "Slot");
                    Cell(_board, p.X, p.Y, 1.25, 1.25, Palette.Player(col), Sprites.ThinRing, "SlotRing");
                }
                // Glyph in the yard corner so colour is never the only clue.
                var g = Cell(_board, centre.X, centre.Y, 0.9, 0.9, Palette.PlayerDark(col), Sprites.GlyphSprite(Sprites.GlyphFor(col)), "BaseGlyph");
                g.color = new Color(g.color.r, g.color.g, g.color.b, 0.45f);
            }

            // Shared track.
            for (int i = 0; i < Board.TrackLength; i++)
            {
                var p = Board.TrackPoint(i);
                Color c = Palette.Cream;
                if (Board.IsStartCell(i)) c = Palette.Player((PlayerColor)(i / 13));
                Cell(_board, p.X, p.Y, 0.94, 0.94, c, null, "Track" + i);
                if (Board.IsStarCell(i)) Cell(_board, p.X, p.Y, 0.7, 0.7, new Color(Palette.Ink.r, Palette.Ink.g, Palette.Ink.b, 0.28f), Sprites.Star, "Star");
                if (Board.IsStartCell(i))
                {
                    var col = (PlayerColor)(i / 13);
                    var arrow = Cell(_board, p.X, p.Y, 0.62, 0.62, Palette.OnPlayer(col), Sprites.Arrow, "StartArrow");
                    arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, ArrowAngle(Board.TrackPoint(i), Board.TrackPoint(i + 1)));
                }
            }

            // Home lanes and the arrow on each lane's doorway square.
            for (int c = 0; c < 4; c++)
            {
                var col = (PlayerColor)c;
                for (int k = 0; k < Board.LaneLength; k++)
                {
                    var p = Board.LanePoint(col, k);
                    Cell(_board, p.X, p.Y, 0.94, 0.94, Palette.Player(col), null, "Lane");
                }
                var door = Board.TrackPoint(Board.AbsoluteCell(col, Board.LastTrackStep));
                var lane0 = Board.LanePoint(col, 0);
                var a = Cell(_board, door.X, door.Y, 0.55, 0.55, Palette.Player(col), Sprites.Arrow, "LaneArrow");
                a.rectTransform.localRotation = Quaternion.Euler(0, 0, ArrowAngle(door, lane0));
            }

            // Centre home.
            Cell(_board, 7.5, 7.5, 3, 3, Color.white, Sprites.CentreHome(192), "Home");

            _pieces = Ui.Rect("Pieces", _board);
            _pieces.Fill();
        }

        /// <summary>
        /// Courtyard Ludo's painted board: one picture with the teak frame, rangoli yards, stars and the brass ghar in
        /// the centre. The picture's playfield matches the same 15 x 15 grid the rules use, so pieces land exactly.
        /// </summary>
        void BuildPainted(RectTransform root)
        {
            var art = Ui.Picture(root, "board/board2d", "BoardArt");
            art.preserveAspect = false;
            float f = Art.Board2DFrame;
            art.rectTransform.Place(-f, -f, 1 + f, 1 + f);
            _board = Ui.Rect("Board", root);
            _board.Fill();
            // A soft glow over the yard of whoever is playing (driven in Update).
            for (int c = 0; c < 4; c++)
            {
                var centre = Board.BaseCentre((PlayerColor)c);
                _baseGlow[c] = Cell(_board, centre.X, centre.Y, 6, 6, new Color(1, 1, 1, 0), Sprites.Rounded, "BaseGlow");
            }
            _pieces = Ui.Rect("Pieces", _board);
            _pieces.Fill();
            _painted = true;
        }

        bool _painted;

        static float ArrowAngle(GridPoint from, GridPoint to)
        {
            // Grid y grows downwards; uGUI y grows upwards.
            return Mathf.Atan2((float)(from.Y - to.Y), (float)(to.X - from.X)) * Mathf.Rad2Deg;
        }

        Token MakeToken(int player, int piece, PlayerColor col)
        {
            var t = new Token { Player = player, Piece = piece };
            t.Root = Ui.Rect("Piece", _pieces);
            var hit = t.Root.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0); // invisible, enlarged tap target
            t.Button = t.Root.gameObject.AddComponent<Button>();
            t.Button.transition = Selectable.Transition.None;
            t.Button.onClick.AddListener(() => OnTokenTapped(t));

            if (_painted && Art.Has("board/piece_" + (int)col))
            {
                // Glossy domed piece (shadow and colour glyph are part of the picture), with a gold glow when it can move.
                t.Halo = Ui.Picture(t.Root, "board/piece_hl", "Halo");
                t.Halo.rectTransform.Place(-0.35f, -0.35f, 1.35f, 1.35f);
                t.Halo.enabled = false;
                t.Rim = Ui.Icon(t.Root, null, new Color(0, 0, 0, 0), "Scale");
                t.Rim.rectTransform.Fill();
                t.Body = Ui.Picture(t.Root, "board/piece_" + (int)col, "Body");
                t.Body.rectTransform.Place(-0.08f, -0.08f, 1.08f, 1.08f);
                t.Glyph = t.Rim;
                return t;
            }
            var shadow = Ui.Icon(t.Root, Sprites.Shadow, new Color(0, 0, 0, 0.45f), "Shadow");
            shadow.rectTransform.Place(0.1f, 0.02f, 1.0f, 0.86f);
            t.Halo = Ui.Icon(t.Root, Sprites.Ring, Color.white, "Halo");
            t.Halo.rectTransform.Place(-0.18f, -0.18f, 1.18f, 1.18f);
            t.Halo.enabled = false;
            t.Rim = Ui.Icon(t.Root, Sprites.Circle, Palette.Cream, "Rim");
            t.Rim.rectTransform.Place(0.1f, 0.12f, 0.9f, 0.92f);
            t.Body = Ui.Icon(t.Root, Sprites.Circle, Palette.Player(col), "Body");
            t.Body.rectTransform.Place(0.18f, 0.2f, 0.82f, 0.84f);
            var top = Ui.Icon(t.Root, Sprites.Circle, new Color(1, 1, 1, 0.22f), "Shine");
            top.rectTransform.Place(0.28f, 0.48f, 0.62f, 0.78f);
            t.Glyph = Ui.Icon(t.Root, Sprites.GlyphSprite(Sprites.GlyphFor(col)), Palette.OnPlayer(col), "Glyph");
            t.Glyph.rectTransform.Place(0.36f, 0.38f, 0.64f, 0.66f);
            return t;
        }

        // ---------------- IBoardView ----------------

        public void Show(MatchState s)
        {
            _state = s;
            if (_tokens.Count != s.Players.Length * 4)
            {
                foreach (var t in _tokens) Destroy(t.Root.gameObject);
                _tokens.Clear();
                for (int pl = 0; pl < s.Players.Length; pl++)
                    for (int k = 0; k < 4; k++) _tokens.Add(MakeToken(pl, k, s.Players[pl].Color));
            }
            foreach (var t in _tokens)
            {
                t.ShownPos = s.Players[t.Player].Pieces[t.Piece];
                t.Point = Board.PiecePoint(s.Players[t.Player].Color, t.Piece, t.ShownPos);
            }
            Relayout();
        }

        public void SetCurrentPlayer(int player)
        {
            _current = player;
            for (int c = 0; c < 4; c++) _baseGlow[c].color = new Color(1, 1, 1, 0);
        }

        public void SetHighlights(int player, IList<int> pieces)
        {
            foreach (var t in _tokens)
            {
                t.Highlighted = t.Player == player && pieces != null && pieces.Contains(t.Piece);
                t.Halo.enabled = t.Highlighted;
            }
            Relayout();
        }

        void OnTokenTapped(Token t)
        {
            if (t.Highlighted) { PieceTapped?.Invoke(t.Player, t.Piece); return; }
            // A tap on a stack may hit a piece that can't move; pick a highlighted one on the same square instead.
            foreach (var o in _tokens)
                if (o.Highlighted && SamePoint(o.Point, t.Point)) { PieceTapped?.Invoke(o.Player, o.Piece); return; }
        }

        static bool SamePoint(GridPoint a, GridPoint b) => Math.Abs(a.X - b.X) < 0.01 && Math.Abs(a.Y - b.Y) < 0.01;

        /// <summary>Places all tokens, fanning out tokens that share a square so each stays visible and tappable.</summary>
        void Relayout()
        {
            var groups = new Dictionary<string, List<Token>>();
            foreach (var t in _tokens)
            {
                string key = Math.Round(t.Point.X, 2) + ":" + Math.Round(t.Point.Y, 2);
                if (!groups.TryGetValue(key, out var list)) groups[key] = list = new List<Token>();
                list.Add(t);
            }
            foreach (var list in groups.Values)
            {
                int n = list.Count;
                for (int i = 0; i < n; i++)
                {
                    var t = list[i];
                    double ox = 0, oy = 0, size = TokenSize;
                    bool home = t.ShownPos >= Board.Home;
                    if (n == 2) { ox = i == 0 ? -0.2 : 0.2; size = 0.68; }
                    else if (n >= 3) { ox = (i % 2 == 0 ? -0.22 : 0.22); oy = (i / 2 == 0 ? -0.22 : 0.22) + (i >= 4 ? 0.1 : 0); size = 0.56; }
                    if (home) size = Math.Min(size, 0.6);
                    double hit = t.Highlighted ? 1.3 : 1.0;
                    At(t.Root, t.Point.X + ox, t.Point.Y + oy, size * hit, size * hit);
                    SetInnerScale(t, hit);
                }
            }
            // Highlighted pieces on top so a tap always reaches them.
            foreach (var t in _tokens) if (t.Highlighted) t.Root.SetAsLastSibling();
        }

        static void SetInnerScale(Token t, double hit)
        {
            // The root grows to enlarge the tap target; keep the visible piece the same size.
            float s = (float)(1.0 / hit);
            foreach (Transform child in t.Root) child.localScale = new Vector3(s, s, 1);
        }

        void Update()
        {
            if (_tokens.Count == 0) return;
            float pulse = 1f + 0.08f * Mathf.Sin(Time.unscaledTime * 7f);
            float alpha = 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 7f);
            foreach (var t in _tokens)
            {
                if (!t.Highlighted) continue;
                float inner = t.Body.rectTransform.localScale.x * pulse;
                t.Halo.color = new Color(1f, 0.97f, 0.85f, alpha);
                t.Halo.rectTransform.localScale = new Vector3(inner, inner, 1);
            }
            if (_current >= 0 && _current < 4 && _state != null)
            {
                int c = (int)_state.Players[_current].Color;
                _baseGlow[c].color = new Color(1, 1, 1, 0.10f + 0.08f * Mathf.Sin(Time.unscaledTime * 3f));
            }
        }

        public IEnumerator ShowRoll(MatchState s, int player, int value) { yield break; }

        public void PlayReaction(Reaction r)
        {
            var t = Find(r.Player, r.Piece);
            if (t != null && !GameSettings.ReducedMotion) StartCoroutine(React(t, r));
        }

        IEnumerator React(Token t, Reaction r)
        {
            bool sad = r.Type == ReactionType.Captured || r.Type == ReactionType.ThreeSixes;
            float d = Mathf.Min(r.Seconds, 1.0f), time = 0f;
            var body = t.Body.rectTransform;
            while (time < d)
            {
                time += Time.deltaTime;
                float u = Mathf.Clamp01(time / d);
                float fade = 1f - u;
                if (sad) body.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(u * Mathf.PI * 6f) * 14f * fade);   // little head-shake wobble
                else
                {
                    float s = 1f + Mathf.Abs(Mathf.Sin(u * Mathf.PI * 3f)) * 0.22f * fade;                          // happy bounces
                    body.localScale = new Vector3(s, s, 1) * t.Rim.rectTransform.localScale.x;
                }
                yield return null;
            }
            body.localRotation = Quaternion.identity;
            body.localScale = t.Rim.rectTransform.localScale;
        }

        int _lastSequence;

        /// <summary>Raised at the moment a goti is cut, so the HUD can show GOTI CUT! in time with the hit.</summary>
        public event Action<MatchState, MoveOutcome> CutLanded;

        public IEnumerator PlayMove(MatchState s, MoveOutcome m)
        {
            // Each move plays once: a repeated outcome (or a late call after a resume) is ignored.
            if (m.Sequence > 0 && m.Sequence <= _lastSequence) { Show(s); yield break; }
            _lastSequence = m.Sequence;
            _state = s;
            var t = Find(m.Player, m.Piece);
            var col = s.Players[m.Player].Color;
            SetHighlights(-1, null);
            t.Root.SetAsLastSibling();
            float step = GameSettings.StepTime;
            bool cut = m.Captures.Count > 0;
            if (m.Entered)
            {
                SoundBank.Fx(Sfx.EnterBoard);
                yield return Hop(t, Board.PiecePoint(col, m.Piece, 0), step * 2.2f, 0.6f);
                t.ShownPos = 0;
            }
            else
            {
                // With a cut, the last square is a pounce onto the victim rather than an ordinary step.
                int walk = cut ? m.Path.Count - 1 : m.Path.Count;
                for (int i = 0; i < walk; i++)
                {
                    int pos = m.Path[i];
                    SoundBank.Fx(Sfx.Step, 0.7f, 1f + i * 0.03f);
                    yield return Hop(t, Board.PiecePoint(col, m.Piece, pos), step, 0.25f);
                    t.ShownPos = pos;
                }
            }

            if (cut) yield return CutSequence(s, m, t);
            else Relayout();
            if (m.ReachedHome) SoundBank.Fx(Sfx.Home);
            Show(s); // final truth from the rules
        }

        // ---------------- the goti cut ----------------

        IEnumerator CutSequence(MatchState s, MoveOutcome m, Token attacker)
        {
            var col = s.Players[m.Player].Color;
            var target = Board.PiecePoint(col, m.Piece, m.To);
            var victims = new List<Token>();
            foreach (var c in m.Captures) victims.Add(Find(c.Player, c.Piece));
            // Victims stand where the rules say they stood, whatever the view showed before.
            for (int i = 0; i < victims.Count; i++)
            {
                victims[i].ShownPos = m.Captures[i].FromPos;
                victims[i].Point = Board.PiecePoint(s.Players[m.Captures[i].Player].Color, m.Captures[i].Piece, m.Captures[i].FromPos);
                At(victims[i].Root, victims[i].Point.X, victims[i].Point.Y, TokenSize, TokenSize);
                SetInnerScale(victims[i], 1);
            }

            // 1. Pounce: a quick crouch, then a high leap onto the victim.
            var body = attacker.Body.rectTransform;
            float scale0 = attacker.Rim.rectTransform.localScale.x;
            for (float tc = 0f; tc < CaptureTiming.Crouch; tc += Time.deltaTime)
            {
                float u = tc / CaptureTiming.Crouch;
                body.localScale = new Vector3(scale0 * (1f + 0.14f * u), scale0 * (1f - 0.18f * u), 1);
                yield return null;
            }
            body.localScale = new Vector3(scale0, scale0, 1);
            SoundBank.Fx(Sfx.CutWhoosh, 0.9f);
            yield return Hop(attacker, target, CaptureTiming.Pounce, 0.95f);
            attacker.ShownPos = m.To;

            // 2. Impact.
            SoundBank.Fx(Sfx.CutHit);
            CutLanded?.Invoke(s, m);
            StartCoroutine(Squash(attacker));
            StartCoroutine(ImpactBurst(target, Palette.Player(col)));
            if (CaptureTiming.Shake > 0) StartCoroutine(ShakeBoard(CaptureTiming.Shake, 0.012f));

            // 3-5. Each victim is knocked back, runs home over its own squares and drops into its yard.
            var runs = new List<Coroutine>();
            for (int i = 0; i < victims.Count; i++)
                runs.Add(StartCoroutine(RunHome(s, m.Captures[i], victims[i], i)));
            foreach (var r in runs) yield return r;
            Relayout();
        }

        IEnumerator RunHome(MatchState s, CaptureInfo c, Token v, int order)
        {
            var vc = s.Players[c.Player].Color;
            v.Root.SetAsLastSibling();
            var body = v.Body.rectTransform;
            float scale0 = v.Rim.rectTransform.localScale.x;
            var path = c.ReturnPath;
            int squares = path.Count - 1; // the last entry is the yard
            var from = v.Point;
            var first = squares > 0 ? Board.PiecePoint(vc, c.Piece, path[0]) : Board.BaseSlot(vc, c.Piece);
            // Knocked up and back, spinning, a little after the hit for the second piece of a double cut.
            float delay = order * 0.06f;
            if (delay > 0) yield return new WaitForSeconds(delay);
            float d = CaptureTiming.Knock, time = 0f;
            float spinDir = (c.Piece % 2 == 0) ? 1f : -1f;
            var ghosts = MakeGhosts(v, 3);
            while (time < d && squares > 0)
            {
                time += Time.deltaTime;
                float u = Mathf.Clamp01(time / d);
                var p = Lerp(from, first, Mathf.SmoothStep(0, 1, u));
                double lift = Math.Sin(u * Math.PI) * 1.15;
                float pop = 1f + Mathf.Sin(u * Mathf.PI) * 0.35f;
                At(v.Root, p.X, p.Y - lift, TokenSize * pop, TokenSize * pop);
                SetInnerScale(v, 1);
                if (!GameSettings.ReducedMotion) body.localRotation = Quaternion.Euler(0, 0, spinDir * 540f * Mathf.SmoothStep(0, 1, u));
                TrailGhosts(ghosts, v.Root);
                yield return null;
            }
            body.localRotation = Quaternion.identity;
            v.Point = first;

            // The run home: one light tap per square, speeding along the track the piece had travelled.
            float per = CaptureTiming.PerSquare(squares);
            for (int i = 1; i < squares; i++)
            {
                var a = v.Point;
                var b = Board.PiecePoint(vc, c.Piece, path[i]);
                SoundBank.Fx(Sfx.CutTick, 0.55f, CaptureTiming.TickPitch(i, squares));
                for (float tt = 0f; tt < per; tt += Time.deltaTime)
                {
                    float u = Mathf.Clamp01(tt / per);
                    var p = Lerp(a, b, u);
                    double lift = Math.Sin(u * Math.PI) * 0.12;
                    At(v.Root, p.X, p.Y - lift, TokenSize, TokenSize);
                    SetInnerScale(v, 1);
                    TrailGhosts(ghosts, v.Root);
                    yield return null;
                }
                v.Point = b;
                v.ShownPos = path[i];
            }

            // Into the yard: a last hop with a bump and a puff of dust.
            var slot = Board.BaseSlot(vc, c.Piece);
            yield return Hop(v, slot, CaptureTiming.YardHop, 1.0f);
            foreach (var g in ghosts) Destroy(g.gameObject);
            v.ShownPos = Board.Base;
            SoundBank.Fx(Sfx.CutLand, 0.8f);
            StartCoroutine(Puff(slot, 0.9f, new Color(1f, 0.95f, 0.85f, 0.85f)));
            yield return Squash(v);
        }

        /// <summary>Faint copies trailing a flying piece (a motion streak), removed when it lands.</summary>
        List<Image> MakeGhosts(Token v, int n)
        {
            var list = new List<Image>();
            if (GameSettings.ReducedMotion) return list;
            for (int i = 0; i < n; i++)
            {
                var g = Ui.Icon(_pieces, v.Body.sprite, new Color(1, 1, 1, 0.28f - i * 0.07f), "Ghost");
                g.preserveAspect = true;
                g.rectTransform.anchorMin = v.Root.anchorMin; g.rectTransform.anchorMax = v.Root.anchorMax;
                g.rectTransform.offsetMin = g.rectTransform.offsetMax = Vector2.zero;
                g.transform.SetSiblingIndex(Mathf.Max(0, v.Root.GetSiblingIndex()));
                list.Add(g);
            }
            return list;
        }

        static void TrailGhosts(List<Image> ghosts, RectTransform leader)
        {
            Vector2 min = leader.anchorMin, max = leader.anchorMax;
            for (int i = 0; i < ghosts.Count; i++)
            {
                var g = ghosts[i].rectTransform;
                float k = 0.45f - i * 0.1f;
                g.anchorMin = Vector2.Lerp(g.anchorMin, min, k);
                g.anchorMax = Vector2.Lerp(g.anchorMax, max, k);
            }
        }

        /// <summary>Squash on landing, then an elastic bounce back to round.</summary>
        IEnumerator Squash(Token t)
        {
            var body = t.Body.rectTransform;
            float s0 = t.Rim.rectTransform.localScale.x, d = GameSettings.ReducedMotion ? 0.05f : 0.32f;
            for (float time = 0f; time < d; time += Time.deltaTime)
            {
                float u = time / d;
                float k = Mathf.Exp(-u * 5f) * Mathf.Cos(u * 16f);
                body.localScale = new Vector3(s0 * (1f + 0.28f * k), s0 * (1f - 0.24f * k), 1);
                yield return null;
            }
            body.localScale = new Vector3(s0, s0, 1);
        }

        /// <summary>The hit: a flash, a shock ring, sparks flying out and falling, and a puff of dust, all at the cut square.</summary>
        IEnumerator ImpactBurst(GridPoint at, Color attackerColor)
        {
            bool still = GameSettings.ReducedMotion;
            var fx = new List<Image>();
            Image Add(string art, Sprite fallback, Color c, double size)
            {
                var img = Art.Has(art) ? Ui.Picture(_pieces, art, "Fx") : Ui.Icon(_pieces, fallback, c, "Fx");
                img.color = c;
                img.raycastTarget = false;
                At(img.rectTransform, at.X, at.Y, size, size);
                fx.Add(img);
                return img;
            }
            var flash = Add("fx/glow", Sprites.Circle, new Color(1f, 0.92f, 0.6f, 0.95f), 2.6);
            var ring = Add("fx/ring", Sprites.Ring, new Color(1f, 0.85f, 0.4f, 0.9f), 0.8);
            var star = Add("fx/impact", Sprites.Star, Color.Lerp(attackerColor, Color.white, 0.35f), 1.6);
            var sparks = new List<(Image img, Vector2 vel, float spin, float size)>();
            int n = still ? 0 : 14;
            for (int i = 0; i < n; i++)
            {
                float ang = (i + 0.37f * (i % 3)) / n * Mathf.PI * 2f;
                float speed = 3.2f + 1.6f * ((i * 7) % 5) / 5f;
                var c = i % 3 == 0 ? attackerColor : (i % 3 == 1 ? new Color(1f, 0.82f, 0.3f) : Color.white);
                var img = Add(i % 2 == 0 ? "fx/spark" : "fx/sparkle", Sprites.Circle, c, i % 2 == 0 ? 0.42 : 0.34);
                sparks.Add((img, new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * speed, ang * Mathf.Rad2Deg, i % 2 == 0 ? 0.42f : 0.34f));
            }
            StartCoroutine(Puff(at, 1.4f, new Color(0.96f, 0.9f, 0.78f, 0.8f)));
            // The attacker's glow under the square.
            float d = still ? 0.25f : 0.62f;
            for (float t = 0f; t < d; t += Time.deltaTime)
            {
                float u = t / d;
                flash.color = new Color(1f, 0.92f, 0.6f, 0.95f * (1f - u) * (1f - u));
                float rs = 0.8f + 2.6f * Mathf.Sqrt(u);
                At(ring.rectTransform, at.X, at.Y, rs, rs);
                ring.color = new Color(1f, 0.85f, 0.4f, 0.9f * (1f - u));
                float ss = 1.6f * (u < 0.2f ? Mathf.SmoothStep(0.4f, 1.25f, u / 0.2f) : Mathf.Lerp(1.25f, 0.6f, (u - 0.2f) / 0.8f));
                At(star.rectTransform, at.X, at.Y, ss, ss);
                star.rectTransform.localRotation = Quaternion.Euler(0, 0, u * 40f);
                star.color = new Color(star.color.r, star.color.g, star.color.b, Mathf.Clamp01(1.4f - u * 1.6f));
                foreach (var (img, vel, spin, size) in sparks)
                {
                    // Grid y grows downwards, so gravity adds to y.
                    float x = (float)at.X + vel.x * t, y = (float)at.Y - vel.y * t + 4.5f * t * t;
                    float sz = size * (1f - u * 0.7f);
                    At(img.rectTransform, x, y, sz, sz);
                    img.rectTransform.localRotation = Quaternion.Euler(0, 0, spin + t * 300f);
                    var c = img.color; c.a = 1f - u * u; img.color = c;
                }
                yield return null;
            }
            foreach (var f in fx) Destroy(f.gameObject);
        }

        IEnumerator Puff(GridPoint at, float size, Color c)
        {
            if (GameSettings.ReducedMotion) yield break;
            var puffs = new List<(Image img, Vector2 dir)>();
            for (int i = 0; i < 6; i++)
            {
                float ang = i / 6f * Mathf.PI * 2f + 0.3f;
                var img = Art.Has("fx/puff") ? Ui.Picture(_pieces, "fx/puff", "Puff") : Ui.Icon(_pieces, Sprites.Circle, c, "Puff");
                img.color = c;
                img.raycastTarget = false;
                puffs.Add((img, new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * 0.6f)));
            }
            float d = 0.5f;
            for (float t = 0f; t < d; t += Time.deltaTime)
            {
                float u = t / d, e = 1f - (1f - u) * (1f - u);
                foreach (var (img, dir) in puffs)
                {
                    float s = size * (0.28f + 0.3f * e);
                    At(img.rectTransform, at.X + dir.x * size * 0.55f * e, at.Y + 0.25 - dir.y * size * 0.3f * e, s, s);
                    var col = c; col.a = c.a * (1f - u);
                    img.color = col;
                }
                yield return null;
            }
            foreach (var (img, _) in puffs) Destroy(img.gameObject);
        }

        IEnumerator ShakeBoard(float d, float amount)
        {
            var rt = (RectTransform)transform;
            var home = rt.anchoredPosition;
            float px = rt.rect.width * amount;
            for (float t = 0f; t < d; t += Time.deltaTime)
            {
                float k = (1f - t / d) * px;
                rt.anchoredPosition = home + new Vector2(Mathf.Sin(t * 91f) * k, Mathf.Cos(t * 73f) * k * 0.7f);
                yield return null;
            }
            rt.anchoredPosition = home;
        }

        IEnumerator Hop(Token t, GridPoint target, float duration, float height)
        {
            var from = t.Point;
            float time = 0f;
            if (GameSettings.ReducedMotion) height = 0f;
            while (time < duration)
            {
                time += Time.deltaTime;
                float u = Mathf.Clamp01(time / duration);
                float e = u * u * (3 - 2 * u);
                var p = Lerp(from, target, e);
                double lift = Math.Sin(u * Math.PI) * height;
                double scale = 1 + Math.Sin(u * Math.PI) * 0.12;
                At(t.Root, p.X, p.Y - lift, TokenSize * scale, TokenSize * scale);
                SetInnerScale(t, 1);
                yield return null;
            }
            t.Point = target;
            At(t.Root, target.X, target.Y, TokenSize, TokenSize);
        }

        static GridPoint Lerp(GridPoint a, GridPoint b, float u) => new GridPoint(a.X + (b.X - a.X) * u, a.Y + (b.Y - a.Y) * u);

        Token Find(int player, int piece)
        {
            foreach (var t in _tokens) if (t.Player == player && t.Piece == piece) return t;
            return null;
        }
    }
}
