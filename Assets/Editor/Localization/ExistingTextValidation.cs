#if UNITY_EDITOR
using System;
using System.Collections.Generic;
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
    public static class ExistingTextValidation
    {
        private static string Style(Component component)
        {
            if (component is TMP_Text t) return Newtonsoft.Json.JsonConvert.SerializeObject(new { font=t.font.GetInstanceID(), material=t.fontSharedMaterial.GetInstanceID(), t.fontStyle,t.fontWeight,t.fontSize,t.enableAutoSizing,t.fontSizeMin,t.fontSizeMax,t.characterSpacing,t.wordSpacing,t.lineSpacing,t.paragraphSpacing,margin=new[]{t.margin.x,t.margin.y,t.margin.z,t.margin.w},color=new[]{t.color.r,t.color.g,t.color.b,t.color.a},t.alignment,t.textWrappingMode,t.overflowMode });
            var l=(Text)component; return Newtonsoft.Json.JsonConvert.SerializeObject(new {font=l.font.GetInstanceID(), l.fontStyle,l.fontSize,l.resizeTextForBestFit,l.resizeTextMinSize,l.resizeTextMaxSize,color=new[]{l.color.r,l.color.g,l.color.b,l.color.a},l.alignment,l.lineSpacing,l.horizontalOverflow,l.verticalOverflow});
        }
        public static object ValidateAll()
        {
            var catalog=AssetDatabase.LoadAssetAtPath<GameTextCatalog>(ExistingTextMigration.CatalogPath);
            var problems=new List<string>(); var checks=0;var labels=0;var glyphChecks=0;
            foreach(var entry in catalog.Entries) foreach(var lang in new[]{"en","ja","zh"})
            {
                var value=catalog.Resolve(entry.korean,lang);var font=catalog.FontFor(lang).tmp;
                foreach(var c in value.Where(c=>!char.IsControl(c)&&!char.IsWhiteSpace(c))) {if(!font.HasCharacter(c))problems.Add(lang+" missing "+c);glyphChecks++;}
                if(value==entry.korean && value.Any(c=>c>='가'&&c<='힣'))problems.Add(lang+" untranslated "+entry.korean);
            }
            var old=ImageTextLocalization.Language;var preview=EditorSceneManager.NewPreviewScene();
            Action<GameObject,string> validate=(root,path)=>
            {
                foreach(var binding in root.GetComponentsInChildren<LocalizedGameText>(true))
                {
                    var original=(Component)binding.GetComponent<TMP_Text>()??binding.GetComponent<Text>();
                    var test=new GameObject("Text regression",typeof(RectTransform),typeof(CanvasRenderer));SceneManager.MoveGameObjectToScene(test,preview);
                    try
                    {
                        Component probe;
                        if(original is TMP_Text source)
                        {
                            var t=test.AddComponent<TextMeshProUGUI>();t.font=source.font;t.fontSharedMaterial=source.fontSharedMaterial;t.fontStyle=source.fontStyle;t.fontWeight=source.fontWeight;t.fontSize=source.fontSize;t.enableAutoSizing=source.enableAutoSizing;t.fontSizeMin=source.fontSizeMin;t.fontSizeMax=source.fontSizeMax;t.characterSpacing=source.characterSpacing;t.wordSpacing=source.wordSpacing;t.lineSpacing=source.lineSpacing;t.paragraphSpacing=source.paragraphSpacing;t.margin=source.margin;t.color=source.color;t.alignment=source.alignment;t.textWrappingMode=source.textWrappingMode;t.overflowMode=source.overflowMode;t.text=binding.Korean;probe=t;
                        }
                        else
                        {
                            var legacySource=(Text)original;var t=test.AddComponent<Text>();t.font=legacySource.font;t.fontStyle=legacySource.fontStyle;t.fontSize=legacySource.fontSize;t.resizeTextForBestFit=legacySource.resizeTextForBestFit;t.resizeTextMinSize=legacySource.resizeTextMinSize;t.resizeTextMaxSize=legacySource.resizeTextMaxSize;t.color=legacySource.color;t.alignment=legacySource.alignment;t.lineSpacing=legacySource.lineSpacing;t.horizontalOverflow=legacySource.horizontalOverflow;t.verticalOverflow=legacySource.verticalOverflow;t.text=binding.Korean;probe=t;
                        }
                        var localized=test.AddComponent<LocalizedGameText>();localized.CaptureOriginal();var before=Style(probe);
                        foreach(var language in new[]{"ko","en","ja","zh","ko","en","ko"})
                        {
                            ImageTextLocalization.SetLanguage(language);localized.Refresh();
                            var text=probe is TMP_Text a?a.text:((Text)probe).text;
                            if(text!=catalog.Resolve(binding.Korean,language))problems.Add(path+" translation mismatch: "+binding.Korean);
                            if(language=="ko"&&before!=Style(probe))problems.Add(path+" Korean style changed: "+binding.Korean);
                            if(language!="ko"&&text==binding.Korean&&text.Any(c=>c>='가'&&c<='힣'))problems.Add(path+" missing translation: "+binding.Korean);
                            checks++;
                        }
                        labels++;
                    }
                    finally{Object.DestroyImmediate(test);}
                }
            };
            try
            {
                foreach(var path in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/03.Prefabs"}).Select(AssetDatabase.GUIDToAssetPath))validate(AssetDatabase.LoadAssetAtPath<GameObject>(path),path);
                foreach(var path in EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path))
                {
                    var scene=SceneManager.GetSceneByPath(path);var opened=!scene.IsValid()||!scene.isLoaded;if(opened)scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
                    try{foreach(var root in scene.GetRootGameObjects())validate(root,path);}finally{if(opened)EditorSceneManager.CloseScene(scene,true);}
                }
            }
            finally{ImageTextLocalization.SetLanguage(old);EditorSceneManager.ClosePreviewScene(preview);}
            return new{labels,checks,glyphChecks,problems=problems.Distinct().ToArray()};
        }
        public static string RenderCommand(string language,string output)
        {
            var sourceScene=SceneManager.GetSceneByPath("Assets/01.Scenes/Minigame.unity");var opened=!sourceScene.IsValid()||!sourceScene.isLoaded;if(opened)sourceScene=EditorSceneManager.OpenScene("Assets/01.Scenes/Minigame.unity",OpenSceneMode.Additive);
            var source=sourceScene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<TMP_Text>(true)).First(t=>t.name=="ToDo_Text");
            var scene=EditorSceneManager.NewPreviewScene();var old=ImageTextLocalization.Language;GameObject root=null;RenderTexture rt=null;var previous=RenderTexture.active;
            try
            {
                root=new GameObject("Typography Preview");SceneManager.MoveGameObjectToScene(root,scene);
                var go=new GameObject("Camera",typeof(Camera));go.transform.SetParent(root.transform,false);var camera=go.GetComponent<Camera>();camera.scene=scene;camera.overrideSceneCullingMask=EditorSceneManager.GetSceneCullingMask(scene);camera.orthographic=true;camera.orthographicSize=180;camera.transform.position=new Vector3(0,0,-10);camera.backgroundColor=new Color(.12f,.13f,.16f);camera.clearFlags=CameraClearFlags.SolidColor;
                var canvasObject=new GameObject("Canvas",typeof(RectTransform),typeof(Canvas));canvasObject.transform.SetParent(root.transform,false);var canvas=canvasObject.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=camera;((RectTransform)canvas.transform).sizeDelta=new Vector2(1280,360);
                var labelObject=new GameObject("Original command TMP",typeof(RectTransform),typeof(CanvasRenderer),typeof(TextMeshProUGUI));labelObject.transform.SetParent(canvas.transform,false);var label=labelObject.GetComponent<TextMeshProUGUI>();label.rectTransform.sizeDelta=new Vector2(1200,220);label.font=source.font;label.fontSharedMaterial=source.fontSharedMaterial;label.fontStyle=source.fontStyle;label.fontWeight=source.fontWeight;label.fontSize=source.fontSize;label.alignment=TextAlignmentOptions.Center;label.color=source.color;label.text="개수를 채워라!";var binding=labelObject.AddComponent<LocalizedGameText>();binding.CaptureOriginal();ImageTextLocalization.SetLanguage(language);binding.Refresh();
                rt=new RenderTexture(1280,360,24);camera.targetTexture=rt;camera.aspect=1280f/360f;Canvas.ForceUpdateCanvases();label.ForceMeshUpdate(true,true);Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;var shot=new Texture2D(1280,360,TextureFormat.RGB24,false);shot.ReadPixels(new Rect(0,0,1280,360),0,0);shot.Apply();Directory.CreateDirectory(Path.GetDirectoryName(output));File.WriteAllBytes(output,shot.EncodeToPNG());Object.DestroyImmediate(shot);return output;
            }
            finally{RenderTexture.active=previous;ImageTextLocalization.SetLanguage(old);if(root!=null)Object.DestroyImmediate(root);if(rt!=null){rt.Release();Object.DestroyImmediate(rt);}EditorSceneManager.ClosePreviewScene(scene);if(opened)EditorSceneManager.CloseScene(sourceScene,true);}
        }
    }
}
#endif
