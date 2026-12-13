using UnityEditor;
using UnityEngine;
using TMPro;
using ModularUIEffects;
namespace ModularUISprites
{
    internal static class AtlasAndTextValidation
    {
        internal static void Validate()
        {
            var shader=Resources.Load<Shader>("ModularUI/BakedTextSDF");
            if(shader==null||!shader.isSupported){Debug.LogError("Baked TMP shader missing or unsupported.");return;}
            var font=TMP_Settings.defaultFontAsset;
            if(font==null){Debug.LogWarning("Assign a default TMP font before validation.");return;}
            GameObject root=null;
            try
            {
                root=new GameObject("Baked TMP Test",typeof(RectTransform),typeof(Canvas));root.hideFlags=HideFlags.HideAndDontSave;
                var a=Create(root.transform,font,"Single Player");var b=Create(root.transform,font,"100,500");
                a.color=Color.red;b.color=Color.green;a.ForceMeshUpdate();b.ForceMeshUpdate();
                if(a.fontSharedMaterial.shader!=shader||a.fontSharedMaterial!=b.fontSharedMaterial)throw new System.Exception("Shared material test failed.");
                var fx=b.GetComponent<UIBakedText>();fx.outlineWidth=.2f;fx.Refresh();
                if(a.fontSharedMaterial==b.fontSharedMaterial)throw new System.Exception("Different styles should not mutate shared materials.");
                Debug.Log("Baked TMP material sharing smoke test passed. Inspect visual output and Frame Debugger separately.");
            }
            finally{if(root!=null)Object.DestroyImmediate(root);}
        }
        static TextMeshProUGUI Create(Transform parent,TMP_FontAsset font,string content)
        {
            var g=new GameObject("Test Text",typeof(RectTransform));g.transform.SetParent(parent,false);var t=g.AddComponent<TextMeshProUGUI>();t.font=font;t.text=content;g.AddComponent<UIBakedText>();return t;
        }
    }
}
