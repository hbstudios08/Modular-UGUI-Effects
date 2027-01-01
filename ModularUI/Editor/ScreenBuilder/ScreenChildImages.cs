using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ModularUIEffects
{
    [Serializable]
    internal sealed class ScreenChildImage
    {
        public Sprite Sprite;
        public string Symbol="home";
        public bool UseSprite,Filled;
        public MaterialSymbolStyle Style=MaterialSymbolStyle.Rounded;
        public BakedPalette Preset=BakedPalette.Custom;
        public ModularUIColorPalette CustomPalette;
        public Color Tint=Color.white;
        public Rect Bounds=new Rect(.3f,.3f,.4f,.4f);
        public ScreenChildImage Copy(){var copy=(ScreenChildImage)MemberwiseClone();copy.CustomPalette=CustomPalette?.Copy();return copy;}
    }

    internal static class ScreenChildImages
    {
        internal static bool ButtonEnabled(ScreenElement e)=>e.OverrideButtonInteraction?e.ButtonInteractionEnabled:e.Kind==ScreenElementKind.Button;
        internal static bool CanEdit(GameObject go)
        {
            if(!go||go.GetComponent<LayoutGroup>())return false;
            var owner=go.GetComponent<ModularUIComposite>();
            if(!owner||owner.ChildImages==null)return true;
            if(owner.ChildImages.FindAll(x=>x&&x.gameObject.activeSelf).Count>ModularUIComposite.MaxChildImages)return false;
            foreach(var image in owner.ChildImages)
            {
                if(!image||!image.gameObject.activeSelf)continue;
                var rt=image.rectTransform;
                if(rt.parent!=go.transform||rt.offsetMin.sqrMagnitude>.001f||rt.offsetMax.sqrMagnitude>.001f||
                    (rt.localScale-Vector3.one).sqrMagnitude>.001f||Quaternion.Angle(rt.localRotation,Quaternion.identity)>.05f)return false;
            }
            return true;
        }
        internal static List<ScreenChildImage> Capture(GameObject go)
        {
            var result=new List<ScreenChildImage>();var owner=go.GetComponent<ModularUIComposite>();
            if(!owner||owner.ChildImages==null)return result;
            foreach(var image in owner.ChildImages)
                if(image&&image.transform.parent==go.transform&&image.gameObject.activeSelf)
                    result.Add(new ScreenChildImage{UseSprite=true,Sprite=image.sprite,Tint=image.color,Bounds=ModularUIComposite.ChildBounds(image)});
            return result;
        }
        internal static bool Same(List<ScreenChildImage> a,List<ScreenChildImage> b)
        {
            int count=a?.Count??0;if(count!=(b?.Count??0))return false;
            for(int i=0;i<count;i++)
            {
                var x=a[i];var y=b[i];
                if(x.UseSprite!=y.UseSprite||x.Sprite!=y.Sprite||x.Symbol!=y.Symbol||x.Style!=y.Style||x.Filled!=y.Filled||x.Preset!=y.Preset||JsonUtility.ToJson(x.CustomPalette)!=JsonUtility.ToJson(y.CustomPalette)||x.Tint!=y.Tint||x.Bounds!=y.Bounds)return false;
            }
            return true;
        }
        internal static void Validate(ScreenElement element)
        {
            if(!ModularUIComposite.Supports(element.Kind))return;
            if((element.ChildImages?.Count??0)>ModularUIComposite.MaxChildImages)throw new InvalidOperationException("Too many child images.");
            if(element.ChildImages==null)return;
            foreach(var child in element.ChildImages)
            {
                if(child==null||child.UseSprite&&!child.Sprite||!child.UseSprite&&!MaterialSymbolCatalog.Load(child.Style,child.Filled).Has(child.Symbol))
                    throw new InvalidOperationException("Choose a valid child sprite or Google icon for "+element.Name+".");
                var b=child.Bounds;
                if(b.width<=0||b.height<=0||b.x<0||b.y<0||b.xMax>1.0001f||b.yMax>1.0001f||
                    float.IsNaN(b.x)||float.IsNaN(b.y)||float.IsNaN(b.width)||float.IsNaN(b.height))
                    throw new InvalidOperationException("Invalid child image bounds.");
            }
        }
        internal static void ApplyButton(GameObject go,ScreenElement e)
        {
            if(!ModularUIComposite.Supports(e.Kind)||!e.OverrideButtonInteraction)return;
            var button=go.GetComponent<Button>();var image=go.GetComponent<Image>();
            if(!button&&!e.ButtonInteractionEnabled)return;
            bool created=!button;
            if(created)button=Undo.AddComponent<Button>(go);
            Undo.RecordObject(button,"Set Button Interaction");if(image)Undo.RecordObject(image,"Set Button Interaction");
            ModularUIComposite.ConfigureButton(button,image,e.ButtonInteractionEnabled,created,e.Kind==ScreenElementKind.Image);
            if(e.Kind==ScreenElementKind.Image)
            {
                var owner=go.GetComponent<ModularUIComposite>();if(!owner)owner=Undo.AddComponent<ModularUIComposite>(go);
                Undo.RecordObject(owner,"Set Image Control");owner.ImageControl=true;PrefabUtility.RecordPrefabInstancePropertyModifications(owner);
            }
            PrefabUtility.RecordPrefabInstancePropertyModifications(button);if(image)PrefabUtility.RecordPrefabInstancePropertyModifications(image);
        }
        internal static void Apply(GameObject go,ScreenElement element)
        {
            if(!ModularUIComposite.Supports(element.Kind))return;
            var entries=element.ChildImages??new List<ScreenChildImage>();var owner=go.GetComponent<ModularUIComposite>();
            if(entries.Count==0&&!owner)return;
            if(!owner)owner=Undo.AddComponent<ModularUIComposite>(go);
            Undo.RecordObject(owner,"Edit Child Images");owner.ImageControl=element.Kind==ScreenElementKind.Image;
            if(owner.ChildImages==null)owner.ChildImages=new List<Image>();
            var active=owner.ChildImages.FindAll(x=>x&&x.transform.parent==go.transform&&x.gameObject.activeSelf);
            for(int i=0;i<entries.Count;i++)
            {
                var data=entries[i];
                var sprite=data.UseSprite?data.Sprite:MaterialSymbolAssets.GetOrCreate(data.Symbol,data.Style,data.Filled,64,false,data.Preset);
                Image child=i<active.Count?active[i]:null;
                if(!child)
                {
                    var node=new GameObject("Child Image",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
                    Undo.RegisterCreatedObjectUndo(node,"Add Child Image");Undo.SetTransformParent(node.transform,go.transform,"Parent Child Image");
                    node.transform.localScale=Vector3.one;node.transform.localRotation=Quaternion.identity;node.transform.localPosition=Vector3.zero;
                    node.layer=go.layer;child=node.GetComponent<Image>();owner.ChildImages.Add(child);
                }
                Undo.RecordObjects(new UnityEngine.Object[]{child,child.rectTransform},"Edit Child Image");
                ModularUIComposite.ConfigureImage(child,sprite,data.Tint,ScreenAppearance.Clamp(data.Bounds));
                PrefabUtility.RecordPrefabInstancePropertyModifications(child);PrefabUtility.RecordPrefabInstancePropertyModifications(child.rectTransform);
            }
            // Keep removed authored children as disabled objects, protecting existing scene references.
            for(int i=entries.Count;i<active.Count;i++)
            {Undo.RecordObject(active[i].gameObject,"Disable Child Image");active[i].gameObject.SetActive(false);PrefabUtility.RecordPrefabInstancePropertyModifications(active[i].gameObject);}
            PrefabUtility.RecordPrefabInstancePropertyModifications(owner);
        }
    }
}
