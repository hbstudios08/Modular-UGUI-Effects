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
        static GameObject BuildScrollView(Transform parent,Assets a,BakedPalette p)
        {
            GameObject go;Image image;
            go=Attach(DefaultControls.CreateScrollView(UGUIResources(a)),parent,new Vector2(360,260));image=go.GetComponent<Image>();Style(image,a,"SoftPanel",p,"Panel");
            var scroll=go.GetComponent<ScrollRect>();Undo.RecordObject(scroll,"Configure Scroll View");scroll.horizontal=false;if(scroll.horizontalScrollbar){Undo.RecordObject(scroll.horizontalScrollbar.gameObject,"Configure Scrollbars");scroll.horizontalScrollbar.gameObject.SetActive(false);scroll.horizontalScrollbar=null;}
            if(scroll.viewport){var viewportImage=scroll.viewport.GetComponent<Image>();if(viewportImage)Plain(viewportImage,a.Normal("Rectangle"),Color.white,true);var mask=scroll.viewport.GetComponent<Mask>();if(mask){Undo.RecordObject(mask,"Configure Viewport Mask");mask.showMaskGraphic=false;}}
            if(scroll.verticalScrollbar)StyleScrollbar(scroll.verticalScrollbar,a,p);
            if(scroll.content){Undo.RecordObject(scroll.content,"Layout Scroll Content");scroll.content.anchorMin=new Vector2(0,1);scroll.content.anchorMax=new Vector2(1,1);scroll.content.pivot=new Vector2(.5f,1);scroll.content.anchoredPosition=Vector2.zero;scroll.content.sizeDelta=new Vector2(0,480);}
            return go;
        }
    }
}
