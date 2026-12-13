using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;
using UnityEngine.UI;

namespace ModularUIEffects
{
    internal sealed class BakedAtlasPicker
    {
        const string DefaultAtlas = "Assets/ModularUIAtlases/BakedMasks.spriteatlasv2";
        string selectedPath;
        readonly Dictionary<string, Sprite[]> catalog = new Dictionary<string, Sprite[]>();
        bool dirty = true;

        public void Invalidate() { dirty = true; }

        static bool IsMask(string path)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            return imp != null && imp.textureType == TextureImporterType.Sprite && !imp.sRGBTexture &&
                !imp.alphaIsTransparency && imp.textureCompression == TextureImporterCompression.Uncompressed &&
                (path.EndsWith("_TintMask.png", StringComparison.OrdinalIgnoreCase) ||
                 path.StartsWith("Assets/ModularUIAtlases/DefaultSprites/Masks/", StringComparison.Ordinal));
        }

        static bool IsNormal(string path)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            return imp != null && imp.textureType == TextureImporterType.Sprite && imp.sRGBTexture;
        }

        internal static Dictionary<string, Sprite[]> Discover(bool masks)
        {
            var result = new Dictionary<string, Sprite[]>();
            var paths = AssetDatabase.FindAssets("t:SpriteAtlas").Concat(AssetDatabase.FindAssets("t:SpriteAtlasAsset"))
                .Select(AssetDatabase.GUIDToAssetPath).Distinct();
            foreach (var path in paths)
            {
                var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(path);
                if (!atlas) continue;
                var importer = AssetImporter.GetAtPath(path) as SpriteAtlasImporter;
                if ((importer != null ? importer.textureSettings.sRGB : atlas.GetTextureSettings().sRGB) == masks) continue;
                var sprites = new HashSet<Sprite>();
                foreach (var packable in atlas.GetPackables())
                {
                    if (!packable) continue;
                    var p = AssetDatabase.GetAssetPath(packable);
                    if (packable is Sprite single)
                    {
                        if (masks ? IsMask(p) : IsNormal(p)) sprites.Add(single);
                        continue;
                    }
                    var files = AssetDatabase.IsValidFolder(p)
                        ? AssetDatabase.FindAssets("t:Texture2D", new[] { p }).Select(AssetDatabase.GUIDToAssetPath)
                        : new[] { p };
                    foreach (var file in files)
                        if (masks ? IsMask(file) : IsNormal(file))
                            foreach (var sprite in AssetDatabase.LoadAllAssetsAtPath(file).OfType<Sprite>()) sprites.Add(sprite);
                }
                if (sprites.Count == 0) continue;
                result[path] = sprites.OrderBy(s => s.name, StringComparer.OrdinalIgnoreCase).ThenBy(s => AssetDatabase.GetAssetPath(s)).ToArray();
            }
            return result;
        }

        void Refresh()
        {
            if (!dirty) return;
            dirty = false;
            catalog.Clear();
            foreach (var entry in Discover(true)) catalog.Add(entry.Key, entry.Value);
        }

        public void Draw(UnityEngine.Object[] targets)
        {
            Refresh();
            var images = targets.OfType<UIBakedSprite>().Select(t => t.GetComponent<Image>()).Where(i => i != null).ToArray();
            if (images.Length == 0) return;
            var first = images[0].sprite;
            bool mixed = images.Any(i => i.sprite != first);
            if (selectedPath == null || !catalog.ContainsKey(selectedPath))
                selectedPath = catalog.Keys.FirstOrDefault(p => !mixed && catalog[p].Contains(first)) ??
                    (catalog.ContainsKey(DefaultAtlas) ? DefaultAtlas : catalog.Keys.OrderBy(p => p).FirstOrDefault());
            using (new EditorGUILayout.VerticalScope())
            {
                if (catalog.Count == 0)
                    EditorGUILayout.HelpBox("Create default UI atlases from Tools > Modular UI > Create Default UI Atlases.", MessageType.Info);
                else
                {
                    var paths = catalog.Keys.OrderBy(p => p).ToArray();
                    int index = Array.IndexOf(paths, selectedPath);
                    int next = EditorGUILayout.Popup("Atlas", Mathf.Max(0, index), paths.Select(p => p.Substring(p.LastIndexOf('/') + 1) + (paths.Count(other => other.Substring(other.LastIndexOf('/') + 1) == p.Substring(p.LastIndexOf('/') + 1)) > 1 ? " — " + p : "")).ToArray());
                    bool atlasChanged = paths[next] != selectedPath;
                    selectedPath = paths[next];
                    var sprites = catalog[selectedPath];
                    if (atlasChanged && sprites.Length > 0 && (mixed || !sprites.Contains(first)))
                    {
                        Assign(images, sprites[0]);
                        first = sprites[0];
                        mixed = false;
                    }
                    string label = mixed ? "Mixed" : first ? ObjectNames.NicifyVariableName(first.name.Replace("_TintMask", "")) : "None";
                    if (GUILayout.Button("Shape Preset: " + label, EditorStyles.popup))
                    {
                        var menu = new GenericMenu();
                        if (sprites.Length == 0) menu.AddDisabledItem(new GUIContent("No compatible masks"));
                        foreach (var sprite in sprites)
                        {
                            var choice = sprite;
                            string name = ObjectNames.NicifyVariableName(sprite.name.Replace("_TintMask", ""));
                            if (sprites.Count(s => s.name == sprite.name) > 1) name += " (" + AssetDatabase.GetAssetPath(sprite).Replace('/', '\u2215') + ")";
                            menu.AddItem(new GUIContent(name), !mixed && first == sprite, () => Assign(images, choice));
                        }
                        menu.ShowAsContext();
                    }
                    if (images.Any(i => i.overrideSprite != i.sprite && i.overrideSprite != null))
                        EditorGUILayout.HelpBox("An Image override sprite is active. Selecting a shape clears the current override. Selectable Sprite Swap can set it again.", MessageType.Info);
                    if (!mixed && first && !sprites.Contains(first)) EditorGUILayout.LabelField("Current sprite is outside selected atlas", EditorStyles.miniLabel);

                }

            }
        }

        static void Assign(Image[] images, Sprite sprite)
        {
            if (!sprite) return;
            Undo.RecordObjects(images, "Apply Atlas Shape");
            foreach (var image in images)
            {
                if (!image) continue;
                image.overrideSprite = null;
                var serializedImage = new SerializedObject(image);
                serializedImage.Update();
                var source = serializedImage.FindProperty("m_Sprite");
                if (source != null)
                {
                    source.objectReferenceValue = sprite;
                    serializedImage.ApplyModifiedProperties();
                }
                image.sprite = sprite;
                if (image.type == Image.Type.Simple || image.type == Image.Type.Sliced)
                    image.type = sprite.border.sqrMagnitude > 0 ? Image.Type.Sliced : Image.Type.Simple;
                image.SetAllDirty();
                var tint = image.GetComponent<UIBakedSprite>();
                if (tint) tint.Refresh();
                var owner=image.GetComponent<ModularUIImage>();
                if(owner && owner.Initialized && owner.ActiveMode!=ModularImageMode.LiveEffects)
                {
                    Undo.RecordObject(owner,"Capture Atlas Shape");
                    owner.CaptureCurrentSource();
                    EditorUtility.SetDirty(owner);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(owner);
                }
                EditorUtility.SetDirty(image);
                PrefabUtility.RecordPrefabInstancePropertyModifications(image);
            }
            Canvas.ForceUpdateCanvases();
            SceneView.RepaintAll();
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }
    }
}
