using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    // Style the closed field while preserving native Unity popup selection,
    // keyboard navigation, change checks, mixed values and enum serialization.
    internal static class DesignerDropdown
    {
        static readonly Dictionary<DesignerThemeMode,GUIStyle> styles=new Dictionary<DesignerThemeMode,GUIStyle>();
        static readonly List<Texture2D> textures=new List<Texture2D>();
        static DesignerDropdown(){AssemblyReloadEvents.beforeAssemblyReload+=Release;}
        static GUIStyle Style
        {
            get
            {
                var mode=DesignerTheme.Mode;
                if(mode==DesignerThemeMode.UnityDefault)return EditorStyles.popup;
                if(styles.TryGetValue(mode,out var value))return value;
                bool light=mode==DesignerThemeMode.Light;
                Color32 ink=light?new Color32(32,38,51,255):new Color32(238,240,245,255);
                Color32 normal=light?new Color32(219,225,235,255):new Color32(53,56,64,255);
                Color32 hover=light?new Color32(196,208,229,255):new Color32(67,74,88,255);
                Color32 active=DesignerTheme.Accent;
                var n=Texture(normal,ink);var h=Texture(hover,ink);var a=Texture(active,Color.white);
                value=new GUIStyle(EditorStyles.popup){alignment=TextAnchor.MiddleLeft,clipping=TextClipping.Clip,
                    border=new RectOffset(2,15,2,2),padding=new RectOffset(6,17,1,1),fixedHeight=EditorGUIUtility.singleLineHeight};
                Set(value.normal,n,ink);Set(value.hover,h,ink);Set(value.focused,h,ink);Set(value.active,a,Color.white);
                Set(value.onNormal,a,Color.white);Set(value.onHover,a,Color.white);Set(value.onFocused,a,Color.white);Set(value.onActive,a,Color.white);
                styles[mode]=value;return value;
            }
        }
        static Texture2D Texture(Color32 bg,Color32 arrow)
        {
            const int width=24,height=16;
            var tex=new Texture2D(width,height,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[width*height];for(int i=0;i<pixels.Length;i++)pixels[i]=bg;
            // Downward chevron anchored inside the non-stretching right border.
            for(int j=0;j<4;j++){pixels[(9-j)*width+13+j]=arrow;pixels[(9-j)*width+19-j]=arrow;}
            tex.SetPixels32(pixels);tex.Apply(false,true);textures.Add(tex);return tex;
        }
        static void Set(GUIStyleState state,Texture2D tex,Color ink)
        {
            state.background=tex;
            state.scaledBackgrounds=Array.Empty<Texture2D>();
            state.textColor=ink;
        }
        internal static int Popup(string label,int selected,string[] items,params GUILayoutOption[] options)
            =>EditorGUILayout.Popup(label,selected,items,Style,options);
        internal static int Popup(int selected,string[] items,params GUILayoutOption[] options)
            =>EditorGUILayout.Popup(selected,items,Style,options);
        internal static int Popup(Rect rect,int selected,string[] items)
            =>EditorGUI.Popup(rect,selected,items,Style);
        internal static Enum EnumPopup(string label,Enum selected,params GUILayoutOption[] options)
            =>EditorGUILayout.EnumPopup(label,selected,Style,options);
        internal static int IntPopup(string label,int selected,string[] items,int[] values,params GUILayoutOption[] options)
            =>EditorGUILayout.IntPopup(label,selected,items,values,Style,options);
        // Plain serialized enums in our animator inspector use the same field style.
        // Preserve prefab overrides and mixed-value editing via BeginProperty.
        internal static void EnumProperty(SerializedProperty property)
        {
            if(property==null)return;
            if(property.propertyType!=SerializedPropertyType.Enum||DesignerTheme.Mode==DesignerThemeMode.UnityDefault)
            {EditorGUILayout.PropertyField(property);return;}
            var rect=EditorGUILayout.GetControlRect();
            var content=EditorGUI.BeginProperty(rect,new GUIContent(property.displayName,property.tooltip),property);
            bool mixed=EditorGUI.showMixedValue;
            int indent=EditorGUI.indentLevel;
            try
            {
                EditorGUI.showMixedValue=property.hasMultipleDifferentValues;
                var field=EditorGUI.PrefixLabel(rect,content);EditorGUI.indentLevel=0;
                EditorGUI.BeginChangeCheck();
                int next=EditorGUI.Popup(field,property.enumValueIndex,property.enumDisplayNames,Style);
                if(EditorGUI.EndChangeCheck()&&next>=0&&next<property.enumDisplayNames.Length)
                    property.enumValueIndex=next;
            }
            finally{EditorGUI.indentLevel=indent;EditorGUI.showMixedValue=mixed;EditorGUI.EndProperty();}
        }
        static void Release()
        {
            foreach(var tex in textures)if(tex)UnityEngine.Object.DestroyImmediate(tex);
            textures.Clear();styles.Clear();
        }
    }
}
