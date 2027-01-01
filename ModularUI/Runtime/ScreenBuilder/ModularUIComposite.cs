using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ModularUIEffects
{
    // Serialized ownership only: no Update or extra rendering. Images are ordinary native uGUI children.
    [DisallowMultipleComponent]
    public sealed class ModularUIComposite : MonoBehaviour
    {
        public const int MaxChildImages=16;
        public bool ImageControl;
        public List<Image> ChildImages=new List<Image>();

        public static bool Supports(ScreenElementKind kind)=>kind==ScreenElementKind.Image||kind==ScreenElementKind.Button;
        public static Rect ChildBounds(Image image)
        {
            var rt=image.rectTransform;
            return Rect.MinMaxRect(rt.anchorMin.x,1-rt.anchorMax.y,rt.anchorMax.x,1-rt.anchorMin.y);
        }
        public static void ConfigureImage(Image image,Sprite sprite,Color tint,Rect bounds)
        {
            image.sprite=sprite;image.color=tint;image.type=Image.Type.Simple;image.preserveAspect=true;image.raycastTarget=false;
            image.enabled=true;RuntimeScreenInstance.SetRect(image.rectTransform,bounds);
        }
        public static bool ButtonEnabled(GameObject go)
        {
            var button=go.GetComponent<Button>();return button&&button.enabled&&button.interactable;
        }
        public static void ConfigureButton(Button button,Image image,bool enabled,bool created,bool imageControl)
        {
            if(created){button.targetGraphic=image;button.transition=Selectable.Transition.None;}
            if(image&&(enabled||imageControl))image.raycastTarget=enabled;
            if(enabled)button.interactable=true;
            button.enabled=enabled;
        }
    }
}
