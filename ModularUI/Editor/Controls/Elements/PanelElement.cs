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
        static GameObject BuildPanel(Transform parent,Assets a,BakedPalette p,bool framed)
        {
            GameObject go;
            go=Root(ObjectNames.NicifyVariableName(Control.Panel.ToString()),parent,new Vector2(400,280));Style(go.GetComponent<Image>(),a,framed?"FramedPanel":"SoftPanel",p,"Panel",false);return go;
        }
    }
}
