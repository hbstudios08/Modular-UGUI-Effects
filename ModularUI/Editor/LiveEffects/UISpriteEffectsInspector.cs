using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ModularUIEffects
{
    [CustomEditor(typeof(UISpriteEffects)), CanEditMultipleObjects]
    public sealed class UISpriteEffectsInspector : Editor
    {
        string[] effectPresetsCache;
        bool renderOpen, actionsOpen;
        static string[] FindEffectPresets() => FindPresets("Presets");
        static string[] FindParticlePresets() => FindPresets("Particles");
        static string[] FindPresetPaths(string folder)
        {
            string marker = "/Resources/ModularUI/" + folder + "/";
            return AssetDatabase.GetAllAssetPaths()
                .Where(path => path.IndexOf(marker, StringComparison.OrdinalIgnoreCase) >= 0 && path.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                .Where(path => folder != "Presets" || PresetNames.Canonical(Path.GetFileNameWithoutExtension(path)) == Path.GetFileNameWithoutExtension(path) || AssetDatabase.LoadAssetAtPath<TextAsset>(Path.GetDirectoryName(path).Replace('\\','/') + "/" + PresetNames.Canonical(Path.GetFileNameWithoutExtension(path)) + ".json") == null)
                .OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray();
        }
        static string[] FindPresets(string folder)
        {
            return FindPresetPaths(folder).Select(path => Path.GetFileNameWithoutExtension(path))
                .Distinct(StringComparer.Ordinal).OrderBy(name => name, StringComparer.OrdinalIgnoreCase).ToArray();
        }
        void ApplyEditorPreset(string path)
        {
            try
            {
                var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
                if (asset == null) throw new InvalidOperationException("Not imported as TextAsset: " + path);
                if (!Effects.LoadJson(asset.text, asset.name)) throw new InvalidOperationException("Invalid effect preset; see preceding Console warning: " + path);
                Debug.Log("Applied effect preset: " + path, Effects);
            }
            catch (Exception e)
            {
                Debug.LogError(e.Message, Effects);
                EditorUtility.DisplayDialog("Preset load failed", e.Message, "OK");
            }
        }

        string selectedParticlePreset;
        string[] particlePresetsCache;
        void RefreshPresets() { particlePresetsCache = null; effectPresetsCache = null; Repaint(); }
        UISpriteEffects Effects => (UISpriteEffects)target;

        void OnEnable() { EditorApplication.update += Tick; EditorApplication.projectChanged += RefreshPresets; }
        void OnDisable() { EditorApplication.update -= Tick; EditorApplication.projectChanged -= RefreshPresets; }
        void Tick()
        {
            if (Application.isPlaying || !targets.OfType<UISpriteEffects>().Any(e => e != null && e.animateInEditor && e.ShouldRender)) return;
            EditorApplication.QueuePlayerLoopUpdate();
            SceneView.RepaintAll();
        }

        public override void OnInspectorGUI()
        {
            string current = Effects.CurrentPreset;
            foreach (var obj in targets)
                if (((UISpriteEffects)obj).CurrentPreset != current) { current = "Mixed"; break; }
            if(targets.Length>1) EditorGUILayout.LabelField("Current Preset", ObjectNames.NicifyVariableName(current));
            if (targets.Length > 1) { DrawMultiSelection(); return; }
            if (Effects.IsBaked)
            {
                EditorGUILayout.HelpBox("Baked: dynamic effects are suspended. Restore to edit or change presets.",MessageType.Info);
                if(GUILayout.Button("Restore dynamic effects")) UIEffectsOptimization.RestoreAll(new[]{Effects});
                return;
            }
            serializedObject.Update();
            EditorGUI.BeginChangeCheck();
            renderOpen=EditorGUILayout.Foldout(renderOpen,"Rendering Settings",true);
            if(renderOpen)
            {
            EditorGUILayout.PropertyField(serializedObject.FindProperty("previewInEditor"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("animateInEditor"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("useUnscaledTime"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("expandSimpleMesh"),new GUIContent("Expand Effect Mesh", "Allow outer effects on Simple and filled Sliced Images without changing RectTransform dimensions."));
            if (!Effects.IsTextTarget)
            {
                EditorGUILayout.PropertyField(serializedObject.FindProperty("effectScalingMode"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("useVertexGradient"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("useCachedEdgeField"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("edgeRenderingMode"));
            }
            EditorGUILayout.PropertyField(serializedObject.FindProperty("useGpuShine"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("useSharedEffectMaterials"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("synchronizeGpuShine"));
            if(Effects.UsesSharedEffectMaterial) EditorGUILayout.LabelField("Shared effect material", Effects.SharedEffectMaterialUsers + " users");
            if(Effects.UsesSharedGradient)EditorGUILayout.LabelField("Rendering", "Shared vertex gradient");
            if(Effects.HasCachedEdgeField)EditorGUILayout.LabelField("Outline / Glow", "Cached distance field");
            if(Effects.UsesGpuShine)EditorGUILayout.LabelField("Shine", "GPU clock");
            if (Effects.IsTextTarget) EditorGUILayout.PropertyField(serializedObject.FindProperty("tmpShaderOverride"));
            else EditorGUILayout.PropertyField(serializedObject.FindProperty("shaderOverride"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("startupPreset"));
            EditorGUILayout.Space();

            }
            ModularPresetPicker.Draw("Effect Preset: " + ObjectNames.NicifyVariableName(Effects.CurrentPreset), "Presets", asset => Edit("Apply effect preset", () => ApplyEditorPreset(AssetDatabase.GetAssetPath(asset))), Effects.CurrentPreset);
            EditorGUILayout.LabelField("Effects",EditorStyles.boldLabel);
            var list = serializedObject.FindProperty("modules");
            int remove=-1;
            for(int i=0;i<list.arraySize;i++)
            {
                var p=list.GetArrayElementAtIndex(i);
                var module=p.managedReferenceValue as SpriteEffectModule;
                using(new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    var enabled=p.FindPropertyRelative("enabled");
                    using(new EditorGUILayout.HorizontalScope())
                    {
                        p.isExpanded=EditorGUILayout.Foldout(p.isExpanded,module!=null?ObjectNames.NicifyVariableName(module.GetType().Name):"Missing module",true);
                        if(enabled!=null)
                        {
                            EditorGUI.BeginChangeCheck();
                            bool value=EditorGUILayout.Toggle(enabled.boolValue,GUILayout.Width(20));
                            if(EditorGUI.EndChangeCheck()){enabled.boolValue=value;if(value)p.isExpanded=true;}
                        }
                        if(GUILayout.Button("×",EditorStyles.miniButton,GUILayout.Width(24)))remove=i;
                    }
                    if(p.isExpanded && module!=null)
                    {
                        EditorGUILayout.LabelField("Effect Settings",EditorStyles.miniBoldLabel);
                        if(module is ShineEffect || module is PulseEffect || module is DissolveEffect)
                        {
                            string[] fields=module is ShineEffect?new[]{"color","intensity","width","angle","animate","cyclesPerSecond","phase"}:module is PulseEffect?new[]{"minimumOpacity","minimumBrightness","maximumBrightness","cyclesPerSecond"}:new[]{"amount","edgeWidth","cellCount","edgeColor"};
                            using(new EditorGUI.IndentLevelScope())foreach(var field in fields)
                            {
                                var property=p.FindPropertyRelative(field);
                                if(property!=null)EditorGUILayout.PropertyField(property,true);
                                else EditorGUILayout.HelpBox("Missing setting: "+field,MessageType.Warning);
                            }
                            continue;
                        }
                        var child=p.Copy(); var end=p.GetEndProperty(); bool enter=true;
                        EditorGUI.indentLevel++;
                        while(child.NextVisible(enter) && !SerializedProperty.EqualContents(child,end))
                        {
                            enter=false;
                            if(child.depth!=p.depth+1)break;
                            if(child.name=="enabled")continue;
                            if(p.FindPropertyRelative("independentRings")!=null)
                            {
                                bool dual=p.FindPropertyRelative("doubleBezel").boolValue;
                                bool independent=dual && p.FindPropertyRelative("independentRings").boolValue;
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
            if(remove>=0)
            {
                int before=list.arraySize;
                list.DeleteArrayElementAtIndex(remove);
                if(list.arraySize==before)list.DeleteArrayElementAtIndex(remove);
            }
            if (Effects.Get<ParticleEffect>() != null)
            {
                EditorGUILayout.PropertyField(serializedObject.FindProperty("particleTextureOverride"),
                    new GUIContent("Particle Texture Override", "Optional Texture2D. Leave empty to use the preset texture."));
            }
            if (Effects.Get<LiquidGlassEffect>() != null)
            {
                EditorGUILayout.PropertyField(serializedObject.FindProperty("glassBackdrop"),new GUIContent("Glass Backdrop", "Optional matching background texture or RenderTexture. Empty uses translucent styling without refraction."));
                EditorGUILayout.HelpBox("Assign a matching backdrop for refraction. Empty uses translucent glass styling; no automatic screen capture.",MessageType.Info);
            }
            bool changed=EditorGUI.EndChangeCheck();
            if(serializedObject.ApplyModifiedProperties() || changed || remove>=0) Effects.Refresh();
            if(GUILayout.Button("Add effect module")) AddMenu();
            if(Effects.Get<ParticleEffect>()!=null)
            {
                using(new EditorGUILayout.HorizontalScope())
                {
                    var particlePresets = particlePresetsCache ?? (particlePresetsCache = FindParticlePresets());
                    if (particlePresets.Length == 0)
                    {
                        EditorGUILayout.LabelField("No particle presets found");
                    }
                    else
                    {
                        int index = Array.IndexOf(particlePresets, selectedParticlePreset);
                        if (index < 0)
                            index = Array.IndexOf(particlePresets, Effects.Get<ParticleEffect>().settings?.id);
                        index = EditorGUILayout.Popup(Mathf.Max(0, index), particlePresets);
                        selectedParticlePreset = particlePresets[index];
                        if (GUILayout.Button("Load particles"))
                            Edit("Load particles", () => Effects.PlayParticles(selectedParticlePreset));
                    }
                    if(GUILayout.Button("Restart")) Effects.RestartParticles();
                }
            }
            EditorGUILayout.Space();
            actionsOpen=EditorGUILayout.Foldout(actionsOpen,"Advanced Effect Tools",true);
            if(actionsOpen)
            {
            if(GUILayout.Button("Open Sprite Generator")) ModularUISprites.UISpriteGeneratorWindow.OpenForEffects(new[]{Effects});
            using(new EditorGUILayout.HorizontalScope())
            {
                if(GUILayout.Button("Save JSON")) SaveJson();
                if(GUILayout.Button("Load JSON")) LoadJson();
            }
            using(new EditorGUILayout.HorizontalScope())
            {
                if(GUILayout.Button("Save Preset Asset")) SaveAsset();
                if(GUILayout.Button("Apply Startup Preset")) Edit("Apply startup preset",()=>Effects.ApplyPreset(Effects.startupPreset));
            }
            using(new EditorGUILayout.HorizontalScope())
            {
                if(GUILayout.Button("Reset Effects")) Edit("Reset effects",Effects.ResetEffects);
                if(GUILayout.Button("Restart Animation")) Effects.RestartAnimation();
            }
            if (!Effects.IsTextTarget && GUILayout.Button("Bake current look to PNG",GUILayout.Height(28))) SpriteEffectsBaker.Save(Effects);
            if (!Effects.IsTextTarget && GUILayout.Button("Bake & Optimize")) UIEffectsOptimization.BakeAll(new[]{Effects});
            }
            if (Effects.IsTextTarget)
            {
                EditorGUILayout.HelpBox("TMP SDF: Gradient Mapping = Per Character for the legacy metallic reflection, or Automatic for metallic text. Use white Vertex Color and disable native Color Gradient for accurate preset colors. Enable Extra Padding for glow/outline. Only the primary SDF atlas is styled; fallback fonts, inline sprites and secondary materials keep their original look. Text PNG baking is not supported.",MessageType.Info);
                if (Effects.TextTarget.fontSharedMaterial == null || !Effects.TextTarget.fontSharedMaterial.HasProperty("_GradientScale")) EditorGUILayout.HelpBox("Assign an SDF font material.",MessageType.Warning);
            }
            else if(Effects.ActiveSprite==null) EditorGUILayout.HelpBox("Assign a sprite to the Image. Spatial effects need a texture with meaningful dimensions.",MessageType.Info);
            else if(!Effects.SpatialSupported) EditorGUILayout.HelpBox("Rotated or tightly packed atlas sprites: glow, outline, blur and shadow are disabled. Use a Full Rect sprite and disable atlas rotation/tight packing.",MessageType.Warning);
            if(Effects.Target!=null && (Effects.Target.type==Image.Type.Tiled || Effects.Target.type==Image.Type.Filled || (Effects.Target.type==Image.Type.Simple && Effects.Target.useSpriteMesh) || (Effects.Target.type==Image.Type.Sliced && (!Effects.Target.fillCenter || Effects.effectScalingMode==EffectScalingMode.TexturePixels)))) EditorGUILayout.HelpBox("This geometry uses legacy texture sampling. Outer expansion requires Simple quad or filled Sliced geometry in a layout scaling mode.",MessageType.Info);
            if(Effects.GetComponent<Mask>()!=null) EditorGUILayout.HelpBox("Place effects on a child Image, not the Mask writer itself.",MessageType.Warning);
            EditorGUILayout.LabelField(Effects.IsTextTarget ? "Spatial padding (atlas units)" : "Spatial padding (selected units)",Effects.RequiredPadding().ToString("0.0"));
        }

        void EditMultiple(string label, Action<UISpriteEffects> action)
        {
            var selection = targets.OfType<UISpriteEffects>().Where(e => e != null).ToArray();
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(label);
            Undo.RecordObjects(selection, label);
            int failed = 0;
            foreach (var e in selection)
            {
                try { action(e); }
                catch (Exception ex) { failed++; Debug.LogError(e.name + ": " + ex.Message, e); }
                finally { EditorUtility.SetDirty(e); PrefabUtility.RecordPrefabInstancePropertyModifications(e); }
            }
            Undo.CollapseUndoOperations(group);
            serializedObject.Update();
            Repaint();
            if (failed > 0) EditorUtility.DisplayDialog("Bulk edit", failed + " object(s) failed. See Console for details.", "OK");
        }
        void ApplyMultipleJson(string json, string presetName = null)
        {
            try { EffectPresetData.Read(json); }
            catch (Exception ex) { EditorUtility.DisplayDialog("Invalid preset", ex.Message, "OK"); return; }
            EditMultiple("Apply effect preset to selection", e => {
                if (!e.LoadJson(json, presetName)) throw new InvalidOperationException("Preset could not be loaded.");
            });
        }
        void DrawMultiSelection()
        {
            var selection = targets.OfType<UISpriteEffects>().ToArray();
            if(GUILayout.Button("Bake & Optimize All")) UIEffectsOptimization.BakeAll(selection);
            if(GUILayout.Button("Restore Dynamic All")) UIEffectsOptimization.RestoreAll(selection);
            EditorGUILayout.LabelField("Multi-selection — " + selection.Length + " objects", EditorStyles.boldLabel);
            serializedObject.Update();
            foreach (string field in new[] { "previewInEditor", "animateInEditor", "useUnscaledTime", "expandSimpleMesh", "effectScalingMode", "useVertexGradient", "useCachedEdgeField", "edgeRenderingMode", "useGpuShine", "useSharedEffectMaterials", "synchronizeGpuShine", "startupPreset", "particleTextureOverride", "glassBackdrop" })
                EditorGUILayout.PropertyField(serializedObject.FindProperty(field), field=="expandSimpleMesh" ? new GUIContent("Expand Effect Mesh") : new GUIContent(ObjectNames.NicifyVariableName(field)));
            if (selection.All(e => e.IsTextTarget)) EditorGUILayout.PropertyField(serializedObject.FindProperty("tmpShaderOverride"));
            if (selection.All(e => !e.IsTextTarget)) EditorGUILayout.PropertyField(serializedObject.FindProperty("shaderOverride"));
            if (serializedObject.ApplyModifiedProperties()) foreach (var e in selection) e.Refresh();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Presets (Auto Discovery v3 — Bulk)", EditorStyles.boldLabel);
            if(GUILayout.Button("Open Shared Preset Browser / Sprite Generator")) ModularUISprites.UISpriteGeneratorWindow.OpenForEffects(selection);
            var presets = effectPresetsCache ?? (effectPresetsCache = FindPresetPaths("Presets"));
            using (new EditorGUILayout.HorizontalScope())
            {
                if (presets.Length > 0)
                {
                    string current = selection.Select(e => e.CurrentPreset).Distinct().Count() == 1 ? selection[0].CurrentPreset : "Mixed";
                    ModularPresetPicker.Draw("Effect Preset: " + ObjectNames.NicifyVariableName(current), "Presets", asset => ApplyMultipleJson(asset.text, asset.name), current);
                }
                else EditorGUILayout.LabelField("No effect presets found");
                if (GUILayout.Button("Refresh", GUILayout.Width(65))) { AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport); RefreshPresets(); }
            }
            if (GUILayout.Button("Load JSON to all"))
            {
                string p = EditorUtility.OpenFilePanel("Load effect preset", Application.dataPath, "json");
                if (!string.IsNullOrEmpty(p)) try { ApplyMultipleJson(File.ReadAllText(p)); } catch (Exception ex) { Debug.LogException(ex); }
            }
            if (GUILayout.Button("Apply startup presets")) EditMultiple("Apply startup presets", e => { if (!e.ApplyPreset(e.startupPreset)) throw new InvalidOperationException("Missing or invalid startup preset."); });
            if (GUILayout.Button("Copy active object's effects to all"))
            {
                var source = Selection.activeGameObject != null ? Selection.activeGameObject.GetComponent<UISpriteEffects>() : null;
                if (source == null || !selection.Contains(source)) source = Effects;
                if (EditorUtility.DisplayDialog("Copy effect modules", "Replace effect modules on all selected objects with those from " + source.name + "?", "Copy", "Cancel")) ApplyMultipleJson(source.ExportJson());
            }
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Bulk module actions", EditorStyles.boldLabel);
            var types = TypeCache.GetTypesDerivedFrom<SpriteEffectModule>().Where(t => !t.IsAbstract && !t.ContainsGenericParameters && t.GetConstructor(Type.EmptyTypes) != null && t.IsSerializable).OrderBy(t => t.Name).ToArray();
            if (GUILayout.Button("Add effect module to all"))
            {
                var menu = new GenericMenu();
                foreach (var type in types)
                {
                    var t = type;
                    menu.AddItem(new GUIContent(ObjectNames.NicifyVariableName(t.Name)), false, () => EditMultiple("Add module", e => {
                        if (e.modules == null) e.modules = new System.Collections.Generic.List<SpriteEffectModule>();
                        if (!e.modules.Any(m => m != null && m.GetType() == t)) e.modules.Add((SpriteEffectModule)Activator.CreateInstance(t));
                        e.Refresh();
                    }));
                }
                menu.ShowAsContext();
            }
            foreach (var type in types.Where(t => selection.Any(e => e.modules != null && e.modules.Any(m => m != null && m.GetType() == t))))
            {
                var t = type;
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField(ObjectNames.NicifyVariableName(t.Name));
                    if (GUILayout.Button("On", GUILayout.Width(40))) EditMultiple("Enable module", e => { if (e.modules != null) foreach (var m in e.modules.Where(m => m != null && m.GetType() == t)) m.enabled = true; e.Refresh(); });
                    if (GUILayout.Button("Off", GUILayout.Width(40))) EditMultiple("Disable module", e => { if (e.modules != null) foreach (var m in e.modules.Where(m => m != null && m.GetType() == t)) m.enabled = false; e.Refresh(); });
                    if (GUILayout.Button("Remove", GUILayout.Width(65))) EditMultiple("Remove module", e => { e.modules?.RemoveAll(m => m != null && m.GetType() == t); e.Refresh(); });
                }
            }
            var particles = particlePresetsCache ?? (particlePresetsCache = FindParticlePresets());
            if (particles.Length > 0)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Particle presets", EditorStyles.boldLabel);
                int index = EditorGUILayout.Popup(Mathf.Max(0, Array.IndexOf(particles, selectedParticlePreset)), particles);
                selectedParticlePreset = particles[index];
                if (GUILayout.Button("Load particles to all")) EditMultiple("Load particles", e => { if (!e.PlayParticles(selectedParticlePreset)) throw new InvalidOperationException("Particle preset could not be loaded."); });
            }
            if (GUILayout.Button("Restart animations")) EditMultiple("Restart animations", e => e.RestartAnimation());
            if (GUILayout.Button("Reset effects on all") && EditorUtility.DisplayDialog("Reset effects", "Reset every selected component?", "Reset", "Cancel")) EditMultiple("Reset effects", e => e.ResetEffects());
            EditorGUILayout.HelpBox("Presets replace effect modules. To edit individual module values, edit one object, then select the others and copy the active object's effects. Texture overrides and other component settings are edited separately above.", MessageType.Info);
        }

        void Edit(string label,Action action)
        {
            Undo.RecordObject(Effects,label); action(); EditorUtility.SetDirty(Effects); PrefabUtility.RecordPrefabInstancePropertyModifications(Effects);
            serializedObject.Update(); Repaint();
        }
        void AddMenu()
        {
            var menu=new GenericMenu();
            foreach(var type in TypeCache.GetTypesDerivedFrom<SpriteEffectModule>().Where(t=>!t.IsAbstract && !t.ContainsGenericParameters && t.GetConstructor(Type.EmptyTypes)!=null && t.IsSerializable).OrderBy(t=>t.Name))
            {
                var selected=type;
                string label=ObjectNames.NicifyVariableName(selected.Name);
                if(Effects.modules!=null && Effects.modules.Any(x=>x!=null && x.GetType()==selected)) menu.AddDisabledItem(new GUIContent(label));
                else menu.AddItem(new GUIContent(label),false,()=>Edit("Add effect",()=>{
                    if(Effects.modules==null)Effects.modules=new System.Collections.Generic.List<SpriteEffectModule>();
                    var module=(SpriteEffectModule)Activator.CreateInstance(selected);
                    Effects.modules.Add(module);Effects.Refresh();
                }));
            }
            menu.ShowAsContext();
        }
        static string PresetSaveDirectory()
        {
            var path = AssetDatabase.GetAllAssetPaths().FirstOrDefault(p => p.EndsWith("/Resources/ModularUI/Presets", StringComparison.Ordinal) && AssetDatabase.IsValidFolder(p));
            return string.IsNullOrEmpty(path) ? Application.dataPath : Path.GetFullPath(path);
        }
        void SaveJson()
        {
            string p=EditorUtility.SaveFilePanel("Save effects preset",PresetSaveDirectory(),"SpriteEffects","json");
            if(string.IsNullOrEmpty(p))return;
            try{File.WriteAllText(p,Effects.ExportJson());AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);RefreshPresets();}catch(Exception e){Debug.LogException(e);}
        }
        void LoadJson()
        {
            string p=EditorUtility.OpenFilePanel("Load effects preset",Application.dataPath,"json");
            if(string.IsNullOrEmpty(p))return;
            try{string json=File.ReadAllText(p);Edit("Load effect JSON",()=>{ if (!Effects.LoadJson(json)) throw new InvalidOperationException("Invalid effect preset: " + p); }); Debug.Log("Loaded effect JSON: " + p, Effects);}catch(Exception e){Debug.LogException(e); EditorUtility.DisplayDialog("Preset load failed", e.Message, "OK");}
        }
        internal static void DiagnosePresets()
        {
            var paths = FindPresetPaths("Presets");
            Debug.Log("Preset discovery: " + paths.Length + " effect JSON files.\n" + string.Join("\n", paths));
            foreach (var path in paths)
            {
                try
                {
                    var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
                    if (asset == null) throw new InvalidOperationException("TextAsset import failed");
                    EffectPresetData.Read(asset.text);
                }
                catch (Exception e) { Debug.LogError(path + ": " + e.Message); }
            }
        }
        void SaveAsset()
        {
            string p=EditorUtility.SaveFilePanelInProject("Save effect preset","SpriteEffectPreset","asset","Choose location");
            if(string.IsNullOrEmpty(p))return;
            if(AssetDatabase.LoadMainAssetAtPath(p)!=null){Debug.LogWarning("Choose a new asset filename.");return;}
            var asset=CreateInstance<SpriteEffectPreset>();asset.Capture(Effects);AssetDatabase.CreateAsset(asset,p);AssetDatabase.SaveAssets();EditorGUIUtility.PingObject(asset);
        }
    }
}
