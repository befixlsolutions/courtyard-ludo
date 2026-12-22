using System.Collections;
using System.Collections.Generic;
using GharGharLudo.Core;
using UnityEngine;

namespace GharGharLudo
{
    public enum Sfx
    {
        UiTap, DiceShake, DiceLand, Step, EnterBoard, Capture, Home, Six, NoMove, TurnChime, Win,
        // The goti cut, in the order it plays: the attacker's pounce, the hit, the GOTI CUT! sting, the run home, the drop into the yard.
        CutWhoosh, CutHit, CutSting, CutTick, CutLand, DiceSettle,
    }

    /// <summary>
    /// Sound effects. The goti cut and dice clips are recorded-quality WAV files under Resources/CourtyardArt/audio,
    /// made for this game by tools/sfx.py (layered wood, brass, tabla and ghungroo, no samples, no licences). Everything
    /// else, and any missing file, is synthesised here at start-up.
    /// </summary>
    public sealed class SoundBank : MonoBehaviour
    {
        const int Rate = 44100;
        AudioClip[] _clips;
        AudioSource[] _pool;
        int _next;
        float _lastStep;

        public static SoundBank Instance { get; private set; }

        public static SoundBank Build(Transform parent)
        {
            var go = new GameObject("Sound");
            go.transform.SetParent(parent, false);
            var sb = go.AddComponent<SoundBank>();
            sb.Create();
            sb.Prewarm();
            Instance = sb;
            return sb;
        }

        void Create()
        {
            _clips = new AudioClip[System.Enum.GetValues(typeof(Sfx)).Length];
            _clips[(int)Sfx.UiTap] = Make("tap", 0.05f, t => Mathf.Sin(2 * Mathf.PI * 1320 * t) * Env(t, 0.002f, 0.04f) * 0.35f);
            _clips[(int)Sfx.DiceShake] = Make("shake", 0.42f, Shake);
            _clips[(int)Sfx.DiceLand] = Make("land", 0.16f, Land);
            _clips[(int)Sfx.Step] = Make("step", 0.07f, t => (Mathf.Sin(2 * Mathf.PI * 820 * t) * 0.6f + Mathf.Sin(2 * Mathf.PI * 1640 * t) * 0.2f) * Env(t, 0.001f, 0.03f) * 0.5f);
            _clips[(int)Sfx.EnterBoard] = Make("enter", 0.3f, Sweep(380f, 760f, 0.28f, 0.32f));
            _clips[(int)Sfx.Capture] = Make("capture", 0.5f, CaptureBoing);
            _clips[(int)Sfx.Home] = Make("home", 0.8f, t => Arp(t, new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.09f) * 0.22f);
            _clips[(int)Sfx.Six] = Make("six", 0.35f, t => Arp(t, new[] { 880f, 1174.66f }, 0.07f) * 0.2f);
            _clips[(int)Sfx.NoMove] = Make("nomove", 0.35f, t => (Mathf.Sin(2 * Mathf.PI * 260 * t) + 0.4f * Mathf.Sin(2 * Mathf.PI * 195 * t)) * Env(t, 0.01f, 0.3f) * 0.25f);
            _clips[(int)Sfx.TurnChime] = Make("turn", 0.25f, t => Mathf.Sin(2 * Mathf.PI * 988 * t) * Env(t, 0.003f, 0.2f) * 0.18f);
            _clips[(int)Sfx.Win] = Make("win", 1.6f, Fanfare);
            // Recorded clips replace the synthesised ones where the files are in the build.
            _clips[(int)Sfx.CutWhoosh] = Load("capture_whoosh") ?? Make("whoosh", 0.3f, Sweep(500f, 1600f, 0.3f, 0.2f));
            _clips[(int)Sfx.CutHit] = Load("capture_hit") ?? _clips[(int)Sfx.Capture];
            _clips[(int)Sfx.CutSting] = Load("capture_sting") ?? _clips[(int)Sfx.Six];
            _clips[(int)Sfx.CutTick] = Load("capture_tick") ?? _clips[(int)Sfx.Step];
            _clips[(int)Sfx.CutLand] = Load("capture_land") ?? _clips[(int)Sfx.DiceLand];
            _clips[(int)Sfx.DiceSettle] = Load("dice_settle") ?? _clips[(int)Sfx.DiceLand];
            var shake = Load("dice_shake");
            if (shake != null) _clips[(int)Sfx.DiceShake] = shake;
            _diceHits = new AudioClip[4];
            for (int i = 0; i < 4; i++) _diceHits[i] = Load("dice_hit_" + i) ?? _clips[(int)Sfx.DiceLand];
            _pool = new AudioSource[14];
            for (int i = 0; i < _pool.Length; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0;
                _pool[i] = s;
            }
        }

