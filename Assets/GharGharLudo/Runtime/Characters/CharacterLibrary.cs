using System;
using System.Collections.Generic;
using UnityEngine;

namespace GharGharLudo
{
    /// <summary>
    /// The real character models, found by id ("dadaji", "papa", "mummy", "little-one"). The editor builds this asset
    /// from the FBX files in Assets/GharGharLudo/Characters (menu: Courtyard Ludo > Rebuild Character Library).
    /// A character with no model keeps its stand-in figure, so a missing file never breaks a match.
    /// </summary>
    [CreateAssetMenu(menuName = "Courtyard Ludo/Character Library")]
    public sealed class CharacterLibrary : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public string Id;
            public GameObject Model;
            public AnimationClip[] Clips = new AnimationClip[0];
            [Tooltip("Height on the board in cells. 0 uses the default for the character.")]
            public float Height;
            [Tooltip("Extra turn in degrees if the model faces the wrong way.")]
            public float YawOffset;
        }

        public List<Entry> Entries = new List<Entry>();

        public const string ResourcePath = "GharGharLudoCharacters/CharacterLibrary";

        static CharacterLibrary _loaded;
        static bool _tried;

        public static CharacterLibrary Instance
        {
            get
            {
                if (!_tried) { _tried = true; _loaded = Resources.Load<CharacterLibrary>(ResourcePath); }
                return _loaded;
            }
        }

        public Entry Find(string id)
        {
            foreach (var e in Entries) if (e != null && e.Id == id && e.Model != null) return e;
            return null;
        }

        /// <summary>Default size on the board, in cells, matching the stand-ins.</summary>
        public static float DefaultHeight(string id) => id == "little-one" ? 0.42f : 1.0f;

        static readonly string[][] Keywords =
        {
            new[] { "idle", "breath", "stand" },                                         // Idle
            new[] { "walk" },                                                            // Walk
            new[] { "crawl" },                                                           // Crawl
            new[] { "cheer", "celebrat", "victory", "clap", "jump", "dance", "wave" },   // Happy
            new[] { "sad", "defeat", "disappoint", "sigh", "upset", "shake", "confused", "scratch" }, // Sad
        };

        public enum Motion { Idle = 0, Walk = 1, Crawl = 2, Happy = 3, Sad = 4 }

        /// <summary>Picks the clip whose name matches the motion, or null.</summary>
        public static AnimationClip Pick(Entry e, Motion m)
        {
            if (e == null || e.Clips == null) return null;
            foreach (var key in Keywords[(int)m])
                foreach (var c in e.Clips)
                    if (c != null && c.name.ToLowerInvariant().Contains(key)) return c;
            return null;
        }
    }
}
