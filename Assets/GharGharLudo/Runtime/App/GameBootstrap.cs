using UnityEngine;

namespace GharGharLudo
{
    /// <summary>
    /// Builds the whole game from code at start-up. Put it in a scene, or leave the scene empty: the fallback below
    /// creates it after any scene loads, so the project runs even before the editor setup has made a scene.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        static bool _built;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Fallback()
        {
            if (_built || FindAnyObjectByType<GameBootstrap>() != null) return;
            new GameObject("Courtyard Ludo").AddComponent<GameBootstrap>();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _built = false; }

        void Awake()
        {
            if (_built) { Destroy(gameObject); return; }
            _built = true;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            // Portrait and landscape are both first-class (blueprint 19).
            Screen.autorotateToPortrait = true;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;

            // The menus and the 2D board are pure UI; a plain camera clears the background behind them.
            var camGo = new GameObject("UiCamera");
            camGo.transform.SetParent(transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Navy;
            cam.cullingMask = 0;
            cam.depth = -10;

            SoundBank.Build(transform);
            Ui.EnsureEventSystem();
            var canvas = Ui.Canvas(transform, "UI", 10);
            AppFlow.Create(canvas);
        }
    }
}
