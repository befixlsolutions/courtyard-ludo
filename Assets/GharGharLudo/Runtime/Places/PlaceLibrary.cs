using System;
using System.Collections.Generic;
using System.Globalization;
using GharGharLudo.Core;
using UnityEngine;

namespace GharGharLudo
{
    /// <summary>
    /// The places the 3D board can be played in, read from Resources/CourtyardArt/places (one settings file each), and the
    /// player's progress towards opening them (total wins, kept in PlayerPrefs). The unlock rules live in the core
    /// (PlaceProgress), where they are tested.
    /// </summary>
    public static class PlaceLibrary
    {
        const string ProgressKey = "ggl.progress";
        const string PlaceKey = "ggl.place";
        const string LegacyThemeKey = "ggl.theme";

        static PlaceCatalog _catalog;
        static PlaceProgress _progress;

        public static PlaceCatalog Catalog
        {
            get
            {
                if (_catalog != null) return _catalog;
                _catalog = PlaceCatalog.Load(name =>
                {
                    var t = Resources.Load<TextAsset>("CourtyardArt/places/" + name);
                    return t != null ? t.text : null;
                });
                return _catalog;
            }
        }

        /// <summary>The device's own date: festival places open on the player's own Diwali.</summary>
        public static DateTime Today => DateTime.Now;

        public static PlaceProgress Progress
        {
            get
            {
                if (_progress != null) return _progress;
                string saved = PlayerPrefs.GetString(ProgressKey, "");
                if (!string.IsNullOrEmpty(saved)) _progress = PlaceProgress.Parse(saved);
                else
                {
                    // Before places existed the 3D board had five table themes. Keep the place that grew out of the one
                    // the player picked, so updating never takes a look away.
                    string legacy = PlayerPrefs.HasKey(LegacyThemeKey) ? PlayerPrefs.GetString(LegacyThemeKey, "") : null;
                    _progress = PlaceProgress.FromLegacy(Catalog, legacy);
                    Save();
                }
                return _progress;
            }
        }

        static void Save()
        {
            PlayerPrefs.SetString(ProgressKey, _progress.Serialize());
            PlayerPrefs.Save();
        }

        /// <summary>The place picked for 3D matches; falls back to a playable one if the saved pick can't be played.</summary>
        public static string Selected
        {
            get
            {
                string id = PlayerPrefs.GetString(PlaceKey, "");
                if (string.IsNullOrEmpty(id))
                {
                    var legacy = Catalog.ForLegacy(PlayerPrefs.GetString(LegacyThemeKey, ""));
                    id = legacy != null ? legacy.Id : Catalog.DefaultId;
                }
                var p = Catalog.Get(id);
                if (p == null || !Progress.IsPlayable(p, Today)) id = Catalog.DefaultId;
                return id;
            }
            set { PlayerPrefs.SetString(PlaceKey, value); PlayerPrefs.Save(); }
        }

        public static PlaceInfo SelectedPlace => Catalog.Get(Selected);

        /// <summary>Counts a finished match if a person won it. Returns the places it opened (empty if none or not a win).</summary>
        public static List<PlaceInfo> RecordMatch(MatchState s, BoardStyle style)
        {
            if (!PlaceProgress.CountsAsWin(s)) return new List<PlaceInfo>();
            string played = style == BoardStyle.Family3D ? Selected : "";
            var opened = Progress.RecordWin(Catalog, played, Today, PlaceProgress.MatchKey(s));
            Save();
            return opened;
        }

        /// <summary>One short line for a place's tile: open, how many wins to go, or when it opens.</summary>
        public static string Status(PlaceInfo p)
        {
            var pr = Progress;
            if (pr.IsUnlocked(p, Today)) return p.Built ? "" : "Unlocked · arrives in an update";
            if (p.Festival)
            {
                var next = p.NextFestival(Today);
                return next != null ? "Opens for Diwali, " + next.Value.ToString("d MMM", CultureInfo.InvariantCulture) : "Opens for Diwali";
            }
            int n = pr.WinsToGo(p);
            return n == 1 ? "Win 1 more match" : $"Win {n} more matches";
        }