        AudioClip[] _diceHits;
        int _nextHit;

        static AudioClip Load(string name) => Resources.Load<AudioClip>("CourtyardArt/audio/" + name);

        /// <summary>A die striking the table; <paramref name="strength"/> 0..1 sets the loudness. Bounces cycle through four takes.</summary>
        public void PlayDiceHit(float strength)
        {
            if (!GameSettings.Sound || _diceHits == null) return;
            var src = _pool[_next];
            _next = (_next + 1) % _pool.Length;
            src.pitch = 0.96f + 0.08f * ((_nextHit * 37) % 10) / 10f;
            src.PlayOneShot(_diceHits[_nextHit++ % _diceHits.Length], Mathf.Clamp(0.25f + strength, 0.2f, 1f));
        }

        public static void DiceHit(float strength) { if (Instance != null) Instance.PlayDiceHit(strength); }

        AudioSource _ambience;
        string _ambienceName;

        /// <summary>
        /// A place's background sound (birds and fountains in Haveli Garden), looped quietly under the match. Null stops it.
        /// Follows the Sound setting each frame, so turning sound off silences it at once.
        /// </summary>
        public static void Ambience(string name)
        {
            if (Instance == null) return;
            var sb = Instance;
            if (name == sb._ambienceName) return;
            sb._ambienceName = name;
            if (sb._ambience == null)
            {
                sb._ambience = sb.gameObject.AddComponent<AudioSource>();
                sb._ambience.loop = true; sb._ambience.playOnAwake = false; sb._ambience.spatialBlend = 0; sb._ambience.volume = 0.32f;
            }
            sb._ambience.Stop();
            var clip = string.IsNullOrEmpty(name) ? null : Load(name);
            sb._ambience.clip = clip;
            if (clip != null) sb._ambience.Play();
        }

        // ---------------- music ----------------

        /// <summary>How loud the music plays: its files peak at -3 dB with an average near -16 dB, so 0.12 puts it about
        /// 34 dB below full scale, well under the dice, the goti cut, the voices and each place's own sounds.</summary>
        public const float MusicVolume = 0.12f;
        AudioSource _music;
        string _musicName, _pendingMusic;
        float _musicFade = 1f, _duckUntil, _duck = 1f;

        /// <summary>
        /// Plays a music loop from Resources/CourtyardArt/audio (music_home, music_board2d, or a place's own). Asking for
        /// the loop already playing changes nothing, so moving between menus doesn't restart it; a new loop fades in after
        /// the old one fades out. Null fades the music out. Follows the Music setting each frame.
        /// </summary>
        public static void Music(string name)
        {
            if (Instance == null) return;
            var sb = Instance;
            if (name == sb._musicName && sb._pendingMusic == null) return;
            if (sb._music == null)
            {
                sb._music = sb.gameObject.AddComponent<AudioSource>();
                sb._music.loop = true; sb._music.playOnAwake = false; sb._music.spatialBlend = 0; sb._music.volume = 0;
                sb._music.priority = 200;    // effects come first if the device runs short of voices
            }
            sb._pendingMusic = name ?? "";
            sb._musicName = name;
        }

