using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using ModularUIEffects;
namespace ModularUISprites
{
    public class UISpriteGeneratorWindow : EditorWindow
    {
        [SerializeField] SpriteRecipe recipe=new SpriteRecipe();
        [SerializeField] bool live=true;
        [SerializeField] bool fullResolutionPreview;
        [SerializeField] int preset, effectPreset;
        Vector2 scroll;
        Texture2D preview,checker;
        bool dirty=true;
        string error;
        SharedSpritePresets.Entry[] catalog, shapeCatalog, effectCatalog;
        GeneratorEffectSettings effectSettings;
        SerializedObject effectEditor;
        string loadedEffects;
        [SerializeField] UISpriteEffects[] linkedTargets;
        public static void OpenForEffects(UISpriteEffects[] targets)
        {
            Open();var w=GetWindow<UISpriteGeneratorWindow>();w.linkedTargets=targets;
            if(targets!=null&&targets.Length>0&&targets[0]!=null)
            {
                w.recipe=SpritePresets.Create(11);w.recipe.effectJson=targets[0].ExportJson();
                w.recipe.neutralEffectBase=true;
                if(targets[0].Target!=null && targets[0].ActiveSprite!=null)
                {try{RuntimeSpritePreview.Capture(w.recipe,targets[0].Target);}catch(Exception e){Debug.LogWarning(e.Message);}}
                if(targets[0].TargetRect!=null)w.recipe.effectLayoutSize=targets[0].TargetRect.rect.size;
                var backdrop=targets[0].glassBackdrop;
                if(backdrop!=null)w.recipe.glassBackdropGuid=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(backdrop));
                w.dirty=true;w.error=null;
            }
            w.Repaint();
        }
        void InvalidateCatalog(){catalog=null;shapeCatalog=null;effectCatalog=null;Repaint();}
        void EnsureCatalog()
        {
            if(catalog!=null)return;
            catalog=SharedSpritePresets.Discover();shapeCatalog=SharedSpritePresets.Shapes(catalog);effectCatalog=SharedSpritePresets.Effects(catalog);
        }
        void SyncEffects()
        {
            if(effectSettings==null){effectSettings=CreateInstance<GeneratorEffectSettings>();effectSettings.hideFlags=HideFlags.HideInHierarchy | HideFlags.DontSave;effectEditor=new SerializedObject(effectSettings);loadedEffects=null;}
            if(loadedEffects==recipe.effectJson)return;
            effectSettings.modules=GeneratorRuntimeEffects.Read(recipe);loadedEffects=recipe.effectJson;effectEditor.Update();
        }
        void StoreEffects(){recipe.effectJson=EffectPresetData.Write(effectSettings.modules);loadedEffects=recipe.effectJson;dirty=true;Repaint();}
        void SetRecipe(SpriteRecipe r){recipe=r;dirty=true;error=null;loadedEffects=null;}
        void LoadShapeEntry(){try{SetRecipe(SharedSpritePresets.LoadShape(shapeCatalog[preset],recipe));}catch(Exception e){error=e.Message;}}
        void LoadEffectEntry(){try{SetRecipe(SharedSpritePresets.LoadEffect(effectCatalog[effectPreset],recipe));}catch(Exception e){error=e.Message;}}
        void LoadEffectFile()
        {
            string path=EditorUtility.OpenFilePanel("Load runtime effects JSON",Application.dataPath,"json");
            if(string.IsNullOrEmpty(path))return;
            try{SetRecipe(SharedSpritePresets.LoadEffectJson(File.ReadAllText(path),recipe));}catch(Exception e){error=e.Message;}
        }
        void AddEffectMenu()
        {
            var menu=new GenericMenu();
            foreach(var type in TypeCache.GetTypesDerivedFrom<SpriteEffectModule>().Where(t=>!t.IsAbstract&&!t.ContainsGenericParameters&&t.IsSerializable&&t.GetConstructor(Type.EmptyTypes)!=null).OrderBy(t=>t.Name))
            {
                var m=(SpriteEffectModule)Activator.CreateInstance(type);
                var name=ObjectNames.NicifyVariableName(type.Name)+(GeneratorRuntimeEffects.IsShaderEffect(m)?"":" (Live only)");
                if(effectSettings.modules.Any(x=>x.Id==m.Id))menu.AddDisabledItem(new GUIContent(name));
                else menu.AddItem(new GUIContent(name),false,()=>{effectSettings.modules.Add(m);StoreEffects();});
            }
            menu.ShowAsContext();
        }
        void DrawRuntimeEffects()
        {
            GUILayout.Label("Runtime effect modules (shared)",EditorStyles.boldLabel);
            EnsureCatalog();
            if(effectCatalog.Length>0)
            {
                effectPreset=EditorGUILayout.Popup("Effect preset",Mathf.Clamp(effectPreset,0,effectCatalog.Length-1),effectCatalog.Select(e=>e.label).ToArray());
                if(GUILayout.Button("Load effect preset")){LoadEffectEntry();GUIUtility.ExitGUI();}
            }
            else EditorGUILayout.HelpBox("No runtime presets found. Add JSON to Resources/ModularUI/Presets or create a SpriteEffectPreset asset.",MessageType.Info);
            using(new EditorGUILayout.HorizontalScope())
            {
                if(GUILayout.Button("Load effects JSON")){LoadEffectFile();GUIUtility.ExitGUI();}
                if(GUILayout.Button("Refresh presets"))InvalidateCatalog();
            }
            EditorGUILayout.HelpBox("Loading effects replaces only the module stack. Shape, size, source sprite and export settings stay unchanged.",MessageType.None);
            recipe.useLegacyBake=EditorGUILayout.ToggleLeft("Legacy bake renderer (compatibility)",recipe.useLegacyBake);
            recipe.autoEffectPadding=EditorGUILayout.ToggleLeft("Fit expanded effects into output",recipe.autoEffectPadding);
            recipe.previewScalingMode=(int)(EffectScalingMode)EditorGUILayout.EnumPopup("Effect scaling",(EffectScalingMode)recipe.previewScalingMode);
            recipe.previewEdgeMode=(int)(EdgeRenderingMode)EditorGUILayout.EnumPopup("Edge rendering",(EdgeRenderingMode)recipe.previewEdgeMode);
            recipe.previewCachedEdge=EditorGUILayout.Toggle("Cached edge field",recipe.previewCachedEdge);
            recipe.previewExpand=EditorGUILayout.Toggle("Expand effect mesh",recipe.previewExpand);
            recipe.effectLayoutSize=EditorGUILayout.Vector2Field("Effect UI layout size",recipe.effectLayoutSize);
            recipe.effectLayoutSize=Vector2.Max(Vector2.zero,recipe.effectLayoutSize);
            EditorGUILayout.HelpBox("Use the target RectTransform width and height in UI Layout Units. Zero uses PNG dimensions. Capturing an Image sets these values automatically.",MessageType.Info);
            if(GUILayout.Button("Use selected Image size"))
            {
                var selected=Selection.activeGameObject!=null?Selection.activeGameObject.GetComponent<Image>():null;
                if(selected==null){var target=ApplyTargets().FirstOrDefault();if(target!=null)selected=target.Target;}
                if(selected!=null){recipe.effectLayoutSize=selected.rectTransform.rect.size;dirty=true;}
                else error="Select an Image in the Hierarchy first.";
            }
            fullResolutionPreview=EditorGUILayout.ToggleLeft("Full resolution preview (slower)",fullResolutionPreview);
            SyncEffects();effectEditor.Update();var list=effectEditor.FindProperty("modules");int remove=-1;
            for(int i=0;i<list.arraySize;i++)
            {
                var item=list.GetArrayElementAtIndex(i);var m=item.managedReferenceValue as SpriteEffectModule;
                if(m==null)continue;
                using(new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    using(new EditorGUILayout.HorizontalScope())
                    {
                        item.isExpanded=EditorGUILayout.Foldout(item.isExpanded,ObjectNames.NicifyVariableName(m.GetType().Name)+(GeneratorRuntimeEffects.IsShaderEffect(m)?"":" (Live only)"),true);
                        var enabled=item.FindPropertyRelative("enabled");if(enabled!=null)enabled.boolValue=EditorGUILayout.Toggle(enabled.boolValue,GUILayout.Width(20));
                        if(GUILayout.Button("×",GUILayout.Width(24)))remove=i;
                    }
                    if(item.isExpanded)
                    {
                        var child=item.Copy();var end=item.GetEndProperty();bool enter=true;
                        EditorGUI.indentLevel++;
                        while(child.NextVisible(enter)&&!SerializedProperty.EqualContents(child,end))
                        {
                            enter=false;if(child.depth!=item.depth+1)break;
                            if(child.name!="enabled")EditorGUILayout.PropertyField(child,true);
                        }
                        EditorGUI.indentLevel--;
                    }
                }
            }
            if(effectEditor.ApplyModifiedProperties())StoreEffects();
            if(remove>=0){effectSettings.modules.RemoveAt(remove);StoreEffects();}
            using(new EditorGUILayout.HorizontalScope())
            {
                if(GUILayout.Button("Add effect module"))AddEffectMenu();
                if(GUILayout.Button("Clear modules")){effectSettings.modules.Clear();StoreEffects();}
            }
            recipe.effectTime=Mathf.Max(0,EditorGUILayout.FloatField("Snapshot time (seconds)",recipe.effectTime));
            if(effectSettings.modules.Any(m=>m.enabled&&m is LiquidGlassEffect))
            {
                var current=GeneratorRuntimeEffects.Backdrop(recipe);
                var next=(Texture2D)EditorGUILayout.ObjectField("Glass backdrop (optional)",current,typeof(Texture2D),false);
                if(next!=current)recipe.glassBackdropGuid=next==null?"":AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(next));
                EditorGUILayout.HelpBox("Glass is baked against this fixed backdrop, or as translucent highlights without one. It cannot refract a changing scene in a PNG.",MessageType.Info);
            }
            var liveOnly=effectSettings.modules.Where(m=>m.enabled&&!GeneratorRuntimeEffects.IsShaderEffect(m)).Select(m=>m.Id).ToArray();
            if(liveOnly.Length>0)
            {
                EditorGUILayout.HelpBox("Live-only modules are retained in JSON but not rendered in the PNG preview: "+string.Join(", ",liveOnly),MessageType.Warning);
                recipe.allowOmitLiveEffects=EditorGUILayout.ToggleLeft("Export without live-only effects",recipe.allowOmitLiveEffects);
            }
            float padding=effectSettings.modules.Where(m=>m.enabled&&GeneratorRuntimeEffects.IsShaderEffect(m)).Select(m=>m.Padding).DefaultIfEmpty(0).Max();
            if(recipe.useLegacyBake&&recipe.padding<padding)EditorGUILayout.HelpBox("Increase shape padding to at least "+Mathf.CeilToInt(padding)+" px to avoid clipping outer effects.",MessageType.Warning);
        }
        UISpriteEffects[] ApplyTargets()
        {
            if(linkedTargets!=null&&linkedTargets.Any(t=>t!=null))return linkedTargets.Where(t=>t!=null).Distinct().ToArray();
            return Selection.gameObjects.Select(g=>g.GetComponent<UISpriteEffects>()).Where(t=>t!=null).Distinct().ToArray();
        }
        void ApplyLive(bool generateBase)
        {
            try
            {
                var targets=ApplyTargets();if(targets.Length==0)throw new InvalidOperationException("Select UI objects with Modular Sprite Effects or open from their Inspector.");
                if(targets.Any(t=>t.IsBaked))throw new InvalidOperationException("Restore dynamic effects on baked targets first.");
                var json=string.IsNullOrWhiteSpace(recipe.effectJson)?EffectPresetData.Write(new SpriteEffectModule[0]):recipe.effectJson;
                EffectPresetData.Read(json);
                Sprite sprite=null;
                if(generateBase)
                {
                    if(targets.Any(t=>t.GetComponent<Image>()==null))throw new InvalidOperationException("Generating a base sprite requires Image targets, not TMP.");
                    string path=EditorUtility.SaveFilePanelInProject("Generate base sprite",recipe.name+"_Base","png","Choose a new PNG asset for the selected Images.");
                    if(string.IsNullOrEmpty(path))return;
                    path=AssetDatabase.GenerateUniqueAssetPath(path);SpriteExport.Save(recipe,path,true);
                    sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(sprite==null)throw new InvalidOperationException("Base sprite import failed.");
                }
                Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Apply shared UI preset");
                foreach(var target in targets)
                {
                    Undo.RecordObject(target,"Apply shared UI preset");
                    if(sprite!=null)
                    {
                        var image=target.GetComponent<Image>();Undo.RecordObject(image,"Assign generated sprite");
                        image.overrideSprite=null;image.sprite=sprite;image.color=Color.white;image.type=recipe.nineSlice?Image.Type.Sliced:Image.Type.Simple;image.fillCenter=true;
                        EditorUtility.SetDirty(image);PrefabUtility.RecordPrefabInstancePropertyModifications(image);
                    }
                    if(GeneratorRuntimeEffects.Read(recipe).Any(m=>m is LiquidGlassEffect&&m.enabled))target.glassBackdrop=GeneratorRuntimeEffects.Backdrop(recipe);
                    if(!target.LoadJson(json))throw new InvalidOperationException("Failed to apply effect preset to "+target.name);
                    EditorUtility.SetDirty(target);PrefabUtility.RecordPrefabInstancePropertyModifications(target);
                }
                Undo.CollapseUndoOperations(group);error=null;Debug.Log("Applied shared UI preset to "+targets.Length+" object(s).");
            }
            catch(Exception e){error=e.Message;Debug.LogException(e);}
        }
        void SaveEffectsJson()
        {
            var folder=AssetDatabase.GetAllAssetPaths().FirstOrDefault(p=>p.EndsWith("/Resources/ModularUI/Presets",StringComparison.Ordinal)&&AssetDatabase.IsValidFolder(p));
            string p=EditorUtility.SaveFilePanel("Save effect modules JSON",folder==null?Application.dataPath:Path.GetFullPath(folder),recipe.name+"_Effects","json");if(string.IsNullOrEmpty(p))return;
            try{File.WriteAllText(p,EffectPresetData.Write(GeneratorRuntimeEffects.Read(recipe)));AssetDatabase.Refresh();}catch(Exception e){error=e.Message;}
        }
        [MenuItem("Tools/UI Sprite Generator")]
        static void Open(){var w=GetWindow<UISpriteGeneratorWindow>("UI Sprite Generator");w.minSize=new Vector2(600,420);}
        void OnEnable(){dirty=true;EditorApplication.projectChanged+=InvalidateCatalog;}
        void OnDisable(){EditorApplication.projectChanged-=InvalidateCatalog;if(preview)DestroyImmediate(preview);if(checker)DestroyImmediate(checker);if(effectSettings)DestroyImmediate(effectSettings);effectSettings=null;effectEditor=null;loadedEffects=null;}
        void OnGUI()
        {
            if(recipe==null)recipe=new SpriteRecipe();
            using(new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                EnsureCatalog();
                if(shapeCatalog.Length>0)
                {
                    preset=EditorGUILayout.Popup(Mathf.Clamp(preset,0,shapeCatalog.Length-1),shapeCatalog.Select(e=>e.label.Replace("Generator / ","")).ToArray(),GUILayout.MinWidth(130),GUILayout.MaxWidth(250));
                    if(GUILayout.Button("Load shape",EditorStyles.toolbarButton))LoadShapeEntry();
                }
                if(GUILayout.Button("Refresh",EditorStyles.toolbarButton))InvalidateCatalog();
                if(GUILayout.Button("Open recipe JSON",EditorStyles.toolbarButton))Load();
                if(GUILayout.Button("Save JSON",EditorStyles.toolbarButton))SaveRecipe();
                GUILayout.FlexibleSpace();live=GUILayout.Toggle(live,"Live preview",EditorStyles.toolbarButton);
            }
            using(new EditorGUILayout.HorizontalScope())
            {
                using(new EditorGUILayout.VerticalScope(GUILayout.Width(Mathf.Clamp(position.width*.48f,280,430))))
                {
                    scroll=EditorGUILayout.BeginScrollView(scroll);
                    EditorGUI.BeginChangeCheck();DrawSettings();if(EditorGUI.EndChangeCheck())dirty=true;
                    EditorGUILayout.EndScrollView();
                    if(GUILayout.Button("Refresh Preview"))Refresh();
                    if(GUILayout.Button("Generate & Save Sprite",GUILayout.Height(32)))Export();
                    if(GUILayout.Button("Open Sprite Sheet Generator",GUILayout.Height(26)))SpriteSheetWindow.Open(recipe);
                    if(GUILayout.Button("Save Effects JSON"))SaveEffectsJson();
                    EditorGUILayout.LabelField("Live target(s): "+ApplyTargets().Length,EditorStyles.miniLabel);
                    if(linkedTargets!=null&&linkedTargets.Length>0&&GUILayout.Button("Use current selection instead"))linkedTargets=null;
                    using(new EditorGUI.DisabledScope(ApplyTargets().Length==0))
                    {
                        using(new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(recipe.effectJson)))
                            if(GUILayout.Button("Apply effects only (keep sprite)"))ApplyLive(false);
                        using(new EditorGUI.DisabledScope(!string.IsNullOrEmpty(recipe.sourceSpriteGuid)))
                            if(GUILayout.Button("Generate base + apply live preset"))ApplyLive(true);
                    }
                }
                using(new EditorGUILayout.VerticalScope())
                {
                    GUILayout.Label("Preview",EditorStyles.boldLabel);
                    Rect rect=GUILayoutUtility.GetRect(100,100,GUILayout.ExpandWidth(true),GUILayout.ExpandHeight(true));
                    if(dirty&&(live||preview==null)&&Event.current.type==EventType.Repaint)Refresh();
                    if(preview!=null){float scale=Mathf.Min(rect.width/preview.width,rect.height/preview.height);var fit=new Rect(rect.center.x-preview.width*scale/2,rect.center.y-preview.height*scale/2,preview.width*scale,preview.height*scale);DrawChecker(fit);GUI.DrawTexture(fit,preview,ScaleMode.StretchToFill,true);}
                    GUILayout.Label($"{Mathf.Clamp(recipe.width,8,2048)} × {Mathf.Clamp(recipe.height,8,2048)} px | RGBA PNG",EditorStyles.miniLabel);
                    if(!string.IsNullOrEmpty(error))EditorGUILayout.HelpBox(error,MessageType.Error);
                }
            }
        }
        void DrawSettings()
        {
            var r=recipe;
            GUILayout.Label("Canvas & Shape",EditorStyles.boldLabel);
            r.name=EditorGUILayout.TextField("Asset name",r.name);r.width=EditorGUILayout.IntSlider("Width",r.width,8,2048);r.height=EditorGUILayout.IntSlider("Height",r.height,8,2048);
            r.shape=Choose("Shape",r.shape,SpriteModules.Shapes.Select(x=>x.Name).ToArray());r.padding=Mathf.Max(0,EditorGUILayout.FloatField("Padding",r.padding));r.cornerRadius=Mathf.Max(0,EditorGUILayout.FloatField("Corner radius",r.cornerRadius));r.shapeParameter=EditorGUILayout.Slider("Star inner ratio",r.shapeParameter,.1f,.95f);r.feather=EditorGUILayout.Slider("Edge softness",r.feather,.1f,12);
            r.fillEnabled=EditorGUILayout.Toggle("Fill enabled",r.fillEnabled);
            if(!r.fillEnabled && r.neutralEffectBase)r.borderWidth=Mathf.Max(0,EditorGUILayout.FloatField("Base ring width",r.borderWidth));
            r.neutralEffectBase=!EditorGUILayout.ToggleLeft("Legacy native styling",!r.neutralEffectBase);
            var currentSource=RuntimeSpritePreview.Source(r);
            using(new EditorGUI.DisabledScope(true))EditorGUILayout.ObjectField("Captured source",currentSource,typeof(Sprite),false);
            if(!string.IsNullOrEmpty(r.sourceSpriteGuid))EditorGUILayout.HelpBox("Captured sprite and Image geometry replace the generated shape. Export is a flattened image; native source nine-slice borders are not automatically transferred.",MessageType.Info);
            if(GUILayout.Button("Capture selected UI Image"))
            {
                try{var img=Selection.activeGameObject==null?null:Selection.activeGameObject.GetComponent<Image>();if(img==null)throw new InvalidOperationException("Select a UI Image in the Hierarchy.");RuntimeSpritePreview.Capture(r,img);loadedEffects=null;dirty=true;error=null;}
                catch(Exception e){error=e.Message;}
            }
            if(!string.IsNullOrEmpty(r.sourceSpriteGuid)&&GUILayout.Button("Use generated shape instead")){r.sourceSpriteGuid="";r.sourceSpriteId=0;dirty=true;}
            if(!r.neutralEffectBase)
            {
            GUILayout.Label("Legacy Fill & Border",EditorStyles.boldLabel);
            string[] fills=SpriteModules.Fills.Select(x=>x.Name).ToArray();
            r.fill=Choose("Fill",r.fill,fills);r.color=EditorGUILayout.ColorField("Solid color",r.color);r.top=EditorGUILayout.ColorField("Gradient top / center",r.top);r.bottom=EditorGUILayout.ColorField("Gradient bottom / edge",r.bottom);r.angle=EditorGUILayout.Slider("Gradient angle",r.angle,-180,180);
            r.borderWidth=Mathf.Max(0,EditorGUILayout.FloatField("Border width",r.borderWidth));r.borderFill=Choose("Border fill",r.borderFill,fills);r.borderColor=EditorGUILayout.ColorField("Border solid color",r.borderColor);
            if(r.fill=="Metallic"||r.borderFill=="Metallic"){
                GUILayout.Label("Metallic palette",EditorStyles.boldLabel);r.metalTop=EditorGUILayout.ColorField("Top",r.metalTop);r.metalDark=EditorGUILayout.ColorField("Dark band",r.metalDark);r.metalHighlight=EditorGUILayout.ColorField("Reflection",r.metalHighlight);r.metalBottom=EditorGUILayout.ColorField("Bottom",r.metalBottom);r.reflection=EditorGUILayout.Slider("Reflection position",r.reflection,.05f,.9f);r.reflectionWidth=EditorGUILayout.Slider("Reflection width",r.reflectionWidth,.01f,.3f);}
            GUILayout.Label("Effects",EditorStyles.boldLabel);r.glowEnabled=EditorGUILayout.Toggle("Outer glow",r.glowEnabled);if(r.glowEnabled){r.glowColor=EditorGUILayout.ColorField("Glow color",r.glowColor);r.glowRadius=Mathf.Max(.01f,EditorGUILayout.FloatField("Glow radius",r.glowRadius));}
            r.shadowEnabled=EditorGUILayout.Toggle("Shadow",r.shadowEnabled);if(r.shadowEnabled){r.shadowColor=EditorGUILayout.ColorField("Shadow color",r.shadowColor);r.shadowRadius=Mathf.Max(.01f,EditorGUILayout.FloatField("Shadow radius",r.shadowRadius));r.shadowOffset=EditorGUILayout.Vector2Field("Shadow offset",r.shadowOffset);}
            var modules = new System.Collections.Generic.List<object>{SpriteModules.Shape(r.shape),SpriteModules.Fill(r.fill),SpriteModules.Fill(r.borderFill)};
            foreach(var layer in SpriteModules.Layers)modules.Add(layer);
            foreach(var module in modules.Distinct())if(module is ISpriteModuleGUI custom)custom.DrawSettings(r);
            }
            DrawRuntimeEffects();
            GUILayout.Label("Import settings",EditorStyles.boldLabel);r.pixelsPerUnit=Mathf.Max(1,EditorGUILayout.FloatField("Pixels per unit",r.pixelsPerUnit));r.nineSlice=EditorGUILayout.Toggle("Nine-slice",r.nineSlice);if(r.nineSlice)r.slice=EditorGUILayout.Vector4Field("Left Bottom Right Top",r.slice);
            if(r.glowEnabled&&r.padding<r.glowRadius)EditorGUILayout.HelpBox("Increase padding if glow is clipped.",MessageType.Info);
        }
        static string Choose(string label,string current,string[] values){int i=Array.IndexOf(values,current);return values[EditorGUILayout.Popup(label,Mathf.Max(0,i),values)];}
        void Refresh(){try{var t=SpriteRendererCore.Generate(recipe,fullResolutionPreview?2048:384);if(preview)DestroyImmediate(preview);preview=t;dirty=false;error=null;}catch(Exception e){error=e.Message;dirty=false;}Repaint();}
        void DrawChecker(Rect rect){if(!checker){checker=new Texture2D(2,2,TextureFormat.RGBA32,false);checker.SetPixels(new[]{new Color(.28f,.28f,.28f),new Color(.4f,.4f,.4f),new Color(.4f,.4f,.4f),new Color(.28f,.28f,.28f)});checker.Apply();checker.filterMode=FilterMode.Point;checker.wrapMode=TextureWrapMode.Repeat;checker.hideFlags=HideFlags.HideAndDontSave;}GUI.DrawTextureWithTexCoords(rect,checker,new Rect(0,0,rect.width/20,rect.height/20));}
        void Load(){string p=EditorUtility.OpenFilePanel("Load sprite recipe",Application.dataPath,"json");if(string.IsNullOrEmpty(p))return;try{SetRecipe(SharedSpritePresets.LoadJson(File.ReadAllText(p),Path.GetFileNameWithoutExtension(p),recipe));}catch(Exception e){error=e.Message;}}
        void SaveRecipe(){string p=EditorUtility.SaveFilePanel("Save sprite recipe",Application.dataPath,recipe.name,"json");if(string.IsNullOrEmpty(p))return;try{File.WriteAllText(p,JsonUtility.ToJson(recipe,true));AssetDatabase.Refresh();}catch(Exception e){error=e.Message;}}
        void Export(){string p=EditorUtility.SaveFilePanelInProject("Save sprite",recipe.name,"png","Choose output location");if(string.IsNullOrEmpty(p))return;try{SpriteExport.Save(recipe,p);error=null;}catch(Exception e){error=e.Message;Debug.LogException(e);}}
    }
}
