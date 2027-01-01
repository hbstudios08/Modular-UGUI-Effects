using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    [InitializeOnLoad]
    internal static class EditorDesignerTheme
    {
        static EditorDesignerTheme(){AssemblyReloadEvents.beforeAssemblyReload+=DesignerTheme.Release;DesignerTheme.Changed+=RepaintWindows;}
        public static DesignerTheme.Scope Open(EditorWindow window)
        {
            var scope=new DesignerTheme.Scope(true,EditorGUIUtility.isProSkin);
            if(DesignerTheme.Mode!=DesignerThemeMode.UnityDefault)
                DesignerTheme.Paint(new Rect(0,0,window.position.width,window.position.height),DesignerTheme.Panel);
            return scope;
        }
        [MenuItem("ModularUI/Designer Theme/Dark")]
        static void Dark()=>Set(DesignerThemeMode.Dark);
        [MenuItem("ModularUI/Designer Theme/Light")]
        static void Light()=>Set(DesignerThemeMode.Light);
        [MenuItem("ModularUI/Designer Theme/Unity Default")]
        static void Default()=>Set(DesignerThemeMode.UnityDefault);
        static void Set(DesignerThemeMode mode)
        {
            DesignerTheme.Mode=mode;
        }
        static void RepaintWindows()
        {
            foreach(var w in Resources.FindObjectsOfTypeAll<EditorWindow>())w.Repaint();
        }
    }
}
