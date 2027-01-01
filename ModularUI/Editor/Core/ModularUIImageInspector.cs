using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ModularUIEffects
{
    [CustomEditor(typeof(ModularUIImage)), CanEditMultipleObjects]
    public sealed class ModularUIImageInspector : Editor
    {
        Editor backendEditor;
        bool advancedOpen, statusOpen, pulseOpen, dissolveOpen;
        ModularUIImage Owner => (ModularUIImage)target;
        void OnEnable()
        {
            Undo.undoRedoPerformed += OnUndo;
            var pending=targets.OfType<ModularUIImage>().Where(o=>o && !o.Initialized && !EditorUtility.IsPersistent(o)).ToArray();
            if(pending.Length>0 && !EditorApplication.isPlayingOrWillChangePlaymode)EditorApplication.delayCall+=()=>
            {
                if(EditorApplication.isPlayingOrWillChangePlaymode)return;
                foreach(var o in pending)if(o && !o.Initialized && o.gameObject.scene.IsValid() && (o.IsText || (o.GetComponent<Image>() && o.GetComponent<Image>().sprite)))Initialize(o);
            };
        }
        void OnDisable() { Undo.undoRedoPerformed -= OnUndo; if (backendEditor) DestroyImmediate(backendEditor); }
        void OnUndo() { foreach(var owner in targets.OfType<ModularUIImage>()) if(owner && owner.Initialized) owner.Refresh(); Repaint(); }
        static Object[] AffectedObjects(ModularUIImage owner)
        {
            var objects=new Object[]{owner,owner.GetComponent<Image>(),owner.GetComponent<TextMeshProUGUI>(),owner.Baked,owner.BakedText,owner.LiveEffects}.Where(o=>o);
            var range=owner.GetComponent<ModularUIRangeControl>();
            if(range)objects=objects.Concat(range.GetComponentsInChildren<Component>(true).Where(c=>c is RectTransform || c is Image || c is ModularUIImage || c is UIBakedSprite || c is UISpriteEffects || c is ModularUIRangeControl || c is Slider).Cast<Object>());
            return objects.Distinct().ToArray();
        }
        internal static void Record(ModularUIImage owner, string label)
        {
            Undo.RecordObjects(AffectedObjects(owner),label);
        }
        internal static void Persist(ModularUIImage owner)
        {
            foreach(var obj in AffectedObjects(owner))
            {
                if(!obj)continue;
                EditorUtility.SetDirty(obj);
                PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
            }
        }
        static Sprite FindDefaultSprite(bool mask)
        {
            var sprites=BakedAtlasPicker.Discover(mask).Values.SelectMany(x=>x).Distinct().ToArray();
            var names=mask?new[]{"SoftPanel_TintMask","SoftButton_TintMask"}:new[]{"RoundedRectangle","Rectangle"};
            foreach(var name in names)
            {
                var sprite=sprites.Where(x=>x && x.name==name)
                    .OrderByDescending(x=>AssetDatabase.GetAssetPath(x).StartsWith("Assets/ModularUIAtlases/DefaultSprites/",System.StringComparison.Ordinal))
                    .ThenBy(x=>AssetDatabase.GetAssetPath(x)).FirstOrDefault();
                if(sprite)return sprite;
            }
            return null;
        }
        internal static void Initialize(ModularUIImage owner)
        {
            if(owner.IsText)
            {
                var text=owner.GetComponent<TextMeshProUGUI>();
                var baked=owner.GetComponent<UIBakedText>();
                var effects=owner.GetComponent<UISpriteEffects>();
                bool preferBaked=baked && baked.enabled;
                Undo.RecordObjects(new Object[]{owner,text,baked,effects}.Where(o=>o).ToArray(),"Initialize Modular UI Text");
                if(effects)effects.enabled=false;
                if(!baked)
                {
                    baked=Undo.AddComponent<UIBakedText>(owner.gameObject);
                    baked.outlineWidth=0; baked.metallicStrength=0; baked.bevelStrength=0; baked.shadowStrength=0; baked.shadowDepth=0;
                }
                baked.enabled=false;
                if(!effects) { effects=Undo.AddComponent<UISpriteEffects>(owner.gameObject); foreach(var module in effects.modules)module.enabled=false; }
                effects.enabled=false;
                owner.BindTextBackends(baked,effects,preferBaked);
                baked.hideFlags|=HideFlags.HideInInspector; effects.hideFlags|=HideFlags.HideInInspector;
                Persist(owner); return;
            }
            var image=owner.GetComponent<Image>();
            if(!image)return;
            var tint=owner.GetComponent<UIBakedSprite>();
            var live=owner.GetComponent<UISpriteEffects>();
            if(live && live.IsBaked) { EditorUtility.DisplayDialog("Restore live effects", "Restore the baked component before conversion.","OK"); return; }
            bool useTint=ModularUIImage.LooksLikeMask(image.sprite) || (tint && owner.bakedSprite && image.sprite==owner.bakedSprite);
            bool empty=!image.sprite && !image.overrideSprite;
            Sprite defaultMask=null, defaultNormal=null;
            if(empty)
            {
                defaultMask=owner.bakedSprite?owner.bakedSprite:FindDefaultSprite(true);
                defaultNormal=owner.normalSprite?owner.normalSprite:FindDefaultSprite(false);
            }
            Undo.RecordObjects(new Object[]{owner,image},"Initialize Modular UI Image");
            if(tint)Undo.RecordObject(tint,"Initialize Modular UI Image");
            if(live) { Undo.RecordObject(live,"Initialize Modular UI Image"); live.enabled=false; }
            if(!tint)tint=Undo.AddComponent<UIBakedSprite>(owner.gameObject);
            tint.enabled=false;
            if(!live)live=Undo.AddComponent<UISpriteEffects>(owner.gameObject);
            live.enabled=false;
            if(empty)
            {
                owner.bakedSprite=defaultMask;
                owner.normalSprite=defaultNormal;
                useTint=defaultMask;
                var source=useTint?defaultMask:defaultNormal;
                if(source)
                {
                    image.overrideSprite=null;
                    image.sprite=source;
                    image.type=source.border.sqrMagnitude>0?Image.Type.Sliced:Image.Type.Simple;
                }
                else Debug.LogWarning("No default Modular UI shape found. Create Default UI Atlases and assign a source sprite.",owner);
            }
            owner.BindBackends(tint,live,useTint);
            tint.hideFlags|=HideFlags.HideInInspector; live.hideFlags|=HideFlags.HideInInspector;
            Persist(owner);
        }
        public override void OnInspectorGUI()
        {
            if(targets.Length>1) { DrawMultiple(); return; }
            var owner=Owner;
            if(!owner.Initialized)
            {
                EditorGUILayout.HelpBox("Initialize to reuse existing effects and tint settings. Both source sprite types can be assigned independently.",MessageType.Info);
                if(GUILayout.Button("Initialize / Adopt Existing Components") && (owner.IsText || ModularUIConversionAtlasCheck.Ensure()))Initialize(owner);
                return;
            }

            DrawMode(new[]{owner});
            if(owner.IsText) { DrawText(new[]{owner}); return; }
            DrawStatus(owner);
            DrawSpriteStyle(new[]{owner});
            if(owner.mode==ModularImageMode.Hybrid)
            {
                serializedObject.Update();
                EditorGUILayout.Space(5);
                EditorGUILayout.LabelField("Hybrid Effects",EditorStyles.boldLabel);
                if(owner.ResolveMode()==ModularImageMode.LiveEffects)EditorGUILayout.HelpBox("These settings apply to the baked source in Hybrid mode.",MessageType.Info);
                DrawHybridEffect(ref pulseOpen,"Pulse","pulse","minimumOpacity","minimumBrightness","maximumBrightness","cyclesPerSecond");
                DrawHybridEffect(ref dissolveOpen,"Dissolve","dissolve","amount","edgeWidth","cellCount","edgeColor");
                if(serializedObject.hasModifiedProperties)
                {
                    Record(owner,"Change Hybrid Effects");
                    serializedObject.ApplyModifiedProperties(); owner.Refresh(); Persist(owner);
                }
            }
            EditorGUILayout.Space(5);
            advancedOpen = EditorGUILayout.Foldout(advancedOpen,"Advanced",true);
            if(!advancedOpen) return;
            statusOpen=EditorGUILayout.Foldout(statusOpen,"Rendering Diagnostics",true);
            if(statusOpen)DrawStatus(owner,true);
            if(GUILayout.Button("Refresh Renderer")) { Record(owner,"Refresh Modular UI Image"); owner.Refresh(); Persist(owner); }
            bool revealed=(owner.Baked.hideFlags & HideFlags.HideInInspector)==0 && (owner.LiveEffects.hideFlags & HideFlags.HideInInspector)==0;
            bool show=EditorGUILayout.Toggle("Show Backend Components",revealed);
            if(show!=revealed)
            {
                Record(owner,"Backend Visibility");
                if(show) { owner.Baked.hideFlags &= ~HideFlags.HideInInspector; owner.LiveEffects.hideFlags &= ~HideFlags.HideInInspector; }
                else { owner.Baked.hideFlags |= HideFlags.HideInInspector; owner.LiveEffects.hideFlags |= HideFlags.HideInInspector; }
                Persist(owner);
            }
            if(GUILayout.Button("Detach Controller") && EditorUtility.DisplayDialog("Detach Controller", "Keep the active backend? Hybrid pulse and dissolve require the controller.", "Detach", "Cancel"))
            {
                var tint=owner.Baked; var live=owner.LiveEffects;
                bool useLive=owner.ActiveMode==ModularImageMode.LiveEffects;
                Record(owner,"Detach Modular UI Image");
                tint.hideFlags &= ~HideFlags.HideInInspector; live.hideFlags &= ~HideFlags.HideInInspector;
                Undo.DestroyObjectImmediate(owner);
                tint.enabled=!useLive; live.enabled=useLive;
                EditorUtility.SetDirty(tint); EditorUtility.SetDirty(live);
                GUIUtility.ExitGUI();
            }
        }
        void DrawMultiple()
        {
            var owners=targets.OfType<ModularUIImage>().Where(o=>o).ToArray();
            EditorGUILayout.LabelField("Selected Objects",owners.Length.ToString(),EditorStyles.boldLabel);
            if(owners.Any(o=>!o.Initialized))
            {
                EditorGUILayout.HelpBox("Initialize the remaining objects before editing the selection.",MessageType.Info);
                if(GUILayout.Button("Initialize Selected Objects") && (owners.All(o=>o.IsText) || ModularUIConversionAtlasCheck.Ensure()))
                    foreach(var o in owners) if(!o.Initialized) Initialize(o);
                return;
            }
            DrawMode(owners);
            var modes=owners.Select(o=>o.ActiveMode).Distinct().ToArray();
            EditorGUILayout.LabelField("Last Applied Mode",modes.Length==1?modes[0].ToString():"Mixed");
            foreach(var warning in owners.Select(o=>o.Status).Where(x=>!string.IsNullOrEmpty(x)).Distinct())
                EditorGUILayout.HelpBox(warning,MessageType.Warning);
            if(owners.Any(o=>o.IsText)) { if(owners.All(o=>o.IsText))DrawText(owners); else EditorGUILayout.HelpBox("Select only Images or only Text to edit appearance.",MessageType.Info); return; }
            DrawSpriteStyle(owners);
            if(owners.All(o=>o.mode==ModularImageMode.Hybrid))
            {
                serializedObject.Update();
                EditorGUILayout.Space(5);
                EditorGUILayout.LabelField("Hybrid Effects",EditorStyles.boldLabel);
                DrawHybridEffect(ref pulseOpen,"Pulse","pulse","minimumOpacity","minimumBrightness","maximumBrightness","cyclesPerSecond");
                DrawHybridEffect(ref dissolveOpen,"Dissolve","dissolve","amount","edgeWidth","cellCount","edgeColor");
                if(serializedObject.hasModifiedProperties)
                {
                    foreach(var o in owners) Record(o,"Change Selected Hybrid Effects");
                    serializedObject.ApplyModifiedProperties();
                    foreach(var o in owners) { o.Refresh(); Persist(o); }
                }
            }
            advancedOpen=EditorGUILayout.Foldout(advancedOpen,"Advanced",true);
            if(advancedOpen && GUILayout.Button("Refresh Selected Renderers"))
                foreach(var o in owners) { Record(o,"Refresh Selected Renderers"); o.Refresh(); Persist(o); }
        }
        static Sprite ModeSource(ModularUIImage owner, bool mask, Sprite[] catalog)
        {
            var role=ModularUIThemeGenerator.GuessRole(owner);
            var name=owner.name.ToLowerInvariant();
            bool circle=name.Contains("circle") || name.Contains("round icon");
            bool button=role==ModularPaletteRole.Button || name.Contains("button") || name.EndsWith("btn");
            bool input=role==ModularPaletteRole.Input || name.Contains("input");
            var preferred=mask?(circle?"CircleButton_TintMask":input?"InputField_TintMask":button?"SoftButton_TintMask":"SoftPanel_TintMask"):(circle?"Circle":button?"RoundedButton":"RoundedRectangle");
            return catalog.FirstOrDefault(x=>x && x.name==preferred) ?? catalog.FirstOrDefault(x=>x && x.name==(mask?"SoftPanel_TintMask":"RoundedRectangle")) ?? catalog.FirstOrDefault(x=>x);
        }
        static bool NeedsSource(ModularUIImage o, ModularImageMode mode, bool mask)
        {
            if(o.IsText)return false;
            return mask ? (mode==ModularImageMode.Baked || mode==ModularImageMode.Hybrid) && !o.bakedSprite : mode==ModularImageMode.LiveEffects && !o.normalSprite;
        }
        void DrawMode(ModularUIImage[] owners)
        {
            var current=owners[0].ResolveMode();
            bool mixed=owners.Any(o=>o.ResolveMode()!=current);
            EditorGUI.BeginChangeCheck();
            EditorGUI.showMixedValue=mixed;
            var choices=owners.Any(o=>o.IsText)?new[]{ModularImageMode.Baked,ModularImageMode.LiveEffects}:new[]{ModularImageMode.Baked,ModularImageMode.LiveEffects,ModularImageMode.Hybrid};
            int index=ModularUIEffects.DesignerDropdown.Popup("Mode",System.Array.IndexOf(choices,current),choices.Select(x=>x==ModularImageMode.LiveEffects?"Live Effects":x.ToString()).ToArray());
            var next=index>=0?choices[index]:current;
            EditorGUI.showMixedValue=false;
            if(!EditorGUI.EndChangeCheck())return;
            if(owners.Any(o=>o.LiveEffects.IsBaked))
            { EditorUtility.DisplayDialog("Mode change cancelled","Restore baked live effects before switching.","OK"); return; }
            bool needsMask=owners.Any(o=>NeedsSource(o,next,true));
            bool needsNormal=owners.Any(o=>NeedsSource(o,next,false));
            var masks=needsMask?BakedAtlasPicker.Discover(true).Values.SelectMany(x=>x).Distinct().ToArray():new Sprite[0];
            var normals=needsNormal?BakedAtlasPicker.Discover(false).Values.SelectMany(x=>x).Distinct().ToArray():new Sprite[0];
            if((needsMask && masks.Length==0)||(needsNormal && normals.Length==0))
            {
                int choice=EditorUtility.DisplayDialogComplex("Missing source sprites","Create default atlases, or assign the source manually in Sprite & Style before switching modes.","Create Default Atlases","Cancel","Assign Manually");
                if(choice!=0)return;
                var selection=Selection.objects;
                try { ModularUISprites.DefaultUIAtlasCreator.Create(); }
                finally { Selection.objects=selection; }
                if(needsMask)masks=BakedAtlasPicker.Discover(true).Values.SelectMany(x=>x).Distinct().ToArray();
                if(needsNormal)normals=BakedAtlasPicker.Discover(false).Values.SelectMany(x=>x).Distinct().ToArray();
            }
            var plannedMasks=owners.Select(o=>NeedsSource(o,next,true)?ModeSource(o,true,masks):o.bakedSprite).ToArray();
            var plannedNormals=owners.Select(o=>NeedsSource(o,next,false)?ModeSource(o,false,normals):o.normalSprite).ToArray();
            for(int i=0;i<owners.Length;i++)
            {
                if((NeedsSource(owners[i],next,true)&&!plannedMasks[i]) || (NeedsSource(owners[i],next,false)&&!plannedNormals[i]) ||
                   (!owners[i].IsText && !ModularUIImage.ValidateSources(next,plannedNormals[i],plannedMasks[i],out var reason)) || (owners[i].IsText && next==ModularImageMode.Baked && !owners[i].CanUseBakedText()))
                { EditorUtility.DisplayDialog("Mode change cancelled","A compatible source or shader is missing. Check Sprite & Style and try again.","OK"); return; }
            }
            Undo.IncrementCurrentGroup();
            int group=Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Change Modular UI Mode");
            for(int i=0;i<owners.Length;i++)
            {
                var o=owners[i]; Record(o,"Change Modular UI Mode");
                o.normalSprite=plannedNormals[i]; o.bakedSprite=plannedMasks[i];
                o.SetMode(next); Persist(o);
            }
            Undo.CollapseUndoOperations(group);
            GUIUtility.ExitGUI();
        }
        void DrawSpriteStyle(ModularUIImage[] owners)
        {
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Sprite & Style",EditorStyles.boldLabel);
            bool allBaked=owners.All(o=>o.ResolveMode()!=ModularImageMode.LiveEffects);
            if(allBaked && owners.All(o=>o.bakedSprite && o.ActiveMode!=ModularImageMode.LiveEffects))
            {
                CreateCachedEditor(owners.Select(o=>(Object)o.Baked).ToArray(),null,ref backendEditor);
                if(backendEditor is UIBakedSpriteInspector bakedEditor)bakedEditor.DrawAtlas();
            }
            serializedObject.Update();
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("normalSprite"));
            bool normalChanged=EditorGUI.EndChangeCheck();
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("bakedSprite"),new GUIContent("Baked Sprite"));
            bool bakedChanged=EditorGUI.EndChangeCheck();
            if(serializedObject.hasModifiedProperties)
            {
                foreach(var o in owners)Record(o,"Change Modular UI Sources");
                serializedObject.ApplyModifiedProperties();
                foreach(var o in owners)
                {
                    o.Refresh();
                    Persist(o);
                }
                // Rebuild the layout on the next GUI event if the backend changes.
                if(allBaked!=owners.All(o=>o.ResolveMode()!=ModularImageMode.LiveEffects))GUIUtility.ExitGUI();
            }
            allBaked=owners.All(o=>o.ResolveMode()!=ModularImageMode.LiveEffects);
            bool allLive=owners.All(o=>o.ResolveMode()==ModularImageMode.LiveEffects);
            if(allBaked && owners.Any(o=>!o.bakedSprite || (o.isActiveAndEnabled && o.ActiveMode==ModularImageMode.LiveEffects)))
            { EditorGUILayout.HelpBox("Assign a Baked Sprite to activate the requested renderer.",MessageType.Info); return; }
            if(!allBaked && !allLive)
            {
                EditorGUILayout.HelpBox("Mixed baked and live backends. Choose a common rendering mode to edit their appearance.",MessageType.Info);
                return;
            }
            CreateCachedEditor(owners.Select(o=>allLive?(Object)o.LiveEffects:o.Baked).ToArray(),null,ref backendEditor);
            var before=owners.Select(o=>o.GetComponent<Image>().sprite).ToArray();
            if(backendEditor is UIBakedSpriteInspector baked)baked.DrawStyleAndEffects(()=>DrawRangeSettings(owners));
            else if(backendEditor)backendEditor.OnInspectorGUI();
            for(int i=0;i<owners.Length;i++)
            {
                var o=owners[i];
                if(before[i]!=o.GetComponent<Image>().sprite)
                {
                    Undo.RecordObject(o,"Capture Atlas Shape");
                    o.CaptureCurrentSource();Persist(o);
                }
            }
        }
        static void DrawRangeSettings(ModularUIImage[] owners)
        {
            var ranges=owners.Select(o=>o.GetComponent<ModularUIRangeControl>()).Where(c=>c).ToArray();
            if(ranges.Length!=owners.Length || ranges.Length==0)return;
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Range Settings",EditorStyles.boldLabel);
            bool radial=ranges.All(c=>c.IsRadial), linear=ranges.All(c=>!c.IsRadial);
            EditorGUILayout.LabelField("Layout",radial?"Radial":linear?"Linear":"Mixed");
            if(ranges.Any(c=>!c.NativeSlider))
            {
                EditorGUILayout.HelpBox("Native Slider is missing. Recreate this range control or add a Slider and configure its values.",MessageType.Warning);
                return;
            }
            if(!radial)return;
            EditorGUILayout.HelpBox("The native Slider owns values and events. Fill Rect and Handle Rect are intentionally empty in radial mode.",MessageType.None);
            var settings=new SerializedObject(ranges.Cast<Object>().ToArray());
            settings.Update();
            EditorGUILayout.PropertyField(settings.FindProperty("clockwise"));
            EditorGUILayout.PropertyField(settings.FindProperty("arcDegrees"),new GUIContent("Arc Degrees"));
            if(settings.hasModifiedProperties)
            {
                foreach(var owner in owners)Record(owner,"Change Radial Range Settings");
                settings.ApplyModifiedProperties();
                foreach(var owner in owners){owner.GetComponent<ModularUIRangeControl>().RefreshGeometry();Persist(owner);}
            }
        }
        void DrawText(ModularUIImage[] owners)
        {
            var modes=owners.Select(o=>o.ResolveMode()).Distinct().ToArray();
            EditorGUILayout.LabelField("Active Renderer",owners.Select(o=>o.ActiveMode).Distinct().Count()==1?owners[0].ActiveMode.ToString():"Mixed");
            if(modes.Length!=1) { EditorGUILayout.HelpBox("Choose a common mode to edit text effects.",MessageType.Info); return; }
            bool live=modes[0]==ModularImageMode.LiveEffects;
            EditorGUILayout.LabelField(live?"Live Effects":"Baked Text",EditorStyles.boldLabel);
            CreateCachedEditor(owners.Select(o=>live?(Object)o.LiveEffects:o.BakedText).ToArray(),null,ref backendEditor);
            if(live && backendEditor)backendEditor.OnInspectorGUI();
            else if(!live)
            {
                var textSettings=new SerializedObject(owners.Select(o=>(Object)o.BakedText).ToArray());
                textSettings.Update();
                foreach(var field in new[]{"palette","outlineColor","outlineWidth","metallicStrength","bevelStrength","reflectionPosition","reflectionWidth","shadowStrength","shadowDepth"})EditorGUILayout.PropertyField(textSettings.FindProperty(field));
                if(textSettings.ApplyModifiedProperties())foreach(var o in owners) { o.Refresh(); Persist(o); }
            }
            advancedOpen=EditorGUILayout.Foldout(advancedOpen,"Advanced",true);
            if(advancedOpen && GUILayout.Button("Refresh Renderer"))foreach(var o in owners) { Record(o,"Refresh Text Renderer"); o.Refresh(); Persist(o); }
        }
        void DrawHybridEffect(ref bool open,string label,string path,params string[] fields)
        {
            var effect=serializedObject.FindProperty(path);
            var enabled=effect?.FindPropertyRelative("enabled");
            if(enabled==null) { EditorGUILayout.HelpBox(label+" settings unavailable.",MessageType.Warning); return; }
            using(new EditorGUILayout.HorizontalScope())
            {
                open=EditorGUILayout.Foldout(open,label,true);
                EditorGUI.BeginChangeCheck();
                bool oldMixed=EditorGUI.showMixedValue;
                EditorGUI.showMixedValue=enabled.hasMultipleDifferentValues;
                bool value=EditorGUILayout.Toggle(enabled.boolValue,GUILayout.Width(20));
                if(EditorGUI.EndChangeCheck()) { enabled.boolValue=value; if(value)open=true; }
                EditorGUI.showMixedValue=oldMixed;
            }
            if(!open)return;
            using(new EditorGUI.IndentLevelScope())
            {
                EditorGUILayout.LabelField("Animation Settings",EditorStyles.miniBoldLabel);
                foreach(var field in fields)
                {
                    var property=effect.FindPropertyRelative(field);
                    if(property!=null)EditorGUILayout.PropertyField(property,true);
                    else EditorGUILayout.HelpBox("Missing setting: "+field,MessageType.Warning);
                }
                if(!enabled.hasMultipleDifferentValues && !enabled.boolValue)EditorGUILayout.LabelField("Disabled — settings retained",EditorStyles.miniLabel);
            }
        }
        void DrawStatus(ModularUIImage owner, bool details=false)
        {
            var image=owner.GetComponent<Image>();
            bool tint=owner.Baked.isActiveAndEnabled, live=owner.LiveEffects.isActiveAndEnabled;
            var baseMaterial=image.material;
            var submitted=image.canvasRenderer.materialCount>0?image.canvasRenderer.GetMaterial(0):null;
            var material=submitted?submitted:baseMaterial;
            string shader=material && material.shader?material.shader.name:"None";
            string actual=!owner.isActiveAndEnabled?"Disabled":tint && live?"Conflict":live?(owner.LiveEffects.ShouldRender?"Live Effects":"Live Effects (suspended)"):tint?(shader=="ModularUI/HybridSprite"?"Hybrid":shader=="ModularUI/BakedSprite"?"Baked":"Baked (shader unconfirmed)"):"Inactive";
            using(new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                if(!details)EditorGUILayout.LabelField("Active Renderer",actual,EditorStyles.boldLabel);
                if(!string.IsNullOrEmpty(owner.Status))EditorGUILayout.HelpBox(owner.Status,MessageType.Warning);
                if(tint && live)EditorGUILayout.HelpBox("Both backends are enabled. Only one should render.",MessageType.Error);
                if(owner.isActiveAndEnabled && owner.ResolveMode()==ModularImageMode.Hybrid && actual!="Hybrid")EditorGUILayout.HelpBox("Hybrid requested but not confirmed by the current material. Check the shader and source; Canvas submission may be pending.",MessageType.Warning);
                if(details)
                {
                    EditorGUILayout.LabelField("Resolved Mode",owner.ResolveMode().ToString());
                    EditorGUILayout.LabelField("Last Applied Mode",owner.ActiveMode.ToString());
                    EditorGUILayout.LabelField("Shader",shader);
                    EditorGUILayout.LabelField("Material Source",submitted?"Canvas (last submitted)":"Image (base material)");
                    EditorGUILayout.LabelField("Material",material?material.name:"None");
                    EditorGUILayout.LabelField("Material Strategy",actual=="Hybrid"?"Private hybrid":live?(owner.LiveEffects.UsesSharedEffectMaterial?"Shared effect cache":owner.LiveEffects.UsesSharedGradient?"Shared gradient":"Not confirmed"):actual=="Baked"?"Shared baked path":"Not confirmed");
                    var sprite=image.overrideSprite?image.overrideSprite:image.sprite;
                    EditorGUILayout.LabelField("Source Sprite",sprite?sprite.name:"None");
                    EditorGUILayout.LabelField("Source Type",!sprite?"None":sprite==owner.bakedSprite||ModularUIImage.LooksLikeMask(sprite)?"RGB mask (declared)":"Normal / unclassified");
                    if(sprite)
                    {
                        int width=Mathf.RoundToInt(sprite.rect.width), height=Mathf.RoundToInt(sprite.rect.height);
                        EditorGUILayout.LabelField("Sprite Size",$"{width} × {height} px");
                        var importer=AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sprite)) as TextureImporter;
                        if(importer!=null)
                        {
                            importer.GetSourceTextureWidthAndHeight(out int sourceWidth,out int sourceHeight);
                            if(sourceWidth!=width || sourceHeight!=height)
                                EditorGUILayout.LabelField("Source Texture Size",$"{sourceWidth} × {sourceHeight} px");
                        }
                        if(sprite.texture && (sprite.packed || sprite.texture.width!=width || sprite.texture.height!=height))
                            EditorGUILayout.LabelField(sprite.packed?"Atlas Texture Size":"Backing Texture Size",$"{sprite.texture.width} × {sprite.texture.height} px");
                    }
                    if(actual=="Hybrid")EditorGUILayout.HelpBox("Hybrid uses a private material; batching may be reduced.",MessageType.Info);
                    EditorGUILayout.LabelField("Baked Backend",tint?"Enabled":"Inactive");
                    EditorGUILayout.LabelField("Live Backend",live?"Enabled":"Inactive");
                }
            }
        }
        static bool CanConvert(GameObject go)
        {
            return go && !EditorUtility.IsPersistent(go) && go.scene.IsValid() && go.scene.isLoaded &&
                UnityEditor.SceneManagement.StageUtility.GetStageHandle(go).Equals(UnityEditor.SceneManagement.StageUtility.GetCurrentStageHandle()) &&
                ((go.GetComponent<Image>() && !go.GetComponent<ModularUIImage>()) ||
                (!go.GetComponent<Image>() && go.GetComponent<TextMeshProUGUI>() && !go.GetComponent<ModularUIImage>()));
        }
        internal static bool CanConvertSelection() => !EditorApplication.isPlayingOrWillChangePlaymode && Selection.gameObjects.Any(CanConvert);
        static GameObject[] ConvertMenuTargets(MenuCommand command)
        {
            var context=command?.context as GameObject;
            var selected=Selection.gameObjects;
            return context && !selected.Contains(context) ? new[]{context} : selected;
        }
        [MenuItem("GameObject/Convert to Modular UI", true, 49)]
        static bool ValidateConvert(MenuCommand command) =>
            !EditorApplication.isPlayingOrWillChangePlaymode && ConvertMenuTargets(command).Any(CanConvert);
        [MenuItem("GameObject/Convert to Modular UI", false, 49)]
        static void ConvertContext(MenuCommand command) => ConvertObjects(ConvertMenuTargets(command));

        // Same conversion as Quick Start, with Hierarchy context menu priority.
        [MenuItem("GameObject/Modular UI/Add Component/Modular UI Image", false, 10)]
        static void AddModularUIImageContext(MenuCommand command) => ConvertContext(command);
        [MenuItem("GameObject/Modular UI/Add Component/Modular UI Image", true, 10)]
        static bool ValidateAddModularUIImageContext(MenuCommand command) => ValidateConvert(command);
        internal static void ConvertSelected() => ConvertObjects(Selection.gameObjects);
        static void ConvertObjects(GameObject[] candidates)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var objects = candidates.Where(CanConvert).Distinct().ToArray();
            if (objects.Length == 0) return;
            if (objects.Any(go => go.GetComponent<Image>() && !go.GetComponent<Image>().sprite) && !ModularUIConversionAtlasCheck.Ensure()) return;
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Convert to Modular UI");
            try
            {
                foreach (var go in objects)
                {
                    if (!CanConvert(go)) continue;
                    var live = go.GetComponent<UISpriteEffects>();
                    if (live && live.IsBaked) { Debug.LogWarning("Restore baked live effects before conversion.",go); continue; }
                    var owner = Undo.AddComponent<ModularUIImage>(go);
                    if (!owner.Initialized) Initialize(owner);
                }
            }
            finally { Undo.CollapseUndoOperations(group); }
        }
    }
}
