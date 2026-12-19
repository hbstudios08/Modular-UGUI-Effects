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
        static GameObject BuildRange(Control c,Transform parent,Assets a,BakedPalette p)
        {
            GameObject go;Image image;
            go=Root(c==Control.Slider?"Slider":"Progress Bar",parent,new Vector2(240,32));image=go.GetComponent<Image>();Style(image,a,"InputField",p,"Input",c==Control.Slider);
            var fillArea=Child("Fill Area",go.transform,Vector2.zero,Vector2.one,new Vector2(6,6),new Vector2(-6,-6));
            var fill=ChildImage("Fill",fillArea,Vector2.zero,new Vector2(.65f,1),Vector2.zero,Vector2.zero);Style(fill,a,"SoftButton",p,"Button",false);
            var slider=Undo.AddComponent<Slider>(go);Undo.RecordObject(slider,"Configure Slider");slider.fillRect=fill.rectTransform;slider.minValue=0;slider.maxValue=1;slider.direction=Slider.Direction.LeftToRight;
            if(c==Control.Slider){var slideArea=Child("Handle Slide Area",go.transform,Vector2.zero,Vector2.one,new Vector2(16,0),new Vector2(-16,0));var handle=ChildImage("Handle",slideArea,new Vector2(.65f,0),new Vector2(.65f,1),new Vector2(-16,0),new Vector2(16,0));Style(handle,a,"CircleButton",p,"Button");handle.preserveAspect=true;slider.handleRect=handle.rectTransform;SelectableStyle(slider,handle);}
            else{slider.interactable=false;slider.transition=Selectable.Transition.None;slider.targetGraphic=null;}
            var range=Undo.AddComponent<ModularUIRangeControl>(go);Undo.RecordObject(range,"Configure Range Geometry");range.Configure(image,fill,slider.handleRect);slider.SetValueWithoutNotify(.65f);range.RefreshGeometry();return go;
        }
    }
}
