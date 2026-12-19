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
        static GameObject BuildToggle(Transform parent,Assets a,BakedPalette p)
        {
            GameObject go;Image image;
            go=Attach(new GameObject("Toggle",typeof(RectTransform),typeof(Toggle)),parent,new Vector2(200,44));
            image=ChildImage("Background",go.transform,new Vector2(0,.5f),new Vector2(0,.5f),new Vector2(0,-16),new Vector2(32,16));Style(image,a,"OutlinedCircle",p,"Input");
            var mark=ChildImage("Indicator",image.transform,Vector2.zero,Vector2.one,new Vector2(8,8),new Vector2(-8,-8));Plain(mark,a.Normal("Circle"),Accent(p));
            var toggle=go.GetComponent<Toggle>();Undo.RecordObject(toggle,"Configure Toggle");toggle.graphic=mark;SelectableStyle(toggle,image);toggle.isOn=true;
            Label(go.transform,"Toggle",TextColor(p),Vector2.zero,Vector2.one,new Vector2(42,0),Vector2.zero,TextAlignmentOptions.MidlineLeft).raycastTarget=true;return go;
        }
    }
}
