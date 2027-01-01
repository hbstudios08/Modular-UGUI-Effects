using System;
using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    // Compact draft-only icon row. The catalog grid lives in a separate utility window.
    internal sealed class ScreenDesignerIconPicker : IDisposable
    {
        string selectedKey;
        Texture2D selectedTexture;
        ScreenDesignerIconSelectionWindow window;

        public void Dispose()
        {
            if(window)window.Close();
            window=null;ClearSelected();
        }
        void ClearSelected()
        {if(selectedTexture)UnityEngine.Object.DestroyImmediate(selectedTexture);selectedTexture=null;selectedKey=null;}

        internal void Draw(string current,bool canAuto,MaterialSymbolStyle style,bool filled,Action auto,Action<string> select)
        {
            try
            {
                current=current??"";
                var catalog=MaterialSymbolCatalog.Load(style,filled);
                string key=style+"|"+filled+"|"+current;
                if(key!=selectedKey)
                {
                    ClearSelected();
                    if(catalog.Has(current))selectedTexture=MaterialSymbolRasterizer.Render(catalog.Get(current),32);
                    selectedKey=key;
                }
                EditorGUILayout.BeginHorizontal();
                try
                {
                    var previewStyle=new GUIStyle(EditorStyles.label){imagePosition=ImagePosition.ImageLeft,clipping=TextClipping.Clip};
                    var name=(current??"Choose icon").Replace('_',' ');
                    GUILayout.Label(new GUIContent(name,selectedTexture,current),previewStyle,GUILayout.Height(36),GUILayout.ExpandWidth(true));
                    using(new EditorGUI.DisabledScope(!canAuto))
                        if(GUILayout.Button("Auto",GUILayout.Width(44),GUILayout.Height(24)))
                        {if(window)window.Close();auto?.Invoke();}
                    if(GUILayout.Button("Select Icon",GUILayout.Width(82),GUILayout.Height(24)))
                    {
                        if(window)window.Close();
                        window=ScreenDesignerIconSelectionWindow.Open(current,style,filled,select);
                    }
                }
                finally{EditorGUILayout.EndHorizontal();}
                if(!catalog.Has(current))EditorGUILayout.HelpBox("Icon not found. Use Select Icon to choose a valid Google symbol.",MessageType.Warning);
            }
            catch(Exception ex){EditorGUILayout.HelpBox(ex.Message,MessageType.Warning);}
        }
    }
}
