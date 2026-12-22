using UnityEngine;

namespace GharGharLudo
{
    /// <summary>
    /// Which ways the screen may turn. The 3D board is played sideways, so a 3D match turns the phone to landscape and
    /// keeps it there (either way round); everything else turns freely, as before.
    /// </summary>
    public static class Orientation
    {
        public static bool LockedLandscape { get; private set; }

        public static void Landscape()
        {
            LockedLandscape = true;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            if (Screen.orientation != ScreenOrientation.LandscapeLeft && Screen.orientation != ScreenOrientation.LandscapeRight)
                Screen.orientation = ScreenOrientation.LandscapeLeft;
            Screen.orientation = ScreenOrientation.AutoRotation;
        }

        public static void Free()
        {
            if (!LockedLandscape) return;
            LockedLandscape = false;
            Screen.autorotateToPortrait = true;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;
        }
    }

    /// <summary>Turns a picture slowly (the light burst behind an unlocked place).</summary>
    public sealed class Spin : MonoBehaviour
    {
        public float Speed = 12f;
        void Update() { transform.Rotate(0, 0, -Speed * Time.unscaledDeltaTime); }
    }

    /// <summary>Grows a picture in with a small overshoot when it appears.</summary>
    public sealed class PopIn : MonoBehaviour
    {
        float _t;
        void OnEnable() { _t = 0; transform.localScale = Vector3.one * 0.6f; }
        void Update()
        {
            if (_t >= 1f) return;
            _t = Mathf.Min(1f, _t + Time.unscaledDeltaTime / 0.45f);
            float k = 1f + 0.12f * Mathf.Sin(_t * Mathf.PI) * (1f - _t) * 3f;
            transform.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, 1f - (1f - _t) * (1f - _t)) * k;
        }
    }
}
