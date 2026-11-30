#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using DreamOfMilitary.Localization;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DreamOfMilitary.EditorTools
{
    public static class TitleArtworkInstaller
    {
        [Serializable] public sealed class Variant { public string code, generatedPath, prompt; }
        [Serializable] public sealed class Input { public Variant[] variants; }

        public static string Install(string manifestPath, string originalRoot)
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode before changing title assets.");
            const string titlePath = "Assets/05.Sprites/Title/Title_Title.png";
            const string combinedPath = "Assets/05.Sprites/Title/Title_Combined.png";
            File.Copy(Path.Combine(originalRoot, titlePath), titlePath, true);
            File.Copy(Path.Combine(originalRoot, combinedPath), combinedPath, true);
            AssetDatabase.ImportAsset(titlePath, ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.ImportAsset(combinedPath, ImportAssetOptions.ForceSynchronousImport);
            var data = JsonUtility.FromJson<Input>(File.ReadAllText(manifestPath));
            const string folder = "Assets/05.Sprites/Title/Localized";
            Directory.CreateDirectory(folder);
            foreach (var variant in data.variants)
            {
                var path = folder + "/Title_Logo_" + variant.code + ".png";
                CropTransparent(File.ReadAllBytes(variant.generatedPath), path);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true; importer.mipmapEnabled = false; importer.maxTextureSize = 2048;
                importer.textureCompression = TextureImporterCompression.Uncompressed; importer.spritePixelsPerUnit = 100;
                var textureSettings = new TextureImporterSettings(); importer.ReadTextureSettings(textureSettings);
                textureSettings.spriteMeshType = SpriteMeshType.FullRect; importer.SetTextureSettings(textureSettings);
                importer.SaveAndReimport();
            }

            var catalog = AssetDatabase.LoadAssetAtPath<ImageTextCatalog>("Assets/04.Datas/Localization/ImageTextCatalog.asset");
            var serialized = new SerializedObject(catalog); var images = serialized.FindProperty("images");
            for (var i = images.arraySize - 1; i >= 0; i--)
            {
                var path = AssetDatabase.GetAssetPath(images.GetArrayElementAtIndex(i).FindPropertyRelative("sprite").objectReferenceValue);
                if (path == titlePath || path == combinedPath) images.DeleteArrayElementAtIndex(i);
            }
            serialized.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(catalog);

            var originalScene = SceneManager.GetActiveScene();
            var scene = SceneManager.GetSceneByPath("Assets/01.Scenes/Title.unity");
            var opened = !scene.IsValid() || !scene.isLoaded;
            if (!opened && scene.isDirty) throw new InvalidOperationException("Title has unsaved changes.");
            if (opened) scene = EditorSceneManager.OpenScene("Assets/01.Scenes/Title.unity", OpenSceneMode.Additive);
            try
            {
                var canvas = scene.GetRootGameObjects().First(g => g.name == "Title_Canvas");
                var title = canvas.transform.Find("Title_Back/Title_Text");
                RemoveTextOverlay(title);
                RemoveTextOverlay(canvas.transform.Find("Title_Back/Title_Combined"));
                var artwork = title.GetComponent<LocalizedTitleArtwork>();
                if (artwork == null) artwork = title.gameObject.AddComponent<LocalizedTitleArtwork>();
                artwork.Configure(AssetDatabase.LoadAllAssetsAtPath(titlePath).OfType<Sprite>().First(),
                    AssetDatabase.LoadAssetAtPath<Sprite>(folder + "/Title_Logo_en.png"),
                    AssetDatabase.LoadAssetAtPath<Sprite>(folder + "/Title_Logo_ja.png"),
                    AssetDatabase.LoadAssetAtPath<Sprite>(folder + "/Title_Logo_zh.png"));
                EditorUtility.SetDirty(artwork);
                EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
                if (originalScene.IsValid() && originalScene.isLoaded) SceneManager.SetActiveScene(originalScene);
            }
            AssetDatabase.SaveAssets();
            return "Restored original Korean title artwork, removed title TMP, and connected English/Japanese/Chinese logo images.";
        }

        private static void RemoveTextOverlay(Transform owner)
        {
            var overlay = owner.GetComponent<LocalizedImageText>();
            if (overlay != null) Object.DestroyImmediate(overlay);
            var text = owner.Find("LocalizedText");
            if (text != null) Object.DestroyImmediate(text.gameObject);
        }

        private static void CropTransparent(byte[] png, string output)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Texture2D cropped = null;
            try
            {
                texture.LoadImage(png); var pixels = texture.GetPixels32();
                var minX = texture.width; var minY = texture.height; var maxX = 0; var maxY = 0;
                for (var y = 0; y < texture.height; y++) for (var x = 0; x < texture.width; x++)
                    if (pixels[y * texture.width + x].a > 16)
                    { minX = Math.Min(minX, x); minY = Math.Min(minY, y); maxX = Math.Max(maxX, x); maxY = Math.Max(maxY, y); }
                if (minX > maxX || minY > maxY) throw new InvalidOperationException("Logo has no visible pixels.");
                minX = Math.Max(0, minX - 2); minY = Math.Max(0, minY - 2);
                maxX = Math.Min(texture.width - 1, maxX + 2); maxY = Math.Min(texture.height - 1, maxY + 2);
                var w = maxX - minX + 1; var h = maxY - minY + 1;
                cropped = new Texture2D(w, h, TextureFormat.RGBA32, false);
                cropped.SetPixels(texture.GetPixels(minX, minY, w, h)); cropped.Apply();
                File.WriteAllBytes(output, cropped.EncodeToPNG());
            }
            finally { Object.DestroyImmediate(texture); if (cropped != null) Object.DestroyImmediate(cropped); }
        }
    }
}
#endif
