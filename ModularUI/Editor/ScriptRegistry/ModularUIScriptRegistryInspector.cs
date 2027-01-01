using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    [CustomEditor(typeof(ModularUIScriptRegistry))]
    internal sealed class ModularUIScriptRegistryInspector : Editor
    {
        bool showMethods;
        bool attemptedPreparation;
        public override void OnInspectorGUI()
        {
            var registry=(ModularUIScriptRegistry)target;
            EditorGUILayout.HelpBox("Assign existing scene components. Only public void methods with up to eight string, int, float or bool parameters declared on each unique script type are available. No extra script instances are created.",MessageType.Info);
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("Scripts"),true);
            bool changed=serializedObject.ApplyModifiedProperties();
            var scripts=registry.UniqueScripts(out var warning);
            if(!string.IsNullOrEmpty(warning))EditorGUILayout.HelpBox(warning,MessageType.Warning);
            if(changed&&Application.isPlaying)registry.Refresh();
            if(!Application.isPlaying&&(!attemptedPreparation||changed)){attemptedPreparation=true;ScriptRegistryPreservation.Ensure(registry);}
            if(GUILayout.Button(Application.isPlaying?"Refresh Registered Methods":"Refresh Methods / Prepare IL2CPP"))
            {
                if(Application.isPlaying)registry.Refresh();
                else ScriptRegistryPreservation.Ensure(registry);
            }
            EditorGUILayout.LabelField("Registered script types",scripts.Count.ToString());
            showMethods=EditorGUILayout.Foldout(showMethods,"Available Methods",true);
            if(showMethods)foreach(var script in scripts)
            {
                EditorGUILayout.LabelField(script.GetType().Name,EditorStyles.boldLabel);
                foreach(var method in ScriptMethodResolver.Methods(script.GetType()))EditorGUILayout.LabelField("    "+ScriptActionArguments.Label(method));
            }
        }
        [MenuItem("ModularUI/Create Script Registry",false,36)]
        internal static void CreateRegistry()
        {
            var registry=ModularUIScriptRegistry.FindActive(out var reason);
            if(registry){Selection.activeGameObject=registry.gameObject;return;}
            if(!string.IsNullOrEmpty(reason)&&reason.StartsWith("Multiple")){Debug.LogWarning(reason);return;}
            var go=new GameObject("Modular UI Script Registry");
            Undo.RegisterCreatedObjectUndo(go,"Create Script Registry");
            Undo.AddComponent<ModularUIScriptRegistry>(go);
            Selection.activeGameObject=go;
        }
    }
}
