using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace GharGharLudo.EditorTools
{
    /// <summary>
    /// Imports the family character models made in Tripo. Drop dadaji.fbx, papa.fbx, mummy.fbx and little-one.fbx into
    /// Assets/GharGharLudo/Characters; this sets their import options (Generic rig, looping idle and walk clips)
    /// and rebuilds the Character Library that the 3D board reads. Files named like "dadaji@walk.fbx" add extra clips.
    /// An unrigged Tripo .glb (for example dadaji.glb) also works, through the glTFast package in Packages/manifest.json;
    /// it has no clips, so the figure moves with the board's own bob and lean. When both exist, the .fbx wins.
    /// </summary>
    public sealed class CharacterImporter : AssetPostprocessor
    {
        public const string Folder = "Assets/GharGharLudo/Characters";
        const string LibraryDir = "Assets/GharGharLudo/Resources/GharGharLudoCharacters";
        const string LibraryPath = LibraryDir + "/CharacterLibrary.asset";
        static readonly string[] Ids = { "dadaji", "papa", "mummy", "little-one" };

        static bool InFolder(string path) => path.Replace('\\', '/').StartsWith(Folder + "/");

        void OnPreprocessModel()
        {
            if (!InFolder(assetPath)) return;
            var importer = (ModelImporter)assetImporter;
            // Generic keeps Tripo's own skeleton as it is; the board plays clips by name without an Animator Controller.
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.importAnimation = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            importer.importCameras = false;
            importer.importLights = false;
        }

        void OnPreprocessAnimation()
        {
            if (!InFolder(assetPath)) return;
            var importer = (ModelImporter)assetImporter;
            var clips = importer.defaultClipAnimations;
            if (clips == null || clips.Length == 0) return;
            foreach (var c in clips)
            {
                string n = c.name.ToLowerInvariant() + " " + Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
                c.loopTime = n.Contains("idle") || n.Contains("walk") || n.Contains("crawl") || n.Contains("breath");
            }
            importer.clipAnimations = clips;
        }

        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            bool touched = false;
            foreach (var p in imported) if (InFolder(p)) touched = true;
            foreach (var p in deleted) if (InFolder(p)) touched = true;
            foreach (var p in moved) if (InFolder(p)) touched = true;
            if (touched) EditorApplication.delayCall += Rebuild;
        }

        [MenuItem("Courtyard Ludo/Rebuild Character Library")]
        public static void Rebuild()
        {
            EnsureFolder(Folder);
            EnsureFolder(LibraryDir);
            var lib = AssetDatabase.LoadAssetAtPath<CharacterLibrary>(LibraryPath);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<CharacterLibrary>();
                AssetDatabase.CreateAsset(lib, LibraryPath);
            }
            var keep = new Dictionary<string, CharacterLibrary.Entry>();
            foreach (var e in lib.Entries) if (e != null && !string.IsNullOrEmpty(e.Id)) keep[e.Id] = e;
            lib.Entries.Clear();

            var report = new List<string>();
            foreach (var id in Ids)
            {
                string modelPath = FindModel(id);
                if (modelPath == null) { report.Add(id + ": no model yet (stand-in used)"); continue; }
                var entry = keep.TryGetValue(id, out var old) ? old : new CharacterLibrary.Entry { Id = id };
                entry.Model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                var clips = new List<AnimationClip>();
                AddClips(modelPath, clips);
                foreach (var extra in Directory.GetFiles(Folder, id + "@*.fbx")) AddClips(extra.Replace('\\', '/'), clips);
                entry.Clips = clips.ToArray();
                lib.Entries.Add(entry);
                var names = new List<string>();
                foreach (var c in clips) names.Add(c.name);
                report.Add($"{id}: {Path.GetFileName(modelPath)}, clips: {(names.Count == 0 ? "none (procedural motion only)" : string.Join(", ", names))}");
            }
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            Debug.Log("[Courtyard Ludo] Character library rebuilt.\n" + string.Join("\n", report));
        }

        static string FindModel(string id)
        {
            foreach (var ext in new[] { ".fbx", ".FBX", ".glb", ".GLB", ".obj" })
            {
                string p = Folder + "/" + id + ext;
                if (File.Exists(p)) return p;
            }
            return null;
        }

        static void AddClips(string path, List<AnimationClip> into)
        {
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                var clip = o as AnimationClip;
                if (clip == null || clip.name.StartsWith("__preview__")) continue;
                into.Add(clip);
            }
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
