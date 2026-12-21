using System.Collections.Generic;
using GharGharLudo.Core;
using UnityEngine;

namespace GharGharLudo
{
    public enum VoiceLine { UhOh, Pout, Cheer, Chuckle, Arre, Ooh, Hmm }

    /// <summary>
    /// Tiny cartoon voices made with formant synthesis: a buzzy source shaped by three vowel resonances.
    /// They are placeholders with the right feel (a child's high "uh-oh", Dadaji's low chuckle) until recorded
    /// voice lines replace them. No audio files, so nothing to licence.
    /// </summary>
    public static class VoiceSynth
    {
        const int Rate = 44100;

        struct Syl
        {
            public char V; public float Dur, F0a, F0b, Gap, Amp;
            public Syl(char v, float dur, float f0a, float f0b, float gap = 0f, float amp = 1f) { V = v; Dur = dur; F0a = f0a; F0b = f0b; Gap = gap; Amp = amp; }
        }

        struct VoiceProfile { public float F0, FormantScale, Vibrato, Breath; }

        static VoiceProfile Profile(string character)
        {
            switch (character)
            {
                case "dadaji": return new VoiceProfile { F0 = 118f, FormantScale = 0.97f, Vibrato = 0.035f, Breath = 0.12f };
                case "papa": return new VoiceProfile { F0 = 128f, FormantScale = 1.0f, Vibrato = 0.006f, Breath = 0.05f };
                case "mummy": return new VoiceProfile { F0 = 225f, FormantScale = 1.14f, Vibrato = 0.01f, Breath = 0.07f };
                default: return new VoiceProfile { F0 = 360f, FormantScale = 1.32f, Vibrato = 0.012f, Breath = 0.06f };
            }
        }

        static Syl[] Script(VoiceLine line)
        {
            switch (line)
            {
                case VoiceLine.UhOh: return new[] { new Syl('u', 0.13f, 1.15f, 1.2f, 0.06f), new Syl('o', 0.26f, 0.98f, 0.76f) };
                case VoiceLine.Pout: return new[] { new Syl('m', 0.34f, 1.0f, 0.82f, 0f, 0.75f) };
                case VoiceLine.Cheer: return new[] { new Syl('e', 0.11f, 1.0f, 1.25f), new Syl('i', 0.3f, 1.3f, 1.55f) };
                case VoiceLine.Chuckle: return new[] { new Syl('a', 0.08f, 1.22f, 1.2f, 0.05f), new Syl('a', 0.08f, 1.16f, 1.14f, 0.05f), new Syl('a', 0.12f, 1.1f, 0.98f) };
                case VoiceLine.Arre: return new[] { new Syl('a', 0.12f, 1.1f, 1.02f), new Syl('e', 0.26f, 1.18f, 0.84f) };
                case VoiceLine.Ooh: return new[] { new Syl('o', 0.34f, 0.92f, 1.32f) };
                default: return new[] { new Syl('m', 0.32f, 1.0f, 0.92f, 0f, 0.7f) };
            }
        }

        static Vector3 Formants(char v)
        {
            switch (v)
            {
                case 'a': return new Vector3(800, 1200, 2500);
                case 'e': return new Vector3(450, 2000, 2600);
                case 'i': return new Vector3(300, 2300, 3000);
                case 'o': return new Vector3(500, 900, 2400);
                case 'u': return new Vector3(330, 850, 2300);
                default: return new Vector3(260, 1100, 2300); // 'm', a closed hum
            }
        }

        sealed class Bandpass
        {
            float _b0, _b2, _a1, _a2, _x1, _x2, _y1, _y2;
            public void Set(float freq, float bandwidth)
            {
                float w0 = 2f * Mathf.PI * Mathf.Min(freq, Rate * 0.45f) / Rate;
                float q = Mathf.Max(0.5f, freq / bandwidth);
                float alpha = Mathf.Sin(w0) / (2f * q);
                float a0 = 1f + alpha;
                _b0 = alpha / a0; _b2 = -alpha / a0;
                _a1 = -2f * Mathf.Cos(w0) / a0; _a2 = (1f - alpha) / a0;
            }
            public float Run(float x)
            {
                float y = _b0 * x + _b2 * _x2 - _a1 * _y1 - _a2 * _y2;
                _x2 = _x1; _x1 = x; _y2 = _y1; _y1 = y;
                return y;
            }
        }

        static uint _noise = 777;
        static float Noise()
        {
            _noise ^= _noise << 13; _noise ^= _noise >> 17; _noise ^= _noise << 5;
            return (_noise & 0xffff) / 32768f - 1f;
        }

        public static float[] Render(string character, VoiceLine line)
        {
            var prof = Profile(character);
            var script = Script(line);
            float total = 0.05f;
            foreach (var s in script) total += s.Dur + s.Gap;
            int n = Mathf.CeilToInt(total * Rate);
            var data = new float[n];
            var f1 = new Bandpass(); var f2 = new Bandpass(); var f3 = new Bandpass();
            float phase = 0f;
            int i = 0;
            foreach (var s in script)
            {
                var fm = Formants(s.V) * prof.FormantScale;
                f1.Set(fm.x, 90f); f2.Set(fm.y, 120f); f3.Set(fm.z, 160f);
                int len = Mathf.CeilToInt(s.Dur * Rate);
                for (int k = 0; k < len && i < n; k++, i++)
                {
                    float u = k / (float)len;
                    float t = i / (float)Rate;
                    float f0 = prof.F0 * Mathf.Lerp(s.F0a, s.F0b, u) * (1f + prof.Vibrato * Mathf.Sin(2f * Mathf.PI * 6f * t));
                    phase += f0 / Rate;
                    if (phase >= 1f) phase -= 1f;
                    float src = (2f * phase - 1f) + Noise() * prof.Breath;
                    float env = Mathf.Min(1f, k / (0.015f * Rate)) * Mathf.Min(1f, (len - k) / (0.045f * Rate));
                    float y = f1.Run(src) + 0.6f * f2.Run(src) + 0.3f * f3.Run(src);
                    data[i] = y * env * s.Amp;
                }
                i += Mathf.CeilToInt(s.Gap * Rate);
            }
            float peak = 1e-4f;
            for (int k = 0; k < n; k++) peak = Mathf.Max(peak, Mathf.Abs(data[k]));
            float g = 0.55f / peak;
            for (int k = 0; k < n; k++) data[k] *= g;
            return data;
        }

        /// <summary>The voice lines a reaction uses, in order. Full adds a second beat where it fits (the Little One's pout).</summary>
        public static List<VoiceLine> LinesFor(string character, ReactionType t, bool full)
        {
            bool child = character == "little-one" || string.IsNullOrEmpty(character);
            var list = new List<VoiceLine>();
            switch (t)
            {
                case ReactionType.Captured:
                    if (child) { list.Add(VoiceLine.UhOh); if (full) list.Add(VoiceLine.Pout); }
                    else list.Add(VoiceLine.Arre);
                    break;
                case ReactionType.Capturer: list.Add(VoiceLine.Chuckle); break;
                case ReactionType.ReachedHome:
                case ReactionType.Finished: list.Add(VoiceLine.Cheer); break;
                case ReactionType.RolledSix:
                case ReactionType.EnteredBoard: list.Add(VoiceLine.Ooh); break;
                default: list.Add(child ? VoiceLine.Pout : VoiceLine.Hmm); break;
            }
            return list;
        }
    }
}
