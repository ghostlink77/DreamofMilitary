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
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace DreamOfMilitary.EditorTools
{
    public static class ImageTextMigration
    {
        private const string CatalogPath = "Assets/04.Datas/Localization/ImageTextCatalog.asset";
        private const string FontFolder = "Assets/06.Fonts/Localization";

        [Serializable] public sealed class Box
        {
            public int x, y, w, h;
            public string sourcePath;
            public float sourceOffsetX;
            public float[] sourceBox, targetBox;
        }
        [Serializable] public sealed class LabelInput
        {
            public string key, korean;
            public float x, y, w, h, fontSize, rotation, outline;
            public float[] color;
        }
        [Serializable] public sealed class ImageInput
        {
            public int id, width, height;
            public string path, cleaned;
            public LabelInput[] labels;
            public Box[] patches;
        }
        [Serializable] public sealed class Input
        {
            public ImageInput[] images;
            public ImageTextCatalog.Translation[] translations;
        }

        public static string Apply(string manifestPath, string backupRoot, string stagedFonts)
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode before migration.");
            foreach (var s in Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt))
                if (s.isDirty) throw new InvalidOperationException("Unsaved scene must be preserved before migration: " + s.path);
            var data = JsonUtility.FromJson<Input>(File.ReadAllText(manifestPath));
            foreach (var item in data.images) CleanTexture(item, backupRoot);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            Directory.CreateDirectory(FontFolder);
            foreach (var name in new[] { "NotoSansJP-Bold.ttf", "NotoSansSC-Bold.ttf", "OFL-NotoSansJP.txt", "OFL-NotoSansSC.txt" })
                File.Copy(Path.Combine(stagedFonts, name), FontFolder + "/" + name, true);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var korean = CreateFont("ImageText-Korean", "Assets/06.Fonts/NotoSansKR-Bold.ttf", data.translations.Where(t => t.language == "ko" || t.language == "en").Select(t => t.value));
            var japanese = CreateFont("ImageText-Japanese", FontFolder + "/NotoSansJP-Bold.ttf", data.translations.Where(t => t.language == "ja").Select(t => t.value));
            var chinese = CreateFont("ImageText-Chinese", FontFolder + "/NotoSansSC-Bold.ttf", data.translations.Where(t => t.language == "zh").Select(t => t.value));
            var languageFonts = new[] {
                new ImageTextCatalog.LanguageFont {language="ko",font=korean,outlinedMaterial=CreateOutline(korean)},
                new ImageTextCatalog.LanguageFont {language="en",font=korean,outlinedMaterial=CreateOutline(korean)},
                new ImageTextCatalog.LanguageFont {language="ja",font=japanese,outlinedMaterial=CreateOutline(japanese)},
                new ImageTextCatalog.LanguageFont {language="zh",font=chinese,outlinedMaterial=CreateOutline(chinese)}
            };
            Directory.CreateDirectory(Path.GetDirectoryName(CatalogPath));
            var catalog = AssetDatabase.LoadAssetAtPath<ImageTextCatalog>(CatalogPath);
            if (catalog == null) { catalog = ScriptableObject.CreateInstance<ImageTextCatalog>(); AssetDatabase.CreateAsset(catalog, CatalogPath); }
            var entries = data.images.Select(item => new ImageTextCatalog.ImageEntry {
                sprite=AssetDatabase.LoadAllAssetsAtPath(item.path).OfType<Sprite>().First(),
                textureSize=new Vector2(item.width,item.height),
                labels=item.labels.Select(label => new ImageTextCatalog.Label {
                    key=label.key,korean=label.korean,pixels=new Rect(label.x,label.y,label.w,label.h),
                    fontSize=label.fontSize,rotation=label.rotation,outline=label.outline,
                    color=new Color(label.color[0],label.color[1],label.color[2],label.color[3])
                }).ToArray()
            }).ToArray();
            catalog.Configure(korean, entries, data.translations, languageFonts);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();

            foreach (var path in new[]{"Assets/03.Prefabs/MinigGames/ChkCount_Canvas.prefab","Assets/03.Prefabs/MinigGames/MOPP_Canvas.prefab"})
            {
                var root=PrefabUtility.LoadPrefabContents(path);
                try { ApplyToHierarchy(root,catalog); PrefabUtility.SaveAsPrefabAsset(root,path); }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            var originalScene = SceneManager.GetActiveScene();
            foreach (var path in new[]{"Assets/01.Scenes/Title.unity","Assets/01.Scenes/Lobby.unity","Assets/01.Scenes/Ending.unity"})
            {
                var scene=SceneManager.GetSceneByPath(path);
                var opened=!scene.IsValid() || !scene.isLoaded;
                if(opened) scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
                foreach(var root in scene.GetRootGameObjects()) ApplyToHierarchy(root,catalog);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                if(opened) EditorSceneManager.CloseScene(scene,true);
            }
            if(originalScene.IsValid() && originalScene.isLoaded) SceneManager.SetActiveScene(originalScene);
            AssetDatabase.SaveAssets();
            return $"Migrated {entries.Length} textures / {entries.Sum(e=>e.labels.Length)} TMP placements / {data.translations.Length} translations.";
        }

        private static void CleanTexture(ImageInput item,string backupRoot)
        {
            var original=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
            var sources=new Dictionary<string,Texture2D>();
            var pixels=new Dictionary<string,Color32[]>();
            try
            {
                original.LoadImage(File.ReadAllBytes(Path.Combine(backupRoot,item.path)));
                if(original.width!=item.width || original.height!=item.height) throw new InvalidOperationException("Unexpected source size: "+item.path);
                var before=original.GetPixels32();
                foreach(var box in item.patches)
                {
                    var sourcePath=string.IsNullOrEmpty(box.sourcePath)?item.cleaned:box.sourcePath;
                    if(!sources.TryGetValue(sourcePath,out var source))
                    {
                        source=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
                        source.LoadImage(File.ReadAllBytes(sourcePath));sources[sourcePath]=source;pixels[sourcePath]=source.GetPixels32();
                    }
                    var sourcePixels=pixels[sourcePath];
                    for(var top=Math.Max(0,box.y);top<Math.Min(item.height,box.y+box.h);top++)
                        for(var x=Math.Max(0,box.x);x<Math.Min(item.width,box.x+box.w);x++)
                        {
                            var index=(item.height-1-top)*item.width+x;
                            float sx,sy;
                            if(box.sourceBox!=null && box.sourceBox.Length==4)
                            {
                                sx=box.sourceBox[0]+(x+.5f-box.targetBox[0])*box.sourceBox[2]/box.targetBox[2]-.5f;
                                sy=box.sourceBox[1]+(top+.5f-box.targetBox[1])*box.sourceBox[3]/box.targetBox[3]-.5f;
                            }
                            else
                            {
                                sx=(x+box.sourceOffsetX+.5f)*source.width/item.width-.5f;
                                sy=(top+.5f)*source.height/item.height-.5f;
                            }
                            var value=Sample(sourcePixels,source.width,source.height,sx,sy);value.a=before[index].a;before[index]=value;
                        }
                }
                original.SetPixels32(before);original.Apply();
                File.WriteAllBytes(item.path,original.EncodeToPNG());
            }
            finally { Object.DestroyImmediate(original);foreach(var texture in sources.Values)Object.DestroyImmediate(texture); }
        }

        private static Color32 Sample(Color32[] pixels,int width,int height,float x,float top)
        {
            x=Mathf.Clamp(x,0,width-1);top=Mathf.Clamp(top,0,height-1);
            var x0=(int)x;var y0=(int)top;var x1=Math.Min(width-1,x0+1);var y1=Math.Min(height-1,y0+1);
            var a=(Color)pixels[(height-1-y0)*width+x0];var b=(Color)pixels[(height-1-y0)*width+x1];
            var c=(Color)pixels[(height-1-y1)*width+x0];var d=(Color)pixels[(height-1-y1)*width+x1];
            return Color.Lerp(Color.Lerp(a,b,x-x0),Color.Lerp(c,d,x-x0),top-y0);
        }

        private static TMP_FontAsset CreateFont(string name,string source,IEnumerable<string> texts)
        {
            var path=FontFolder+"/"+name+".asset";
            var font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if(font==null)
            {
                font=TMP_FontAsset.CreateFontAsset(AssetDatabase.LoadAssetAtPath<Font>(source),72,9,GlyphRenderMode.SDFAA,2048,2048,AtlasPopulationMode.Dynamic,true);
                font.name=name;AssetDatabase.CreateAsset(font,path);
                AssetDatabase.AddObjectToAsset(font.material,font);
                foreach(var texture in font.atlasTextures) if(texture!=null && !AssetDatabase.Contains(texture))AssetDatabase.AddObjectToAsset(texture,font);
            }
            var chars=new string(string.Concat(texts).Where(c=>!char.IsControl(c)).Concat(Enumerable.Range(32,95).Select(i=>(char)i)).Distinct().ToArray());
            var required=new string(chars.Where(c=>!font.HasCharacter(c)).ToArray());
            if(required.Length>0 && !font.TryAddCharacters(required,out string missing)) throw new InvalidOperationException("Missing glyphs in "+name+": "+missing);
            EditorUtility.SetDirty(font);
            return font;
        }

        private static Material CreateOutline(TMP_FontAsset font)
        {
            var path=FontFolder+"/"+font.name+"-Outline.mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(material!=null)return material;
            material=new Material(font.material){name=font.name+"-Outline"};
            material.SetFloat(ShaderUtilities.ID_OutlineWidth,.18f);
            material.SetColor(ShaderUtilities.ID_OutlineColor,Color.black);
            material.EnableKeyword(ShaderUtilities.Keyword_Outline);
            AssetDatabase.CreateAsset(material,path);
            return material;
        }

        private static void ApplyToHierarchy(GameObject root,ImageTextCatalog catalog)
        {
            foreach(var image in root.GetComponentsInChildren<Image>(true))
                if(catalog.Find(image.sprite)!=null) Bind(image,catalog);
            foreach(var menu in root.GetComponentsInChildren<TrainingMenu>(true))
            {
                var serialized=new SerializedObject(menu);
                Bind((Image)serialized.FindProperty("preview").objectReferenceValue,catalog);
                var card=(Button)serialized.FindProperty("cardTemplate").objectReferenceValue;
                Bind(card.transform.Find("Preview").GetComponent<Image>(),catalog);
            }
        }

        private static void Bind(Image image,ImageTextCatalog catalog)
        {
            var component=image.GetComponent<LocalizedImageText>();
            if(component==null)component=image.gameObject.AddComponent<LocalizedImageText>();
            component.Configure(catalog);EditorUtility.SetDirty(component);
        }

        public static string RenderComparisons(string manifestPath,string backupRoot,string output,int skip=0,int take=24)
        {
            Directory.CreateDirectory(output);
            var data=JsonUtility.FromJson<Input>(File.ReadAllText(manifestPath));
            var catalog=AssetDatabase.LoadAssetAtPath<ImageTextCatalog>(CatalogPath);
            var previousLanguage=ImageTextLocalization.Language;
            var scene=EditorSceneManager.NewPreviewScene();
            var count=0;
            try
            {
                foreach(var item in data.images.Skip(skip).Take(take))
                {
                    var entry=catalog.Images.First(e=>AssetDatabase.GetAssetPath(e.sprite)==item.path);
                    RenderOne(scene,item,File.ReadAllBytes(Path.Combine(backupRoot,item.path)),null,catalog,"ko",output+"/"+item.id+"-before.png");count++;
                    RenderOne(scene,item,File.ReadAllBytes(item.path),null,catalog,"ko",output+"/"+item.id+"-clean.png");count++;
                    foreach(var language in new[]{"ko","en","ja","zh"})
                    { RenderOne(scene,item,File.ReadAllBytes(item.path),entry,catalog,language,output+"/"+item.id+"-"+language+".png");count++; }
                }
            }
            finally { ImageTextLocalization.SetLanguage(previousLanguage);EditorSceneManager.ClosePreviewScene(scene); }
            return "Rendered "+count+" comparison images using Unity Canvas and TextMeshPro.";
        }

        private static void RenderOne(Scene scene,ImageInput item,byte[] png,ImageTextCatalog.ImageEntry entry,ImageTextCatalog source,string language,string path)
        {
            var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);texture.LoadImage(png);
            var sprite=Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),100);
            var root=new GameObject("Localization Comparison");SceneManager.MoveGameObjectToScene(root,scene);
            var tempCatalog=ScriptableObject.CreateInstance<ImageTextCatalog>();
            RenderTexture rt=null;
            var previous=RenderTexture.active;
            try
            {
                var cameraObject=new GameObject("Camera",typeof(Camera));cameraObject.transform.SetParent(root.transform,false);
                var camera=cameraObject.GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=item.height*.5f;camera.transform.position=new Vector3(0,0,-10);
                camera.scene=scene;camera.overrideSceneCullingMask=EditorSceneManager.GetSceneCullingMask(scene);
                camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.78f,.8f,.83f);camera.cullingMask=1<<31;camera.nearClipPlane=.1f;camera.farClipPlane=100;
                var canvasObject=new GameObject("Canvas",typeof(RectTransform),typeof(Canvas));canvasObject.transform.SetParent(root.transform,false);
                var canvas=canvasObject.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=camera;
                ((RectTransform)canvas.transform).sizeDelta=new Vector2(item.width,item.height);
                var imageObject=new GameObject("Artwork",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));imageObject.transform.SetParent(canvas.transform,false);
                var image=imageObject.GetComponent<Image>();image.sprite=sprite;image.raycastTarget=false;image.rectTransform.sizeDelta=new Vector2(item.width,item.height);
                if(entry!=null)
                {
                    // Copy serialized font/translation data, replacing only the sprite to render the whole texture canvas.
                    EditorUtility.CopySerialized(source,tempCatalog);
                    var serialized=new SerializedObject(tempCatalog);var array=serialized.FindProperty("images");array.arraySize=1;serialized.ApplyModifiedPropertiesWithoutUndo();
                    var single=new ImageTextCatalog.ImageEntry {sprite=sprite,textureSize=entry.textureSize,labels=entry.labels};
                    var fonts=GetPrivate<ImageTextCatalog.LanguageFont[]>(source,"languageFonts");
                    var translations=GetPrivate<ImageTextCatalog.Translation[]>(source,"translations");
                    tempCatalog.Configure(GetPrivate<TMP_FontAsset>(source,"defaultFont"),new[]{single},translations,fonts);
                    ImageTextLocalization.SetLanguage(language);
                    imageObject.AddComponent<LocalizedImageText>().Configure(tempCatalog);
                }
                foreach(var t in root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=31;
                var scale=Math.Min(1f,1280f/Math.Max(item.width,item.height));
                var w=Mathf.RoundToInt(item.width*scale);var h=Mathf.RoundToInt(item.height*scale);
                rt=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32);camera.targetTexture=rt;camera.aspect=(float)w/h;
                Canvas.ForceUpdateCanvases();
                foreach(var label in root.GetComponentsInChildren<TextMeshProUGUI>()) label.ForceMeshUpdate(true,true);
                Canvas.ForceUpdateCanvases();camera.Render();
                RenderTexture.active=rt;
                var shot=new Texture2D(w,h,TextureFormat.RGB24,false);shot.ReadPixels(new Rect(0,0,w,h),0,0);shot.Apply();
                File.WriteAllBytes(path,shot.EncodeToPNG());Object.DestroyImmediate(shot);
            }
            finally
            {
                RenderTexture.active=previous;Object.DestroyImmediate(root);Object.DestroyImmediate(sprite);Object.DestroyImmediate(texture);Object.DestroyImmediate(tempCatalog);
                if(rt!=null){rt.Release();Object.DestroyImmediate(rt);}
            }
        }

        private static T GetPrivate<T>(ImageTextCatalog catalog,string field) => (T)typeof(ImageTextCatalog).GetField(field,System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(catalog);

        public static string ValidateCatalog()
        {
            var catalog=AssetDatabase.LoadAssetAtPath<ImageTextCatalog>(CatalogPath);
            var previous=ImageTextLocalization.Language;
            var count=0;var problems=new List<string>();
            try
            {
                foreach(var language in new[]{"ko","en","ja","zh"})
                {
                    ImageTextLocalization.SetLanguage(language);
                    var font=catalog.GetFont();
                    foreach(var image in catalog.Images)
                    {
                        if(image.sprite==null)problems.Add("Missing sprite");
                        foreach(var label in image.labels)
                        {
                            var text=catalog.Resolve(label.key,label.korean);
                            foreach(var character in text.Where(c=>!char.IsControl(c)))
                                if(!font.HasCharacter(character))problems.Add(language+" missing glyph "+character+" in "+label.key);
                            count++;
                        }
                    }
                }
            }
            finally { ImageTextLocalization.SetLanguage(previous); }
            if(problems.Count>0)throw new InvalidOperationException(string.Join("; ",problems.Distinct()));
            return $"Validated {catalog.Images.Count} sprite references, {count} language/placement combinations, and all required font glyphs.";
        }

        [MenuItem("Tools/Localization/Image Text/Korean")] private static void Korean()=>Preview("ko");
        [MenuItem("Tools/Localization/Image Text/English")] private static void English()=>Preview("en");
        [MenuItem("Tools/Localization/Image Text/Japanese")] private static void Japanese()=>Preview("ja");
        [MenuItem("Tools/Localization/Image Text/Chinese Simplified")] private static void Chinese()=>Preview("zh");
        private static void Preview(string code)
        {
            ImageTextLocalization.SetLanguage(code);
            foreach(var image in Resources.FindObjectsOfTypeAll<LocalizedImageText>())
                if(!EditorUtility.IsPersistent(image))image.Refresh();
            foreach(var label in Resources.FindObjectsOfTypeAll<LocalizedImageLabel>())
                if(!EditorUtility.IsPersistent(label))label.Refresh();
            SceneView.RepaintAll();
        }
    }
}
#endif
