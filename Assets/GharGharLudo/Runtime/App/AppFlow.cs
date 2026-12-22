using System;
using System.Collections.Generic;
using GharGharLudo.Core;
using UnityEngine;
using UnityEngine.UI;

namespace GharGharLudo
{
    /// <summary>
    /// Screens and navigation: home, match setup, rules card, the family, dice, the match itself, pause, settings and results.
    /// Every screen is built from code when shown and destroyed when left.
    /// </summary>
    public sealed class AppFlow : MonoBehaviour
    {
        RectTransform _safe, _screen, _overlay;
        MatchDriver _driver;
        MatchSetup _lastSetup;
        Action _back;

        public static AppFlow Create(Canvas canvas)
        {
            var bg = Ui.Panel(canvas.transform, Palette.Navy, "Background", false);
            bg.rectTransform.Fill();
            bg.raycastTarget = false;
            if (Art.Has("ui/bg"))
            {
                // The festive room: maroon jaali wall with soft light. Fills any screen shape without stretching.
                var room = Ui.Picture(bg.transform, "ui/bg", "Room");
                room.preserveAspect = false;
                room.raycastTarget = false;
                var fit = room.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = 1080f / 2400f;
            }
            var safe = Ui.Rect("Safe", canvas.transform);
            safe.Fill();
            safe.gameObject.AddComponent<SafeArea>();
            var flow = canvas.gameObject.AddComponent<AppFlow>();
            flow._safe = safe;
            flow.ShowHome();
            return flow;
        }

        void Update()
        {
            // Android back button.
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (_overlay != null) CloseOverlay();
                else _back?.Invoke();
            }
        }

        RectTransform NewScreen(string name, Action back)
        {
            CloseOverlay();
            if (name != "Match" && name != "Results") Orientation.Free();
            if (_driver != null) { Destroy(_driver); _driver = null; }
            if (_screen != null) Destroy(_screen.gameObject);
            _screen = Ui.Rect(name, _safe);
            _screen.Fill();
            _back = back;
            return _screen;
        }

        RectTransform NewOverlay(string name)
        {
            CloseOverlay();
            var o = Ui.Rect(name, _safe.parent);
            o.Fill();
            o.SetAsLastSibling();
            Ui.Dimmer(o);
            _overlay = o;
            if (_driver != null) _driver.Paused = true;
            return o;
        }

        void CloseOverlay()
        {
            if (_overlay == null) return;
            Destroy(_overlay.gameObject);
            _overlay = null;
            if (_driver != null) _driver.Paused = false;
        }

