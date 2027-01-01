using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    // IMGUI uses the original Font, rather than a TMP SDF material. Imported static
    // TMP assets can retain their source as an editor ref or GUID.
    internal static class ScreenDesignerFontPreview
    {
        static readonly Dictionary<TMP_FontAsset,Font> cache=new Dictionary<TMP_FontAsset,Font>();
        static ScreenDesignerFontPreview(){EditorApplication.projectChanged+=cache.Clear;}
        internal static Font Resolve(TMP_FontAsset asset)
        {
            if(!asset)return null;
            if(cache.TryGetValue(asset,out var font))return font;
            // Some TMP versions expose the source through a property rather than a serialized field.
            try
            {
                var property=asset.GetType().GetProperty("sourceFontFile",System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
                font=property?.GetValue(asset) as Font;
            }
            catch(System.Exception){/* fall back to the editor reference below */}
            if(font){cache[asset]=font;return font;}
            var so=new SerializedObject(asset);
            foreach(string path in new[]{"m_SourceFontFile_EditorRef","m_SourceFontFile"})
            {
                var p=so.FindProperty(path);
                if(p!=null&&p.propertyType==SerializedPropertyType.ObjectReference&&p.objectReferenceValue is Font source)
                {font=source;break;}
            }
            if(!font)
            {
                var p=so.FindProperty("m_SourceFontFileGUID");
                if(p!=null&&p.propertyType==SerializedPropertyType.String&&!string.IsNullOrEmpty(p.stringValue))
                    font=AssetDatabase.LoadAssetAtPath<Font>(AssetDatabase.GUIDToAssetPath(p.stringValue));
            }
            cache[asset]=font;return font;
        }
    }
}
