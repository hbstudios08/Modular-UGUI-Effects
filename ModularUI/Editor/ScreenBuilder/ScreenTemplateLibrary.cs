using System.Linq;
using UnityEditor;
using UnityEngine;
namespace ModularUIEffects
{
    internal static class ScreenTemplateLibrary
    {
        internal const string Folder="Assets/ModularUITemplates";
        internal static GameObject[] Load()
        {
            if(!AssetDatabase.IsValidFolder(Folder))return new GameObject[0];
            return AssetDatabase.FindAssets("t:Prefab",new[]{Folder}).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<GameObject>).Where(p=>p && p.GetComponent<RectTransform>()).OrderBy(p=>p.name).ToArray();
        }
        internal static bool CanSave(GameObject root) => root && !EditorUtility.IsPersistent(root) && root.scene.IsValid() && root.scene.isLoaded && root.GetComponent<RectTransform>() && !root.GetComponent<Canvas>();
        internal static GameObject Save(GameObject root)
        {
            if(!CanSave(root) || !ModularUICreateMenu.ScreenBuildAllowed)return null;
            if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets","ModularUITemplates");
            string name=string.Concat(root.name.Select(c=>System.IO.Path.GetInvalidFileNameChars().Contains(c)||c=='/'||c=='\\'?'_':c)).Trim();
            if(string.IsNullOrEmpty(name))name="UI Template";
            string path=AssetDatabase.GenerateUniqueAssetPath(Folder+"/"+name+".prefab");
            return PrefabUtility.SaveAsPrefabAsset(root,path);
        }
    }
}
