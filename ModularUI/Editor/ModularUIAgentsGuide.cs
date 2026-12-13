using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    public sealed class ModularUIAgentsGuide : EditorWindow
    {
        [SerializeField] string guidePath;
        string guide = "", error = "", task = "";
        int category;
        Vector2 scroll;
        static readonly string[] Categories = { "Preset", "Effect", "Module" };
        static readonly string[] Requests = {
            "Create a preset using the matching existing JSON schema and automatic discovery path. Preserve existing presets and validate the import and appearance.",
            "Implement or refine an effect in the appropriate Baked, Live or Hybrid pipeline. Verify disabled state, shader integration, inspector, preview/export and performance.",
            "Add an independent module using the appropriate runtime or generator interface. Register it where required, expose settings, preserve serialization and test its lifecycle."
        };
        public static void Open(ModularUIManager owner)
        {
            var window = GetWindow<ModularUIAgentsGuide>("Agents Guide");
            var script = MonoScript.FromScriptableObject(owner);
            var path = AssetDatabase.GetAssetPath(script);
            window.guidePath = string.IsNullOrEmpty(path) ? "" : Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(path)), "AGENTS.md");
            window.minSize = new Vector2(440, 360);
            window.Reload();
            window.Show();
        }
        void OnEnable() => Reload();
        void Reload()
        {
            guide = ""; error = "";
            try
            {
                if (string.IsNullOrEmpty(guidePath)) throw new IOException("Open Agents Guide from the Modular UI Inspector to locate the guide.");
                guide = File.ReadAllText(Path.GetFullPath(guidePath));
                if (string.IsNullOrWhiteSpace(guide)) throw new IOException("AGENTS.md is empty.");
            }
            catch (Exception e) { error = e.Message; }
        }
        void OnGUI()
        {
            EditorGUILayout.LabelField("Agents Guide", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Development instructions for AI coding agents", EditorStyles.miniLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Reload")) Reload();
                using (new EditorGUI.DisabledScope(!string.IsNullOrEmpty(error)))
                {
                    if (GUILayout.Button("Copy Guide")) EditorGUIUtility.systemCopyBuffer = guide;
                    if (GUILayout.Button("Open AGENTS.md")) EditorUtility.OpenWithDefaultApp(Path.GetFullPath(guidePath));
                }
            }
            if (!string.IsNullOrEmpty(error)) { EditorGUILayout.HelpBox(error, MessageType.Warning); return; }
            category = GUILayout.Toolbar(category, Categories);
            EditorGUILayout.HelpBox(Requests[category], MessageType.None);
            EditorGUILayout.LabelField("Task details", EditorStyles.boldLabel);
            task = EditorGUILayout.TextArea(task, GUILayout.MinHeight(55));
            if (GUILayout.Button("Copy Agent Prompt"))
                EditorGUIUtility.systemCopyBuffer = guide + "\n\n## Requested task\n" + Requests[category] + "\n" + task;
            EditorGUILayout.LabelField("AGENTS.md", EditorStyles.boldLabel);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            try { EditorGUILayout.SelectableLabel(guide, EditorStyles.wordWrappedLabel, GUILayout.Height(Mathf.Max(100, EditorStyles.wordWrappedLabel.CalcHeight(new GUIContent(guide), Mathf.Max(100, position.width - 35))))); }
            finally { EditorGUILayout.EndScrollView(); }
        }
    }
}
