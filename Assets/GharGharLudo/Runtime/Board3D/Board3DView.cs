using System;
using System.Collections;
using System.Collections.Generic;
using GharGharLudo.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GharGharLudo
{
    /// <summary>
    /// The 3D family board: a wooden tabletop board, a real die and one family figure per piece. A camera renders
    /// it into the HUD's board area, so the same HUD, dice tray and menus serve both board styles.
    /// </summary>
    public sealed class Board3DView : MonoBehaviour, IBoardView, IPointerClickHandler
    {
        sealed class Piece
        {
            public int Player, Index;
            public FamilyFigure Figure;
            public GridPoint Point;
            public int ShownPos;
            public bool Highlighted;
        }

        public event Action<int, int> PieceTapped;

        RectTransform _area;
        RawImage _image;
        Camera _cam;
        RenderTexture _rt;
        Transform _world, _piecesRoot;
        Dice3D _dice;
        readonly List<Piece> _pieces = new List<Piece>();
        MatchState _state;
        int _viewMode; // 0 tilted, 1 top-down
        float _pitch = 58f, _pitchTarget = 58f;
        Vector2Int _rtSize;
        Text _viewLabel;
        RectTransform _viewButton;
        bool _wideLayout;

        static readonly Vector3 WorldOrigin = new Vector3(0, -500f, 0); // far from anything else in the scene

        public static Vector3 ToWorld(GridPoint p) => new Vector3((float)p.X - 7.5f, 0f, 7.5f - (float)p.Y);

        public static Board3DView Create(RectTransform area)
        {
            var host = Ui.Rect("Board3D", area);
            host.Fill();
            var v = host.gameObject.AddComponent<Board3DView>();
            v.Build(area, host);
            return v;
        }

        void Build(RectTransform area, RectTransform host)
        {
            _area = area;
            var frame = Ui.Panel(host, Palette.WoodDark, "Frame");
            frame.rectTransform.Place(0, 0, 1, 1, -6, -6, -6, -6);
            frame.raycastTarget = false;
            var view = Ui.Rect("View", host);
            view.Fill();
            _image = view.gameObject.AddComponent<RawImage>();
            _image.color = Color.white;
            _image.raycastTarget = true;

            _world = new GameObject("Board3DWorld").transform;
            _world.position = WorldOrigin;
            BuildScene();

            var camGo = new GameObject("BoardCamera");
            camGo.transform.SetParent(_world, false);
            _cam = camGo.AddComponent<Camera>();
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = _baked ? _look.Background : _theme != null ? _theme.Background : Color.Lerp(Palette.Navy, Palette.WoodDark, 0.35f);
            _cam.cullingMask = ~DiceStage.LayerMask;
            _cam.fieldOfView = 30f;
            _cam.nearClipPlane = 1f;
            _cam.farClipPlane = 120f;
            _cam.enabled = false;

            // View toggle in the board corner.
            var btn = Ui.Button(host, "Top view", ToggleView, Ui.ButtonStyle.Quiet, 30);
            _viewButton = btn.GetComponent<RectTransform>();
            _viewButton.Box(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-10, -10), new Vector2(190, 70));
            if (!Art.Has("ui/track")) btn.GetComponent<Image>().color = new Color(0.05f, 0.1f, 0.12f, 0.55f);
            _viewLabel = btn.GetComponentInChildren<Text>();
        }

        void OnDestroy()
        {
            SoundBank.Ambience(null);
            if (_world != null) Destroy(_world.gameObject);
            if (_rt != null) { _rt.Release(); Destroy(_rt); }
        }

        void ToggleView()
        {
            _viewMode = 1 - _viewMode;
            _pitchTarget = _viewMode == 0 ? TablePitch : 86f;
            if (GameSettings.ReducedMotion) _pitch = _pitchTarget;
            _viewLabel.text = _viewMode == 0 ? "Top view" : "Table view";
        }

        // ---------------- scene ----------------

        GameObject Box(Transform parent, Vector3 pos, Vector3 size, Color c, string name, float smooth = 0.3f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = Materials3D.Lit(c, smooth);
            return go;
        }

        BoardTheme _theme;

        /// <summary>The place chosen at setup, how it looks, and whether it was built from its baked files.</summary>
        PlaceInfo _place;
        PlaceLook _look;
        bool _baked;
        /// <summary>How far the squares a piece stands on sit above the plain table's board top (baked places have raised tiles).</summary>
        float _floorLift;

        float TablePitch => _baked ? _look.Pitch : 58f;

        void BuildScene()
        {
            _place = PlaceLibrary.SelectedPlace;
            _look = PlaceLook.For(_place);
            if (!string.IsNullOrEmpty(_look.Scene)) _baked = BuildBakedPlace();
            if (!_baked) BuildTable(_look.TableTheme ?? "courtyard");
            _pitch = _pitchTarget = TablePitch;

            _piecesRoot = new GameObject("Pieces").transform;
            _piecesRoot.SetParent(_world, false);
            _piecesRoot.localPosition = new Vector3(0, _floorLift, 0);
            _dice = Dice3D.Create(_world);
            SoundBank.Ambience(_look.Ambience);
            SoundBank.Music(string.IsNullOrEmpty(_look.Music) ? "music_home" : _look.Music);
        }

        /// <summary>
        /// A baked place: its meshes and pictures (light already in them), a sun that lights only the figures and the die to
        /// match the bake, and no real-time shadows (each figure gets a soft blob instead).
        /// </summary>
        bool BuildBakedPlace()
        {
            var root = new GameObject("PlaceRoot").transform;
            root.SetParent(_world, false);
            if (!PlaceScene.Build(root, _look)) { Destroy(root.gameObject); return false; }
            var lightGo = new GameObject("Sun");
            lightGo.transform.SetParent(_world, false);
            lightGo.transform.localRotation = Quaternion.Euler(_look.SunEuler);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = _look.SunColor;
            light.intensity = _look.SunIntensity;
            light.shadows = LightShadows.None;
            light.cullingMask = ~DiceStage.LayerMask;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = _look.Ambient;
            _floorLift = _look.Floor - 0.012f;
            _theme = null;
            return true;
        }

        /// <summary>The table look: the board on a table in one of the original five themes.</summary>
        void BuildTable(string themeId)
        {
            _theme = BoardTheme.Load(themeId);
            var t = _theme ?? new BoardTheme { Id = "courtyard" };

            var lightGo = new GameObject("Sun");
            lightGo.transform.SetParent(_world, false);
            lightGo.transform.localRotation = Quaternion.Euler(t.SunEuler);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = t.SunColor;
            light.intensity = t.SunIntensity;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.55f;
            light.cullingMask = ~DiceStage.LayerMask;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = t.Ambient;

            // Table, board body, trim and the painted top.
            var table = Box(_world, new Vector3(0, -0.85f, 0), new Vector3(60f, 0.2f, 60f), t.Table, "Table");
            var tableTex = t.TableTexture != null ? Art.Tex(t.TableTexture) : null;
            table.GetComponent<MeshRenderer>().sharedMaterial = tableTex != null
                ? Materials3D.Tiled(tableTex, t.TableTiles, Color.white, t.TableSmooth)
                : Materials3D.Lit(t.Table, t.TableSmooth);
            Box(_world, new Vector3(0, -0.36f, 0), new Vector3(16.6f, 0.72f, 16.6f), t.Body, "BoardBody", t.BodySmooth);
            Box(_world, new Vector3(0, -0.02f, 0), new Vector3(15.6f, 0.06f, 15.6f), t.Inlay, "Inlay", t.InlaySmooth);
            Box(_world, new Vector3(0, 0.0f, 7.95f), new Vector3(16.1f, 0.1f, 0.12f), t.Trim, "TrimN", t.TrimSmooth);
            Box(_world, new Vector3(0, 0.0f, -7.95f), new Vector3(16.1f, 0.1f, 0.12f), t.Trim, "TrimS", t.TrimSmooth);
            Box(_world, new Vector3(7.95f, 0.0f, 0), new Vector3(0.12f, 0.1f, 16.1f), t.Trim, "TrimE", t.TrimSmooth);
            Box(_world, new Vector3(-7.95f, 0.0f, 0), new Vector3(0.12f, 0.1f, 16.1f), t.Trim, "TrimW", t.TrimSmooth);

            var top = new GameObject("BoardTop");
            top.transform.SetParent(_world, false);
            top.transform.localPosition = new Vector3(0, 0.012f, 0);
            top.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Plane(15f);
            // The theme's painted board; the courtyard board, then the code-painted one, if that art is missing.
            var painted = Art.Tex(t.Top) ?? Art.Tex("board/top3d");
            top.AddComponent<MeshRenderer>().sharedMaterial = Materials3D.Textured(painted != null ? painted : BoardPainter.Paint(1024), 0.15f);
            if (_theme != null) AddThemeProps(_theme); else AddFestiveTable();

            // Raised home triangles in the centre.
            var c0 = new Vector3(-1.5f, 0.012f, 1.5f); var c1 = new Vector3(1.5f, 0.012f, 1.5f);
            var c2 = new Vector3(1.5f, 0.012f, -1.5f); var c3 = new Vector3(-1.5f, 0.012f, -1.5f);
            var mid = new Vector3(0, 0.012f, 0);
            HomeTri(c3, c0, mid, PlayerColor.Red);    // left
            HomeTri(c0, c1, mid, PlayerColor.Green);  // top
            HomeTri(c1, c2, mid, PlayerColor.Yellow); // right
            HomeTri(c2, c3, mid, PlayerColor.Blue);   // bottom
        }

        /// <summary>Builds the theme's surroundings: its props, lamps, pictures on the table, rain or twinkling lights.</summary>
        void AddThemeProps(BoardTheme t)
        {
            var root = new GameObject("Theme_" + t.Id).transform;
            root.SetParent(_world, false);
            Twinkle twinkle = null;
            foreach (var p in t.Props)
            {
                var go = Primitive(root, p.Kind, p.Pos, p.Scale, p.Color);
                go.transform.localRotation = Quaternion.Euler(p.Euler);
                if (p.Emit > 0f)
                {
                    var mat = Materials3D.Unlit(p.Color);
                    go.GetComponent<MeshRenderer>().sharedMaterial = mat;
                    if (p.Tag == "twinkle" && t.Twinkle)
                    {
                        if (twinkle == null) twinkle = root.gameObject.AddComponent<Twinkle>();
                        twinkle.Bulbs.Add(mat);
                        twinkle.Colors.Add(p.Color);
                    }
                }
                else go.GetComponent<MeshRenderer>().sharedMaterial = Materials3D.Lit(p.Color, p.Smooth);
            }
            foreach (var d in t.Decals)
            {
                var tex = Art.Tex(d.Texture);
                if (tex == null) continue;
                var q = new GameObject("Decal");
                q.transform.SetParent(root, false);
                q.transform.localPosition = d.Pos;
                q.transform.localRotation = Quaternion.Euler(0, d.Yaw, 0);
                q.transform.localScale = new Vector3(d.SizeX / 15f, 1f, d.SizeZ / 15f);
                q.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Plane(15f);
                q.AddComponent<MeshRenderer>().sharedMaterial = Materials3D.Cutout(tex, d.Texture.Contains("puddle") ? 0.9f : 0.2f);
            }
            foreach (var l in t.Lights)
            {
                var lg = new GameObject("Lamp");
                lg.transform.SetParent(root, false);
                lg.transform.localPosition = l.Pos;
                var lamp = lg.AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.color = l.Color;
                lamp.intensity = l.Intensity;
                lamp.range = l.Range;
                lamp.shadows = LightShadows.None;
                lamp.cullingMask = ~DiceStage.LayerMask;
                if (l.Flicker)
                {
                    var f = lg.AddComponent<FlameFlicker>();
                    f.Lamp = lamp;
                    f.Base = l.Intensity;
                }
            }
            if (t.Rain)
            {
                var rain = new GameObject("Rain");
                rain.transform.SetParent(root, false);
                rain.AddComponent<RainFx>().Build(rain.transform, Materials3D.Lit(new Color(0.78f, 0.86f, 0.92f), 0.9f), 140);
            }
        }

        /// <summary>Figures stand a little taller than one square so the family reads on a phone.</summary>
        const float FigureScale = 1.2f;

        /// <summary>The camera sits this much closer than a tight fit; the board's outer frame may touch the edges.</summary>
        const float CameraZoom = 0.9f;

        /// <summary>Clay diyas glowing on the table around the board, and a brass ghar medallion on the centre home.</summary>
        void AddFestiveTable()
        {
            var clay = new Color(0.72f, 0.30f, 0.13f);
            foreach (var at in new[] { new Vector3(-9.6f, -0.75f, 9.6f), new Vector3(9.6f, -0.75f, 9.6f), new Vector3(-9.3f, -0.75f, -4.5f), new Vector3(9.3f, -0.75f, -4.5f) })
            {
                var diya = new GameObject("Diya").transform;
                diya.SetParent(_world, false);
                diya.localPosition = at;
                Primitive(diya, PrimitiveType.Sphere, new Vector3(0, 0.12f, 0), new Vector3(1.1f, 0.5f, 1.1f), clay);
                Primitive(diya, PrimitiveType.Cylinder, new Vector3(0, 0.33f, 0), new Vector3(0.9f, 0.02f, 0.9f), new Color(0.35f, 0.13f, 0.05f));
                var flame = Primitive(diya, PrimitiveType.Sphere, new Vector3(0, 0.6f, 0), new Vector3(0.18f, 0.42f, 0.18f), new Color(1f, 0.85f, 0.4f));
                flame.GetComponent<MeshRenderer>().sharedMaterial = Materials3D.Unlit(new Color(1f, 0.85f, 0.4f));
                var lightGo = new GameObject("Glow");
                lightGo.transform.SetParent(diya, false);
                lightGo.transform.localPosition = new Vector3(0, 0.9f, 0);
                var l = lightGo.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(1f, 0.62f, 0.25f);
                l.intensity = 2.2f;
                l.range = 6f;
                l.shadows = LightShadows.None;
            }
            var brass = new Color(0.80f, 0.58f, 0.25f);
            var maroon = new Color(0.36f, 0.08f, 0.16f);
            Primitive(_world, PrimitiveType.Cylinder, new Vector3(0, 0.13f, 0), new Vector3(1.15f, 0.03f, 1.15f), brass);
            Primitive(_world, PrimitiveType.Cube, new Vector3(0, 0.26f, 0.05f), new Vector3(0.36f, 0.22f, 0.3f), maroon);
            var roof = Primitive(_world, PrimitiveType.Cube, new Vector3(0, 0.42f, 0.05f), new Vector3(0.3f, 0.3f, 0.32f), maroon);
            roof.transform.localRotation = Quaternion.Euler(0, 0, 45f);
        }

        GameObject Primitive(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Color c, Material mat)
        {
            var go = Primitive(parent, type, pos, scale, c);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        GameObject Primitive(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Color c)
        {
            var go = GameObject.CreatePrimitive(type);
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = Materials3D.Lit(c, 0.35f);
            return go;
        }

        void HomeTri(Vector3 a, Vector3 b, Vector3 c, PlayerColor col)
        {
            var go = new GameObject("Home" + col);
            go.transform.SetParent(_world, false);
            go.AddComponent<MeshFilter>().sharedMesh = MeshFactory.Prism(a, b, c, 0.1f);
            go.AddComponent<MeshRenderer>().sharedMaterial = Materials3D.Lit(Palette.Player(col), 0.35f);
        }

        // ---------------- camera and render target ----------------

        void LateUpdate()
        {
            if (_cam == null || _area == null) return;
            var canvas = _area.GetComponentInParent<Canvas>();
            float scale = canvas != null ? canvas.scaleFactor : 1f;
            var size = _area.rect.size * scale;
            var want = new Vector2Int(Mathf.Clamp(Mathf.RoundToInt(size.x), 64, 2048), Mathf.Clamp(Mathf.RoundToInt(size.y), 64, 2048));
            if (_rt == null || Mathf.Abs(want.x - _rtSize.x) > 4 || Mathf.Abs(want.y - _rtSize.y) > 4)
            {
                if (_rt != null) { _rt.Release(); Destroy(_rt); }
                _rt = new RenderTexture(want.x, want.y, 24) { antiAliasing = 4, name = "BoardRT" };
                _rt.Create();
                _rtSize = want;
                _cam.targetTexture = _rt;
                _image.texture = _rt;
                _cam.enabled = true;
                _fittedPitch = -1f;
            }
            bool wide = _area.rect.width > _area.rect.height * 1.3f;
            if (wide != _wideLayout && _viewButton != null)
            {
                // On the full-screen landscape board the corners hold the players, so the button sits at the right edge.
                _wideLayout = wide;
                if (wide) _viewButton.Box(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-24, 0), new Vector2(190, 70));
                else _viewButton.Box(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-10, -10), new Vector2(190, 70));
            }
            _pitch = Mathf.Lerp(_pitch, _pitchTarget, 1f - Mathf.Exp(-Time.deltaTime * 6f));
            if (Mathf.Abs(_pitch - _fittedPitch) > 0.05f) { FitCamera(); _fittedPitch = _pitch; }
            _cam.transform.position = _camHome + _cam.transform.rotation * _shake;
        }

        float _fittedPitch = -1f;
        Vector3 _camHome;
        static readonly float[] Heights = { 0f, 1.1f };

        /// <summary>Places the camera so the whole board (frame included) fills the view at the current pitch.</summary>
        void FitCamera()
        {
            _cam.aspect = _rtSize.y > 0 ? _rtSize.x / (float)_rtSize.y : 1f;
            float pitch = _pitch * Mathf.Deg2Rad;
            var forward = new Vector3(0, -Mathf.Sin(pitch), Mathf.Cos(pitch));
            var target = WorldOrigin + new Vector3(0, 0, -0.35f * Mathf.Cos(pitch));
            // Binary search on distance until the board corners just fit with a small margin.
            float lo = 10f, hi = 90f;
            for (int i = 0; i < 18; i++)
            {
                float d = (lo + hi) * 0.5f;
                _cam.transform.position = target - forward * d;
                _cam.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
                if (Fits()) hi = d; else lo = d;
            }
            _cam.transform.position = target - forward * (hi * (_baked ? 1f : CameraZoom));
            _camHome = _cam.transform.position;
        }

        bool Fits()
        {
            const float m = 0.02f;
            if (_baked && _viewMode == 0)
            {
                // A baked place frames its plaza (the cut-corner octagon) and the havelis' roofs behind it.
                float h = _look.FitHalf, c = _look.FitCut;
                for (int i = 0; i < 8; i++)
                {
                    float x = (i == 0 || i == 5) ? -h + c : (i == 1 || i == 4) ? h - c : (i == 2 || i == 3) ? h : -h;
                    float z = (i == 0 || i == 1) ? -h : (i == 4 || i == 5) ? h : (i == 2 || i == 7) ? -h + c : h - c;
                    if (!InView(new Vector3(x, 0, z), m)) return false;
                }
                foreach (var e in _look.FitExtra) if (!InView(e, m)) return false;
                return true;
            }
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0) ? -8.35f : 8.35f, z = (i < 2) ? -8.35f : 8.35f;
                foreach (float y in Heights)
                {
                    var vp = _cam.WorldToViewportPoint(WorldOrigin + new Vector3(x, y, z));
                    if (vp.z <= 0 || vp.x < m || vp.x > 1 - m || vp.y < m || vp.y > 1 - m) return false;
                }
            }
            return true;
        }

        bool InView(Vector3 local, float m)
        {
            var vp = _cam.WorldToViewportPoint(WorldOrigin + local);
            return vp.z > 0 && vp.x >= m && vp.x <= 1 - m && vp.y >= m && vp.y <= 1 - m;
        }

        // ---------------- taps ----------------

        public void OnPointerClick(PointerEventData e)
        {
            if (_cam == null) return;
            var rt = _image.rectTransform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out var local)) return;
            var r = rt.rect;
            var vp = new Vector2((local.x - r.xMin) / r.width, (local.y - r.yMin) / r.height);
            Piece best = null;
            float bestD = 0.075f;
            foreach (var p in _pieces)
            {
                if (!p.Highlighted) continue;
                var w = _cam.WorldToViewportPoint(p.Figure.transform.position + Vector3.up * 0.35f);
                float d = Vector2.Distance(vp, new Vector2(w.x, w.y));
                if (d < bestD) { bestD = d; best = p; }
            }
            if (best != null) PieceTapped?.Invoke(best.Player, best.Index);
        }

        // ---------------- IBoardView ----------------

        public void Show(MatchState s)
        {
            _state = s;
            if (_pieces.Count != s.Players.Length * 4)
            {
                foreach (var p in _pieces) Destroy(p.Figure.gameObject);
                _pieces.Clear();
                for (int pl = 0; pl < s.Players.Length; pl++)
                    for (int k = 0; k < 4; k++)
                    {
                        var kind = FamilyFigures.KindFor(s.Players[pl].Characters[k], k);
                        var fig = FamilyFigures.Build(_piecesRoot, kind, s.Players[pl].Color);
                        if (_baked) AddBlobShadow(fig.transform);
                        _pieces.Add(new Piece { Player = pl, Index = k, Figure = fig });
                    }
            }
            foreach (var p in _pieces)
            {
                p.ShownPos = s.Players[p.Player].Pieces[p.Index];
                p.Point = Board.PiecePoint(s.Players[p.Player].Color, p.Index, p.ShownPos);
                FaceAlongRoute(p, s.Players[p.Player].Color);
            }
            Relayout();
        }

        /// <summary>A soft round shadow on the ground under a figure.</summary>
        void AddBlobShadow(Transform figure)
        {
            var tex = Art.Tex("fx/blob");
            var mat = tex != null ? Materials3D.BlobShadow(tex) : null;
            if (mat == null) return;
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            var col = q.GetComponent<Collider>();
            if (col != null) Destroy(col);
            q.name = "BlobShadow";
            q.transform.SetParent(figure, false);
            q.transform.localPosition = new Vector3(0, 0.006f, 0);
            q.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            q.transform.localScale = new Vector3(0.72f, 0.72f, 1f);
            var mr = q.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        void FaceAlongRoute(Piece p, PlayerColor col)
        {
            int pos = p.ShownPos;
            GridPoint here = p.Point, next;
            if (pos < 0) { next = Board.BaseCentre(col); p.Figure.Face(ToWorld(here) - ToWorld(next)); return; } // look out of the yard
            if (pos >= Board.Home) { p.Figure.Face(-ToWorld(here)); return; }
            next = Board.PiecePoint(col, p.Index, Board.Step(pos, true));
            p.Figure.Face(ToWorld(next) - ToWorld(here));
        }

        public void SetCurrentPlayer(int player) { }

        public void SetHighlights(int player, IList<int> pieces)
        {
            foreach (var p in _pieces)
            {
                p.Highlighted = p.Player == player && pieces != null && pieces.Contains(p.Index);
                p.Figure.SetHighlighted(p.Highlighted);
            }
        }

        void Relayout()
        {
            var groups = new Dictionary<string, List<Piece>>();
            foreach (var p in _pieces)
            {
                string key = Math.Round(p.Point.X, 2) + ":" + Math.Round(p.Point.Y, 2);
                if (!groups.TryGetValue(key, out var list)) groups[key] = list = new List<Piece>();
                list.Add(p);
            }
            foreach (var list in groups.Values)
            {
                int n = list.Count;
                for (int i = 0; i < n; i++)
                {
                    var p = list[i];
                    float ox = 0, oz = 0, scale = 1f;
                    if (n == 2) { ox = i == 0 ? -0.22f : 0.22f; scale = 0.78f; }
                    else if (n >= 3) { ox = i % 2 == 0 ? -0.22f : 0.22f; oz = (i / 2) % 2 == 0 ? 0.22f : -0.22f; scale = 0.64f; }
                    if (p.ShownPos >= Board.Home) scale = Mathf.Min(scale, 0.7f);
                    p.Figure.transform.localPosition = ToWorld(p.Point) + new Vector3(ox, 0.012f, oz);
                    scale *= FigureScale;
                    p.Figure.transform.localScale = new Vector3(scale, scale, scale);
                }
            }
        }

        public void PlayReaction(Reaction r)
        {
            var p = Find(r.Player, r.Piece);
            if (p != null) p.Figure.React(r.Type, r.Seconds);
        }

        public IEnumerator ShowRoll(MatchState s, int player, int value)
        {
            var col = s.Players[player].Color;
            var at = ToWorld(Board.BaseCentre(col)) + new Vector3(0, 0.012f + _floorLift, 0);
            // Thrown in from the yard's outer side, between two of the waiting pieces, towards the board.
            var toCentre = -ToWorld(Board.BaseCentre(col));
            var dir = ((int)col % 2 == 0) ? new Vector3(Mathf.Sign(toCentre.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(toCentre.z));
            yield return _dice.Roll(at, value, Core.DiceTumble.SeedFor(s), dir);
        }

        int _lastSequence;

        public event Action<MatchState, MoveOutcome> CutLanded;

        public IEnumerator PlayMove(MatchState s, MoveOutcome m)
        {
            // Each move plays once: a repeated outcome is ignored.
            if (m.Sequence > 0 && m.Sequence <= _lastSequence) { Show(s); yield break; }
            _lastSequence = m.Sequence;
            _state = s;
            SetHighlights(-1, null);
            var p = Find(m.Player, m.Piece);
            var col = s.Players[m.Player].Color;
            p.Figure.transform.localScale = Vector3.one * FigureScale;
            float step = GameSettings.StepTime * 1.25f;
            bool cut = m.Captures.Count > 0;

            if (m.Entered)
            {
                SoundBank.Fx(Sfx.EnterBoard);
                var target = Board.PiecePoint(col, m.Piece, 0);
                p.Figure.Face(ToWorld(target) - ToWorld(p.Point));
                yield return Hop(p, target, step * 2.5f, 0.9f);
                p.ShownPos = 0;
            }
            else
            {
                p.Figure.SetWalking(true);
                int walk = cut ? m.Path.Count - 1 : m.Path.Count;
                for (int i = 0; i < walk; i++)
                {
                    var target = Board.PiecePoint(col, m.Piece, m.Path[i]);
                    p.Figure.Face(ToWorld(target) - ToWorld(p.Point));
                    SoundBank.Fx(Sfx.Step, 0.6f, 1f + i * 0.03f);
                    yield return Hop(p, target, step, 0f);
                    p.ShownPos = m.Path[i];
                }
                p.Figure.SetWalking(false);
            }

            if (cut) yield return CutSequence(s, m, p);
            else Relayout();
            if (m.ReachedHome) SoundBank.Fx(Sfx.Home);
            Show(s);
        }

        // ---------------- the goti cut ----------------

        IEnumerator CutSequence(MatchState s, MoveOutcome m, Piece attacker)
        {
            var col = s.Players[m.Player].Color;
            var target = Board.PiecePoint(col, m.Piece, m.To);
            var victims = new List<Piece>();
            foreach (var c in m.Captures)
            {
                var v = Find(c.Player, c.Piece);
                v.ShownPos = c.FromPos;
                v.Point = Board.PiecePoint(s.Players[c.Player].Color, c.Piece, c.FromPos);
                v.Figure.transform.localPosition = ToWorld(v.Point) + new Vector3(0, 0.012f, 0);
                v.Figure.transform.localScale = Vector3.one * FigureScale;
                // The victim turns to see what's coming.
                v.Figure.Face(ToWorld(attacker.Point) - ToWorld(v.Point));
                victims.Add(v);
            }

            // 1. Pounce: crouch, then a high leap onto the victim.
            var tr = attacker.Figure.transform;
            attacker.Figure.Face(ToWorld(target) - ToWorld(attacker.Point));
            for (float t = 0f; t < CaptureTiming.Crouch; t += Time.deltaTime)
            {
                float u = t / CaptureTiming.Crouch;
                tr.localScale = new Vector3(1f + 0.12f * u, 1f - 0.2f * u, 1f + 0.12f * u) * FigureScale;
                yield return null;
            }
            tr.localScale = Vector3.one * FigureScale;
            SoundBank.Fx(Sfx.CutWhoosh, 0.9f);
            yield return Hop(attacker, target, CaptureTiming.Pounce, 1.25f);
            attacker.ShownPos = m.To;

            // 2. Impact: sound, banner, burst, flash and a small camera shake.
            SoundBank.Fx(Sfx.CutHit);
            CutLanded?.Invoke(s, m);
            var at = ToWorld(target) + new Vector3(0, 0.15f, 0);
            StartCoroutine(Squash(tr));
            StartCoroutine(ImpactBurst(at, Palette.Player(col)));
            if (CaptureTiming.Shake > 0) StartCoroutine(ShakeCamera(CaptureTiming.Shake, 0.16f));
            attacker.Figure.React(ReactionType.RolledSix, 0.8f);

            var runs = new List<Coroutine>();
            for (int i = 0; i < victims.Count; i++) runs.Add(StartCoroutine(RunHome(s, m.Captures[i], victims[i], at, i)));
            foreach (var r in runs) yield return r;
            Relayout();
        }

        IEnumerator RunHome(MatchState s, CaptureInfo c, Piece v, Vector3 impact, int order)
        {
            var vc = s.Players[c.Player].Color;
            var tr = v.Figure.transform;
            var path = c.ReturnPath;
            int squares = path.Count - 1;
            if (order > 0) yield return new WaitForSeconds(order * 0.07f);

            // Knocked up and back, tumbling head over heels.
            var from = tr.localPosition;
            var firstPt = squares > 0 ? Board.PiecePoint(vc, c.Piece, path[0]) : Board.BaseSlot(vc, c.Piece);
            var first = ToWorld(firstPt) + new Vector3(0, 0.012f, 0);
            var away = (first - impact); away.y = 0;
            if (away.sqrMagnitude < 0.01f) away = Vector3.back;
            var tumbleAxis = Vector3.Cross(Vector3.up, away.normalized);
            var rest = tr.localRotation;
            float d = CaptureTiming.Knock;
            if (squares > 0)
            {
                for (float t = 0f; t < d; t += Time.deltaTime)
                {
                    float u = Mathf.Clamp01(t / d);
                    var pos = Vector3.Lerp(from, first, Mathf.SmoothStep(0, 1, u));
                    pos.y += Mathf.Sin(u * Mathf.PI) * 1.7f;
                    tr.localPosition = pos;
                    if (!GameSettings.ReducedMotion) tr.localRotation = Quaternion.AngleAxis(-360f * Mathf.SmoothStep(0, 1, u), tumbleAxis) * rest;
                    yield return null;
                }
                tr.localRotation = rest;
                tr.localPosition = first;
                v.Point = firstPt;
                StartCoroutine(Dust(first, 0.7f));
            }

            // The run home, square by square and faster and faster, with a tap on each.
            float per = CaptureTiming.PerSquare(squares);
            v.Figure.SetWalking(true);
            for (int i = 1; i < squares; i++)
            {
                var b = Board.PiecePoint(vc, c.Piece, path[i]);
                v.Figure.Face(ToWorld(b) - ToWorld(v.Point));
                SoundBank.Fx(Sfx.CutTick, 0.5f, CaptureTiming.TickPitch(i, squares));
                yield return Hop(v, b, per, 0.18f);
                v.ShownPos = path[i];
            }
            v.Figure.SetWalking(false);

            // A last jump into the yard slot, a bump and a puff of dust, then the sad little reaction.
            var slot = Board.BaseSlot(vc, c.Piece);
            v.Figure.Face(ToWorld(slot) - ToWorld(v.Point));
            yield return Hop(v, slot, CaptureTiming.YardHop, 1.3f);
            v.ShownPos = Board.Base;
            SoundBank.Fx(Sfx.CutLand, 0.8f);
            StartCoroutine(Dust(tr.localPosition, 0.9f));
            yield return Squash(tr);
            FaceAlongRoute(v, vc);
        }

        IEnumerator Squash(Transform tr)
        {
            float d = GameSettings.ReducedMotion ? 0.05f : 0.34f;
            for (float t = 0f; t < d; t += Time.deltaTime)
            {
                float u = t / d, k = Mathf.Exp(-u * 5f) * Mathf.Cos(u * 16f);
                tr.localScale = new Vector3(1f + 0.22f * k, 1f - 0.26f * k, 1f + 0.22f * k) * FigureScale;
                yield return null;
            }
            tr.localScale = Vector3.one * FigureScale;
        }

        /// <summary>The hit in 3D: a warm flash of light, a ring of sparks racing outwards, sparks thrown up and falling, and dust.</summary>
        IEnumerator ImpactBurst(Vector3 at, Color attackerColor)
        {
            bool still = GameSettings.ReducedMotion;
            var root = new GameObject("CutFx").transform;
            root.SetParent(_world, false);
            root.localPosition = at;
            var lightGo = new GameObject("Flash");
            lightGo.transform.SetParent(root, false);
            lightGo.transform.localPosition = new Vector3(0, 0.8f, 0);
            var flash = lightGo.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.color = new Color(1f, 0.8f, 0.45f);
            flash.range = 5f;
            flash.shadows = LightShadows.None;

            var gold = new Color(1f, 0.82f, 0.32f);
            var ring = new List<Transform>();
            int ringCount = still ? 0 : 20;
            for (int i = 0; i < ringCount; i++)
                ring.Add(Primitive(root, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.12f, gold, Materials3D.Unlit(gold)).transform);
            var sparks = new List<(Transform tr, Vector3 vel)>();
            int sparkCount = still ? 0 : 16;
            var rnd = new System.Random(7);
            for (int i = 0; i < sparkCount; i++)
            {
                float ang = i / (float)sparkCount * Mathf.PI * 2f;
                var c = i % 3 == 0 ? attackerColor : i % 3 == 1 ? gold : Color.white;
                var go = Primitive(root, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.1f, c, Materials3D.Unlit(c));
                var vel = new Vector3(Mathf.Cos(ang) * (2.2f + (float)rnd.NextDouble() * 1.6f), 3.2f + (float)rnd.NextDouble() * 2.4f, Mathf.Sin(ang) * (2.2f + (float)rnd.NextDouble() * 1.6f));
                sparks.Add((go.transform, vel));
            }
            StartCoroutine(Dust(at - new Vector3(0, 0.14f, 0), 1.2f));
            float d = still ? 0.25f : 0.7f;
            for (float t = 0f; t < d; t += Time.deltaTime)
            {
                float u = t / d;
                flash.intensity = 7f * (1f - u) * (1f - u);
                float r = 0.3f + 2.4f * Mathf.Sqrt(u);
                for (int i = 0; i < ring.Count; i++)
                {
                    float ang = i / (float)ring.Count * Mathf.PI * 2f;
                    ring[i].localPosition = new Vector3(Mathf.Cos(ang) * r, 0.05f, Mathf.Sin(ang) * r);
                    ring[i].localScale = Vector3.one * 0.14f * (1f - u);
                }
                foreach (var (tr, vel) in sparks)
                {
                    var p = vel * t + new Vector3(0, -9f, 0) * t * t * 0.5f;
                    if (p.y < -0.1f) p.y = -0.1f;
                    tr.localPosition = p;
                    tr.localScale = Vector3.one * 0.11f * (1f - u * 0.8f);
                }
                yield return null;
            }
            Destroy(root.gameObject);
        }

        IEnumerator Dust(Vector3 at, float size)
        {
            if (GameSettings.ReducedMotion) yield break;
            var dust = new Color(0.86f, 0.78f, 0.66f);
            var puffs = new List<(Transform tr, Vector3 dir)>();
            for (int i = 0; i < 7; i++)
            {
                float ang = i / 7f * Mathf.PI * 2f + 0.4f;
                var go = Primitive(_world, PrimitiveType.Sphere, at, Vector3.one * 0.1f, dust);
                puffs.Add((go.transform, new Vector3(Mathf.Cos(ang), 0.25f, Mathf.Sin(ang))));
            }
            float d = 0.55f;
            for (float t = 0f; t < d; t += Time.deltaTime)
            {
                float u = t / d, e = 1f - (1f - u) * (1f - u);
                foreach (var (tr, dir) in puffs)
                {
                    tr.localPosition = at + dir * size * 0.7f * e + new Vector3(0, 0.12f, 0);
                    tr.localScale = Vector3.one * size * 0.42f * Mathf.Sin(Mathf.Clamp01(u * 1.2f) * Mathf.PI) + Vector3.one * 0.01f;
                }
                yield return null;
            }
            foreach (var (tr, _) in puffs) Destroy(tr.gameObject);
        }

        Vector3 _shake;

        IEnumerator ShakeCamera(float d, float amount)
        {
            for (float t = 0f; t < d; t += Time.deltaTime)
            {
                float k = (1f - t / d) * amount;
                _shake = new Vector3(Mathf.Sin(t * 91f) * k, Mathf.Cos(t * 77f) * k * 0.6f, 0);
                yield return null;
            }
            _shake = Vector3.zero;
        }

        IEnumerator Hop(Piece p, GridPoint target, float duration, float height)
        {
            var tr = p.Figure.transform;
            var from = tr.localPosition;
            var to = ToWorld(target) + new Vector3(0, 0.012f, 0);
            if (GameSettings.ReducedMotion) height = 0f;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                var pos = Vector3.Lerp(from, to, u * u * (3 - 2 * u));
                pos.y += Mathf.Sin(u * Mathf.PI) * height;
                tr.localPosition = pos;
                yield return null;
            }
            tr.localPosition = to;
            p.Point = target;
        }

        Piece Find(int player, int index)
        {
            foreach (var p in _pieces) if (p.Player == player && p.Index == index) return p;
            return null;
        }
    }
}
