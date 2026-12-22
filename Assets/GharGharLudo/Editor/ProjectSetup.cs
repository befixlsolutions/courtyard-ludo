using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace GharGharLudo.EditorTools
{
    /// <summary>
    /// One-time project setup, run automatically the first time the project opens and again from
    /// the menu Courtyard Ludo > Set Up Project. It creates the Main scene, adds it to the build and sets the
    /// Android player settings. Every step is safe to run again.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        const string Marker = "ProjectSettings/GharGharLudoSetup.txt";
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string MaterialsDir = "Assets/GharGharLudo/Resources/GharGharLudoMaterials";

        static ProjectSetup()
        {
            EditorApplication.delayCall += () =>
            {
                // Version 2 adds the Unlit and BlobShadow templates for baked places (Haveli Garden): run again once.
                if (!File.Exists(Marker) || !File.ReadAllText(Marker).Contains("version=2")) Run();
            };
        }

        [MenuItem("Courtyard Ludo/Set Up Project")]
        public static void Run()
        {
            SetupPlayer();
            CreateTemplateMaterials();
            CreateScene();
            AssetDatabase.SaveAssets();
            File.WriteAllText(Marker, "version=2\n");
            Debug.Log("[Courtyard Ludo] Project setup finished. Open Assets/Scenes/Main.unity and press Play.");
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        /// <summary>
        /// The 3D board copies this material at runtime. Saving it under Resources keeps its shader in builds:
        /// URP Lit when the project uses the Universal Render Pipeline, otherwise the built-in Standard shader.
        /// </summary>
        static void CreateTemplateMaterials()
        {
            EnsureFolder(MaterialsDir);
            bool urp = GraphicsSettings.defaultRenderPipeline != null;
            var shader = Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard");
            if (shader == null) { Debug.LogWarning("[Courtyard Ludo] Lit shader not found; the 3D board may look pink."); return; }
            string path = MaterialsDir + "/Lit.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) AssetDatabase.CreateAsset(new Material(shader), path);
            else if (mat.shader != shader) { mat.shader = shader; EditorUtility.SetDirty(mat); }

            // Baked places show their pictures unlit: the light is already in them.
            var unlit = Shader.Find(urp ? "Universal Render Pipeline/Unlit" : "Unlit/Texture");
            if (unlit != null) Template("Unlit.mat", unlit, false, urp);
            // The soft shadow under each figure on a baked place: unlit and see-through.
            var blob = Shader.Find(urp ? "Universal Render Pipeline/Unlit" : "Unlit/Transparent");
            if (blob != null) Template("BlobShadow.mat", blob, true, urp);
        }

        static void Template(string file, Shader shader, bool transparent, bool urp)
        {
            string path = MaterialsDir + "/" + file;
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            else if (mat.shader != shader) mat.shader = shader;
            if (transparent && urp)
            {
                // What URP's material inspector sets for Surface Type: Transparent, Blending Mode: Alpha.
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                mat.SetOverrideTag("RenderType", "Transparent");
            }
            EditorUtility.SetDirty(mat);
        }

        [MenuItem("Courtyard Ludo/Refresh 3D Materials")]
        public static void RefreshMaterials() { CreateTemplateMaterials(); AssetDatabase.SaveAssets(); }

        static void SetupPlayer()
        {
            PlayerSettings.productName = "Courtyard Ludo";
            if (PlayerSettings.companyName == "DefaultCompany") PlayerSettings.companyName = "Courtyard Ludo";
            var android = NamedBuildTarget.Android;
            string id = PlayerSettings.GetApplicationIdentifier(android);
            if (string.IsNullOrEmpty(id) || id.StartsWith("com.DefaultCompany") || id.StartsWith("com.Unity"))
                PlayerSettings.SetApplicationIdentifier(android, "com.courtyardludo.game");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.colorSpace = ColorSpace.Linear;

            // The game reads the Android back button through the classic Input class. If a project is set to the
            // new Input System only, switch to Both so it keeps working (Unity asks to restart after this change).
            var ps = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (ps != null && ps.Length > 0)
            {
                var so = new SerializedObject(ps[0]);
                var prop = so.FindProperty("activeInputHandler");
                if (prop != null && prop.intValue == 1)
                {
                    prop.intValue = 2;
                    so.ApplyModifiedProperties();
                    Debug.LogWarning("[Courtyard Ludo] Active Input Handling set to Both. Restart Unity when it asks.");
                }
            }
        }

        static void CreateScene()
        {
            if (File.Exists(ScenePath)) { AddToBuild(); return; }
            EnsureFolder("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Courtyard Ludo").AddComponent<GameBootstrap>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuild();
        }

        static void AddToBuild()
        {
            var scenes = EditorBuildSettings.scenes;
            foreach (var s in scenes) if (s.path == ScenePath) return;
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(scenes);
            list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        [MenuItem("Courtyard Ludo/Build Android APK")]
        public static void BuildAndroid()
        {
            Run();
            string dir = "Builds/Android";
            Directory.CreateDirectory(dir);
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = dir + "/CourtyardLudo.apk",
                target = BuildTarget.Android,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("[Courtyard Ludo] Android build: " + report.summary.result + " -> " + opts.locationPathName);
        }
    }
}