        /// <summary>Clears the cached catalog and progress (for tests in the editor).</summary>
        public static void Reload() { _catalog = null; _progress = null; }
    }

    /// <summary>
    /// How a built place looks in 3D: the lines of its file that the core passes through (sun, camera, scene, effects).
    /// </summary>
    public sealed class PlaceLook
    {
        public string Scene;                       // Resources path of the baked scene (without extension), or null
        public string TableTheme;                  // for "table:<theme>" places: the old table theme to draw
        public Vector3 SunEuler = new Vector3(40f, 50f, 0f);
        public Color SunColor = new Color(1f, 0.82f, 0.6f);
        public float SunIntensity = 1.15f;
        public Color Ambient = new Color(0.62f, 0.55f, 0.48f), Background = new Color(0.42f, 0.55f, 0.3f);
        public float Pitch = 52f, FitHalf = 9.25f, FitCut = 3.55f;
        public readonly List<Vector3> FitExtra = new List<Vector3>();
        public float Floor = 0.07f;
        public readonly List<string> Fx = new List<string>();
        public readonly List<Vector3> Fountains = new List<Vector3>();
        public string Ambience;
        public string Music;                                                // the place's own music loop, or null for the default
        // Rain: streaks only outside the plaza square |x|,|z| < RainInner, out to RainOuter, at this opacity.
        public float RainInner = 9.8f, RainOuter = 17f, RainAlpha = 0.22f;
        public readonly List<Vector4> Puddles = new List<Vector4>();       // x, y, z, radius
        public readonly List<Vector3> BoatPath = new List<Vector3>();      // start and end of the drain
        public Vector2 BoatGap = new Vector2(1f, -1f);                      // x range where the boat is under a slab

        static float F(string s) => float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);

        public static PlaceLook For(PlaceInfo p)
        {
            var look = new PlaceLook();
            if (p == null) return look;
            if (p.Look.StartsWith("table:")) look.TableTheme = p.Look.Substring(6);
            foreach (var line in p.Extra)
            {
                var f = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                try
                {
                    switch (f[0])
                    {
                        case "scene": look.Scene = f[1]; break;
                        case "sun":
                            look.SunEuler = new Vector3(F(f[1]), F(f[2]), 0);
                            look.SunColor = new Color(F(f[3]), F(f[4]), F(f[5])); look.SunIntensity = F(f[6]);
                            break;
                        case "ambient": look.Ambient = new Color(F(f[1]), F(f[2]), F(f[3])); break;
                        case "bg": look.Background = new Color(F(f[1]), F(f[2]), F(f[3])); break;
                        case "camera":
                            look.Pitch = F(f[1]);
                            if (f.Length > 2) look.FitHalf = F(f[2]);
                            if (f.Length > 3) look.FitCut = F(f[3]);
                            break;
                        case "fit": look.FitExtra.Add(new Vector3(F(f[1]), F(f[2]), F(f[3]))); break;
                        case "floor": look.Floor = F(f[1]); break;
                        case "fx": look.Fx.Add(line.Substring(3).Trim()); break;
                        case "fountain": look.Fountains.Add(new Vector3(F(f[1]), F(f[2]), F(f[3]))); break;
                        case "sound": look.Ambience = f[1]; break;
                        case "music": look.Music = f[1]; break;
                        case "rain":
                            look.RainInner = F(f[1]); look.RainOuter = F(f[2]); look.RainAlpha = F(f[3]);
                            break;
                        case "puddle": look.Puddles.Add(new Vector4(F(f[1]), F(f[2]), F(f[3]), F(f[4]))); break;
                        case "boat":
                            look.BoatPath.Add(new Vector3(F(f[1]), F(f[2]), F(f[3])));
                            look.BoatPath.Add(new Vector3(F(f[4]), F(f[5]), F(f[6])));
                            if (f.Length > 8) look.BoatGap = new Vector2(F(f[7]), F(f[8]));
                            break;
                    }
                }
                catch (Exception e) { Debug.LogWarning("Place " + p.Id + ": skipped a line (" + e.Message + "): " + line); }
            }
            return look;
        }
    }
}
