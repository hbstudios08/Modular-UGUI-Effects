using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using ModularUISprites;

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
        [MenuItem("ModularUI/Dev and Updates", false, 60)]
        public static void Open() => Open(null);

        public static void Open(ModularUIManager owner)
        {
            var window = GetWindow<ModularUIAgentsGuide>("Dev and Updates");
            var script = MonoScript.FromScriptableObject(owner ? (ScriptableObject)owner : window);
            var path = AssetDatabase.GetAssetPath(script);
            window.guidePath = FindRootGuide(path);
            window.minSize = new Vector2(440, 420);
            window.Reload();
            window.Show();
        }
        static string FindRootGuide(string assetPath)
        {
            if(string.IsNullOrEmpty(assetPath))return "";
            var directory=new DirectoryInfo(Path.GetFullPath(Path.GetDirectoryName(assetPath)));
            while(directory!=null)
            {
                var candidate=Path.Combine(directory.FullName,"AGENTS.md");
                if(File.Exists(candidate)&&Directory.Exists(Path.Combine(directory.FullName,"Runtime"))&&Directory.Exists(Path.Combine(directory.FullName,"Editor")))return candidate;
                directory=directory.Parent;
            }
            return "";
        }
        void OnEnable()
        {
            titleContent = new GUIContent("Dev and Updates");
            Reload();
        }
        void Reload()
        {
            guide = ""; error = "";
            try
            {
                if (string.IsNullOrEmpty(guidePath)) throw new IOException("Open Dev and Updates from ModularUI to locate the guide.");
                guide = File.ReadAllText(Path.GetFullPath(guidePath));
                if (string.IsNullOrWhiteSpace(guide)) throw new IOException("AGENTS.md is empty.");
            }
            catch (Exception e) { error = e.Message; }
        }
        void OnGUI()
        {
            using(var theme=ModularUIEffects.EditorDesignerTheme.Open(this))DrawThemedGUI();
        }
        void DrawThemedGUI()
        {
            EditorGUILayout.LabelField("Updates", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Back up the existing atlas folder and create missing reusable shapes. Existing sprites, scene references, prefabs and custom presets are retained.", EditorStyles.wordWrappedLabel);
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating))
            {
                if (GUILayout.Button("Safe Migration"))
                    EditorApplication.delayCall += ModularUISafeMigration.Run;
                if (GUILayout.Button(new GUIContent("Optimize Sliced Outlines (Open Scene/Prefab)", "Only the active scene or current Prefab Mode contents. No project-wide loading.")))
                    EditorApplication.delayCall += ModularUIOutlineMigration.Run;
            }
            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Validation", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(EditorApplication.isCompiling || EditorApplication.isUpdating))
            {
                if (ModularUIOptionalModules.Has("ModularUISprites.AnimatorValidation") && GUILayout.Button("Validate UI Animator"))
                    EditorApplication.delayCall += () => ModularUIOptionalModules.Validate("ModularUISprites.AnimatorValidation");
                using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
                    if (ModularUIOptionalModules.Has("ModularUIEffects.ParticleValidation") && GUILayout.Button("Validate UI Particles"))
                        EditorApplication.delayCall += () => ModularUIOptionalModules.Validate("ModularUIEffects.ParticleValidation");
            }
            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Developer Guide", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Task routing guide — read only the relevant feature guide", EditorStyles.miniLabel);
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
                EditorGUIUtility.systemCopyBuffer = guide + "\n\n## Requested task\nOpen only the relevant feature folder and its AGENTS.md; follow cross-feature dependencies only when needed.\n" + Requests[category] + "\n" + task;
            EditorGUILayout.LabelField("AGENTS.md", EditorStyles.boldLabel);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            try { EditorGUILayout.SelectableLabel(guide, EditorStyles.wordWrappedLabel, GUILayout.Height(Mathf.Max(100, EditorStyles.wordWrappedLabel.CalcHeight(new GUIContent(guide), Mathf.Max(100, position.width - 35))))); }
            finally { EditorGUILayout.EndScrollView(); }
        }
    }
}
