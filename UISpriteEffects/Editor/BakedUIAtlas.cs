using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace ModularUIEffects
{
    internal static class BakedUIAtlas
    {
        [MenuItem("Tools/Modular UI/Create Baked UI Atlas")]
        static void Create()
        {
            const string folder = "Assets/ModularUIBaked";
            if (!AssetDatabase.IsValidFolder(folder))
            {
                EditorUtility.DisplayDialog("Baked UI Atlas", "Bake static UI Images first.", "OK");
                return;
            }
            var existing = AssetDatabase.LoadAssetAtPath<SpriteAtlas>("Assets/ModularUIBakedAtlas.spriteatlas");
            if (existing != null)
            {
                Selection.activeObject = existing;
                EditorGUIUtility.PingObject(existing);
                return;
            }
            var packable = AssetDatabase.LoadAssetAtPath<DefaultAsset>(folder);
            if (packable == null) return;
            var atlas = new SpriteAtlas();
            var packing = atlas.GetPackingSettings();
            packing.enableRotation = false;
            packing.enableTightPacking = false;
            packing.padding = 4;
            atlas.SetPackingSettings(packing);
            atlas.Add(new Object[] { packable });
            atlas.SetIncludeInBuild(true);
            string path = AssetDatabase.GenerateUniqueAssetPath("Assets/ModularUIBakedAtlas.spriteatlas");
            AssetDatabase.CreateAsset(atlas, path);
            AssetDatabase.SaveAssets();
            Selection.activeObject = atlas;
            EditorGUIUtility.PingObject(atlas);
            Debug.Log("Modular UI: created baked UI atlas. Check Pack Preview and test batching in Play Mode.", atlas);
        }
    }
}
