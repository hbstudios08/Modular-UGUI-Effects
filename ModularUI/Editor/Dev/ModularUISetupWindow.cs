using UnityEditor;
using UnityEngine;
using ModularUIEffects;

namespace ModularUISprites
{
    public sealed class ModularUISetupWindow : EditorWindow
    {
        Vector2 scroll;
        int page;
        ModularUIManager batch;

        [MenuItem("Tools/Modular UI", false, 10)]
        public static void OpenGuide()
        {
            var window = GetWindow<ModularUISetupWindow>("Modular UI");
            window.page = 0;
            window.minSize = new Vector2(460, 390);
            window.Show();
        }

        void OnEnable()
        {
            batch = CreateInstance<ModularUIManager>();
            batch.hideFlags = HideFlags.HideAndDontSave;
            batch.HostRepaint = Repaint;
        }

        void OnDisable()
        {
            if (batch) DestroyImmediate(batch);
            batch = null;
        }

        void OnGUI()
        {
            page = GUILayout.Toolbar(page, new[] { "Quick Start", "Batch Manager" });
            if (GUILayout.Button("Dev and Updates") && batch) ModularUIAgentsGuide.Open(batch);
            if (page == 1 && batch) { batch.DrawBatchManager(); return; }
            scroll = EditorGUILayout.BeginScrollView(scroll);
            try { DrawGuide(); }
            finally { EditorGUILayout.EndScrollView(); }
        }

        static void Step(string title, string description)
        {
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            EditorGUILayout.LabelField(description, EditorStyles.wordWrappedLabel);
        }

        void DrawGuide()
        {
            EditorGUILayout.LabelField("Get started with Modular UI", EditorStyles.largeLabel);
            EditorGUILayout.HelpBox("Use one Modular UI Image component for baked masks, live effects and supported hybrid animations. Existing UI can be converted without replacing its artwork.", MessageType.Info);
            if (GUILayout.Button("Open Palette Generator / Starter UI")) EditorApplication.delayCall += () => EditorApplication.ExecuteMenuItem("GameObject/Modular UI/Palette Generator...");
            Step("1. Create reusable sprites and atlases", "Create the starter normal sprites and linear baked masks. Existing sprites are preserved. You can also use compatible atlases already in your project.");
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (GUILayout.Button("Create Default UI Atlases")) EditorApplication.delayCall += DefaultUIAtlasCreator.Create;
            }
            Step("2. Create or convert UI", "Use GameObject/Modular UI to create styled buttons, panels, dropdowns and other controls, or convert existing Images and TextMeshPro UI text. Existing sprites, text content and layout are retained.");
            if (GUILayout.Button("Create Styled Control")) EditorApplication.delayCall += () => EditorApplication.ExecuteMenuItem("GameObject/Modular UI/Choose Style and Control...");
            using (new EditorGUI.DisabledScope(!ModularUIImageInspector.CanConvertSelection()))
            {
                if (GUILayout.Button("Convert Selected Images or Text")) EditorApplication.delayCall += ModularUIImageInspector.ConvertSelected;
            }
            Step("3. Choose a rendering mode and appearance", "In Modular UI Image, use Baked for masks, Live Effects for normal sprites, or Hybrid for mask pulse and dissolve. Text supports Baked and Live Effects. Select an atlas, palette and geometry, then a universal appearance or a palette style. Border and lighting are editable separately.");
            Step("4. Create custom sprites", "Open the generator, select a shape and effect, preview the result, then export a normal sprite or baked RGB mask. Enable automatic atlas registration when appropriate.");
            if (GUILayout.Button("Open Sprite Generator")) EditorApplication.delayCall += UISpriteGeneratorWindow.Open;
            EditorGUILayout.Space(8);
        }
    }
}
