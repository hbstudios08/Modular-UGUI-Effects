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
        static GameObject BuildButton(Transform parent,Assets a,BakedPalette p)
        {
            GameObject go;Image image;
            go=Root(ObjectNames.NicifyVariableName(Control.Button.ToString()),parent,new Vector2(200,56));image=go.GetComponent<Image>();
            Style(image,a,"SoftButton",p,"Button");
            SelectableStyle(Undo.AddComponent<Button>(go),image);Label(go.transform,"Button",TextColor(p,true),Vector2.zero,Vector2.one,new Vector2(8,4),new Vector2(-8,-4));return go;
        }
    }
}
