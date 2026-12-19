using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    public static class ModularPresetPicker
    {
        public static void Draw(string label, string folder, Action<TextAsset> apply, string current = null, Func<TextAsset, bool> filter = null)
        {
            if (!GUILayout.Button(label, EditorStyles.popup)) return;
            Show(folder, apply, current, filter);
        }

        internal static void Show(string folder, Action<TextAsset> apply, string current = null, Func<TextAsset, bool> filter = null, Action<GenericMenu> extras = null,string prefix = "")
        {
            var menu = new GenericMenu();
            extras?.Invoke(menu);
            var paths = AssetDatabase.GetAllAssetPaths().Where(p => p.EndsWith(".json", StringComparison.OrdinalIgnoreCase) && p.IndexOf("/Resources/ModularUI/" + folder + "/", StringComparison.OrdinalIgnoreCase) >= 0).OrderBy(p => p, StringComparer.OrdinalIgnoreCase).ToArray();
            foreach (var path in paths)
            {
                if (folder == "Presets")
                {
                    string name = System.IO.Path.GetFileNameWithoutExtension(path);
                    string canonical = PresetNames.Canonical(name);
                    if (canonical != name && AssetDatabase.LoadAssetAtPath<TextAsset>(System.IO.Path.GetDirectoryName(path).Replace('\\', '/') + "/" + canonical + ".json")) continue;
                }
                var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
                if (!asset || (filter != null && !filter(asset))) continue;
                var relative = path.Substring(path.IndexOf("/Resources/ModularUI/" + folder + "/", StringComparison.OrdinalIgnoreCase) + ("/Resources/ModularUI/" + folder + "/").Length);
                var title = string.Join("/", relative.Substring(0, relative.Length - 5).Split('/').Select(ObjectNames.NicifyVariableName));
                var content = new GUIContent(prefix+title, path);
                menu.AddItem(content, asset.name == current, () => apply(asset));
            }
            if (menu.GetItemCount() == 0) menu.AddDisabledItem(new GUIContent("No presets found"));
            menu.ShowAsContext();
        }
    }
}
