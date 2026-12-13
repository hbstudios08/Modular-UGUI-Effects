using System.Linq;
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
        void OnEnable() { Undo.undoRedoPerformed += OnUndo; }
        void OnDisable() { Undo.undoRedoPerformed -= OnUndo; if (backendEditor) DestroyImmediate(backendEditor); }
        void OnUndo() { foreach(var owner in targets.OfType<ModularUIImage>()) if(owner && owner.Initialized) owner.Refresh(); Repaint(); }
        static void Record(ModularUIImage owner, string label)
        {
            Undo.RecordObjects(new Object[]{owner,owner.GetComponent<Image>(),owner.Baked,owner.LiveEffects}.Where(o=>o).ToArray(),label);
        }
        static void Persist(ModularUIImage owner)
        {
            foreach(var obj in new Object[]{owner,owner.GetComponent<Image>(),owner.Baked,owner.LiveEffects})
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
            var image=owner.GetComponent<Image>();
            var tint=owner.GetComponent<UIBakedSprite>();
            var live=owner.GetComponent<UISpriteEffects>();
            if(live && live.IsBaked) { EditorUtility.DisplayDialog("Restore live effects", "Restore the baked component before conversion.","OK"); return; }
            bool useTint=(tint && tint.enabled) || ModularUIImage.LooksLikeMask(image.sprite);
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
                useTint=owner.mode!=ModularImageMode.LiveEffects && defaultMask;
                var source=useTint?defaultMask:defaultNormal;
                if(!source && owner.mode==ModularImageMode.Auto && defaultMask)
                { source=defaultMask; useTint=true; }
                if(source)
                {
                    image.overrideSprite=null;
                    image.sprite=source;
                    image.type=source.border.sqrMagnitude>0?Image.Type.Sliced:Image.Type.Simple;
                }
                else Debug.LogWarning("No default Modular UI shape found. Create Default UI Atlases and assign a source sprite.",owner);
            }
            owner.BindBackends(tint,live,useTint);
            if(useTint && owner.mode==ModularImageMode.Auto && owner.ActiveMode==ModularImageMode.LiveEffects) { owner.mode=ModularImageMode.Baked; owner.Refresh(); }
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
                if(GUILayout.Button("Initialize / Adopt Existing Components") && ModularUIConversionAtlasCheck.Ensure())Initialize(owner);
                return;
            }

            DrawMode(new[]{owner});
            DrawStatus(owner);
            DrawSpriteStyle(new[]{owner});
            if(owner.mode==ModularImageMode.Auto || owner.mode==ModularImageMode.Hybrid)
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
            EditorGUILayout.LabelField("Selected Images",owners.Length.ToString(),EditorStyles.boldLabel);
            if(owners.Any(o=>!o.Initialized))
            {
                EditorGUILayout.HelpBox("Initialize the remaining Images before editing the selection.",MessageType.Info);
                if(GUILayout.Button("Initialize Selected Images") && ModularUIConversionAtlasCheck.Ensure())
                    foreach(var o in owners) if(!o.Initialized) Initialize(o);
                return;
            }
            DrawMode(owners);
            var modes=owners.Select(o=>o.ActiveMode).Distinct().ToArray();
            EditorGUILayout.LabelField("Last Applied Mode",modes.Length==1?modes[0].ToString():"Mixed");
            foreach(var warning in owners.Select(o=>o.Status).Where(x=>!string.IsNullOrEmpty(x)).Distinct())
                EditorGUILayout.HelpBox(warning,MessageType.Warning);
            DrawSpriteStyle(owners);
            if(owners.All(o=>o.mode==ModularImageMode.Auto || o.mode==ModularImageMode.Hybrid))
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
        void DrawMode(ModularUIImage[] owners)
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("mode"));
            if(!serializedObject.hasModifiedProperties)return;
            foreach(var o in owners)Record(o,"Change Modular UI Mode");
            serializedObject.ApplyModifiedProperties();
            foreach(var o in owners){o.Refresh();Persist(o);}
        }
        void DrawSpriteStyle(ModularUIImage[] owners)
        {
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Sprite & Style",EditorStyles.boldLabel);
            bool allBaked=owners.All(o=>o.ActiveMode!=ModularImageMode.LiveEffects);
            if(allBaked)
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
                    if(o.mode==ModularImageMode.Auto && bakedChanged && o.bakedSprite)o.SetSource(o.bakedSprite,true);
                    else if(o.mode==ModularImageMode.Auto && normalChanged && o.normalSprite)o.SetSource(o.normalSprite,false);
                    else o.Refresh();
                    Persist(o);
                }
                // Rebuild the layout on the next GUI event if the backend changes.
                if(allBaked!=owners.All(o=>o.ActiveMode!=ModularImageMode.LiveEffects))GUIUtility.ExitGUI();
            }
            allBaked=owners.All(o=>o.ActiveMode!=ModularImageMode.LiveEffects);
            bool allLive=owners.All(o=>o.ActiveMode==ModularImageMode.LiveEffects);
            if(!allBaked && !allLive)
            {
                EditorGUILayout.HelpBox("Mixed baked and live backends. Choose a common rendering mode to edit their appearance.",MessageType.Info);
                return;
            }
            CreateCachedEditor(owners.Select(o=>allLive?(Object)o.LiveEffects:o.Baked).ToArray(),null,ref backendEditor);
            var before=owners.Select(o=>o.GetComponent<Image>().sprite).ToArray();
            if(backendEditor is UIBakedSpriteInspector baked)baked.DrawStyleAndEffects();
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
        void DrawStatus(ModularUIImage owner)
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
                EditorGUILayout.LabelField("Active Renderer",actual,EditorStyles.boldLabel);
                if(!string.IsNullOrEmpty(owner.Status))EditorGUILayout.HelpBox(owner.Status,MessageType.Warning);
                if(tint && live)EditorGUILayout.HelpBox("Both backends are enabled. Only one should render.",MessageType.Error);
                if(owner.isActiveAndEnabled && owner.ResolveMode()==ModularImageMode.Hybrid && actual!="Hybrid")EditorGUILayout.HelpBox("Hybrid requested but not confirmed by the current material. Check the shader and source; Canvas submission may be pending.",MessageType.Warning);
                statusOpen=EditorGUILayout.Foldout(statusOpen,"Rendering Details",true);
                if(statusOpen)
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
                    if(sprite && sprite.texture)EditorGUILayout.LabelField("Texture Size",sprite.texture.width+" × "+sprite.texture.height);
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
                go.GetComponent<Image>() && !go.GetComponent<ModularUIImage>();
        }
        internal static bool CanConvertSelection() => !EditorApplication.isPlayingOrWillChangePlaymode && Selection.gameObjects.Any(CanConvert);
        [MenuItem("GameObject/Convert to Modular UI", true, 49)]
        static bool ValidateConvert() => CanConvertSelection();
        [MenuItem("GameObject/Convert to Modular UI", false, 49)]
        static void ConvertContext(MenuCommand command)
        {
            var context = command.context as GameObject;
            ConvertObjects(context && !Selection.gameObjects.Contains(context) ? new[]{context} : Selection.gameObjects);
        }
        internal static void ConvertSelected() => ConvertObjects(Selection.gameObjects);
        static void ConvertObjects(GameObject[] candidates)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var objects = candidates.Where(CanConvert).Distinct().ToArray();
            if (objects.Length == 0 || !ModularUIConversionAtlasCheck.Ensure()) return;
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
