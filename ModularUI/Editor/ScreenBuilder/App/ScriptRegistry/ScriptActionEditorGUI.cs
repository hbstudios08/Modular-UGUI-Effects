using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    internal static class ScriptActionEditorGUI
    {
        public static void Draw(AppNavigation route,AppProjectSettings settings)
        {
            var registry=ModularUIScriptRegistry.FindActive(out var reason);
            if(!registry)
            {
                EditorGUILayout.HelpBox(reason,MessageType.Info);
                if(GUILayout.Button("Create / Open Script Registry"))ModularUIScriptRegistryInspector.CreateRegistry();
                if(!string.IsNullOrEmpty(route.ScriptMethod))EditorGUILayout.LabelField("Saved method",ScriptActionArguments.SavedSignature(route));
                return;
            }
            var scripts=ScriptActionAuthoringGUI.Choices(registry,out var warning);
            if(!string.IsNullOrEmpty(warning))EditorGUILayout.HelpBox(warning,MessageType.Warning);
            if(GUILayout.Button("Open Script Registry"))Selection.activeGameObject=registry.gameObject;
            if(scripts.Count==0){EditorGUILayout.HelpBox("No eligible registered methods. Assign scripts to the registry first.",MessageType.Info);return;}
            int selected=scripts.FindIndex(s=>s.Id==route.ScriptTypeId)+1;
            var labels=new List<string>{ScriptActionAuthoringGUI.MissingLabel("Choose script",selected==0?route.ScriptTypeId:"")};
            labels.AddRange(scripts.ConvertAll(s=>s.Label));
            int next=DesignerDropdown.Popup("Script Instance",selected,labels.ToArray());
            if(next!=selected){route.ScriptTypeId=next==0?"":scripts[next-1].Id;ScriptActionArguments.SelectMethod(route,null);}
            if(next==0)return;
            var methods=scripts[next-1].Methods;
            int current=ScriptActionAuthoringGUI.MethodIndex(methods,route);
            int choice=DesignerDropdown.Popup("Public Method",current,ScriptActionAuthoringGUI.MethodLabels(methods,route,current));
            if(choice!=current)ScriptActionArguments.SelectMethod(route,choice==0?null:methods[choice-1]);
            if(choice>0)ScriptActionAuthoringGUI.DrawArguments(route,methods[choice-1],settings,(label,index,options)=>DesignerDropdown.Popup(label,index,options));
        }
    }
}