        /// <summary>Lowers the music for a moment (the goti cut, a win, a place unlocking), then brings it back.</summary>
        public static void DuckMusic(float seconds, float level = 0.3f)
        {
            if (Instance == null) return;
            Instance._duckUntil = Mathf.Max(Instance._duckUntil, Time.unscaledTime + seconds);
            Instance._duckLevel = level;
        }
        float _duckLevel = 0.3f;

        void UpdateMusic()
        {
            if (_music == null) return;
            float dt = Time.unscaledDeltaTime;
            if (_pendingMusic != null)
            {
                // Fade the old loop out, then start the new one from silence.
                _musicFade = _music.isPlaying ? Mathf.MoveTowards(_musicFade, 0f, dt / 0.6f) : 0f;
                if (_musicFade <= 0f)
                {
                    _music.Stop();
                    var clip = _pendingMusic.Length == 0 ? null : Load(_pendingMusic);
                    _music.clip = clip;
                    if (clip != null) _music.Play();
                    _pendingMusic = null;
                }
            }
            else _musicFade = Mathf.MoveTowards(_musicFade, 1f, dt / 1.5f);
            float duckTarget = Time.unscaledTime < _duckUntil ? _duckLevel : 1f;
            _duck = Mathf.MoveTowards(_duck, duckTarget, dt / (duckTarget < _duck ? 0.15f : 1.2f));
            _music.volume = MusicVolume * _musicFade * _duck;
            _music.mute = !GameSettings.Music;
        }

        void LateUpdate()
        {
            if (_ambience != null) _ambience.mute = !GameSettings.Sound;
            UpdateMusic();
        }

        static AudioClip Make(string name, float seconds, System.Func<float, float> f)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(f(i / (float)Rate), -1f, 1f);
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float Env(float t, float attack, float decay) =>
            t < attack ? t / attack : Mathf.Exp(-(t - attack) / (decay * 0.3f));

        static uint _noise = 22222;
        static float Noise()
        {
            _noise ^= _noise << 13; _noise ^= _noise >> 17; _noise ^= _noise << 5;
            return (_noise & 0xffff) / 32768f - 1f;
        }

        // A wooden die rattling in a cupped hand: a run of short knocks with uneven spacing.
        static float Shake(float t)
        {
            float s = 0;
            for (int k = 0; k < 9; k++)
            {
                float t0 = k * 0.043f + (k % 3) * 0.009f;
                if (t > t0) s += Mathf.Sin(2 * Mathf.PI * (1500 + (k % 4) * 260) * (t - t0)) * Env(t - t0, 0.0005f, 0.014f) * 0.32f;
            }
            return s + Noise() * 0.05f * Mathf.Clamp01(1f - t / 0.42f);
        }

        // The die landing on the wooden board.
        static float Land(float t) =>
            (Mathf.Sin(2 * Mathf.PI * 420 * t) * 0.7f + Mathf.Sin(2 * Mathf.PI * 1250 * t) * 0.3f) * Env(t, 0.001f, 0.06f) * 0.6f
            + Noise() * Env(t, 0.0005f, 0.01f) * 0.3f;

        static System.Func<float, float> Sweep(float f0, float f1, float dur, float vol) => t =>
        {
            float u = Mathf.Clamp01(t / dur);
            float phase = 2 * Mathf.PI * (f0 * t + (f1 - f0) * t * u * 0.5f);
            return Mathf.Sin(phase) * Env(t, 0.01f, dur) * vol;
        };

        // Playful "boing" with a falling pitch: a cartoon bump, not a hit.
        static float CaptureBoing(float t)
        {
            float phase = 2 * Mathf.PI * (140f * t + 520f * (1f - Mathf.Exp(-t * 3.2f)) / 3.2f);
            float wob = 1f + 0.12f * Mathf.Sin(2 * Mathf.PI * 18f * t);
            return Mathf.Sin(phase * wob) * Env(t, 0.004f, 0.42f) * 0.38f;
        }

