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
        [SerializeField] SpriteRecipe recipe=SpriteRecipe.CreateNeutral();
        [SerializeField] bool live=true;
        [SerializeField] bool fullResolutionPreview;
        [SerializeField] bool advancedRendering;
        [SerializeField] int preset=-1, effectPreset=-1;
        bool comparisonDirty=true, forcePresetPreview;
        Vector2 scroll;
        Texture2D preview,checker,comparison;
        [SerializeField] int comparisonMode;
        [SerializeField] Vector2 comparisonSize = new Vector2(200,75);
        [SerializeField] Color comparisonTint=Color.white;
        [SerializeField] Color maskFill=new Color32(160,0,70,255);
        [SerializeField] Color maskBorder=new Color32(214,172,81,255);
        [SerializeField] float maskHighlight=.55f;
        [SerializeField] Color maskHighlightColor=Color.white;
        [SerializeField] float maskShadow=1,maskContrast=1,maskBrightness=1,maskSaturation=1,maskBorderBrightness=1;
        [SerializeField] bool maskAdaptive;
        [SerializeField] bool maskBorderEnabled=true,maskBevelLighting=true,maskOutlineOnly;
        [SerializeField] float maskBorderStrength=1,maskShineTime;
        [SerializeField] BakedShine maskShine=new BakedShine();
        [SerializeField] BakedGradient maskFillGradient=new BakedGradient(),maskBorderGradient=new BakedGradient();
        [SerializeField] BakedPalette maskPalette;
        [SerializeField] BakedAppearanceStyle maskAppearanceStyle;
        [SerializeField] BakedBorderData maskDefaultBorder;
        [SerializeField] bool hasMaskDefaultBorder;
        BakedBorderData MaskDefaultBorder => hasMaskDefaultBorder && maskDefaultBorder != null && maskDefaultBorder.gradient != null ? maskDefaultBorder : BakedBorderData.PaletteDefault(maskPalette);
        void ApplyMaskBorder(BakedBorderPreset preset)
        {
            var data=MaskDefaultBorder.Resolve(preset);
            maskBorder=data.color;maskBorderGradient=data.gradient;maskBorderStrength=data.strength;maskBorderBrightness=data.brightness;comparisonDirty=true;Repaint();
        }
        bool dirty=true;
        string error;
        SharedSpritePresets.Entry[] catalog, shapeCatalog, effectCatalog;
        int[] grayEffectIndices, coloredEffectIndices;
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
                if(targets[0].TargetRect!=null)w.recipe.effectLayoutSize=targets[0].TargetRect.rect.size;
                var backdrop=targets[0].glassBackdrop;
                if(backdrop!=null)w.recipe.glassBackdropGuid=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(backdrop));
                SharedSpritePresets.StripLiveModules(w.recipe);w.dirty=true;w.error=null;
            }
            w.Repaint();
        }
        void InvalidateCatalog(){preset=-1;effectPreset=-1;catalog=null;shapeCatalog=null;effectCatalog=null;Repaint();}
        void EnsureCatalog()
        {
            if(catalog!=null)return;
            preset=-1;effectPreset=-1;
            catalog=SharedSpritePresets.Discover();shapeCatalog=SharedSpritePresets.Shapes(catalog);effectCatalog=SharedSpritePresets.Effects(catalog);
            grayEffectIndices=Enumerable.Range(0,effectCatalog.Length).Where(i=>SharedSpritePresets.IsGrayscale(effectCatalog[i])).ToArray();
            coloredEffectIndices=Enumerable.Range(0,effectCatalog.Length).Except(grayEffectIndices).ToArray();
        }
        void SyncEffects()
        {
            if(effectSettings==null){effectSettings=CreateInstance<GeneratorEffectSettings>();effectSettings.hideFlags=HideFlags.HideInHierarchy | HideFlags.DontSave;effectEditor=new SerializedObject(effectSettings);loadedEffects=null;}
            if(loadedEffects==recipe.effectJson)return;
            SharedSpritePresets.StripLiveModules(recipe);effectSettings.modules=GeneratorRuntimeEffects.Read(recipe);loadedEffects=recipe.effectJson;effectEditor.Update();
        }
        void StoreEffects(){effectPreset=-1;recipe.effectJson=EffectPresetData.Write(effectSettings.modules);loadedEffects=recipe.effectJson;dirty=true;comparisonDirty=true;Repaint();}
        void SetRecipe(SpriteRecipe r){recipe=SharedSpritePresets.StripLiveModules(r);dirty=true;comparisonDirty=true;error=null;loadedEffects=null;}
        void LoadShapeEntry(){try{forcePresetPreview=true;SetRecipe(SharedSpritePresets.LoadShape(shapeCatalog[preset],recipe));comparisonSize=recipe.effectLayoutSize;}catch(Exception e){error=e.Message;}}
        void EnsureAutomaticLayout()
        {
            if(recipe.effectLayoutSize.x>0&&recipe.effectLayoutSize.y>0)return;
            SharedSpritePresets.ResetEffectLayout(recipe);
        }
        void LoadEffectEntry(){try{forcePresetPreview=true;SetRecipe(SharedSpritePresets.LoadEffect(effectCatalog[effectPreset],recipe));comparisonSize=recipe.effectLayoutSize;}catch(Exception e){error=e.Message;}}
        void LoadEffectFile()
        {
            string path=EditorUtility.OpenFilePanel("Load runtime effects JSON",Application.dataPath,"json");
            if(string.IsNullOrEmpty(path))return;
            try{SetRecipe(SharedSpritePresets.LoadEffectJson(File.ReadAllText(path),recipe));comparisonSize=recipe.effectLayoutSize;forcePresetPreview=true;effectPreset=-1;}catch(Exception e){error=e.Message;}
        }
        void AddEffectMenu()
        {
            var menu=new GenericMenu();
            foreach(var type in TypeCache.GetTypesDerivedFrom<SpriteEffectModule>().Where(t=>t!=typeof(ParticleEffect)&&!t.IsAbstract&&!t.ContainsGenericParameters&&t.IsSerializable&&t.GetConstructor(Type.EmptyTypes)!=null).OrderBy(t=>t.Name))
            {
                var m=(SpriteEffectModule)Activator.CreateInstance(type);
                if(!GeneratorRuntimeEffects.IsShaderEffect(m))continue;
                var name=ObjectNames.NicifyVariableName(type.Name);
                if(effectSettings.modules.Any(x=>x.Id==m.Id))menu.AddDisabledItem(new GUIContent(name));
                else menu.AddItem(new GUIContent(name),false,()=>{effectSettings.modules.Add(m);StoreEffects();});
            }
            menu.ShowAsContext();
        }
        void DrawEffectCategory(string label,int[] indices,bool colored=false)
        {
            int current=Array.IndexOf(indices,effectPreset)+1;
            bool customModules=effectPreset<0&&recipe.neutralEffectBase&&GeneratorRuntimeEffects.Read(recipe).Count>0;
            bool customHere=customModules&&(colored!=SharedSpritePresets.IsGrayscale(recipe));
            var names=new[]{customHere?"Custom":"Select preset..."}.Concat(indices.Select(i=>SharedSpritePresets.EffectLabel(effectCatalog[i]))).ToList();
            if(colored)
            {
                names.Add("Custom (Legacy)");
                if(!recipe.neutralEffectBase)current=names.Count-1;
            }
            using(new EditorGUI.DisabledScope(indices.Length==0&&!colored))
            {
                int next=ModularUIEffects.DesignerDropdown.Popup(label,current,names.ToArray());
                if(next!=current&&next>0)
                {
                    if(colored&&next==names.Count-1)
                    {
                        recipe.neutralEffectBase=false;effectPreset=-1;dirty=true;comparisonDirty=true;
                    }
                    else{effectPreset=indices[next-1];LoadEffectEntry();}
                    GUIUtility.ExitGUI();
                }
            }
        }
        void DrawRuntimeEffects()
        {
            EditorGUILayout.Space(4);
            GUILayout.Label("Effects",EditorStyles.boldLabel);
            EnsureCatalog();
            if(effectCatalog.Length>0)
            {
                DrawEffectCategory("Grayscale / neutral",grayEffectIndices);
                DrawEffectCategory("Colored",coloredEffectIndices,true);
                if(effectPreset>=0&&GUILayout.Button("Reapply effect preset")){LoadEffectEntry();GUIUtility.ExitGUI();}
            }
            else { DrawEffectCategory("Colored",coloredEffectIndices,true); EditorGUILayout.HelpBox("No runtime presets found. Add JSON to Resources/ModularUI/Presets or create a SpriteEffectPreset asset.",MessageType.Info); }
            if(!recipe.neutralEffectBase)DrawLegacyStyle(recipe);
            using(new EditorGUILayout.HorizontalScope())
            {
                if(GUILayout.Button("Load effects JSON")){LoadEffectFile();GUIUtility.ExitGUI();}
                if(GUILayout.Button("Refresh presets"))InvalidateCatalog();
            }
            recipe.effectLayoutSize=Vector2.Max(Vector2.zero,EditorGUILayout.Vector2Field("Effect layout size",recipe.effectLayoutSize));
            recipe.previewScalingMode=(int)(EffectScalingMode)ModularUIEffects.DesignerDropdown.EnumPopup("Effect scaling",(EffectScalingMode)recipe.previewScalingMode);
            SyncEffects();effectEditor.Update();var list=effectEditor.FindProperty("modules");int remove=-1;
            for(int i=0;i<list.arraySize;i++)
            {
                var item=list.GetArrayElementAtIndex(i);var m=item.managedReferenceValue as SpriteEffectModule;
                if(m==null||!GeneratorRuntimeEffects.IsShaderEffect(m))continue;
                using(new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    using(new EditorGUILayout.HorizontalScope())
                    {
                        item.isExpanded=EditorGUILayout.Foldout(item.isExpanded,ObjectNames.NicifyVariableName(m.GetType().Name),true);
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
                            if(child.name=="enabled")continue;
                            if(item.FindPropertyRelative("independentRings")!=null)
                            {
                                bool dual=item.FindPropertyRelative("doubleBezel").boolValue;
                                bool independent=dual && item.FindPropertyRelative("independentRings").boolValue;
                                if(child.name=="independentRings" && !dual)continue;
                                if(child.name=="thickness" && independent)continue;
                                if((child.name=="outerBorderThickness" || child.name=="borderSpacing" || child.name=="innerBorderThickness" || child.name=="innerBorderOpacity") && !independent)continue;
                            }
                            EditorGUILayout.PropertyField(child,true);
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
                    var combined=EffectPresetData.Read(json).Concat(EffectPresetData.Read(target.ExportJson()).Where(m=>!GeneratorRuntimeEffects.IsShaderEffect(m)));
                    if(!target.LoadJson(EffectPresetData.Write(combined)))throw new InvalidOperationException("Failed to apply effect preset to "+target.name);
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
        [MenuItem("ModularUI/Sprite Generator", false, 41)]
        public static void Open(){var w=GetWindow<UISpriteGeneratorWindow>("UI Sprite Generator");w.minSize=new Vector2(600,420);}
        void OnEnable(){dirty=true;EditorApplication.projectChanged+=InvalidateCatalog;}
        void OnDisable(){EditorApplication.projectChanged-=InvalidateCatalog;if(preview)DestroyImmediate(preview);if(comparison)DestroyImmediate(comparison);if(checker)DestroyImmediate(checker);if(effectSettings)DestroyImmediate(effectSettings);effectSettings=null;effectEditor=null;loadedEffects=null;}
        void OnGUI()
        {
            using(var theme=ModularUIEffects.EditorDesignerTheme.Open(this))DrawThemedGUI();
        }
        void DrawThemedGUI()
        {
            if(recipe==null)recipe=SpriteRecipe.CreateNeutral();
            EnsureAutomaticLayout();
            using(new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                EnsureCatalog();
                if(shapeCatalog.Length>0)
                {
                    int next=ModularUIEffects.DesignerDropdown.Popup(Mathf.Clamp(preset+1,0,shapeCatalog.Length),new[]{"Select shape preset..."}.Concat(shapeCatalog.Select(e=>e.label.Replace("Generator / ",""))).ToArray(),GUILayout.MinWidth(130),GUILayout.MaxWidth(250))-1;
                    if(next!=preset){preset=next;if(next>=0){LoadShapeEntry();GUIUtility.ExitGUI();}}
                    if(preset>=0&&GUILayout.Button("Reapply shape",EditorStyles.toolbarButton)){LoadShapeEntry();GUIUtility.ExitGUI();}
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
                    EditorGUI.BeginChangeCheck();DrawSettings();if(EditorGUI.EndChangeCheck()){dirty=true;comparisonDirty=true;}
                    EditorGUILayout.EndScrollView();
                    if(GUILayout.Button("Refresh Preview"))Refresh();
                    if(GUILayout.Button("Generate & Save Sprite",GUILayout.Height(32)))Export();
                    if(GUILayout.Button("Export Baked RGB Mask"))ExportTintMask();
                    using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
                        if(GUILayout.Button("Create Default UI Atlases",GUILayout.Height(30)))DefaultUIAtlasCreator.Create();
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
                    EditorGUI.BeginChangeCheck();
                    if(RuntimeSpritePreview.IsSupported)
                        comparisonMode=ModularUIEffects.DesignerDropdown.Popup("View",comparisonMode,new[]{"Generated PNG","Runtime reference (1x)","Baked Image","Sliced Image","Difference (runtime vs baked Image)","Tinted Image","Baked RGB Mask preview"});
                    else
                    {
                        if(comparisonMode!=0&&comparisonMode!=1&&comparisonMode!=6){comparisonMode=0;error=null;comparisonDirty=true;}
                        comparisonMode=ModularUIEffects.DesignerDropdown.IntPopup("View",comparisonMode,new[]{"Generated PNG","Compatibility reference","Baked RGB Mask preview"},new[]{0,1,6});
                        EditorGUILayout.HelpBox("SRP detected: generated sprites and RGB masks automatically use compatibility baking. Camera-based Image comparisons require Built-in.",MessageType.Info);
                    }
                    if(comparisonMode==3 || comparisonMode==5)comparisonSize=EditorGUILayout.Vector2Field("Test layout size",comparisonSize);
                    if(comparisonMode==5)comparisonTint=EditorGUILayout.ColorField("Test tint",comparisonTint);
                    if(comparisonMode==6){
                        var selected=(BakedPalette)ModularUIEffects.DesignerDropdown.EnumPopup("Tint palette",maskPalette);
                        if(selected!=maskPalette)
                        {
                            var style=maskAppearanceStyle;bool outline=maskOutlineOnly;
                            maskPalette=selected;hasMaskDefaultBorder=false;
                            if(selected!=BakedPalette.Custom)
                            {
                                BakedGradient.ApplyPalette(selected,maskFillGradient,maskBorderGradient,out maskFill,out maskBorder);
                                if(selected==BakedPalette.MetallicBlack || selected==BakedPalette.LiquidGlass || selected==BakedPalette.FrostedGlass)maskHighlightColor=Color.white;
                                ApplyMaskBorder(BakedBorderPreset.Default);
                                if(style!=BakedAppearanceStyle.Custom)ApplyMaskAppearance(style);
                                if(outline)SetMaskOutline(true);
                            }
                        }
                        if(GUILayout.Button(maskOutlineOnly?"Style: Outline":maskAppearanceStyle!=BakedAppearanceStyle.Custom?"Style: "+BakedAppearance.Label(maskAppearanceStyle):"Apply Tint Style...",EditorStyles.popup))
                            ModularPresetPicker.Show("TintStyles",asset=>ApplyTintStyleJson(asset.text,asset.name),null,asset=>ModularPresetLibrary.StylePalette(asset.text,asset.name)==maskPalette,menu=>{
                                menu.AddItem(new GUIContent("Outline"),maskOutlineOnly,()=>SetMaskOutline(true));
                                menu.AddItem(new GUIContent("Filled"),!maskOutlineOnly,()=>SetMaskOutline(false));
                                menu.AddSeparator("");
                                foreach(BakedAppearanceStyle style in Enum.GetValues(typeof(BakedAppearanceStyle)))
                                {
                                    if(style==BakedAppearanceStyle.Custom)continue;
                                    var choice=style;
                                    menu.AddItem(new GUIContent(BakedAppearance.Label(style)),!maskOutlineOnly&&style==maskAppearanceStyle,()=>ApplyMaskAppearance(choice));
                                }
                                menu.AddSeparator("");
                            },"Palette Styles/");
                        if(maskOutlineOnly)EditorGUILayout.HelpBox("Outline needs a baked border channel. Enable an Outline or Bezel effect on the source recipe if the preview is empty.",MessageType.Info);
                        EditorGUILayout.BeginHorizontal();if(GUILayout.Button("Load tint style JSON"))LoadTintStyle();if(GUILayout.Button("Save tint style JSON"))SaveTintStyle();EditorGUILayout.EndHorizontal();
                        maskFill=EditorGUILayout.ColorField("Fill tint",maskFill);
                        maskFill.a=EditorGUILayout.Slider(new GUIContent("Fill Alpha","Overall opacity of the graphic."),maskFill.a,0f,1f);
                        DrawTintGradient("Fill",maskFillGradient);
                        maskHighlight=EditorGUILayout.Slider("Highlight strength",maskHighlight,0,1);
                        maskHighlightColor=EditorGUILayout.ColorField("Highlight color",maskHighlightColor);
                        maskShadow=EditorGUILayout.Slider("Shadow strength (baked shading)",maskShadow,0,1);
                        maskContrast=EditorGUILayout.Slider("Lighting contrast",maskContrast,.25f,2);
                        maskBrightness=EditorGUILayout.Slider("Fill brightness",maskBrightness,0,2);
                        maskSaturation=EditorGUILayout.Slider("Fill saturation",maskSaturation,0,2);
                        maskAdaptive=EditorGUILayout.Toggle("Adaptive highlights",maskAdaptive);
                        using(new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                        {
                            EditorGUILayout.LabelField("Border Settings",EditorStyles.boldLabel);
                            maskBorderEnabled=EditorGUILayout.Toggle("Border enabled",maskBorderEnabled);
                            if(maskBorderEnabled)
                            {
                                var currentBorder=MaskDefaultBorder.Identify(BakedBorderData.Capture(maskBorder,maskBorderGradient,maskBorderStrength,maskBorderBrightness));
                                if(GUILayout.Button("Border Preset: "+currentBorder,EditorStyles.popup))
                                {
                                    var menu=new GenericMenu();
                                    foreach(BakedBorderPreset option in Enum.GetValues(typeof(BakedBorderPreset)))
                                    {
                                        if(option==BakedBorderPreset.Custom)continue;
                                        var choice=option;
                                        menu.AddItem(new GUIContent(choice.ToString()),choice==currentBorder,()=>ApplyMaskBorder(choice));
                                    }
                                    menu.ShowAsContext();
                                }
                                maskBorder=EditorGUILayout.ColorField("Border tint",maskBorder);
                                maskBorderStrength=EditorGUILayout.Slider("Border strength",maskBorderStrength,0,1);
                                maskBorderBrightness=EditorGUILayout.Slider("Border brightness",maskBorderBrightness,0,2);
                                DrawTintGradient("Border",maskBorderGradient);
                            }
                        }
                        maskBevelLighting=EditorGUILayout.Toggle("Baked lighting enabled",maskBevelLighting);
                        var sp=(BakedShinePreset)ModularUIEffects.DesignerDropdown.EnumPopup("Shine preset",maskShine.preset);if(sp!=maskShine.preset)maskShine.Apply(sp);
                        maskShine.enabled=EditorGUILayout.Toggle("Shine enabled",maskShine.enabled);
                        if(maskShine.enabled){maskShine.region=(BakedShineRegion)ModularUIEffects.DesignerDropdown.EnumPopup("Shine region",maskShine.region);maskShine.intensity=EditorGUILayout.Slider("Shine intensity",maskShine.intensity,0,1);maskShine.width=EditorGUILayout.Slider("Shine width",maskShine.width,.03f,.5f);maskShine.angle=EditorGUILayout.Slider("Shine angle",maskShine.angle,0,360);maskShine.duration=EditorGUILayout.Slider("Shine duration",maskShine.duration,.25f,4);maskShine.interval=EditorGUILayout.Slider("Shine interval",maskShine.interval,.5f,12);maskShineTime=EditorGUILayout.Slider("Shine snapshot time",maskShineTime,0,12);}
                    }
                    if(EditorGUI.EndChangeCheck())comparisonDirty=true;
                    if(comparisonMode!=0&&GUILayout.Button("Render comparison"))RenderComparison();
                    Rect rect=GUILayoutUtility.GetRect(100,100,GUILayout.ExpandWidth(true),GUILayout.ExpandHeight(true));
                    if(dirty&&(live||preview==null||forcePresetPreview)&&Event.current.type==EventType.Repaint)Refresh();
                    if(comparisonMode!=0&&comparisonDirty&&(live||comparison==null||forcePresetPreview)&&Event.current.type==EventType.Repaint)RenderComparison();
                    if(Event.current.type==EventType.Repaint)forcePresetPreview=false;
                    var display=comparisonMode==0?preview:comparison;
                    if(display!=null){float scale=Mathf.Min(rect.width/display.width,rect.height/display.height);var fit=new Rect(rect.center.x-display.width*scale/2,rect.center.y-display.height*scale/2,display.width*scale,display.height*scale);DrawChecker(fit);GUI.DrawTexture(fit,display,ScaleMode.StretchToFill,true);if(recipe.nineSlice&&comparisonMode==0)DrawSliceGuides(fit);}
                    GUILayout.Label($"{Mathf.Clamp(recipe.width,8,2048)} × {Mathf.Clamp(recipe.height,8,2048)} px | RGBA PNG",EditorStyles.miniLabel);
                    if(!string.IsNullOrEmpty(error))EditorGUILayout.HelpBox(error,MessageType.Error);
                }
            }
        }
        void DrawSettings()
        {
            var r=recipe;
            GUILayout.Label("Canvas & Shape",EditorStyles.boldLabel);
            r.fillEnabled=EditorGUILayout.Toggle("Fill Enabled",r.fillEnabled);
            if(!r.fillEnabled && r.neutralEffectBase)r.borderWidth=Mathf.Max(0,EditorGUILayout.FloatField("Base ring width",r.borderWidth));
            int previousWidth=r.width,previousHeight=r.height;string previousShape=r.shape;
            r.name=EditorGUILayout.TextField("Asset name",r.name);r.width=EditorGUILayout.IntSlider("Width",r.width,8,2048);r.height=EditorGUILayout.IntSlider("Height",r.height,8,2048);
            r.shape=Choose("Shape",r.shape,SpriteModules.Shapes.Select(x=>x.Name).ToArray());r.padding=Mathf.Max(0,EditorGUILayout.FloatField("Padding",r.padding));if(r.shape=="Rounded Rectangle")r.cornerRadius=Mathf.Max(0,EditorGUILayout.FloatField("Corner radius",r.cornerRadius));if(r.shape=="Star"||r.shape=="Spark")r.shapeParameter=EditorGUILayout.Slider("Inner ratio",r.shapeParameter,.1f,.95f);r.feather=EditorGUILayout.Slider("Edge softness",r.feather,.1f,12);
            if(r.width!=previousWidth||r.height!=previousHeight||r.shape!=previousShape)
            {
                SharedSpritePresets.ResetEffectLayout(r);comparisonSize=r.effectLayoutSize;
                dirty=true;comparisonDirty=true;forcePresetPreview=true;
            }
            if(SpriteExport.GeneratedFrame(r))
                r.paddingAsShapeInset=ModularUIEffects.DesignerDropdown.Popup("Padding mode",r.paddingAsShapeInset?1:0,new[]{"Canvas margin","Shape inset"})==1;
            if(!string.IsNullOrEmpty(r.sourceSpriteGuid))
            {
                EditorGUILayout.HelpBox("This loaded recipe references an existing sprite.",MessageType.Info);
                if(GUILayout.Button("Use generated shape")){r.sourceSpriteGuid="";r.sourceSpriteId=0;dirty=true;comparisonDirty=true;}
            }
            DrawRuntimeEffects();
            GUILayout.Label("Import settings",EditorStyles.boldLabel);GeneratedUIAtlas.Auto=EditorGUILayout.Toggle("Automatically add to atlas",GeneratedUIAtlas.Auto);using(new EditorGUI.DisabledScope(r.nineSlice&&r.autoSlice)) {float ppu=EditorGUILayout.FloatField("Pixels per unit",SpriteExport.EffectivePPU(r));if(!r.nineSlice||!r.autoSlice)r.pixelsPerUnit=Mathf.Max(1,ppu);}r.nineSlice=EditorGUILayout.Toggle("Nine-slice",r.nineSlice);if(r.nineSlice){r.autoSlice=EditorGUILayout.Toggle("Automatic slicing (borders + PPU)",r.autoSlice);EnsureAutomaticLayout();if(r.autoSlice){EditorGUILayout.HelpBox("Automatic PPU matches the export to the effect layout size. Set the layout size to your target button size.",MessageType.Info);using(new EditorGUI.DisabledScope(true))EditorGUILayout.Vector4Field("Estimated L B R T",SpriteExport.SliceBorders(r));}else{r.slice=EditorGUILayout.Vector4Field("Left Bottom Right Top",r.slice);r.slice=SpriteExport.SliceBorders(r);}var borders=SpriteExport.SliceBorders(r);float factor=Mathf.Max(1,r.previewReferencePPU)/SpriteExport.EffectivePPU(r);var target=comparisonMode==3||comparisonMode==5?comparisonSize:r.effectLayoutSize;
            if(target.x>0&&target.y>0&&((borders.x+borders.z)*factor>=target.x||(borders.y+borders.w)*factor>=target.y))EditorGUILayout.HelpBox("Slice borders fill the target size; the stretchable center will collapse. Increase the target size or reduce the borders.",MessageType.Warning);
            EditorGUILayout.HelpBox("Green preview guides show the exported slice borders. Guides are not included in the PNG.",MessageType.None);}
            DrawAdvancedRendering();
            if(r.glowEnabled&&r.padding<r.glowRadius)EditorGUILayout.HelpBox("Increase padding if glow is clipped.",MessageType.Info);
        }
        void DrawAdvancedRendering()
        {
            advancedRendering=EditorGUILayout.Foldout(advancedRendering,"Advanced Rendering",true);
            if(!advancedRendering)return;
            recipe.useLegacyBake=ModularUIEffects.DesignerDropdown.Popup("Renderer",recipe.useLegacyBake?1:0,new[]{"Runtime shader","Legacy compatibility"})==1;
            if(!RuntimeSpritePreview.IsSupported)EditorGUILayout.HelpBox("Keep Runtime shader selected for neutral RGB masks. Compatibility rendering is selected automatically in SRP; explicit legacy mode retains its existing recipe semantics.",MessageType.Info);
            recipe.autoEffectPadding=EditorGUILayout.ToggleLeft("Fit expanded effects into output",recipe.autoEffectPadding);
            if(SpriteExport.GeneratedFrame(recipe))
            {
                using(new EditorGUI.DisabledScope(!recipe.autoEffectPadding||!recipe.previewExpand))
                    recipe.preserveOuterEffectsAtZeroPadding=EditorGUILayout.ToggleLeft("Preserve outer effects (auto fit)",recipe.preserveOuterEffectsAtZeroPadding);
                if(!SpriteExport.PreserveOuter(recipe))EditorGUILayout.HelpBox("Fixed frame: outward effects beyond the render area are clipped. Enable Preserve outer effects (auto fit) to reserve room for them.",MessageType.Info);
            }

            recipe.previewEdgeMode=(int)(EdgeRenderingMode)ModularUIEffects.DesignerDropdown.EnumPopup("Edge rendering",(EdgeRenderingMode)recipe.previewEdgeMode);
            recipe.previewHighQuality=ModularUIEffects.DesignerDropdown.Popup("Export quality",recipe.previewHighQuality?1:0,new[]{"Standard","High"})==1;
            if(GeneratorRuntimeEffects.Read(recipe).Any(m=>m.enabled&&m is ExtrusionEffect))EditorGUILayout.HelpBox("Extrusion uses full depth sampling in the generator, even when Optimized edge rendering is selected.",MessageType.Info);


            recipe.supersampling=EditorGUILayout.IntSlider("Supersampling",Mathf.Clamp(recipe.supersampling,1,4),1,4);
            recipe.previewReferencePPU=Mathf.Max(1,EditorGUILayout.FloatField("Canvas reference PPU",recipe.previewReferencePPU));
            if(recipe.previewScalingMode==(int)EffectScalingMode.ScreenPixels)recipe.previewScreenScale=Vector2.Max(Vector2.one*.001f,EditorGUILayout.Vector2Field("Source screen scale",recipe.previewScreenScale));
            fullResolutionPreview=ModularUIEffects.DesignerDropdown.Popup("Preview resolution",fullResolutionPreview?1:0,new[]{"Fast","Full"})==1;
        }
        void DrawLegacyStyle(SpriteRecipe r)
        {
            using(new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                if(GUILayout.Button("Reset to neutral shape styling"))
                { SharedSpritePresets.ResetNativeStyle(r); effectPreset=-1; dirty=true;comparisonDirty=true;GUIUtility.ExitGUI(); }
            GUILayout.Label("Legacy Fill & Border",EditorStyles.boldLabel);
            string[] fills=SpriteModules.Fills.Select(x=>x.Name).ToArray();
            r.fill=Choose("Fill",r.fill,fills);r.color=EditorGUILayout.ColorField("Solid color",r.color);r.top=EditorGUILayout.ColorField("Gradient top / center",r.top);r.bottom=EditorGUILayout.ColorField("Gradient bottom / edge",r.bottom);r.angle=EditorGUILayout.Slider("Gradient angle",r.angle,-180,180);
            r.borderWidth=Mathf.Max(0,EditorGUILayout.FloatField("Border width",r.borderWidth));r.borderFill=Choose("Border fill",r.borderFill,fills);r.borderColor=EditorGUILayout.ColorField("Border solid color",r.borderColor);
            if(r.fill=="Metallic"||r.borderFill=="Metallic"){
                GUILayout.Label("Metallic palette",EditorStyles.boldLabel);r.metalTop=EditorGUILayout.ColorField("Top",r.metalTop);r.metalDark=EditorGUILayout.ColorField("Dark band",r.metalDark);r.metalHighlight=EditorGUILayout.ColorField("Reflection",r.metalHighlight);r.metalBottom=EditorGUILayout.ColorField("Bottom",r.metalBottom);r.reflection=EditorGUILayout.Slider("Reflection position",r.reflection,.05f,.9f);r.reflectionWidth=EditorGUILayout.Slider("Reflection width",r.reflectionWidth,.01f,.3f);}
            GUILayout.Label("Legacy Effects",EditorStyles.boldLabel);r.glowEnabled=EditorGUILayout.Toggle("Outer glow",r.glowEnabled);if(r.glowEnabled){r.glowColor=EditorGUILayout.ColorField("Glow color",r.glowColor);r.glowRadius=Mathf.Max(.01f,EditorGUILayout.FloatField("Glow radius",r.glowRadius));}
            r.shadowEnabled=EditorGUILayout.Toggle("Shadow",r.shadowEnabled);if(r.shadowEnabled){r.shadowColor=EditorGUILayout.ColorField("Shadow color",r.shadowColor);r.shadowRadius=Mathf.Max(.01f,EditorGUILayout.FloatField("Shadow radius",r.shadowRadius));r.shadowOffset=EditorGUILayout.Vector2Field("Shadow offset",r.shadowOffset);}
            var modules = new System.Collections.Generic.List<object>{SpriteModules.Shape(r.shape),SpriteModules.Fill(r.fill),SpriteModules.Fill(r.borderFill)};
            foreach(var layer in SpriteModules.Layers)modules.Add(layer);
            foreach(var module in modules.Distinct())if(module is ISpriteModuleGUI custom)custom.DrawSettings(r);
            }
        }
        void SetMaskOutline(bool value)
        {
            maskOutlineOnly=value;
            if(value){maskBorderEnabled=true;if(maskBorderStrength<=0)maskBorderStrength=1;}
            comparisonDirty=true;Repaint();
        }
        UIBakedSprite.StyleData CaptureMaskStyle() => new UIBakedSprite.StyleData{appearanceStyle=maskAppearanceStyle,fill=maskFill,border=maskBorder,highlightColor=maskHighlightColor,highlight=maskHighlight,shadow=maskShadow,contrast=maskContrast,brightness=maskBrightness,saturation=maskSaturation,borderBrightness=maskBorderBrightness,borderStrength=maskBorderStrength,adaptive=maskAdaptive,borderEnabled=maskBorderEnabled,bevelLighting=maskBevelLighting,outlineOnly=maskOutlineOnly,fillGradient=maskFillGradient,borderGradient=maskBorderGradient,shine=maskShine};
        void ApplyMaskAppearance(BakedAppearanceStyle style)
        {
            var data=CaptureMaskStyle();BakedAppearance.Apply(data,style);
            ApplyTintStyleJson(ModularPresetLibrary.WithPalette(JsonUtility.ToJson(data),maskPalette));
        }
        void SaveTintStyle()
        {
            string path=EditorUtility.SaveFilePanel("Save baked style",Application.dataPath,recipe.name+"_TintStyle","json");if(string.IsNullOrEmpty(path))return;
            File.WriteAllText(path,ModularPresetLibrary.WithPalette(JsonUtility.ToJson(CaptureMaskStyle(),true),maskPalette));AssetDatabase.Refresh();
        }
        void LoadTintStyle()
        {
            string path=EditorUtility.OpenFilePanel("Load baked style",Application.dataPath,"json");if(string.IsNullOrEmpty(path))return;
            try { ApplyTintStyleJson(File.ReadAllText(path),Path.GetFileNameWithoutExtension(path)); } catch(Exception e) { error=e.Message; }
        }
        void ApplyTintStyleJson(string json, string name = null)
        {
            try{var data=new UIBakedSprite.StyleData();JsonUtility.FromJsonOverwrite(json,data);if(data.version!=1||data.fillGradient==null||data.borderGradient==null||data.shine==null)throw new ArgumentException("Invalid baked style.");
            maskDefaultBorder=BakedBorderData.FromStyle(data);hasMaskDefaultBorder=true;maskPalette=ModularPresetLibrary.StylePalette(json,name);maskFill=data.fill;maskBorder=data.border;maskHighlightColor=data.highlightColor;maskHighlight=data.highlight;maskShadow=data.shadow;maskContrast=data.contrast;maskBrightness=data.brightness;maskSaturation=data.saturation;maskBorderBrightness=data.borderBrightness;maskBorderStrength=data.borderStrength;maskAdaptive=data.adaptive;maskBorderEnabled=data.borderEnabled;maskBevelLighting=data.bevelLighting;maskOutlineOnly=data.outlineOnly;maskAppearanceStyle=Enum.IsDefined(typeof(BakedAppearanceStyle),data.appearanceStyle)?data.appearanceStyle:BakedAppearanceStyle.Custom;maskFillGradient=data.fillGradient;maskBorderGradient=data.borderGradient;maskShine=data.shine;comparisonDirty=true;Repaint();}catch(Exception e){error=e.Message;}
        }
        static void DrawTintGradient(string label,BakedGradient g)
        {
            g.mode=(BakedGradientMode)ModularUIEffects.DesignerDropdown.EnumPopup(label+" gradient",g.mode);
            if(g.mode==BakedGradientMode.Solid)return;
            g.bottom=EditorGUILayout.ColorField(label+" bottom / left",g.bottom);
            if(label=="Fill")g.bottom.a=EditorGUILayout.Slider(new GUIContent("Gradient Alpha","Bottom/left opacity relative to Fill Alpha."),g.bottom.a,0f,1f);
            if(g.mode==BakedGradientMode.Angled||g.mode==BakedGradientMode.Metallic)g.angle=EditorGUILayout.Slider(label+" angle",g.angle,0,360);
            if(g.mode==BakedGradientMode.Metallic)g.metallicStrength=EditorGUILayout.Slider(label+" metallic strength",g.metallicStrength,0,1);
        }
        static string Choose(string label,string current,string[] values){int i=Array.IndexOf(values,current);return values[ModularUIEffects.DesignerDropdown.Popup(label,Mathf.Max(0,i),values)];}
        void Refresh(){comparisonDirty=true;try{var t=SpriteRendererCore.Generate(recipe,fullResolutionPreview?2048:384);if(preview)DestroyImmediate(preview);preview=t;dirty=false;error=null;}catch(Exception e){error=e.Message;dirty=false;}Repaint();}
        void RenderComparison()
        {
            comparisonDirty=false;
            Texture2D reference=null,baked=null,result=null;
            try
            {
                var r=JsonUtility.FromJson<SpriteRecipe>(JsonUtility.ToJson(recipe));
                r.pixelsPerUnit=SpriteExport.EffectivePPU(r);
                int w=Mathf.Clamp(r.width,8,2048),h=Mathf.Clamp(r.height,8,2048);
                if(comparisonMode==6)
                {
                    result=BakedMaskExport.Preview(r,maskFill,maskBorder,maskHighlight,maskHighlightColor,maskShadow,maskContrast,maskBrightness,maskSaturation,maskBorderBrightness,maskAdaptive,maskFillGradient,maskBorderGradient,maskBorderEnabled,maskBorderStrength,maskBevelLighting,maskShine,maskShineTime,maskOutlineOnly);
                    if(comparison)DestroyImmediate(comparison);comparison=result;result=null;error=null;Repaint();return;
                }
                baked=SpriteRendererCore.Generate(r);
                if(comparisonMode==1||comparisonMode==4)
                {
                    r.supersampling=1;reference=SpriteRendererCore.Generate(r);
                    if(comparisonMode==1){result=reference;reference=null;}
                    else
                    {
                        var compareRecipe=JsonUtility.FromJson<SpriteRecipe>(JsonUtility.ToJson(r));compareRecipe.nineSlice=false;compareRecipe.sourceTint=Color.white;compareRecipe.autoEffectPadding=false;compareRecipe.effectJson="";compareRecipe.effectLayoutSize=new Vector2(w,h);
                        var displayed=RuntimeSpritePreview.Render(baked,compareRecipe,w,h,true);
                        var a=reference.GetPixels();var b=displayed.GetPixels();DestroyImmediate(displayed);var diff=new Color[a.Length];double sum=0;
                        for(int i=0;i<a.Length;i++){float d=Mathf.Max(Mathf.Abs(a[i].a-b[i].a),Mathf.Max(Mathf.Abs(a[i].r*a[i].a-b[i].r*b[i].a),Mathf.Max(Mathf.Abs(a[i].g*a[i].a-b[i].g*b[i].a),Mathf.Abs(a[i].b*a[i].a-b[i].b*b[i].a))));sum+=d;diff[i]=new Color(Mathf.Clamp01(d*4),0,0,1);}
                        result=new Texture2D(w,h,TextureFormat.RGBA32,false);result.SetPixels(diff);result.Apply();Debug.Log("Modular UI mean pixel difference (1x runtime vs baked Image): "+(sum/a.Length).ToString("F5"));
                    }
                }
                else
                {
                    var borders=SpriteExport.SliceBorders(r);r.autoSlice=false;r.slice=borders;r.sourceSpriteGuid="";r.sourceSpriteId=0;r.effectJson="";r.autoEffectPadding=false;r.supersampling=1;r.nineSlice=comparisonMode==3||(comparisonMode==5&&recipe.nineSlice);r.sourceTint=comparisonMode==5?comparisonTint:Color.white;
                    r.effectLayoutSize=comparisonMode==2?new Vector2(w,h):Vector2.Max(Vector2.one,comparisonSize);
                    int tw=comparisonMode==2?w:Mathf.Clamp(Mathf.RoundToInt(r.effectLayoutSize.x),8,2048),th=comparisonMode==2?h:Mathf.Clamp(Mathf.RoundToInt(r.effectLayoutSize.y),8,2048);
                    result=RuntimeSpritePreview.Render(baked,r,tw,th,true);
                }
                if(comparison)DestroyImmediate(comparison);comparison=result;result=null;error=null;
            }
            catch(Exception ex){error=ex.Message;}
            finally{if(reference)DestroyImmediate(reference);if(baked)DestroyImmediate(baked);if(result)DestroyImmediate(result);}
            Repaint();
        }
        void DrawSliceGuides(Rect fit)
        {
            if(Event.current.type!=EventType.Repaint)return;
            var s=SpriteExport.SliceBorders(recipe);
            float w=Mathf.Clamp(recipe.width,8,2048),h=Mathf.Clamp(recipe.height,8,2048);
            float left=fit.xMin+fit.width*s.x/w,right=fit.xMax-fit.width*s.z/w;
            float top=fit.yMin+fit.height*s.w/h,bottom=fit.yMax-fit.height*s.y/h;
            var color=new Color(.2f,1f,.4f,1f);
            if(s.x>0)EditorGUI.DrawRect(new Rect(left-.5f,fit.yMin,1,fit.height),color);
            if(s.z>0)EditorGUI.DrawRect(new Rect(right-.5f,fit.yMin,1,fit.height),color);
            if(s.w>0)EditorGUI.DrawRect(new Rect(fit.xMin,top-.5f,fit.width,1),color);
            if(s.y>0)EditorGUI.DrawRect(new Rect(fit.xMin,bottom-.5f,fit.width,1),color);
        }
        void DrawChecker(Rect rect){if(!checker){checker=new Texture2D(2,2,TextureFormat.RGBA32,false);checker.SetPixels(new[]{new Color(.28f,.28f,.28f),new Color(.4f,.4f,.4f),new Color(.4f,.4f,.4f),new Color(.28f,.28f,.28f)});checker.Apply();checker.filterMode=FilterMode.Point;checker.wrapMode=TextureWrapMode.Repeat;checker.hideFlags=HideFlags.HideAndDontSave;}GUI.DrawTextureWithTexCoords(rect,checker,new Rect(0,0,rect.width/20,rect.height/20));}
        void Load(){string p=EditorUtility.OpenFilePanel("Load sprite recipe",Application.dataPath,"json");if(string.IsNullOrEmpty(p))return;try{SetRecipe(SharedSpritePresets.LoadJson(File.ReadAllText(p),Path.GetFileNameWithoutExtension(p),recipe));preset=-1;effectPreset=-1;}catch(Exception e){error=e.Message;}}
        void SaveRecipe(){string p=EditorUtility.SaveFilePanel("Save sprite recipe",Application.dataPath,recipe.name,"json");if(string.IsNullOrEmpty(p))return;try{File.WriteAllText(p,JsonUtility.ToJson(recipe,true));AssetDatabase.Refresh();}catch(Exception e){error=e.Message;}}
        void ExportTintMask()
        {
            string path=EditorUtility.SaveFilePanelInProject("Export baked mask",recipe.name+"_TintMask","png","Choose an output asset for the baked mask.");
            if(string.IsNullOrEmpty(path))return;
            try{BakedMaskExport.Save(recipe,path);error=null;}catch(Exception ex){error=ex.Message;Debug.LogException(ex);}
        }
        void Export(){string p=EditorUtility.SaveFilePanelInProject("Save sprite",recipe.name,"png","Choose output location");if(string.IsNullOrEmpty(p))return;try{SpriteExport.Save(recipe,p);error=null;}catch(Exception e){error=e.Message;Debug.LogException(e);}}
    }
}
