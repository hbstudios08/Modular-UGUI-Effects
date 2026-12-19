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
        static GameObject BuildInputField(Transform parent,Assets a,BakedPalette p)
        {
            GameObject go;Image image;
            go=Attach(TMP_DefaultControls.CreateInputField(TMPResources(a)),parent,new Vector2(240,48));
            var input=go.GetComponent<TMP_InputField>();image=go.GetComponent<Image>();Style(image,a,"InputField",p,"Input");SelectableStyle(input,image);
            Undo.RecordObject(input.textComponent,"Style Input Text");input.textComponent.font=TMP_Settings.defaultFontAsset;input.textComponent.color=TextColor(p);if(input.placeholder is TMP_Text placeholder){Undo.RecordObject(placeholder,"Style Placeholder");placeholder.font=TMP_Settings.defaultFontAsset;placeholder.text="Enter text...";placeholder.color=new Color(.8f,.76f,.7f,1);}return go;
        }
    }
}