        /// <summary>A card in the middle of an overlay, sized for either orientation.</summary>
        static RectTransform Card(RectTransform overlay, float width, float height, bool ivory = false)
        {
            var card = Ui.Card(overlay, ivory);
            var rt = card.rectTransform;
            rt.Box(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, height));
            var fit = card.gameObject.AddComponent<FitInside>();
            fit.Margin = 40;
            return rt;
        }

        /// <summary>
        /// Home, Family and Dice are laid out for a phone held upright. On a sideways screen they are shown whole,
        /// scaled down and centred, and they rebuild themselves when the phone turns.
        /// </summary>
        static RectTransform Upright(RectTransform screen, Action rebuild)
        {
            bool portrait = Screen.width <= Screen.height;
            var watch = screen.gameObject.AddComponent<RebuildOnRotate>();
            watch.Portrait = portrait;
            watch.Rebuild = rebuild;
            if (portrait) return screen;
            var frame = Ui.Rect("Upright", screen);
            frame.Box(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1080, 1920));
            frame.gameObject.AddComponent<FitInside>().Margin = 0;
            return frame;
        }

        /// <summary>Back button and a gold title across the top of a full screen.</summary>
        static void TopBar(RectTransform s, string title, string sub, Action back)
        {
            var top = Ui.Rect("Top", s);
            top.Place(0, 1, 1, 1, 20, -150, 20, 20);
            if (back != null)
            {
                var b = Ui.RoundButton(top, "back", back, "Back");
                b.GetComponent<RectTransform>().Box(new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(124, 130));
            }
            var t = Ui.FitLabel(top, title, 64, Palette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.rectTransform.Place(0, 0, 1, 1, 150, sub != null ? 36 : 0, 150, 0);
            t.Outlined(new Color(0.16f, 0.03f, 0.07f), 3f);
            if (sub != null)
            {
                var st = Ui.FitLabel(s, sub, 32, Palette.Muted, TextAnchor.MiddleCenter);
                st.rectTransform.Place(0, 1, 1, 1, 40, -200, 40, 150);
            }
        }

        // ---------------- home ----------------

        public void ShowHome()
        {
            var s = Upright(NewScreen("Home", null), ShowHome);
            SoundBank.Music("music_home");
            bool saved = GameSettings.HasSavedMatch;
            if (!Art.Has("ui/logo")) { ShowHomePlain(s, saved); return; }

            // Marigold toran across the top, the wordmark, and the family on their brass stand.
            var toran = Ui.Picture(s, "ui/toran", "Toran");
            toran.rectTransform.Place(0, 1, 1, 1, 0, -250, 0, 0);
            var logo = Ui.Picture(s, "ui/logo", "Logo");
            logo.rectTransform.Box(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(900, 310));
            var tag = Ui.Label(s, "Ludo for the whole family", 38, Palette.Muted, TextAnchor.MiddleCenter);
            tag.rectTransform.Box(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -455), new Vector2(900, 60));

            float buttonsTop = saved ? 780 : 620;
            var stage = Ui.Rect("Stage", s);
            stage.Place(0, 0, 1, 1, 60, buttonsTop + 10, 60, 520);
            var glow = Ui.Picture(stage, "fx/glow", "Glow");
            glow.color = new Color(1f, 0.6f, 0.25f, 0.35f);
            glow.preserveAspect = false;
            glow.rectTransform.Place(-0.15f, -0.1f, 1.15f, 1.1f);
            var family = Ui.Picture(stage, "chars/family", "Family");
            family.rectTransform.Fill();
            foreach (float side in new[] { 0f, 1f })
            {
                var diya = Ui.Picture(s, "fx/diya", "Diya");
                diya.rectTransform.Box(new Vector2(side, 0), new Vector2(side, 0), new Vector2(side == 0 ? 40 : -40, buttonsTop + 20), new Vector2(150, 165));
            }

            float y = buttonsTop;
            if (saved)
            {
                PlaceButton(Ui.Button(s, "Continue match", ContinueMatch, Ui.ButtonStyle.Primary, 58), y, 150); y -= 170;
            }
            PlaceButton(Ui.Button(s, "Play vs computer", () => ShowSetup(false), saved ? Ui.ButtonStyle.Secondary : Ui.ButtonStyle.Primary, 60), y, 160); y -= 180;
            PlaceButton(Ui.Button(s, "Pass and play", () => ShowSetup(true), Ui.ButtonStyle.Green, 54), y, 140);

            var row = Ui.Rect("Icons", s);
            row.Place(0, 0, 1, 0, 40, 30, 40, -230);
            string[] icons = { "book", "family", "dice", "gear" };
            string[] labels = { "How to play", "Family", "Dice", "Settings" };
            Action[] acts = { ShowHowToPlay, () => ShowFamily(0), () => ShowDice(ShowHome), ShowSettings };
            for (int i = 0; i < 4; i++)
            {
                float x = (i + 0.5f) / 4f;
                var b = Ui.RoundButton(row, icons[i], acts[i], labels[i]);
                b.GetComponent<RectTransform>().Box(new Vector2(x, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(124, 132));
                var l = Ui.Label(row, labels[i], 30, Palette.Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
                l.rectTransform.Box(new Vector2(x, 0), new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(250, 60));
            }
        }

        static void PlaceButton(Button b, float top, float height)
        {
            b.GetComponent<RectTransform>().Place(0, 0, 1, 0, 110, top - height, 110, -top);
        }

        /// <summary>The home screen without the painted art (used only if the art pieces are missing).</summary>
        void ShowHomePlain(RectTransform s, bool saved)
        {
            var col = Ui.Column(s, 26);
            col.Box(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820, 1100));
            col.gameObject.AddComponent<FitInside>().Margin = 30;
            Ui.Label(col, "Courtyard Ludo", 96, Palette.Cream, TextAnchor.MiddleCenter, FontStyle.Bold).Height(130);
            Ui.Label(col, "Ludo for the whole family", 42, Palette.Gold, TextAnchor.MiddleCenter).Height(70);
            Ui.Rect("Gap", col).Height(30);
            if (saved) Ui.Button(col, "Continue match", ContinueMatch, Ui.ButtonStyle.Primary, 50).Height(130);
            Ui.Button(col, "Play vs computer", () => ShowSetup(false), saved ? Ui.ButtonStyle.Secondary : Ui.ButtonStyle.Primary, 50).Height(130);
            Ui.Button(col, "Pass and play", () => ShowSetup(true), Ui.ButtonStyle.Secondary, 50).Height(130);
            Ui.Button(col, "Family", () => ShowFamily(0), Ui.ButtonStyle.Quiet, 40).Height(110);
            Ui.Button(col, "How to play", ShowHowToPlay, Ui.ButtonStyle.Quiet, 40).Height(110);
            Ui.Button(col, "Settings", ShowSettings, Ui.ButtonStyle.Quiet, 40).Height(110);
        }

        // ---------------- setup ----------------

        public void ShowSetup(bool passAndPlay)
        {
            var m = GameSettings.LoadSetup(passAndPlay);
            BuildSetup(m);
        }

        void BuildSetup(MatchSetup m)
        {
            var s = NewScreen("Setup", ShowHome);
            TopBar(s, m.PassAndPlay ? "Pass and play" : "Play vs computer", null, ShowHome);

            var content = Scroll(s, 160, 210);

            var players = Section(content, "Players", 90, m.PassAndPlay ? 0 : 60);
            Ui.Segmented(players, new[] { "2", "3", "4" }, m.Players - 2, i => { m.Players = i + 2; BuildSetup(m); }, 46).Place(0, 1, 1, 1, 0, -90, 0, 0);

            var colors = RuleConfig.SeatColors(m.Players);
            if (m.PassAndPlay)
            {
                int rows = (m.Players + 1) / 2;
                var seatsCard = Section(content, "Who plays each colour (tap to switch)", rows * 110 + (rows - 1) * 14, 0);
                var seats = Grid(seatsCard, 2, 110);
                seats.Fill();
                for (int i = 0; i < m.Players; i++)
                {
                    int seat = i;
                    var b = Ui.Button(seats, SeatLabel(colors[i], m.Computer[i]), null, Ui.ButtonStyle.Secondary, 34);
                    b.GetComponent<Image>().color = Color.Lerp(Color.white, Palette.Player(colors[i]), 0.45f);
                    b.onClick.AddListener(() => { m.Computer[seat] = !m.Computer[seat]; b.SetLabel(SeatLabel(colors[seat], m.Computer[seat])); });
                }
            }
            else
            {
                var note = Ui.Label(players, $"You play {Board.ColorName(colors[0])} against {m.Players - 1} computer player{(m.Players == 2 ? "" : "s")}.", 30, Palette.Muted);
                note.rectTransform.Place(0, 0, 1, 0, 0, 0, 0, -60);
            }

            var level = Section(content, "Computer level", 90, 0);
            Ui.Segmented(level, new[] { "Easy", "Normal", "Hard" }, (int)m.Level, i => m.Level = (AiLevel)i).Fill();

            // Board: two picture tiles, the chosen one framed in gold.
            var board = Section(content, "Board", 320, 0);
            var tiles = new Button[2];
            string[] names = { "2D Classic", "3D Family" };
            string[] thumbs = { "board/thumb2d", "board/thumb3d" };
            Action paintTiles = null;
            for (int i = 0; i < 2; i++)
            {
                int idx = i;
                var rt = Ui.Rect("Tile", board);
                rt.Place(i * 0.5f, 0, i * 0.5f + 0.5f, 1, i == 0 ? 0 : 10, 0, i == 0 ? 10 : 0, 0);
                var bg = rt.gameObject.AddComponent<Image>();
                bg.UseArt("ui/tile");
                if (bg.sprite == null) { bg.sprite = Sprites.Rounded; bg.type = Image.Type.Sliced; bg.color = Palette.NavyPanel; }
                var thumb = Ui.Picture(rt, thumbs[i], "Thumb");
                thumb.rectTransform.Place(0.1f, 0.22f, 0.9f, 0.95f);
                var label = Ui.FitLabel(rt, names[i], 38, Palette.Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
                label.rectTransform.Place(0, 0, 1, 0.22f, 10, 6, 10, 0);
                var check = Ui.Picture(rt, "ui/check", "Check");
                check.rectTransform.Box(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-10, -10), new Vector2(56, 56));
                tiles[i] = rt.gameObject.AddComponent<Button>();
                tiles[i].targetGraphic = bg;
                tiles[i].onClick.AddListener(() => { SoundBank.Ui(); m.Style = (BoardStyle)idx; paintTiles(); });
            }
            paintTiles = () =>
            {
                for (int i = 0; i < 2; i++)
                {
                    bool on = (int)m.Style == i;
                    var bg = tiles[i].GetComponent<Image>();
                    if (Art.Has("ui/tile_sel")) bg.UseArt(on ? "ui/tile_sel" : "ui/tile");
                    else bg.color = on ? Color.Lerp(Palette.NavyPanel, Palette.Gold, 0.35f) : Palette.NavyPanel;
                    tiles[i].GetComponentInChildren<Text>().color = on ? Palette.Gold : Palette.Cream;
                    var check = tiles[i].transform.Find("Check");
                    if (check != null) check.gameObject.SetActive(on && Art.Has("ui/check"));
                }
            };
            paintTiles();

            // Places for the 3D board: open ones can be picked; locked ones say how many more wins open them.
            var cat = PlaceLibrary.Catalog;
            var progress = PlaceLibrary.Progress;
            int placeRows = (cat.Places.Count + 2) / 3;
            const float placeCell = 300;
            var placeCard = Section(content, "3D place", placeRows * placeCell + (placeRows - 1) * 14, 60);
            var placeGrid = Grid(placeCard, 3, placeCell);
            placeGrid.Place(0, 0, 1, 1, 0, 60, 0, 0);
            var placeTiles = new System.Collections.Generic.List<Button>();
            Action paintPlaces = null;
            Text placeNote = null;
            foreach (var place in cat.Places)
            {
                var info = place;
                bool open = progress.IsPlayable(info, PlaceLibrary.Today);
                var rt = Ui.Rect("Place", placeGrid);
                var bg = rt.gameObject.AddComponent<Image>();
                bg.UseArt("ui/tile");
                if (bg.sprite == null) { bg.sprite = Sprites.Rounded; bg.type = Image.Type.Sliced; bg.color = Palette.NavyPanel; }
                string thumb = info.Look.StartsWith("table:") ? "themes/" + info.Look.Substring(6) + "_thumb" : "places/" + info.Id + "_thumb";
                var pic = Ui.Picture(rt, thumb, "Thumb");
                pic.rectTransform.Place(0.07f, 0.34f, 0.93f, 0.95f);
                if (!open) pic.color = new Color(0.42f, 0.4f, 0.45f, 1f);
                var label = Ui.FitLabel(rt, info.Name, 28, open ? Palette.Cream : Palette.Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
                label.rectTransform.Place(0, 0.17f, 1, 0.34f, 8, 0, 8, 0);
                var status = Ui.FitLabel(rt, PlaceLibrary.Status(info), 22, open ? Palette.Muted : Palette.Gold, TextAnchor.MiddleCenter);
                status.rectTransform.Place(0, 0, 1, 0.17f, 8, 6, 8, 0);
                if (!open)
                {
                    var lockIcon = Ui.Picture(rt, "places/lock", "Lock");
                    lockIcon.rectTransform.Box(new Vector2(0.5f, 0.64f), new Vector2(0.5f, 0.64f), Vector2.zero, new Vector2(84, 84));
                }
                var check = Ui.Picture(rt, "ui/check", "Check");
                check.rectTransform.Box(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-8, -8), new Vector2(48, 48));
                var b = rt.gameObject.AddComponent<Button>();
                b.targetGraphic = bg;
                b.onClick.AddListener(() =>
                {
                    SoundBank.Ui();
                    if (!progress.IsPlayable(info, PlaceLibrary.Today))
                    {
                        placeNote.text = info.Name + ": " + (progress.IsUnlocked(info, PlaceLibrary.Today) ? "unlocked, and it arrives in an update." : PlaceLibrary.Status(info) + " to open it.");
                        return;
                    }
                    PlaceLibrary.Selected = info.Id;
                    if (m.Style != BoardStyle.Family3D) { m.Style = BoardStyle.Family3D; paintTiles(); }
                    paintPlaces();
                });
                placeTiles.Add(b);
            }
            paintPlaces = () =>
            {
                string sel = PlaceLibrary.Selected;
                for (int i = 0; i < placeTiles.Count; i++)
                {
                    bool on = cat.Places[i].Id == sel;
                    var bg = placeTiles[i].GetComponent<Image>();
                    if (Art.Has("ui/tile_sel")) bg.UseArt(on ? "ui/tile_sel" : "ui/tile");
                    else bg.color = on ? Color.Lerp(Palette.NavyPanel, Palette.Gold, 0.35f) : Palette.NavyPanel;
                    var check = placeTiles[i].transform.Find("Check");
                    if (check != null) check.gameObject.SetActive(on && Art.Has("ui/check"));
                }
                var next = progress.NextByWins(cat);
                placeNote.text = $"Wins so far: {progress.Wins}." + (next != null ? $" {next.Name} opens at {next.WinsNeeded}." : " Every place is open.") + " 3D plays sideways.";
            };
            placeNote = Ui.FitLabel(placeCard, "", 27, Palette.Muted, TextAnchor.MiddleLeft);
            placeNote.rectTransform.Place(0, 0, 1, 0, 0, 0, 0, -60);
            paintPlaces();

            var rules = Section(content, "Rules", 90, 70);
            Ui.Segmented(rules, new[] { "Classic", "Quick" }, m.Rules.Preset == RulePreset.Quick ? 1 : 0, i =>
            {
                var keep = m.Rules;
                m.Rules = i == 1 ? RuleConfig.Quick(m.Players) : RuleConfig.Classic(m.Players);
                // House-rule switches carry over between presets.
                m.Rules.Blocks = keep.Blocks; m.Rules.Entry = keep.Entry; m.Rules.StarsAreSafe = keep.StarsAreSafe;
                m.Rules.BonusOnCapture = keep.BonusOnCapture; m.Rules.BonusOnHome = keep.BonusOnHome; m.Rules.ThreeSixesEndTurn = keep.ThreeSixesEndTurn;
            }).Place(0, 1, 1, 1, 0, -90, 0, 0);
            var quick = Ui.Label(rules, "Quick: two pieces start out, capture once to open your home lane, first piece home wins.", 27, Palette.Muted);
            quick.rectTransform.Place(0, 0, 1, 0, 0, 0, 0, -70);

            var house = Section(content, "House rules", 3 * 80 + 28, 0);
            var grid = Grid(house, 2, 80);
            grid.Fill();
            Ui.Switch(grid, "Walls", () => m.Rules.Blocks == BlockRule.Wall, v => m.Rules.Blocks = v ? BlockRule.Wall : BlockRule.Off);
            Ui.Switch(grid, "Come out on a 1", () => m.Rules.Entry == EntryRule.OneOrSix, v => m.Rules.Entry = v ? EntryRule.OneOrSix : EntryRule.SixOnly);
            Ui.Switch(grid, "Star squares safe", () => m.Rules.StarsAreSafe, v => m.Rules.StarsAreSafe = v);
            Ui.Switch(grid, "Roll again on capture", () => m.Rules.BonusOnCapture, v => m.Rules.BonusOnCapture = v);
            Ui.Switch(grid, "Roll again at home", () => m.Rules.BonusOnHome, v => m.Rules.BonusOnHome = v);
            Ui.Switch(grid, "Three 6s end turn", () => m.Rules.ThreeSixesEndTurn, v => m.Rules.ThreeSixesEndTurn = v);

            var start = Ui.Button(s, "Start", () => { GameSettings.SaveSetup(m); ShowRulesCard(m); }, Ui.ButtonStyle.Primary, 64);
            start.GetComponent<RectTransform>().Place(0, 0, 1, 0, 100, 30, 100, -190);
        }

        /// <summary>
        /// A brass-framed card in the setup column with a gold heading. Returns the area for its controls:
        /// <paramref name="controls"/> high, plus <paramref name="below"/> for a note under them.
        /// </summary>
        static RectTransform Section(RectTransform column, string title, float controls, float below)
        {
            var card = Ui.Card(column, false, "Section").Height(80 + controls + below + 40);
            var h = Ui.FitLabel(card.transform, title, 36, Palette.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            h.rectTransform.Place(0, 1, 1, 1, 34, -76, 34, 16);
            var area = Ui.Rect("Area", card.transform);
            area.Place(0, 0, 1, 1, 28, 28, 28, 80);
            return area;
        }

        static string SeatLabel(PlayerColor c, bool computer) => Board.ColorName(c) + ": " + (computer ? "Computer" : "Person");

        static void Header(RectTransform parent, string text)
        {
            Ui.Label(parent, text, 38, Palette.Gold, TextAnchor.LowerLeft, FontStyle.Bold).Height(70);
        }

        static RectTransform Grid(RectTransform parent, int columns, float cellHeight)
        {
            var rt = Ui.Rect("Grid", parent);
            var g = rt.gameObject.AddComponent<GridLayoutGroup>();
            g.spacing = new Vector2(24, 14);
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            g.constraintCount = columns;
            g.cellSize = new Vector2(460, cellHeight);
            rt.gameObject.AddComponent<GridCellFitter>().Columns = columns;
            return rt;
        }

        /// <summary>A vertical scroll area between a top and bottom margin. Returns the content column.</summary>
        static RectTransform Scroll(RectTransform parent, float topMargin, float bottomMargin)
        {
            var view = Ui.Rect("Scroll", parent);
            view.Place(0, 0, 1, 1, 30, bottomMargin, 30, topMargin);
            view.gameObject.AddComponent<RectMask2D>();
            var hit = view.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            var content = Ui.Column(view, 18, "Content");
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = content.offsetMax = Vector2.zero;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var sr = view.gameObject.AddComponent<ScrollRect>();
            sr.content = content;
            sr.viewport = view;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 30;
            return content;
        }

        // ---------------- rules card ----------------

        void ShowRulesCard(MatchSetup m)
        {
            var o = NewOverlay("RulesCard");
            var rules = m.FinalRules();
            var lines = rules.Describe();
            var card = Card(o, 960, 330 + lines.Count * 72, true);
            string title = rules.Preset == RulePreset.Quick ? "Quick rules for this match" : "Rules for this match";
            Ribbon(card, title);
            var col = Ui.Column(card, 8);
            col.Place(0, 0, 1, 1, 60, 190, 50, 90);
            foreach (var l in lines)
            {
                var row = Ui.Rect("Rule", col).Height(64);
                var dot = Ui.Picture(row, "fx/marigold", "Bullet");
                dot.rectTransform.Box(new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(34, 34));
                var t = Ui.FitLabel(row, l, 34, Palette.Ink, TextAnchor.MiddleLeft);
                t.rectTransform.Place(0, 0, 1, 1, 52, 0, 0, 0);
            }
            var buttons = Ui.Rect("Buttons", card);
            buttons.Place(0, 0, 1, 0, 50, 50, 50, -180);
            var h = buttons.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 30; h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = true;
            Ui.Button(buttons, "Change", () => { CloseOverlay(); }, Ui.ButtonStyle.Stone, 50);
            Ui.Button(buttons, "Play", () => StartMatch(m, null), Ui.ButtonStyle.Primary, 58);
        }

        /// <summary>A maroon ribbon banner across the top edge of a card.</summary>
        static void Ribbon(RectTransform card, string title)
        {
            var r = Ui.Panel(card, Palette.Maroon, "Ribbon");
            r.UseArt("ui/ribbon");
            r.rectTransform.Box(new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -8), new Vector2(760, 120));
            var t = Ui.FitLabel(r.transform, title, 44, Palette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.rectTransform.Place(0, 0, 1, 1, 120, 18, 120, 26);
            t.Outlined(new Color(0.16f, 0.03f, 0.07f), 2.5f);
        }

        // ---------------- family ----------------

        sealed class Member { public string Id, Name, Role, About; }

        static readonly Member[] Family =
        {
            new Member { Id = "dadaji", Name = "Dadaji", Role = "The patient one", About = "Walks with his lathi and never rushes a move." },
            new Member { Id = "papa", Name = "Papa", Role = "Always on schedule", About = "Treats every capture like a business deal." },
            new Member { Id = "mummy", Name = "Mummy", Role = "Runs the house", About = "Nobody reaches home before her." },
            new Member { Id = "little-one", Name = "Little One", Role = "The crawler", About = "Giggles at sixes, pouts when caught." },
        };

        /// <summary>Our Family: one member on the stage with their lines, the four of them below, and the dice in use.</summary>
        void ShowFamily(int index)
        {
            var s = Upright(NewScreen("Family", ShowHome), () => ShowFamily(index));
            TopBar(s, "Our Family", "Every piece on the board is one of us", ShowHome);
            var who = Family[index];

            var stage = Ui.Card(s, false, "Stage");
            stage.rectTransform.Place(0, 1, 1, 1, 30, -1080, 30, 220);
            var area = stage.rectTransform;
            var burst = Ui.Picture(area, "fx/sunburst", "Burst");
            burst.rectTransform.Place(0.0f, 0.15f, 0.55f, 0.95f);
            burst.color = new Color(1, 1, 1, 0.45f);
            var portrait = Ui.Picture(area, Art.Portrait(who.Id), "Portrait");
            portrait.rectTransform.Place(0.03f, 0.05f, 0.5f, 0.95f);

            var name = Ui.FitLabel(area, who.Name, 84, Palette.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            name.rectTransform.Place(0.52f, 0.82f, 1, 0.97f, 0, 0, 30, 0);
            name.Outlined(new Color(0.16f, 0.03f, 0.07f), 3.5f);
            var role = Ui.FitLabel(area, who.Role, 38, Palette.Cream, TextAnchor.MiddleLeft, FontStyle.Bold);
            role.rectTransform.Place(0.52f, 0.74f, 1, 0.82f, 0, 0, 30, 0);
            var about = Ui.Label(area, who.About, 30, Palette.Muted, TextAnchor.UpperLeft);
            about.rectTransform.Place(0.52f, 0.56f, 1, 0.73f, 0, 0, 30, 0);

            var lines = new[]
            {
                (index == 3 ? "Six" : index == 1 ? "Captures" : index == 2 ? "Home" : "Six",
                 ReactionPlanner.Caption(who.Id, index == 1 ? ReactionType.Capturer : index == 2 ? ReactionType.ReachedHome : ReactionType.RolledSix)),
                ("Caught", ReactionPlanner.Caption(who.Id, ReactionType.Captured)),
            };
            for (int i = 0; i < lines.Length; i++)
            {
                var chip = Ui.Panel(area, new Color(0, 0, 0, 0.3f), "Line");
                chip.rectTransform.Place(0.52f, 0.38f - i * 0.17f, 1, 0.53f - i * 0.17f, 0, 0, 30, 0);
                var h = Ui.FitLabel(chip.transform, lines[i].Item1, 28, Palette.Gold, TextAnchor.UpperLeft, FontStyle.Bold);
                h.rectTransform.Place(0, 0.55f, 1, 1, 22, 0, 16, 10);
                var said = Ui.FitLabel(chip.transform, "\u201C" + lines[i].Item2 + "\u201D", 30, Palette.Cream, TextAnchor.UpperLeft);
                said.rectTransform.Place(0, 0, 1, 0.58f, 22, 8, 16, 0);
            }
            var hear = Ui.Button(area, "Hear " + who.Name, () =>
            {
                if (SoundBank.Instance != null) SoundBank.Instance.PlayVoice(who.Id, ReactionType.RolledSix, true);
            }, Ui.ButtonStyle.Green, 38);
            hear.GetComponent<RectTransform>().Place(0.52f, 0.04f, 1, 0.16f, 0, 0, 30, 0);

            // The four of them; tap one to put them on the stage.
            var roster = Ui.Rect("Roster", s);
            roster.Place(0, 1, 1, 1, 30, -1440, 30, 1100);
            for (int i = 0; i < Family.Length; i++)
            {
                int idx = i;
                var rt = Ui.Rect("Member", roster);
                rt.Place(i * 0.25f, 0, (i + 1) * 0.25f, 1, 8, 0, 8, 0);
                var bg = rt.gameObject.AddComponent<Image>();
                bg.UseArt(i == index ? "ui/tile_sel" : "ui/tile");
                if (bg.sprite == null) { bg.sprite = Sprites.Rounded; bg.type = Image.Type.Sliced; bg.color = i == index ? Palette.NavyLight : Palette.NavyPanel; }
                var pic = Ui.Picture(rt, Art.Portrait(Family[i].Id), "Portrait");
                pic.rectTransform.Place(0.08f, 0.22f, 0.92f, 0.95f);
                var l = Ui.FitLabel(rt, Family[i].Name, 32, i == index ? Palette.Gold : Palette.Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
                l.rectTransform.Place(0, 0, 1, 0.2f, 8, 6, 8, 0);
                var b = rt.gameObject.AddComponent<Button>();
                b.targetGraphic = bg;
                b.onClick.AddListener(() => { SoundBank.Ui(); ShowFamily(idx); });
            }

            // The dice in use, with a way to change them.
            var dice = Ui.Card(s, false, "Dice");
            dice.rectTransform.Place(0, 1, 1, 1, 30, -1660, 30, 1470);
            int theme = Array.IndexOf(Art.DiceThemes, GameSettings.DiceTheme);
            if (theme < 0) theme = 0;
            var render = Ui.Picture(dice.rectTransform, "dice/" + Art.DiceThemes[theme] + "_render", "Render");
            render.rectTransform.Place(0, 0, 0, 1, 30, 14, -190, 10);
            var dl = Ui.FitLabel(dice.rectTransform, "Dice: " + Art.DiceNames[theme], 40, Palette.Cream, TextAnchor.MiddleLeft, FontStyle.Bold);
            dl.rectTransform.Place(0, 0, 1, 1, 220, 20, 330, 20);
            var change = Ui.Button(dice.rectTransform, "Change", () => ShowDice(() => ShowFamily(index)), Ui.ButtonStyle.Secondary, 40);
            change.GetComponent<RectTransform>().Place(1, 0, 1, 1, -300, 34, 34, 34);

            var play = Ui.Button(s, "Play with the family", () => ShowSetup(false), Ui.ButtonStyle.Primary, 58);
            play.GetComponent<RectTransform>().Place(0, 0, 1, 0, 100, 30, 100, -190);
        }

        // ---------------- dice ----------------

        /// <summary>Four looks for the dice. Every die rolls the same fair way; only its look changes.</summary>
        void ShowDice(Action back)
        {
            var s = Upright(NewScreen("Dice", back), () => ShowDice(back));
            TopBar(s, "Choose your dice", "Rolls the same, looks your way", back);
            var grid = Ui.Rect("Grid", s);
            grid.Place(0, 0, 1, 1, 30, 330, 30, 220);
            string current = GameSettings.DiceTheme;
            for (int i = 0; i < Art.DiceThemes.Length; i++)
            {
                string key = Art.DiceThemes[i];
                bool on = key == current;
                int c = i % 2, r = i / 2;
                var tile = Ui.Card(grid, false, "Die");
                tile.rectTransform.Place(c * 0.5f, 1 - (r + 1) * 0.5f, (c + 1) * 0.5f, 1 - r * 0.5f, 10, 10, 10, 10);
                if (on)
                {
                    var glow = Ui.Picture(tile.rectTransform, "fx/glow", "Glow");
                    glow.preserveAspect = false;
                    glow.color = new Color(1f, 0.82f, 0.3f, 0.45f);
                    glow.rectTransform.Place(-0.1f, -0.1f, 1.1f, 1.1f);
                    glow.transform.SetAsFirstSibling();
                }
                var pic = Ui.Picture(tile.rectTransform, "dice/" + key + "_render", "Render");
                pic.rectTransform.Place(0.1f, 0.32f, 0.9f, 0.95f);
                var n = Ui.FitLabel(tile.rectTransform, Art.DiceNames[i], 50, on ? Palette.Gold : Palette.Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
                n.rectTransform.Place(0, 0.2f, 1, 0.32f, 20, 0, 20, 0);
                var d = Ui.FitLabel(tile.rectTransform, Art.DiceLines[i], 27, Palette.Muted, TextAnchor.UpperCenter);
                d.rectTransform.Place(0, 0.06f, 1, 0.2f, 30, 0, 30, 0);
                if (on)
                {
                    var check = Ui.Picture(tile.rectTransform, "ui/check", "Check");
                    check.rectTransform.Box(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -24), new Vector2(60, 60));
                }
                var b = tile.gameObject.AddComponent<Button>();
                b.targetGraphic = tile;
                b.onClick.AddListener(() => { SoundBank.Ui(); GameSettings.DiceTheme = key; ShowDice(back); });
            }
            var note = Ui.FitLabel(s, "Every die uses the same fair roll; only the look changes.", 30, Palette.Muted, TextAnchor.MiddleCenter);
            note.rectTransform.Place(0, 0, 1, 0, 40, 230, 40, -300);
            var done = Ui.Button(s, "Done", back, Ui.ButtonStyle.Primary, 60);
            done.GetComponent<RectTransform>().Place(0, 0, 1, 0, 100, 30, 100, -190);
        }

        // ---------------- match ----------------

        void ContinueMatch()
        {
            var st = GameSettings.LoadMatch(out var style);
            if (st == null) { ShowHome(); return; }
            var m = new MatchSetup { Style = style, Players = st.Players.Length, Rules = st.Rules.Clone() };
            StartMatch(m, st);
        }

        void StartMatch(MatchSetup m, MatchState resumed)
        {
            _lastSetup = m;
            var st = resumed ?? LudoRules.NewMatch(m.FinalRules(), m.ToSetups(), (ulong)DateTime.Now.Ticks);
            var s = NewScreen("Match", null);
            _back = ShowPause;
            if (m.Style == BoardStyle.Family3D) Orientation.Landscape(); else Orientation.Free();
            if (m.Style != BoardStyle.Family3D) SoundBank.Music("music_board2d");   // 3D plays its place's own loop
            var hud = MatchHud.Create(s, st, m.Style);
            hud.PauseTapped += ShowPause;
            IBoardView view = BoardFactory.Create(m.Style, hud.BoardArea);
            _driver = s.gameObject.AddComponent<MatchDriver>();
            _driver.Finished = ShowResults;
            s.gameObject.AddComponent<ReactionDirector>().Attach(_driver, view, hud, m.Style);
            _driver.Begin(st, view, hud, m.Style);
            GameSettings.SaveMatch(st, m.Style);
        }

        void ShowPause()
        {
            if (_driver == null) return;
            var o = NewOverlay("Pause");
            var card = Card(o, 760, 860);
            var col = Ui.Column(card, 22);
            col.Place(0, 0, 1, 1, 50, 50, 50, 50);
            Ui.Label(col, "Paused", 60, Palette.Cream, TextAnchor.MiddleCenter, FontStyle.Bold).Height(100);
            Ui.Button(col, "Resume", CloseOverlay, Ui.ButtonStyle.Primary, 48).Height(120);
            var rules = _driver.State.Rules;
            Ui.Button(col, "Rules", () => ShowRulesInfo(rules), Ui.ButtonStyle.Secondary, 44).Height(110);
            Ui.Button(col, "Settings", ShowSettings, Ui.ButtonStyle.Secondary, 44).Height(110);
            Ui.Button(col, "Restart", () => { GameSettings.ClearMatch(); StartMatch(_lastSetup, FreshFrom(_driver.State)); }, Ui.ButtonStyle.Quiet, 44).Height(110);
            Ui.Button(col, "Save and go home", ShowHome, Ui.ButtonStyle.Quiet, 44).Height(110);
        }

        /// <summary>A fresh match with the same players and rules as an earlier one.</summary>
        static MatchState FreshFrom(MatchState old)
        {
            var setups = new PlayerSetup[old.Players.Length];
            for (int i = 0; i < setups.Length; i++)
            {
                var p = old.Players[i];
                setups[i] = new PlayerSetup { Name = p.Name, IsComputer = p.IsComputer, Level = p.Level, Characters = (string[])p.Characters.Clone() };
            }
            return LudoRules.NewMatch(old.Rules, setups, (ulong)DateTime.Now.Ticks);
        }

        void ShowRulesInfo(RuleConfig rules)
        {
            var o = NewOverlay("Rules");
            var lines = rules.Describe();
            var card = Card(o, 900, 260 + lines.Count * 66);
            var col = Ui.Column(card, 8);
            col.Place(0, 0, 1, 1, 50, 150, 50, 40);
            Ui.Label(col, "Rules in play", 52, Palette.Cream, TextAnchor.MiddleLeft, FontStyle.Bold).Height(90);
            foreach (var l in lines) Ui.FitLabel(col, "•  " + l, 36, Palette.Cream, TextAnchor.MiddleLeft).Height(58);
            var close = Ui.Button(card, "Close", ShowPause, Ui.ButtonStyle.Primary, 44);
            close.GetComponent<RectTransform>().Place(0, 0, 1, 0, 40, 40, 40, -140);
        }

        // ---------------- results ----------------

        void ShowResults(MatchState st)
        {
            var s = NewScreen("Results", ShowHome);
            var col = Ui.Column(s, 18);
            col.Box(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 1300));
            col.gameObject.AddComponent<FitInside>().Margin = 30;
            var opened = PlaceLibrary.RecordMatch(st, _lastSetup != null ? _lastSetup.Style : BoardStyle.Flat2D);
            var winner = st.Players[st.Winner];
            Ui.FitLabel(col, winner.Name == "You" ? "You win!" : winner.Name + " wins!", 90, Palette.Gold, TextAnchor.MiddleCenter, FontStyle.Bold).Height(140);
            Ui.Label(col, $"{st.TurnNumber} turns · {st.RollHistory.Count} rolls", 34, Palette.Muted).Height(60);
            foreach (int i in st.Standings())
            {
                var p = st.Players[i];
                var row = Ui.Panel(col, p.Place == 1 ? Palette.NavyLight : Palette.NavyPanel, "Row").Height(130);
                var dot = Ui.Icon(row.transform, Sprites.Circle, Palette.Player(p.Color), "Dot");
                dot.rectTransform.Place(0, 0, 0, 1, 20, 20, -110, 20);
                var g = Ui.Icon(dot.transform, Sprites.GlyphSprite(Sprites.GlyphFor(p.Color)), Palette.OnPlayer(p.Color), "Glyph");
                g.rectTransform.Place(0.28f, 0.28f, 0.72f, 0.72f);
                var place = Ui.Label(row.transform, Ordinal(p.Place), 48, Palette.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
                place.rectTransform.Place(0, 0, 0, 1, 130, 0, -260, 0);
                var name = Ui.FitLabel(row.transform, p.Name, 44, Palette.Cream, TextAnchor.LowerLeft, FontStyle.Bold);
                name.rectTransform.Place(0, 0.5f, 1, 1, 270, 0, 20, 10);
                var stats = Ui.FitLabel(row.transform, $"{p.PiecesHome} home · {p.Captures} captures · {p.Sixes} sixes", 32, Palette.Muted, TextAnchor.UpperLeft);
                stats.rectTransform.Place(0, 0, 1, 0.5f, 270, 10, 20, 0);
            }
            Ui.Rect("Gap", col).Height(30);
            var setup = _lastSetup;
            Ui.Button(col, "Play again", () => StartMatch(setup, FreshFrom(st)), Ui.ButtonStyle.Primary, 50).Height(130);
            Ui.Button(col, "Home", ShowHome, Ui.ButtonStyle.Secondary, 46).Height(120);
            if (opened.Count > 0) ShowUnlocked(opened, 0);
        }

        /// <summary>
        /// The unlock moment: a card for each place a win just opened, with its picture, a burst of light, the win fanfare
        /// and a choice to play there next. A place that isn't built yet says it arrives in an update.
        /// </summary>
        void ShowUnlocked(System.Collections.Generic.List<PlaceInfo> opened, int index)
        {
            if (index >= opened.Count) { CloseOverlay(); return; }
            SoundBank.DuckMusic(3.5f, 0.25f);
            var place = opened[index];
            var o = NewOverlay("Unlocked");
            var card = Card(o, 860, 1000, true);
            var burst = Ui.Picture(card, "fx/sunburst", "Burst");
            burst.rectTransform.Place(-0.15f, 0.25f, 1.15f, 1.25f);
            burst.color = new Color(1f, 0.85f, 0.4f, 0.55f);
            burst.gameObject.AddComponent<Spin>().Speed = GameSettings.ReducedMotion ? 0f : 12f;
            var title = Ui.FitLabel(card, "New place unlocked!", 60, Palette.Maroon, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.Place(0, 1, 1, 1, 40, -140, 40, 30);
            string thumb = place.Look.StartsWith("table:") ? "themes/" + place.Look.Substring(6) + "_thumb" : "places/" + place.Id + "_thumb";
            var pic = Ui.Picture(card, thumb, "Thumb");
            pic.rectTransform.Place(0.1f, 0.4f, 0.9f, 0.84f);
            pic.gameObject.AddComponent<PopIn>();
            var name = Ui.FitLabel(card, place.Name, 52, Palette.Maroon, TextAnchor.MiddleCenter, FontStyle.Bold);
            name.rectTransform.Place(0, 0.3f, 1, 0.4f, 40, 0, 40, 0);
            var sub = Ui.FitLabel(card, place.Built ? place.Sub : place.Sub + ". It arrives in an update.", 32, new Color(0.35f, 0.22f, 0.16f), TextAnchor.MiddleCenter);
            sub.rectTransform.Place(0, 0.22f, 1, 0.3f, 50, 0, 50, 0);
            SoundBank.Fx(Sfx.Win, 0.7f);
            var row = Ui.Rect("Buttons", card);
            row.Place(0, 0, 1, 0.2f, 50, 40, 50, 10);
            if (place.Built)
            {
                var play = Ui.Button(row, "Play there next", () => { PlaceLibrary.Selected = place.Id; if (_lastSetup != null) _lastSetup.Style = BoardStyle.Family3D; ShowUnlocked(opened, index + 1); }, Ui.ButtonStyle.Primary, 40);
                play.GetComponent<RectTransform>().Place(0, 0, 0.58f, 1, 0, 0, 10, 0);
                var later = Ui.Button(row, "Later", () => ShowUnlocked(opened, index + 1), Ui.ButtonStyle.Secondary, 40);
                later.GetComponent<RectTransform>().Place(0.58f, 0, 1, 1, 10, 0, 0, 0);
            }
            else
            {
                var ok = Ui.Button(row, "Lovely", () => ShowUnlocked(opened, index + 1), Ui.ButtonStyle.Primary, 40);
                ok.GetComponent<RectTransform>().Fill();
            }
        }

        static string Ordinal(int n) => n == 1 ? "1st" : n == 2 ? "2nd" : n == 3 ? "3rd" : n + "th";

        // ---------------- settings and help ----------------

        void ShowSettings()
        {
            bool fromMatch = _driver != null;
            var o = NewOverlay("Settings");
            var card = Card(o, 900, 1440);
            var col = Ui.Column(card, 12);
            col.Place(0, 0, 1, 1, 50, 170, 50, 40);
            Ui.Label(col, "Settings", 58, Palette.Cream, TextAnchor.MiddleLeft, FontStyle.Bold).Height(100);
            Header(col, "Sound effects");
            Ui.Segmented(col, new[] { "On", "Off" }, GameSettings.Sound ? 0 : 1, i => GameSettings.Sound = i == 0).Height(100);
            Header(col, "Music");
            Ui.Segmented(col, new[] { "On", "Off" }, GameSettings.Music ? 0 : 1, i => GameSettings.Music = i == 0).Height(100);
            Header(col, "Move automatically when there's only one choice");
            Ui.Segmented(col, new[] { "On", "Off" }, GameSettings.AutoMoveSingle ? 0 : 1, i => GameSettings.AutoMoveSingle = i == 0).Height(100);
            Header(col, "Game speed");
            Ui.Segmented(col, new[] { "Normal", "Fast" }, GameSettings.Speed, i => GameSettings.Speed = i).Height(100);
            Header(col, "Reduced motion");
            Ui.Segmented(col, new[] { "Off", "On" }, GameSettings.ReducedMotion ? 1 : 0, i => GameSettings.ReducedMotion = i == 1).Height(100);
            Header(col, "Character reactions and voices");
            Ui.Segmented(col, new[] { "Full", "Short", "Off" }, (int)GameSettings.Reactions, i => GameSettings.Reactions = (ReactionLevel)i).Height(100);
            var close = Ui.Button(card, "Done", () => { if (fromMatch) ShowPause(); else CloseOverlay(); }, Ui.ButtonStyle.Primary, 46);
            close.GetComponent<RectTransform>().Place(0, 0, 1, 0, 40, 40, 40, -140);
        }

        void ShowHowToPlay()
        {
            var o = NewOverlay("HowToPlay");
            var card = Card(o, 920, 1300);
            var col = Ui.Column(card, 10);
            col.Place(0, 0, 1, 1, 50, 170, 50, 40);
            Ui.Label(col, "How to play", 58, Palette.Cream, TextAnchor.MiddleLeft, FontStyle.Bold).Height(100);
            string[] steps =
            {
                "Each player has four pieces waiting in their corner.",
                "Tap the dice to roll. A 6 brings a piece out onto your start square.",
                "Tap a glowing piece to move it that many squares, clockwise.",
                "Land on an opponent to send their piece home. Start and star squares are safe.",
                "After one lap, turn into your coloured lane. You need the exact number to reach the centre.",
                "First to bring all four pieces home wins.",
                "You can change the house rules before each match.",
            };
            for (int i = 0; i < steps.Length; i++)
                Ui.FitLabel(col, (i + 1) + ".  " + steps[i], 36, Palette.Cream, TextAnchor.MiddleLeft).Height(118);
            var close = Ui.Button(card, "Got it", CloseOverlay, Ui.ButtonStyle.Primary, 46);
            close.GetComponent<RectTransform>().Place(0, 0, 1, 0, 40, 40, 40, -140);
        }
    }

    /// <summary>Calls back once when the phone turns between upright and sideways, so a screen can rebuild its layout.</summary>
    public sealed class RebuildOnRotate : MonoBehaviour
    {
        public bool Portrait;
        public Action Rebuild;

        void Update()
        {
            bool now = Screen.width <= Screen.height;
            if (now != Portrait && Rebuild != null) { var r = Rebuild; Rebuild = null; r(); }
        }
    }

    /// <summary>Shrinks a fixed-size panel uniformly so it always fits its parent (portrait or landscape).</summary>
    public sealed class FitInside : MonoBehaviour
    {
        public float Margin = 20;
        RectTransform _rt, _parent;
        Vector2 _last;

        void Awake() { _rt = (RectTransform)transform; _parent = _rt.parent as RectTransform; }

        void LateUpdate()
        {
            if (_parent == null) return;
            var ps = _parent.rect.size;
            if (ps == _last) return;
            _last = ps;
            var size = _rt.sizeDelta;
            if (size.x <= 0 || size.y <= 0) return;
            float s = Mathf.Min(1f, (ps.x - 2 * Margin) / size.x, (ps.y - 2 * Margin) / size.y);
            _rt.localScale = new Vector3(s, s, 1);
        }
    }

    /// <summary>Makes a GridLayoutGroup's cells share the available width.</summary>
    public sealed class GridCellFitter : MonoBehaviour
    {
        public int Columns = 2;
        GridLayoutGroup _grid;
        RectTransform _rt;
        float _lastW;

        void Awake() { _grid = GetComponent<GridLayoutGroup>(); _rt = (RectTransform)transform; }

        void LateUpdate()
        {
            float w = _rt.rect.width;
            if (_grid == null || Mathf.Abs(w - _lastW) < 0.5f || w <= 0) return;
            _lastW = w;
            float cw = (w - _grid.spacing.x * (Columns - 1)) / Columns;
            _grid.cellSize = new Vector2(cw, _grid.cellSize.y);
        }
    }
}
