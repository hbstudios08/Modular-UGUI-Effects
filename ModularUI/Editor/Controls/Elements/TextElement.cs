using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
using Object = UnityEngine.Object;

namespace ModularUIEffects
{
    internal sealed partial class ModularUICreateMenu
    {
        static GameObject BuildText(Transform parent,Assets a,BakedPalette p)
        {
            GameObject go;
            go=Attach(new GameObject("Text",typeof(RectTransform),typeof(TextMeshProUGUI)),parent,new Vector2(200,56));
            var text=go.GetComponent<TextMeshProUGUI>();
            Undo.RecordObject(text,"Configure Modular UI Text");
            text.font=TMP_Settings.defaultFontAsset; text.text="Text"; text.fontSize=24; text.alignment=TextAlignmentOptions.Center; text.color=TextColor(p); text.raycastTarget=false;
            return go;
        }
    }
}