        static float Arp(float t, float[] notes, float gap)
        {
            float s = 0;
            for (int i = 0; i < notes.Length; i++)
            {
                float t0 = i * gap;
                if (t > t0) s += Mathf.Sin(2 * Mathf.PI * notes[i] * (t - t0)) * Env(t - t0, 0.004f, 0.45f);
            }
            return s;
        }

        static float Fanfare(float t)
        {
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f, 783.99f, 1046.5f };
            float[] times = { 0f, 0.12f, 0.24f, 0.36f, 0.62f, 0.74f };
            float s = 0;
            for (int i = 0; i < notes.Length; i++)
            {
                if (t <= times[i]) continue;
                float u = t - times[i];
                s += (Mathf.Sin(2 * Mathf.PI * notes[i] * u) + 0.3f * Mathf.Sin(4 * Mathf.PI * notes[i] * u)) * Env(u, 0.006f, 0.7f);
            }
            return s * 0.16f;
        }

        public void Play(Sfx s, float volume = 1f, float pitch = 1f)
        {
            if (s == Sfx.CutWhoosh) DuckMusic(3.0f);          // the goti cut runs about three seconds
            else if (s == Sfx.Win) DuckMusic(2.5f, 0.2f);
            if (!GameSettings.Sound || volume <= 0.01f || _clips == null) return;
            if (s == Sfx.Step)
            {
                if (Time.unscaledTime - _lastStep < 0.03f) return;
                _lastStep = Time.unscaledTime;
            }
            var src = _pool[_next];
            _next = (_next + 1) % _pool.Length;
            src.pitch = pitch;
            src.PlayOneShot(_clips[(int)s], Mathf.Clamp01(volume));
        }

        // ---------------- character voices ----------------

        readonly Dictionary<string, AudioClip> _voices = new Dictionary<string, AudioClip>();
        AudioSource _voice;

        AudioClip Voice(string character, VoiceLine line)
        {
            string key = character + "/" + line;
            if (_voices.TryGetValue(key, out var clip)) return clip;
            var data = VoiceSynth.Render(character, line);
            clip = AudioClip.Create(key, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            _voices[key] = clip;
            return clip;
        }

        /// <summary>Plays a character's reaction voice. A new reaction cuts off the previous one so voices never pile up.</summary>
        public void PlayVoice(string character, ReactionType type, bool full)
        {
            if (!GameSettings.Sound) return;
            if (_voice == null)
            {
                _voice = gameObject.AddComponent<AudioSource>();
                _voice.playOnAwake = false;
                _voice.spatialBlend = 0;
            }
            StopAllCoroutines();
            _voice.Stop();
            StartCoroutine(PlayLines(character, VoiceSynth.LinesFor(character, type, full)));
        }

        IEnumerator PlayLines(string character, List<VoiceLine> lines)
        {
            foreach (var line in lines)
            {
                var clip = Voice(character, line);
                _voice.clip = clip;
                _voice.volume = 0.9f;
                _voice.Play();
                yield return new WaitForSeconds(clip.length + 0.05f);
            }
        }

        /// <summary>Builds every voice clip ahead of time so the first reaction doesn't stutter.</summary>
        public void Prewarm()
        {
            foreach (var ch in new[] { "dadaji", "papa", "mummy", "little-one" })
                foreach (VoiceLine line in System.Enum.GetValues(typeof(VoiceLine))) Voice(ch, line);
        }

        public static void Ui() { if (Instance != null) Instance.Play(Sfx.UiTap, 0.6f); }
        public static void Fx(Sfx s, float volume = 1f, float pitch = 1f) { if (Instance != null) Instance.Play(s, volume, pitch); }
    }
}
