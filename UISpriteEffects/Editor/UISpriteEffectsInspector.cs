using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ModularUIEffects
{
    [CustomEditor(typeof(UISpriteEffects))]
    public sealed class UISpriteEffectsInspector : Editor
    {
        static readonly string[] Presets = { "LegacyMetallicGold", "RoyalGold", "RoyalSilver", "RoyalPurple", "PlayerTurn", "Offline", "WinnerGold", "SoftBlur", "GoldenRays", "ElectricAura", "RoyalGoldBezel", "DoubleGoldBezel", "SilverBevel", "EmbossedText", "ExtrudedGold", "ClearLiquidGlass", "FrostedLiquidGlass", "PurpleLiquidGlass" };
        int presetIndex;
        static string[] FindParticlePresets()
        {
            return AssetDatabase.FindAssets("t:TextAsset")
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => path.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                .Where(path => (Path.GetDirectoryName(path) ?? "").Replace('\\', '/').EndsWith("/Resources/ModularUI/Particles", StringComparison.Ordinal))
                .Select(Path.GetFileNameWithoutExtension)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        string selectedParticlePreset;
        string[] particlePresetsCache;
        void RefreshParticlePresets() { particlePresetsCache = null; Repaint(); }
        UISpriteEffects Effects => (UISpriteEffects)target;

        void OnEnable() { EditorApplication.update += Tick; EditorApplication.projectChanged += RefreshParticlePresets; }
        void OnDisable() { EditorApplication.update -= Tick; EditorApplication.projectChanged -= RefreshParticlePresets; }
        void Tick()
        {
            if (target == null || Application.isPlaying || !Effects.animateInEditor || !Effects.ShouldRender) return;
            EditorApplication.QueuePlayerLoopUpdate();
            SceneView.RepaintAll();
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("previewInEditor"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("animateInEditor"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("useUnscaledTime"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("expandSimpleMesh"));
            if (Effects.IsTextTarget) EditorGUILayout.PropertyField(serializedObject.FindProperty("tmpShaderOverride"));
            else EditorGUILayout.PropertyField(serializedObject.FindProperty("shaderOverride"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("startupPreset"));
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Effect modules",EditorStyles.boldLabel);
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
                        if(enabled!=null)enabled.boolValue=EditorGUILayout.Toggle(enabled.boolValue,GUILayout.Width(20));
                        if(GUILayout.Button("×",EditorStyles.miniButton,GUILayout.Width(24)))remove=i;
                    }
                    if(p.isExpanded && module!=null)
                    {
                        var child=p.Copy(); var end=p.GetEndProperty(); bool enter=true;
                        EditorGUI.indentLevel++;
                        while(child.NextVisible(enter) && !SerializedProperty.EqualContents(child,end))
                        {
                            enter=false;
                            if(child.depth!=p.depth+1)break;
                            if(child.name!="enabled")EditorGUILayout.PropertyField(child,true);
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
            EditorGUILayout.LabelField("Presets",EditorStyles.boldLabel);
            using(new EditorGUILayout.HorizontalScope())
            {
                presetIndex=EditorGUILayout.Popup(presetIndex,Presets);
                if(GUILayout.Button("Apply",GUILayout.Width(64))) Edit("Apply effect preset",()=>Effects.ApplyPreset(Presets[presetIndex]));
            }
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
            if (Effects.IsTextTarget)
            {
                EditorGUILayout.HelpBox("TMP SDF: Gradient Mapping = Per Character for the legacy metallic reflection, or Automatic for metallic text. Use white Vertex Color and disable native Color Gradient for accurate preset colors. Enable Extra Padding for glow/outline. Only the primary SDF atlas is styled; fallback fonts, inline sprites and secondary materials keep their original look. Text PNG baking is not supported.",MessageType.Info);
                if (Effects.TextTarget.fontSharedMaterial == null || !Effects.TextTarget.fontSharedMaterial.HasProperty("_GradientScale")) EditorGUILayout.HelpBox("Assign an SDF font material.",MessageType.Warning);
            }
            else if(Effects.ActiveSprite==null) EditorGUILayout.HelpBox("Assign a sprite to the Image. Spatial effects need a texture with meaningful dimensions.",MessageType.Info);
            else if(!Effects.SpatialSupported) EditorGUILayout.HelpBox("Rotated or tightly packed atlas sprites: glow, outline, blur and shadow are disabled. Use a Full Rect sprite and disable atlas rotation/tight packing.",MessageType.Warning);
            if(Effects.Target!=null && (Effects.Target.type!=Image.Type.Simple || Effects.Target.useSpriteMesh)) EditorGUILayout.HelpBox("Outer expansion is available only for Simple Images with Use Sprite Mesh disabled. Sliced/Tiled/Filled images can clip effects or show seams; use transparent padding.",MessageType.Info);
            if(Effects.GetComponent<Mask>()!=null) EditorGUILayout.HelpBox("Place effects on a child Image, not the Mask writer itself.",MessageType.Warning);
            EditorGUILayout.LabelField("Spatial padding (texture pixels)",Effects.RequiredPadding().ToString("0.0"));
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
        void SaveJson()
        {
            string p=EditorUtility.SaveFilePanel("Save effects preset",Application.dataPath,"SpriteEffects","json");
            if(string.IsNullOrEmpty(p))return;
            try{File.WriteAllText(p,Effects.ExportJson());AssetDatabase.Refresh();}catch(Exception e){Debug.LogException(e);}
        }
        void LoadJson()
        {
            string p=EditorUtility.OpenFilePanel("Load effects preset",Application.dataPath,"json");
            if(string.IsNullOrEmpty(p))return;
            try{string json=File.ReadAllText(p);Edit("Load effect JSON",()=>Effects.LoadJson(json));}catch(Exception e){Debug.LogException(e);}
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
