using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ModularUIEffects
{
    public sealed class ModularUIManager : EditorWindow
    {
        sealed class PaletteOption
        {
            public string key, label;
            public BakedPalette builtin;
            public ModularUIColorPalette generated;
        }
        ModularUIImage[] instances = Array.Empty<ModularUIImage>();
        ModularUITheme[] themes = Array.Empty<ModularUITheme>();
        PaletteOption[] palettes = Array.Empty<PaletteOption>();
        readonly HashSet<string> expanded = new HashSet<string>();
        string search = "", message = "";
        bool includeInactive = true, preserveCustom = false, selectionOnly;
        bool dirty = true;
        Vector2 scroll;
        int tab;

        [MenuItem("ModularUI/Batch Manager", false, 30)]
        public static void Open()
        {
            var window = GetWindow<ModularUIManager>("Batch Manager");
            window.minSize = new Vector2(460, 390);
            window.Show();
        }
        void OnEnable()
        {
            EditorApplication.hierarchyChanged += Invalidate;
            EditorApplication.projectChanged += Invalidate;
            Undo.undoRedoPerformed += Invalidate;
            Selection.selectionChanged += Invalidate;
        }
        void OnDisable()
        {
            EditorApplication.hierarchyChanged -= Invalidate;
            EditorApplication.projectChanged -= Invalidate;
            Undo.undoRedoPerformed -= Invalidate;
            Selection.selectionChanged -= Invalidate;
        }
        void OnFocus() => Invalidate();
        internal Action HostRepaint;
        void Invalidate() { dirty = true; if (HostRepaint != null) HostRepaint(); else Repaint(); }
        static bool InStage(Component c)
        {
            return c && !EditorUtility.IsPersistent(c) && c.gameObject.scene.IsValid() && c.gameObject.scene.isLoaded
                && (c.hideFlags & HideFlags.DontSave) == 0 && (c.gameObject.hideFlags & HideFlags.DontSave) == 0
                && StageUtility.GetStageHandle(c.gameObject).Equals(StageUtility.GetCurrentStageHandle());
        }
        void Scan()
        {
            instances = Resources.FindObjectsOfTypeAll<ModularUIImage>().Where(c => InStage(c)).OrderBy(c => c.name).ToArray();
            themes = Resources.FindObjectsOfTypeAll<ModularUITheme>().Where(c => InStage(c)).OrderBy(c => c.name).ToArray();
            var choices = new List<PaletteOption>();
            foreach (BakedPalette p in Enum.GetValues(typeof(BakedPalette)))
                if (p != BakedPalette.Custom) choices.Add(new PaletteOption { key = "builtin:" + p, label = ObjectNames.NicifyVariableName(p.ToString()), builtin = p });
            foreach (var asset in ModularUIColorPalette.Assets())
            {
                var p = ModularUIColorPalette.Load(asset.name);
                if (p != null) choices.Add(new PaletteOption { key = "generated:" + asset.name, label = asset.name + (choices.Any(x => x.label == asset.name) ? " (Generated)" : ""), generated = p });
            }
            palettes = choices.ToArray(); dirty = false;
        }
        static bool Eligible(ModularUIImage c) => c && c.Initialized && c.Baked && c.ResolveMode() != ModularImageMode.LiveEffects;
        static string Key(ModularUIImage c)
        {
            if (!c.Initialized) return "Uninitialized";
            if(c.IsText)return c.ResolveMode()==ModularImageMode.Baked?"Baked Text":"Live Text";
            if (!Eligible(c)) return "Live Effects";
            var b = c.Baked;
            if (!string.IsNullOrEmpty(b.GeneratedPalette)) return "generated:" + b.GeneratedPalette;
            return "builtin:" + b.SelectedPalette;
        }
        string Label(string key)
        {
            var p = palettes.FirstOrDefault(x => x.key == key);
            if (p != null) return p.label;
            return key.StartsWith("generated:") ? key.Substring(10) + " (Missing)" : key.Replace("builtin:", "");
        }
        static ModularPaletteRole Role(ModularUIImage c)
        {
            var name = c.Baked.AppliedStyleName ?? "";
            foreach (ModularPaletteRole r in Enum.GetValues(typeof(ModularPaletteRole)))
                if (name.EndsWith(r.ToString(), StringComparison.OrdinalIgnoreCase)) return r;
            return ModularUIThemeGenerator.GuessRole(c);
        }
        void OnGUI(){using(var theme=ModularUIEffects.EditorDesignerTheme.Open(this))DrawBatchManager();}
        public void DrawBatchManager()
        {
            if (dirty) Scan();
            EditorGUILayout.LabelField("Batch Manager", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField(instances.Length + " objects • " + themes.Length + " themes", EditorStyles.miniLabel);
                if (GUILayout.Button("Refresh", GUILayout.Width(75))) Scan();
                if (GUILayout.Button("Palette Generator", GUILayout.Width(130))) ModularUIThemeGenerator.Open();
            }
            tab = GUILayout.Toolbar(tab, new[] { "Instances", "Themes" });
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if (tab == 0) DrawInstances(); else DrawThemes();
            }
            if (!string.IsNullOrEmpty(message)) EditorGUILayout.HelpBox(message, MessageType.Info);
        }
        void DrawInstances()
        {
            search = EditorGUILayout.TextField("Search", search);
            using (new EditorGUILayout.HorizontalScope())
            {
                includeInactive = EditorGUILayout.ToggleLeft("Include inactive", includeInactive);
                selectionOnly = EditorGUILayout.ToggleLeft("Selected only", selectionOnly);
            }
            var selected = new HashSet<GameObject>(Selection.gameObjects);
            var visible = instances.Where(c => c && (includeInactive || c.gameObject.activeInHierarchy) && (!selectionOnly || selected.Contains(c.gameObject)) && (string.IsNullOrEmpty(search) || (c.name + " " + Label(Key(c))).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0)).ToArray();
            preserveCustom = EditorGUILayout.ToggleLeft("Skip manually customized styles", preserveCustom);
            EditorGUILayout.HelpBox("Choose a new palette on a group row to replace the matching visible images' baked styles. Sprites, layout and hybrid animation settings are retained.", MessageType.None);
            ModularUIImage[] pendingMembers = null;
            PaletteOption pendingPalette = null;
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var group in visible.GroupBy(Key).OrderBy(g => Label(g.Key)).ToArray())
            {
                var members = group.ToArray();
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        bool open = EditorGUILayout.Foldout(expanded.Contains(group.Key), Label(group.Key) + " (" + members.Length + ")", true);
                        if (open) expanded.Add(group.Key); else expanded.Remove(group.Key);
                        if (members.Any(Eligible))
                        {
                            var options = palettes.Where(p => p.key != group.Key).ToArray();
                            var labels = new[] { Label(group.Key) }.Concat(options.Select(p => p.label)).ToArray();
                            GUILayout.Label("Move to", EditorStyles.miniLabel, GUILayout.Width(48));
                            using (new EditorGUI.DisabledScope(options.Length == 0))
                            {
                                int next = ModularUIEffects.DesignerDropdown.Popup(0, labels, GUILayout.Width(Mathf.Clamp(EditorGUIUtility.currentViewWidth * 0.32f, 105f, 220f)));
                                if (next > 0 && next <= options.Length)
                                {
                                    pendingMembers = members;
                                    pendingPalette = options[next - 1];
                                }
                            }
                        }
                        else GUILayout.Label("Not applicable", EditorStyles.miniLabel, GUILayout.Width(105));
                    }
                    if (expanded.Contains(group.Key)) foreach (var c in members)
                    {
                        using (new EditorGUILayout.HorizontalScope())
                        {
                            if (GUILayout.Button(c.name, EditorStyles.linkLabel)) { Selection.activeGameObject = c.gameObject; EditorGUIUtility.PingObject(c.gameObject); }
                            GUILayout.FlexibleSpace();
                            EditorGUILayout.LabelField(Eligible(c) ? c.Baked.CurrentPreset : Key(c), EditorStyles.miniLabel, GUILayout.Width(145));
                            EditorGUILayout.LabelField(c.Initialized ? c.ResolveMode().ToString() : "—", EditorStyles.miniLabel, GUILayout.Width(75));
                        }
                    }
                }
            }
            EditorGUILayout.EndScrollView();
            if (pendingPalette != null && pendingMembers != null) Apply(pendingMembers, pendingPalette);
        }
        static void Select(IEnumerable<ModularUIImage> list) => Selection.objects = list.Where(c => c).Select(c => (Object)c.gameObject).Distinct().ToArray();
        void Apply(ModularUIImage[] list, PaletteOption p)
        {
            var targets = list.Where(c => InStage(c) && Eligible(c) && (!preserveCustom || c.Baked.CurrentPreset != "Custom")).Distinct().ToArray();
            if (targets.Length == 0) { message = "No eligible images. Check selection and customization filter."; return; }
            if (!EditorUtility.DisplayDialog("Apply palette", "Replace baked styles on " + targets.Length + " images with " + p.label + "?", "Apply", "Cancel")) return;
            Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Apply Modular UI Palette");
            int count = 0;
            try
            {
                foreach (var c in targets)
                {
                    var b = c.Baked; var image = c.GetComponent<Image>(); var role = Role(c);
                    Undo.RecordObjects(new Object[] { c, b, image }, "Apply Modular UI Palette");
                    if(p.generated!=null)b.ImportPaletteStyleJson(p.generated.StyleJson(role),p.generated.StyleName(role));
                    else
                    {
                        var appearance=b.AppearanceStyle;bool outline=b.OutlineOnly;
                        if(ModularPresetLibrary.ApplyTintStyle(b,p.builtin.ToString()+role))b.RestoreAppearance(appearance,outline);
                        else b.ApplyPalette(p.builtin);
                    }
                    b.Refresh();
                    Persist(c, b, image); count++;
                }
            }
            finally { Undo.CollapseUndoOperations(group); Invalidate(); }
            message = "Applied " + p.label + " to " + count + " images; skipped " + (list.Length - count) + ".";
        }
        static void Persist(params Object[] objects)
        {
            foreach (var o in objects.Where(o => o))
            {
                EditorUtility.SetDirty(o); PrefabUtility.RecordPrefabInstancePropertyModifications(o);
                if (o is Component c && c.gameObject.scene.IsValid()) EditorSceneManager.MarkSceneDirty(c.gameObject.scene);
            }
        }
        void DrawThemes()
        {
            EditorGUILayout.HelpBox("Manage explicit theme bindings here. Select a theme to edit its palette, text and accent bindings in the Inspector.", MessageType.None);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var theme in themes.Where(t => t))
            {
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    EditorGUILayout.LabelField(theme.name, EditorStyles.boldLabel);
                    EditorGUILayout.LabelField("Palette", theme.palette == null ? "None" : theme.palette.name);
                    EditorGUILayout.LabelField("Bindings", theme.images.Count + " images / " + theme.texts.Count + " texts / " + theme.accents.Count + " accents");
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        if (GUILayout.Button("Inspect")) { Selection.activeGameObject = theme.gameObject; EditorGUIUtility.PingObject(theme.gameObject); }
                        if (GUILayout.Button("Select linked")) Select(theme.images.Where(b => b != null && InStage(b.image)).Select(b => b.image));
                        if (GUILayout.Button("Link selected"))
                        {
                            Undo.RecordObject(theme, "Link Theme Images");
                            foreach (var c in Selection.gameObjects.Select(g => g.GetComponent<ModularUIImage>()).Where(c => InStage(c) && Eligible(c)))
                                if ( !theme.images.Any(b => b != null && b.image == c)) theme.images.Add(new ModularUITheme.ImageBinding { image = c, role = Role(c) });
                            Persist(theme);
                        }
                    }
                }
            }
            if (themes.Length == 0) EditorGUILayout.LabelField("No theme components in this editing stage.");
            EditorGUILayout.EndScrollView();
        }
    }
}
