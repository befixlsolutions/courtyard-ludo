using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GharGharLudo.Core
{
    /// <summary>
    /// One place the 3D board can be played in (Haveli Garden, Monsoon Village and so on). Each place has its own
    /// settings file under Resources/CourtyardArt/places; this class keeps the parts the unlock rules need and hands
    /// every other line to the 3D view untouched, so the core stays free of Unity.
    /// </summary>
    public sealed class PlaceInfo
    {
        public string Id = "", Name = "", Sub = "";
        /// <summary>How the place is drawn: "haveli" for a built scene, "table:&lt;theme&gt;" for a table look, empty if not built yet.</summary>
        public string Look = "";
        /// <summary>Total wins needed to open it. 0 means free from the start.</summary>
        public int WinsNeeded;
        /// <summary>Open to everyone during its festival days; a win there keeps it for good.</summary>
        public bool Festival;
        /// <summary>The middle day of each year's festival (Diwali's Lakshmi Puja), and how many days either side count.</summary>
        public readonly List<DateTime> FestivalDays = new List<DateTime>();
        public int FestivalSpan = 3;
        /// <summary>The old 3D table theme this place replaces, so players who picked it keep it.</summary>
        public string Legacy = "";
        /// <summary>Every line of the file the core doesn't read (light, camera, effects, sound), for the 3D view.</summary>
        public readonly List<string> Extra = new List<string>();

        public bool Built => Look.Length > 0;

        public bool InFestival(DateTime day)
        {
            if (!Festival) return false;
            var d = day.Date;
            foreach (var f in FestivalDays)
                if (Math.Abs((d - f.Date).TotalDays) <= FestivalSpan) return true;
            return false;
        }

        /// <summary>The next festival start on or after <paramref name="day"/>, or null if the file lists none.</summary>
        public DateTime? NextFestival(DateTime day)
        {
            DateTime? best = null;
            foreach (var f in FestivalDays)
            {
                var start = f.Date.AddDays(-FestivalSpan);
                if (f.Date.AddDays(FestivalSpan) < day.Date) continue;
                if (best == null || start < best.Value) best = start;
            }
            return best;
        }

        public static PlaceInfo Parse(string id, string text)
        {
            var p = new PlaceInfo { Id = id, Name = id };
            foreach (var raw in (text ?? "").Split('\n'))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                int sp = line.IndexOf(' ');
                string key = sp < 0 ? line : line.Substring(0, sp), rest = sp < 0 ? "" : line.Substring(sp + 1).Trim();
                switch (key)
                {
                    case "name": p.Name = rest; break;
                    case "sub": p.Sub = rest; break;
                    case "look": p.Look = rest; break;
                    case "legacy": p.Legacy = rest; break;
                    case "wins":
                        if (int.TryParse(rest, NumberStyles.Integer, CultureInfo.InvariantCulture, out int w)) p.WinsNeeded = Math.Max(0, w);
                        break;
                    case "festival":
                        p.Festival = true;
                        foreach (var d in rest.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                            if (DateTime.TryParseExact(d, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)) p.FestivalDays.Add(day);
                        break;
                    case "festival_span":
                        if (int.TryParse(rest, NumberStyles.Integer, CultureInfo.InvariantCulture, out int s)) p.FestivalSpan = Math.Max(0, s);
                        break;
                    default: p.Extra.Add(line); break;
                }
            }
            return p;
        }
    }

    /// <summary>All places in the order the setup screen shows them (the order of places/index.txt).</summary>
    public sealed class PlaceCatalog
    {
        public readonly List<PlaceInfo> Places = new List<PlaceInfo>();

        /// <summary>Reads index.txt, then each place's file, through <paramref name="read"/> (name without .txt; null if missing).</summary>
        public static PlaceCatalog Load(Func<string, string> read)
        {
            var c = new PlaceCatalog();
            var index = read("index") ?? "";
            foreach (var raw in index.Split('\n'))
            {
                var id = raw.Trim();
                if (id.Length == 0 || id[0] == '#') continue;
                var text = read(id);
                if (text == null) continue;
                c.Places.Add(PlaceInfo.Parse(id, text));
            }
            return c;
        }

        public PlaceInfo Get(string id)
        {
            foreach (var p in Places) if (p.Id == id) return p;
            return null;
        }

        /// <summary>The first free, built place: where a new player starts.</summary>
        public string DefaultId
        {
            get
            {
                foreach (var p in Places) if (p.WinsNeeded == 0 && !p.Festival && p.Built) return p.Id;
                return Places.Count > 0 ? Places[0].Id : "";
            }
        }

        public PlaceInfo ForLegacy(string theme)
        {
            if (string.IsNullOrEmpty(theme)) return null;
            foreach (var p in Places) if (p.Legacy == theme) return p;
            return null;
        }
    }

    /// <summary>
    /// How far the player has come: total wins on this device and the places kept for good (a festival place won during
    /// its festival, or an old 3D theme picked before places existed). Nothing is ever locked again once opened.
    /// </summary>
    public sealed class PlaceProgress
    {
        public int Wins;
        readonly SortedSet<string> _kept = new SortedSet<string>(StringComparer.Ordinal);
        /// <summary>The last match counted, so a results screen shown twice never counts a win twice.</summary>
        public string LastCounted = "";

        public IEnumerable<string> Kept => _kept;

        public void Keep(string id) { if (!string.IsNullOrEmpty(id)) _kept.Add(id); }

        public bool IsUnlocked(PlaceInfo p, DateTime today)
        {
            if (p == null) return false;
            if (_kept.Contains(p.Id)) return true;
            if (p.Festival) return p.InFestival(today);
            return Wins >= p.WinsNeeded;
        }

        /// <summary>Unlocked and built, so it can be picked for a match.</summary>
        public bool IsPlayable(PlaceInfo p, DateTime today) => p != null && p.Built && IsUnlocked(p, today);

        public int WinsToGo(PlaceInfo p) => p == null || p.Festival ? 0 : Math.Max(0, p.WinsNeeded - Wins);

        /// <summary>The next place that more wins will open, or null when every place is open.</summary>
        public PlaceInfo NextByWins(PlaceCatalog cat)
        {
            PlaceInfo best = null;
            foreach (var p in cat.Places)
            {
                if (p.Festival || _kept.Contains(p.Id) || Wins >= p.WinsNeeded) continue;
                if (best == null || p.WinsNeeded < best.WinsNeeded) best = p;
            }
            return best;
        }

        /// <summary>
        /// Counts a won match played in <paramref name="placeId"/> and returns the places it opened for good, in catalog
        /// order. The same <paramref name="matchKey"/> twice in a row counts once.
        /// </summary>
        public List<PlaceInfo> RecordWin(PlaceCatalog cat, string placeId, DateTime today, string matchKey)
        {
            var opened = new List<PlaceInfo>();
            if (!string.IsNullOrEmpty(matchKey) && matchKey == LastCounted) return opened;
            LastCounted = matchKey ?? "";
            var before = new Dictionary<string, bool>();
            foreach (var p in cat.Places) before[p.Id] = IsKeptOrWon(p);
            Wins++;
            var played = cat.Get(placeId);
            if (played != null && played.Festival && played.InFestival(today)) _kept.Add(played.Id);
            foreach (var p in cat.Places)
                if (!before[p.Id] && IsKeptOrWon(p)) opened.Add(p);
            return opened;
        }

        bool IsKeptOrWon(PlaceInfo p) => _kept.Contains(p.Id) || (!p.Festival && Wins >= p.WinsNeeded);

        public string Serialize()
        {
            var sb = new StringBuilder();
            sb.Append("v=1;wins=").Append(Wins.ToString(CultureInfo.InvariantCulture));
            sb.Append(";keep=").Append(string.Join(",", _kept));
            sb.Append(";last=").Append(LastCounted.Replace(";", "").Replace("=", ""));
            return sb.ToString();
        }

        /// <summary>Reads a saved progress line. Anything unreadable gives a fresh start rather than an error.</summary>
        public static PlaceProgress Parse(string text)
        {
            var p = new PlaceProgress();
            if (string.IsNullOrEmpty(text)) return p;
            foreach (var part in text.Split(';'))
            {
                int eq = part.IndexOf('=');
                if (eq < 0) continue;
                string k = part.Substring(0, eq).Trim(), v = part.Substring(eq + 1).Trim();
                switch (k)
                {
                    case "wins":
                        if (int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int w)) p.Wins = Math.Max(0, w);
                        break;
                    case "keep":
                        foreach (var id in v.Split(',')) if (id.Trim().Length > 0) p._kept.Add(id.Trim());
                        break;
                    case "last": p.LastCounted = v; break;
                }
            }
            return p;
        }

        /// <summary>
        /// Progress for a player from before places existed: no wins counted yet, and the place that grew out of the
        /// 3D theme they had picked is kept, so nobody loses the look they chose.
        /// </summary>
        public static PlaceProgress FromLegacy(PlaceCatalog cat, string legacyTheme)
        {
            var p = new PlaceProgress();
            var place = cat.ForLegacy(legacyTheme);
            if (place != null && (place.Festival || place.WinsNeeded > 0)) p._kept.Add(place.Id);
            return p;
        }

        /// <summary>A short, stable fingerprint of a finished match (FNV-1a over its saved text).</summary>
        public static string MatchKey(MatchState s)
        {
            if (s == null) return "";
            ulong h = 14695981039346656037UL;
            foreach (char ch in s.Serialize()) { h ^= ch; h *= 1099511628211UL; }
            return h.ToString("x16", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Whether a finished match counts as a win on this device: the first player home is a person, not the computer.
        /// In pass-and-play every seat is a person, so any finished match counts.
        /// </summary>
        public static bool CountsAsWin(MatchState s)
        {
            if (s == null || s.Phase != Phase.GameOver || s.Winner < 0 || s.Winner >= s.Players.Length) return false;
            return !s.Players[s.Winner].IsComputer;
        }
    }
}
