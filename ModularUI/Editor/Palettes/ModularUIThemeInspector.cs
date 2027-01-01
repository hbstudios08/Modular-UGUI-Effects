using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace ModularUIEffects
{
    [CustomEditor(typeof(ModularUITheme))]
    public sealed class ModularUIThemeInspector : Editor
    {
        public override void OnInspectorGUI()
        {
            var theme=(ModularUITheme)target;
            EditorGUILayout.HelpBox("Only explicitly linked objects are recolored. Remove a binding to keep an object's custom appearance.",MessageType.Info);
            var assets=ModularUIColorPalette.Assets();var names=new[]{"Load saved palette..."}.Concat(assets.Select(a=>a.name)).ToArray();int index=ModularUIEffects.DesignerDropdown.Popup(0,names);
            if(index>0){var p=ModularUIColorPalette.Load(names[index]);if(p!=null){Undo.RecordObject(theme,"Load UI Palette");theme.palette=p;EditorUtility.SetDirty(theme);}}
            DrawDefaultInspector();
            using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                if(GUILayout.Button("Link Selected Modular Images"))
                {
                    Undo.RecordObject(theme,"Link Theme Images");
                    foreach(var obj in Selection.gameObjects){var owner=obj.GetComponent<ModularUIImage>();if(owner&&!owner.IsText&&!theme.images.Any(b=>b!=null&&b.image==owner))theme.images.Add(new ModularUITheme.ImageBinding{image=owner,role=ModularUIThemeGenerator.GuessRole(owner)});}
                    EditorUtility.SetDirty(theme);PrefabUtility.RecordPrefabInstancePropertyModifications(theme);
                }
                if(GUILayout.Button("Apply Theme to Linked Objects"))
                {
                    Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Apply UI Theme");
                    var objects=theme.images.Where(b=>b!=null&&b.image).SelectMany(b=>new Object[]{b.image,b.image.Baked,b.image.GetComponent<Image>()}).Concat(theme.texts.Where(b=>b!=null&&b.text).SelectMany(b=>new Object[]{b.text,b.text.GetComponent<UIBakedText>()})).Concat(theme.accents.Where(b=>b).Cast<Object>()).Where(o=>o).Distinct().ToArray();
                    Undo.RecordObjects(objects,"Apply UI Theme");theme.Apply();foreach(var o in objects){EditorUtility.SetDirty(o);PrefabUtility.RecordPrefabInstancePropertyModifications(o);}
                    if(theme.gameObject.scene.IsValid())EditorSceneManager.MarkSceneDirty(theme.gameObject.scene);Undo.CollapseUndoOperations(group);
                }
            }
            if(GUILayout.Button("Open Palette Generator"))ModularUIThemeGenerator.Open();
        }
    }
}
