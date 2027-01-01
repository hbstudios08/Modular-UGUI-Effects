using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ModularUIEffects
{
    internal sealed partial class ModularUICreateMenu
    {
        static GameObject BuildImage(Transform parent,Assets assets,BakedPalette palette)
        {
            var go=Root("Image",parent,new Vector2(100,100));
            Style(go.GetComponent<Image>(),assets,"Rectangle",palette,"Panel",false);
            var owner=go.GetComponent<ModularUIImage>();
            Undo.RecordObject(owner,"Set Image source");
            owner.normalSprite=assets.Normal("Rectangle");
            EditorUtility.SetDirty(owner);
            return go;
        }
    }
}
