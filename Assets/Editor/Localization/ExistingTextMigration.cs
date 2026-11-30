#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using DreamOfMilitary.Localization;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DreamOfMilitary.EditorTools
{
    public static class ExistingTextMigration
    {
        [Serializable] public sealed class Input { public GameTextCatalog.Entry[] entries; }
        public const string CatalogPath = "Assets/Resources/Localization/GameTextCatalog.asset";
        public static string Install(string translations, string backup)
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
            foreach (var scene in Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt))
                if (scene.isDirty) throw new InvalidOperationException("Preserve unsaved changes: " + scene.path);
            var input = JsonUtility.FromJson<Input>(File.ReadAllText(translations));
            Directory.CreateDirectory("Assets/Resources/Localization");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var fonts = new[] {
                MakeFont("en", "Assets/06.Fonts/NotoSansKR-Bold.ttf", input.entries.Select(e => e.english)),
                MakeFont("ja", "Assets/06.Fonts/Localization/NotoSansJP-Bold.ttf", input.entries.Select(e => e.japanese)),
                MakeFont("zh", "Assets/06.Fonts/Localization/NotoSansSC-Bold.ttf", input.entries.Select(e => e.chinese))
            };
            var catalog = AssetDatabase.LoadAssetAtPath<GameTextCatalog>(CatalogPath);
            if (catalog == null) { catalog = ScriptableObject.CreateInstance<GameTextCatalog>(); AssetDatabase.CreateAsset(catalog, CatalogPath); }
            catalog.Configure(input.entries, fonts); EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssetIfDirty(catalog);
            var changes = 0;
            foreach (var path in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/03.Prefabs" }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!asset.GetComponentsInChildren<TMP_Text>(true).Any(Eligible) && !asset.GetComponentsInChildren<Text>(true).Any()) continue;
                Backup(path, backup);
                var root = PrefabUtility.LoadPrefabContents(path);
                try { var count = Bind(root); if (count > 0) { PrefabUtility.SaveAsPrefabAsset(root, path); changes += count; } }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            var active = SceneManager.GetActiveScene();
            foreach (var path in EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path))
            {
                Backup(path, backup);
                var scene = SceneManager.GetSceneByPath(path); var opened = !scene.IsValid() || !scene.isLoaded;
                if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try { var count = scene.GetRootGameObjects().Sum(Bind); if (count > 0) { EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); changes += count; } }
                finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
            }
            if (active.IsValid() && active.isLoaded) SceneManager.SetActiveScene(active);
            return $"Added {changes} text bindings; {input.entries.Length} Korean sources with English/Japanese/Chinese translations.";
        }
        private static bool Eligible(TMP_Text text) => text.GetComponent<LocalizedImageLabel>() == null && text.GetComponentInParent<LanguageSelector>(true) == null;
        private static int Bind(GameObject root)
        {
            var count = 0;
            foreach (var component in root.GetComponentsInChildren<TMP_Text>(true).Where(Eligible).Cast<Component>().Concat(root.GetComponentsInChildren<Text>(true)))
            {
                if (component.GetComponent<LocalizedGameText>() != null) continue;
                var binding = component.gameObject.AddComponent<LocalizedGameText>(); binding.CaptureOriginal(); EditorUtility.SetDirty(binding); count++;
            }
            return count;
        }
        private static void Backup(string path, string root)
        {
            var output = Path.Combine(root, path); Directory.CreateDirectory(Path.GetDirectoryName(output));
            if (!File.Exists(output)) File.Copy(path, output);
        }
        private static GameTextCatalog.LanguageFont MakeFont(string code, string source, System.Collections.Generic.IEnumerable<string> strings)
        {
            var path = "Assets/06.Fonts/Localization/GameText-" + code + ".asset";
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (font == null)
            {
                font = TMP_FontAsset.CreateFontAsset(AssetDatabase.LoadAssetAtPath<Font>(source), 72, 9, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
                font.name = "GameText-" + code; AssetDatabase.CreateAsset(font, path); AssetDatabase.AddObjectToAsset(font.material, font);
            }
            var chars = new string(string.Concat(strings).Where(c => !char.IsControl(c)).Concat(Enumerable.Range(32, 95).Select(i => (char)i)).Distinct().ToArray());
            var missing = new string(chars.Where(c => !font.HasCharacter(c)).ToArray());
            if (missing.Length > 0 && !font.TryAddCharacters(missing, out string absent)) throw new InvalidOperationException(code + " missing glyphs: " + absent);
            foreach (var texture in font.atlasTextures) if (texture != null && !AssetDatabase.Contains(texture)) AssetDatabase.AddObjectToAsset(texture, font);
            EditorUtility.SetDirty(font); AssetDatabase.SaveAssetIfDirty(font);
            return new GameTextCatalog.LanguageFont { language = code, tmp = font, legacy = AssetDatabase.LoadAssetAtPath<Font>(source) };
        }
    }
}
#endif
