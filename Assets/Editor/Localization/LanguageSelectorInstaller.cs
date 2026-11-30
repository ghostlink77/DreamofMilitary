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
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DreamOfMilitary.EditorTools
{
    public static class LanguageSelectorInstaller
    {
        private const string PrefabPath = "Assets/03.Prefabs/UI/LanguageSelector.prefab";
        private const string SettingsPath = "Assets/03.Prefabs/UI/SettingsMenu.prefab";
        private const string CatalogPath = "Assets/04.Datas/Localization/ImageTextCatalog.asset";
        private static readonly string[] Codes = { "ko", "en", "ja", "zh" };
        private static readonly string[] Names = { "한국어", "English", "日本語", "简体中文" };
        private static readonly Color Accent = new Color(.13f, .29f, .84f);

        public static string Install()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode before installing UI.");
            foreach (var s in Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt))
                if (s.isDirty) throw new InvalidOperationException("Preserve unsaved scene: " + s.path);
            var catalog = AssetDatabase.LoadAssetAtPath<ImageTextCatalog>(CatalogPath);
            AddHeadingTranslations(catalog);
            EnsureGlyphs(catalog);
            var root = BuildPrefab(catalog);
            try { PrefabUtility.SaveAsPrefabAsset(root, PrefabPath); }
            finally { Object.DestroyImmediate(root); }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);

            var settings = PrefabUtility.LoadPrefabContents(SettingsPath);
            try
            {
                var parent = settings.transform.Find("Setting_BlackBack/SettingsWindow");
                var existing = parent.Find("LanguageSelector");
                if (existing != null) Object.DestroyImmediate(existing.gameObject);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                instance.name = "LanguageSelector";
                var rect = (RectTransform)instance.transform;
                Place(rect, Vector2.one, new Vector2(-196f, -30f), new Vector2(88f, 88f));
                rect.pivot = Vector2.one;
                PrefabUtility.SaveAsPrefabAsset(settings, SettingsPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(settings); }

            var original = SceneManager.GetActiveScene();
            var scene = SceneManager.GetSceneByPath("Assets/01.Scenes/Title.unity");
            var opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene("Assets/01.Scenes/Title.unity", OpenSceneMode.Additive);
            try
            {
                var canvas = scene.GetRootGameObjects().First(g => g.name == "Title_Canvas");
                var parent = canvas.transform.Find("Title_Back");
                var existing = parent.Find("LanguageSelector");
                if (existing != null) Object.DestroyImmediate(existing.gameObject);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                instance.name = "LanguageSelector";
                Place((RectTransform)instance.transform, Vector2.one, new Vector2(-72f, -72f), new Vector2(88f, 88f));
                EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
                if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
            }
            AssetDatabase.SaveAssets();
            return "Installed language selectors in Title and inside shared SettingsMenu.";
        }

        private static GameObject BuildPrefab(ImageTextCatalog catalog)
        {
            var root = new GameObject("LanguageSelector", typeof(RectTransform));
            root.layer = 5;
            ((RectTransform)root.transform).sizeDelta = new Vector2(88f, 88f);
            var selector = root.AddComponent<LanguageSelector>();
            var triggerRect = Rect("GlobeButton", root.transform);
            Stretch(triggerRect);
            var triggerImage = triggerRect.gameObject.AddComponent<Image>();
            triggerImage.sprite = AssetDatabase.LoadAllAssetsAtPath("Assets/05.Sprites/Lobby/Setting_Question.png").OfType<Sprite>().First();
            triggerImage.preserveAspect = true;
            var trigger = triggerRect.gameObject.AddComponent<Button>(); trigger.targetGraphic = triggerImage;
            var colors = trigger.colors; colors.highlightedColor = new Color(.78f, .86f, 1f); colors.selectedColor = colors.highlightedColor; colors.pressedColor = new Color(.57f, .7f, .96f); trigger.colors = colors;
            var glyph = Rect("Globe", triggerRect);
            glyph.anchorMin = new Vector2(.21f, .21f); glyph.anchorMax = new Vector2(.79f, .79f); glyph.offsetMin = glyph.offsetMax = Vector2.zero;
            var graphic = glyph.gameObject.AddComponent<LanguageMenuGlyph>(); graphic.color = Color.white; graphic.raycastTarget = false;

            var popup = Rect("LanguagePopup", root.transform); Stretch(popup);
            var backdropImage = popup.gameObject.AddComponent<Image>(); backdropImage.color = new Color(0f, 0f, 0f, .12f);
            var backdrop = popup.gameObject.AddComponent<Button>(); backdrop.targetGraphic = backdropImage; backdrop.transition = Selectable.Transition.None;
            backdrop.navigation = new Navigation { mode = Navigation.Mode.None };

            var card = Rect("LanguageOptions", popup); card.sizeDelta = new Vector2(336f, 324f);
            var shadow = Rect("Shadow", card); Stretch(shadow); shadow.anchoredPosition = new Vector2(6f, -6f);
            var shadowImage = shadow.gameObject.AddComponent<Image>(); shadowImage.color = new Color(0f, 0f, 0f, .45f); shadowImage.raycastTarget = false;
            var paper = Rect("Paper", card); Stretch(paper); var paperImage = paper.gameObject.AddComponent<Image>(); paperImage.color = Color.white;
            var inside = paper.gameObject.AddComponent<Button>(); inside.targetGraphic = paperImage; inside.transition = Selectable.Transition.None;
            inside.navigation = new Navigation { mode = Navigation.Mode.None };
            var outline = paper.gameObject.AddComponent<Outline>(); outline.effectColor = Color.black; outline.effectDistance = new Vector2(3f, -3f); outline.useGraphicAlpha = false;
            var titleRect = Rect("Heading", card); Place(titleRect, new Vector2(.5f, 1f), new Vector2(0f, -35f), new Vector2(292f, 42f));
            var heading = Text(titleRect, catalog.GetFontForLanguage("ko"), "언어", 28f); heading.fontStyle = FontStyles.Bold;
            var rule = Rect("Divider", card); Place(rule, new Vector2(.5f, 1f), new Vector2(0f, -65f), new Vector2(292f, 2f));
            var line = rule.gameObject.AddComponent<Image>(); line.color = Color.black; line.raycastTarget = false;
            var options = new LanguageSelector.Option[4];
            for (var i = 0; i < 4; i++)
            {
                var row = Rect("Option_" + Codes[i], card); Place(row, new Vector2(.5f, 1f), new Vector2(0f, -103f - i * 56f), new Vector2(300f, 50f));
                var background = row.gameObject.AddComponent<Image>(); background.color = Color.white;
                var button = row.gameObject.AddComponent<Button>(); button.targetGraphic = background;
                var rowColors = button.colors; rowColors.highlightedColor = new Color(.9f, .94f, 1f); rowColors.selectedColor = rowColors.highlightedColor; rowColors.pressedColor = new Color(.74f, .84f, 1f); button.colors = rowColors;
                var labelRect = Rect("Name", row); labelRect.anchorMin = Vector2.zero; labelRect.anchorMax = Vector2.one; labelRect.offsetMin = new Vector2(20f, 0f); labelRect.offsetMax = new Vector2(-54f, 0f);
                var label = Text(labelRect, catalog.GetFontForLanguage(Codes[i]), Names[i], 25f); label.alignment = TextAlignmentOptions.MidlineLeft;
                var markRect = Rect("Selected", row); Place(markRect, new Vector2(1f, .5f), new Vector2(-27f, 0f), new Vector2(24f, 24f));
                var mark = markRect.gameObject.AddComponent<LanguageMenuGlyph>(); mark.SetShape(LanguageMenuGlyph.Shape.Check); mark.color = Accent; mark.raycastTarget = false;
                options[i] = new LanguageSelector.Option { code = Codes[i], button = button, label = label, selectedMark = markRect.gameObject, background = background };
            }
            for (var i = 0; i < options.Length; i++)
                options[i].button.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = options[(i + 3) % 4].button, selectOnDown = options[(i + 1) % 4].button, selectOnLeft = options[i].button, selectOnRight = options[i].button };
            selector.Configure(catalog, trigger, popup, card, heading, backdrop, options);
            popup.gameObject.SetActive(false);
            return root;
        }

        private static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.layer = 5;
            go.transform.SetParent(parent, false); return (RectTransform)go.transform;
        }
        private static void Stretch(RectTransform rect) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        { rect.anchorMin = rect.anchorMax = anchor; rect.pivot = new Vector2(.5f, .5f); rect.anchoredPosition = position; rect.sizeDelta = size; }
        private static TextMeshProUGUI Text(RectTransform rect, TMP_FontAsset font, string value, float size)
        {
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>(); label.font = font; label.text = value; label.fontSize = size;
            label.color = Color.black; label.alignment = TextAlignmentOptions.Center; label.raycastTarget = false;
            label.enableAutoSizing = true; label.fontSizeMin = size * .65f; label.fontSizeMax = size;
            label.textWrappingMode = TextWrappingModes.NoWrap; label.overflowMode = TextOverflowModes.Truncate;
            return label;
        }

        private static void AddHeadingTranslations(ImageTextCatalog catalog)
        {
            var serialized = new SerializedObject(catalog); var translations = serialized.FindProperty("translations");
            var headings = new[] { "언어", "Language", "言語", "语言" };
            for (var i = 0; i < Codes.Length; i++)
            {
                SerializedProperty entry = null;
                for (var j = 0; j < translations.arraySize; j++)
                {
                    var candidate = translations.GetArrayElementAtIndex(j);
                    if (candidate.FindPropertyRelative("key").stringValue == "language.heading" && candidate.FindPropertyRelative("language").stringValue == Codes[i]) { entry = candidate; break; }
                }
                if (entry == null) { translations.arraySize++; entry = translations.GetArrayElementAtIndex(translations.arraySize - 1); }
                entry.FindPropertyRelative("key").stringValue = "language.heading"; entry.FindPropertyRelative("language").stringValue = Codes[i]; entry.FindPropertyRelative("value").stringValue = headings[i];
            }
            serialized.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(catalog);
        }

        private static void EnsureGlyphs(ImageTextCatalog catalog)
        {
            var headings = new[] { "언어", "Language", "言語", "语言" };
            for (var i = 0; i < Codes.Length; i++)
            {
                var font = catalog.GetFontForLanguage(Codes[i]);
                var required = new string((Names[i] + headings[i]).Distinct().Where(c => !font.HasCharacter(c)).ToArray());
                if (required.Length > 0 && !font.TryAddCharacters(required, out string missing)) throw new InvalidOperationException("Missing language-menu glyphs: " + missing);
                EditorUtility.SetDirty(font);
            }
        }

        public static string RenderPreview(bool settings, bool expanded, string output, string language = "ko")
        {
            var preview = EditorSceneManager.NewPreviewScene();
            var originalLanguage = ImageTextLocalization.Language;
            GameObject source = null, clone = null, cameraObject = null;
            var originalScene = SceneManager.GetActiveScene();
            var openedTitle = false;
            RenderTexture render = null;
            var previous = RenderTexture.active;
            try
            {
                ImageTextLocalization.SetLanguage(language);
                if (settings) source = PrefabUtility.LoadPrefabContents(SettingsPath);
                else
                {
                    var title = SceneManager.GetSceneByPath("Assets/01.Scenes/Title.unity");
                    openedTitle = !title.IsValid() || !title.isLoaded;
                    if (openedTitle) title = EditorSceneManager.OpenScene("Assets/01.Scenes/Title.unity", OpenSceneMode.Additive);
                    source = title.GetRootGameObjects().First(g => g.name == "Title_Canvas");
                }
                clone = Object.Instantiate(source); SceneManager.MoveGameObjectToScene(clone, preview);
                foreach (var artwork in clone.GetComponentsInChildren<LocalizedTitleArtwork>(true)) artwork.Refresh();
                foreach (var label in clone.GetComponentsInChildren<LocalizedImageLabel>(true)) label.Refresh();
                foreach (var label in clone.GetComponentsInChildren<LocalizedGameText>(true)) label.Refresh();
                cameraObject = new GameObject("Language UI Preview Camera", typeof(Camera)); SceneManager.MoveGameObjectToScene(cameraObject, preview);
                var camera = cameraObject.GetComponent<Camera>(); camera.scene = preview; camera.overrideSceneCullingMask = EditorSceneManager.GetSceneCullingMask(preview);
                camera.transform.position = new Vector3(0f, 0f, -10f); camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.16f, .18f, .22f);
                camera.orthographic = true; camera.orthographicSize = 5f;
                render = new RenderTexture(1280, 720, 24); camera.targetTexture = render;
                var canvas = clone.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 10f;
                if (settings) clone.transform.Find("Setting_BlackBack").gameObject.SetActive(true);
                var selector = clone.GetComponentInChildren<LanguageSelector>(true);
                if (expanded) selector.Open();
                Canvas.ForceUpdateCanvases();
                foreach (var label in clone.GetComponentsInChildren<TextMeshProUGUI>(true)) if (label.gameObject.activeInHierarchy) label.ForceMeshUpdate(true, true);
                Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = render;
                var png = new Texture2D(1280, 720, TextureFormat.RGB24, false); png.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); png.Apply();
                Directory.CreateDirectory(Path.GetDirectoryName(output)); File.WriteAllBytes(output, png.EncodeToPNG()); Object.DestroyImmediate(png);
                return output;
            }
            finally
            {
                RenderTexture.active = previous; ImageTextLocalization.SetLanguage(originalLanguage);
                if (clone != null) Object.DestroyImmediate(clone);
                if (cameraObject != null) Object.DestroyImmediate(cameraObject);
                if (render != null) { render.Release(); Object.DestroyImmediate(render); }
                if (source != null)
                {
                    if (settings) PrefabUtility.UnloadPrefabContents(source);
                    else if (openedTitle) EditorSceneManager.CloseScene(source.scene, true);
                }
                EditorSceneManager.ClosePreviewScene(preview);
                if (originalScene.IsValid() && originalScene.isLoaded) SceneManager.SetActiveScene(originalScene);
            }
        }
    }
}
#endif
