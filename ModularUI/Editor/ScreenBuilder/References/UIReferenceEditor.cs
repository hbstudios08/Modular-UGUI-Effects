using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    internal static class UIReferenceEditor
    {
        internal static void Draw(UIReferenceSettings data,string display,IEnumerable<UIReferenceSettings> others,bool screen=false)
        {
            if(!screen)data.Enabled=EditorGUILayout.Toggle("Expose to Scripts",data.Enabled);
            else data.Enabled=true;
            if(!data.Enabled)return;
            if(string.IsNullOrEmpty(data.Name))data.Name=UIReferenceNames.Unique(display,others);
            var name=EditorGUILayout.DelayedTextField("Reference Name",data.Name);
            if(name!=data.Name)
            {
                var copy=data.Copy();
                try{copy.Rename(name);UIReferenceNames.Validate(others.Concat(new[]{copy}));data.Rename(name);}
                catch(ArgumentException ex){EditorUtility.DisplayDialog("Script Reference",ex.Message,"OK");}
            }
            if(data.Aliases!=null&&data.Aliases.Count>0)
            {
                EditorGUILayout.LabelField("Previous names",EditorStyles.miniLabel);
                foreach(var alias in data.Aliases.ToArray())
                {
                    EditorGUILayout.BeginHorizontal();EditorGUILayout.LabelField(alias);
                    if(GUILayout.Button("Remove",GUILayout.Width(65))&&EditorUtility.DisplayDialog("Remove alias","Scripts using "+alias+" will need updating.","Remove","Cancel"))data.Aliases.Remove(alias);
                    EditorGUILayout.EndHorizontal();
                }
            }
            EditorGUILayout.LabelField(screen?"Screen: "+data.Name:"Reference: "+data.Name,EditorStyles.wordWrappedMiniLabel);
        }
    }
}
