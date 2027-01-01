using System;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    [CustomEditor(typeof(ModularUIParticles)),CanEditMultipleObjects]
    public sealed class ModularUIParticlesInspector : Editor
    {
        ModularUIParticles[] Selected => targets.OfType<ModularUIParticles>().Where(p=>p!=null).ToArray();
        bool emissionOpen=true,motionOpen,appearanceOpen,advancedOpen;
        void OnEnable(){EditorApplication.update+=EditorTick;Undo.undoRedoPerformed+=RefreshSelection;}
        void OnDisable(){EditorApplication.update-=EditorTick;Undo.undoRedoPerformed-=RefreshSelection;}
        void EditorTick()
        {
            if(Application.isPlaying)return;
            foreach(var item in targets)
                if(item is ModularUIParticles p && p!=null && p.previewInEditor && p.IsPlaying)
                {EditorApplication.QueuePlayerLoopUpdate();SceneView.RepaintAll();Repaint();break;}
        }
        void RefreshSelection()
        {
            foreach(var p in Selected)p.Refresh();
            Repaint();
        }
        void Each(Action<ModularUIParticles> action){foreach(var p in Selected)action(p);}
        void Field(SerializedProperty parent,string name)
        {
            var property=parent.FindPropertyRelative(name);
            if(property!=null)EditorGUILayout.PropertyField(property,true);
        }
        void Fields(SerializedProperty parent,params string[] names){foreach(string name in names)Field(parent,name);}
        public override void OnInspectorGUI()
        {
            using(var theme=new ModularUIEffects.DesignerTheme.Scope(true,EditorGUIUtility.isProSkin))DrawThemedInspector();
        }
        void DrawThemedInspector()
        {
            var selection=Selected;
            if(selection.Length==0)return;
            serializedObject.Update();
            string id=selection.Select(p=>p.CurrentPreset).Distinct().Count()==1?selection[0].CurrentPreset:"Mixed";
            ModularPresetPicker.Draw("Particle Preset: "+ObjectNames.NicifyVariableName(id),"Particles",asset=>ApplyPreset(asset.text),id);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("playOnEnable"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("previewInEditor"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("textureOverride"));
            var s=serializedObject.FindProperty("settings");
            emissionOpen=EditorGUILayout.Foldout(emissionOpen,"Emission & Shape",true);
            if(emissionOpen)
            {
                using(new EditorGUI.IndentLevelScope())
                {
                    Fields(s,"loop","duration","emission","burst","maxParticles","lifetimeMin","lifetimeMax");
                    var shape=s.FindPropertyRelative("shape");
                    string[] shapes={"point","top","bottom","box","circle","ring","rectangle"};
                    int index=Array.IndexOf(shapes,shape.stringValue);
                    EditorGUI.showMixedValue=shape.hasMultipleDifferentValues;
                    EditorGUI.BeginChangeCheck();
                    int next=ModularUIEffects.DesignerDropdown.Popup("Emitter Shape",Mathf.Max(0,index),shapes.Select(ObjectNames.NicifyVariableName).ToArray());
                    if(EditorGUI.EndChangeCheck())shape.stringValue=shapes[next];
                    EditorGUI.showMixedValue=false;
                    if(shape.hasMultipleDifferentValues || shape.stringValue=="box")Fields(s,"width","height");
                    if(shape.hasMultipleDifferentValues || shape.stringValue=="circle" || shape.stringValue=="ring")Field(s,"radius");
                    if(shape.hasMultipleDifferentValues || shape.stringValue=="rectangle")Fields(s,"pathSpeed","borderOffset","cornerRadius","headSize","startPosition","clockwise");
                    Field(s,"emitterOffset");
                }
            }
            motionOpen=EditorGUILayout.Foldout(motionOpen,"Motion",true);
            if(motionOpen)using(new EditorGUI.IndentLevelScope())Fields(s,"velocityMin","velocityMax","acceleration","noise","noiseFrequency","rotationMin","rotationMax");
            appearanceOpen=EditorGUILayout.Foldout(appearanceOpen,"Appearance",true);
            if(appearanceOpen)using(new EditorGUI.IndentLevelScope())Fields(s,"color","rainbow","opacity","sizeMin","sizeMax","fadeIn","fadeOut","endSize","texture","textureResource");
            advancedOpen=EditorGUILayout.Foldout(advancedOpen,"Advanced",true);
            if(advancedOpen)
            {
                using(new EditorGUI.IndentLevelScope())Fields(s,"unscaledTime","id");
                using(new EditorGUILayout.HorizontalScope())
                {
                    if(GUILayout.Button("Load JSON"))
                    {
                        string path=EditorUtility.OpenFilePanel("Load particle preset",Application.dataPath,"json");
                        if(!string.IsNullOrEmpty(path))try{ApplyPreset(File.ReadAllText(path));}catch(Exception e){Debug.LogException(e);}
                    }
                    using(new EditorGUI.DisabledScope(selection.Length!=1))
                        if(GUILayout.Button("Save JSON"))
                        {
                            string path=EditorUtility.SaveFilePanel("Save particle preset",Application.dataPath,selection[0].CurrentPreset,"json");
                            if(!string.IsNullOrEmpty(path))try{File.WriteAllText(path,selection[0].ExportPresetJson());AssetDatabase.Refresh();}catch(Exception e){Debug.LogException(e);}
                        }
                }
            }
            if(serializedObject.ApplyModifiedProperties())RefreshSelection();
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Playback",EditorStyles.boldLabel);
            if(!Application.isPlaying && !selection.Any(p=>p.previewInEditor))
                EditorGUILayout.HelpBox("Enable Preview In Editor to preview particles, or enter Play Mode.",MessageType.Info);
            using(new EditorGUI.DisabledScope(!Application.isPlaying && !selection.Any(p=>p.previewInEditor)))
            {
                using(new EditorGUILayout.HorizontalScope())
                {
                    if(GUILayout.Button("Play / Restart"))Each(p=>p.Play());
                    if(GUILayout.Button("Pause"))Each(p=>p.Pause());
                    if(GUILayout.Button("Resume"))Each(p=>p.Resume());
                }
                using(new EditorGUILayout.HorizontalScope())
                {
                    if(GUILayout.Button("Stop Emission"))Each(p=>p.StopEmission());
                    if(GUILayout.Button("Clear"))Each(p=>p.Clear());
                }
            }
            if(selection.Length==1)EditorGUILayout.LabelField("Active Particles",selection[0].ParticleCount.ToString());
            EditorGUILayout.LabelField("Quality Limit",UIEffectsQuality.ParticleLimit.ToString());
        }

        void ApplyPreset(string json)
        {
            if(!ModularUIParticles.TryReadPreset(json,out _)){EditorUtility.DisplayDialog("Invalid preset","Choose a standalone particle JSON preset.","OK");return;}
            serializedObject.ApplyModifiedProperties();
            foreach(var p in Selected)
            {
                Undo.RecordObject(p,"Apply particle preset");
                p.LoadPresetJson(json);
                EditorUtility.SetDirty(p);
                PrefabUtility.RecordPrefabInstancePropertyModifications(p);
            }
            serializedObject.Update();Repaint();
        }

        static GameObject[] MenuTargets(MenuCommand command)
        {
            var selected=Selection.gameObjects;
            var context=command?.context as GameObject;
            return context!=null && !selected.Contains(context) ? new[]{context} : selected;
        }
        static bool IsEligible(GameObject go) => go!=null && !EditorUtility.IsPersistent(go) &&
            go.scene.IsValid() && go.GetComponent<RectTransform>()!=null &&
            go.GetComponent<ModularUIParticles>()==null &&
            go.GetComponent<UISpriteEffects>()?.Get<ParticleEffect>()==null;

        [MenuItem("GameObject/Modular UI/Add Component/UI Particles",false,10)]
        static void AddParticles(MenuCommand command)
        {
            foreach(var go in MenuTargets(command))
                if(IsEligible(go))Undo.AddComponent<ModularUIParticles>(go);
        }
        [MenuItem("GameObject/Modular UI/Add Component/UI Particles",true,10)]
        static bool CanAddParticles(MenuCommand command)=>MenuTargets(command).Any(IsEligible);
    }
}
