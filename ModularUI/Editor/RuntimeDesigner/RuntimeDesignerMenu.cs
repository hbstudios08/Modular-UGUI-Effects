using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    internal static class RuntimeDesignerMenu
    {
        [MenuItem("ModularUI/Create Runtime Visual Designer",false,35)]
        static void Create()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            var definition=Selection.activeObject as ModularUIScreenDefinition;
            var app=Selection.activeObject as ModularUIAppDefinition;
            var go=new GameObject("Runtime UI Designer");
            Undo.RegisterCreatedObjectUndo(go,"Create Runtime UI Designer");
            var designer=Undo.AddComponent<ModularUIRuntimeDesigner>(go);
            if(definition){Undo.RecordObject(designer,"Assign Runtime Definition");designer.Definition=definition;EditorUtility.SetDirty(designer);}
            if(app){Undo.RecordObject(designer,"Assign App Definition");designer.AppDefinition=app;EditorUtility.SetDirty(designer);}
            Selection.activeGameObject=go;
        }
    }
}
