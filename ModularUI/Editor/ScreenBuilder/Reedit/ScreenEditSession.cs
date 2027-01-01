using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ModularUIEffects
{
    [Serializable]
    internal sealed class ScreenEditBinding
    {
        public string Id;
        public GameObject Target;
        public Transform Parent;
        public Graphic Text;
        public Image Icon;
        public Sprite Mask;
        public ScreenElement Original;
        public int IconResolution=64;
    }

    [Serializable]
    internal sealed class ScreenEditSession
    {
        public GameObject Root;
        public ScreenLayout Draft;
        public List<ScreenEditBinding> Bindings=new List<ScreenEditBinding>();
        public int Skipped;
        public string RootName;
        public static bool CanLoad(GameObject root)
            => ModularUICreateMenu.ScreenBuildAllowed && root && !EditorUtility.IsPersistent(root) && root.scene.IsValid() && root.scene.isLoaded &&
                root.activeInHierarchy && root.GetComponent<RectTransform>() && root.GetComponentInParent<Canvas>() && !root.GetComponent<Canvas>() && !root.GetComponent<LayoutGroup>();
        public static ScreenEditSession Capture(GameObject root,bool includeContainers=false)
        {
            if(!CanLoad(root))throw new InvalidOperationException("Select an active screen root below a Canvas, outside Play or Prefab Mode.");
            Canvas.ForceUpdateCanvases();
            var rect=(RectTransform)root.transform;
            if(rect.rect.width<=1 || rect.rect.height<=1)throw new InvalidOperationException("Screen root has no measurable layout.");
            var session=new ScreenEditSession{Root=root,RootName=root.name,Draft=new ScreenLayout{Name=root.name,Size=rect.rect.size,IsScreen=true}};
            var background=root.GetComponent<ModularUIScreenBackground>();
            if(background&&background.Settings!=null){session.Draft.Background=background.Settings.Copy();session.Draft.BackgroundSprite=background.SourceSprite;}
            session.ReadChildren(rect,rect,includeContainers);
            return session;
        }
        static bool Driven(RectTransform r)
            => r.parent && r.parent.GetComponent<LayoutGroup>() || r.GetComponent<ContentSizeFitter>() || r.GetComponent<AspectRatioFitter>() || r.GetComponent<Canvas>();
        static bool Transparent(RectTransform r)
        {
            // Only recurse into plain layout containers. Any other component may
            // own children or layout; leave it intact.
            return r.GetComponents<Component>().All(c=>c && c is RectTransform);
        }
        void ReadChildren(RectTransform root,RectTransform parent,bool includeContainers=false,string containerId=null)
        {
            foreach(Transform child in parent)
            {
                var background=root.GetComponent<ModularUIScreenBackground>();
                if(background&&background.OwnedVisual==child.gameObject)continue;
                var r=child as RectTransform;
                if(!r || !child.gameObject.activeSelf){Skipped++;continue;}
                var container=r.GetComponent<ModularUILayoutContainer>();
                if(container)
                {
                    if(!includeContainers||container.Settings==null||!TryBounds(root,r,out var containerBounds,true)){Skipped++;continue;}
                    var data=container.Settings.Copy();if(data.Responsive&&data.OverridePortraitBounds&&root.rect.height>root.rect.width)data.PortraitBounds=containerBounds;else data.Bounds=containerBounds;
                    if(!ScreenContainerLayout.Valid(data)||Draft.Containers.Exists(c=>c.Id==data.Id)){Skipped++;continue;}
                    Draft.Containers.Add(data);
                    foreach(Transform slot in r)
                    {
                        if(!(slot is RectTransform slotRect)||!slot.gameObject.activeSelf){Skipped++;continue;}
                        ReadChildren(root,slotRect,true,data.Id);
                    }
                    continue;
                }
                if(Driven(r)){Skipped++;continue;}
                if(Transparent(r)){ReadChildren(root,r,includeContainers,containerId);continue;}
                if(!TryBounds(root,r,out var bounds,!string.IsNullOrEmpty(containerId))){Skipped++;continue;}
                if(!TryKind(r.gameObject,out var kind)){Skipped++;continue;}
                var go=r.gameObject;var text=FindText(go,kind);
                // A full-screen non-interactive image serves as a background.
                if(string.IsNullOrEmpty(containerId)&&kind==ScreenElementKind.Image && !r.GetComponent<ModularUIComposite>() && bounds.width>.98f && bounds.height>.98f)kind=ScreenElementKind.Background;
                var e=new ScreenElement{Kind=kind,Group="Existing",Name=go.name,Text=ReadText(text),Bounds=bounds,
                    EditId=Guid.NewGuid().ToString("N"),EditTextAllowed=text,EditIconAllowed=false,EditStyleAllowed=false,IconEnabled=false};
                var referenceTag=go.GetComponent<ModularUIReferenceTag>();
                if(referenceTag){e.ReferenceId=referenceTag.ElementId;e.Reference=referenceTag.Reference?.Copy();}
                if(kind==ScreenElementKind.ScrollView&&go.TryGetComponent<ModularUIScrollList>(out var list))e.ScrollList=list.Settings?.Copy();
                if(!string.IsNullOrEmpty(containerId))
                {
                    var data=Draft.Containers.Find(c=>c.Id==containerId);
                    e.ContainerId=containerId;e.ContainerLocalBounds=ScreenContainerLayout.Relative(data.BoundsFor(root.rect.height>root.rect.width),bounds);
                }
                var binding=new ScreenEditBinding{Id=e.EditId,Target=go,Parent=r.parent,Text=text};
                var owner=go.GetComponent<ModularUIImage>();var image=go.GetComponent<Image>();
                e.EditPreviewFill=image?image.color:new Color(.32f,.32f,.35f);
                e.EditPreviewBottom=e.EditPreviewFill;e.EditPreviewBorder=Color.Lerp(e.EditPreviewFill,Color.white,.3f);e.EditPreviewText=text?text.color:Color.white;
                if(owner && image && owner.Initialized && owner.Baked && owner.ActiveMode==ModularImageMode.Baked && ScreenAppearance.Supports(kind))
                {
                    e.EditPreviewFill=owner.Baked.FillColor;e.EditPreviewBottom=owner.Baked.fillGradient!=null?owner.Baked.fillGradient.bottom:e.EditPreviewFill;e.EditPreviewBorder=owner.Baked.BorderColor;
                    var shape=ReadShape(image.sprite);
                    if(shape!=ScreenShape.Default)
                    {
                        e.EditStyleAllowed=true;e.Shape=shape;binding.Mask=image.sprite;
                        if(owner.Baked.OutlineOnly)e.Finish=ScreenFinish.Outline;
                        else if(Enum.TryParse<ScreenFinish>(owner.Baked.AppearanceStyle.ToString(),out var finish))e.Finish=finish;
                    }
                }
                ScreenElementDetails.ReadText(e,text);
                e.Fill=e.EditPreviewFill;e.Bottom=e.EditPreviewBottom;e.Border=e.EditPreviewBorder;
                if(kind==ScreenElementKind.Button){ReadIcon(e,binding);e.ButtonTextEnabled=text&&text.enabled;}
                if(ModularUIComposite.Supports(kind)){e.OverrideButtonInteraction=true;e.ButtonInteractionEnabled=ModularUIComposite.ButtonEnabled(go);e.ChildImages=ScreenChildImages.Capture(go);e.EditChildImagesAllowed=ScreenChildImages.CanEdit(go);}
                e.Effects.Capture(go);
                if(ScreenAppearance.CanEditIconBackground(e)&&owner&&owner.Baked)
                {
                    e.IconBackgroundOverride=true;e.IconFill=!owner.Baked.OutlineOnly;
                    e.IconOutline=owner.Baked.BorderEnabled&&owner.Baked.BorderStrength>0;
                }
                binding.Original=e.Snapshot();Draft.Elements.Add(e);Bindings.Add(binding);
            }
        }
        internal static bool TryBounds(RectTransform root,RectTransform r,out Rect bounds,bool small=false)
        {
            bounds=default;
            if(r.localScale.x<=0||r.localScale.y<=0||Quaternion.Angle(r.localRotation,Quaternion.identity)>.05f)return false;
            var points=new Vector3[4];r.GetWorldCorners(points);
            for(int i=0;i<4;i++)points[i]=root.InverseTransformPoint(points[i]);
            // Axis-aligned rectangle in root coordinates; rotations and overflow
            // are not safely representable in this normalized designer.
            if(Mathf.Abs(points[0].x-points[1].x)>.1f||Mathf.Abs(points[1].y-points[2].y)>.1f||
               Mathf.Abs(points[2].x-points[3].x)>.1f||Mathf.Abs(points[3].y-points[0].y)>.1f)return false;
            var rr=root.rect;
            float x=(points[0].x-rr.xMin)/rr.width,y=(rr.yMax-points[1].y)/rr.height;
            float w=(points[2].x-points[0].x)/rr.width,h=(points[1].y-points[0].y)/rr.height;
            if(w<(small ? .00001f : .02f)||h<(small ? .00001f : .02f)||x<-.002f||y<-.002f||x+w>1.002f||y+h>1.002f)return false;
            bounds=small?Rect.MinMaxRect(Mathf.Clamp01(x),Mathf.Clamp01(y),Mathf.Clamp01(x+w),Mathf.Clamp01(y+h)):ScreenAppearance.Clamp(new Rect(x,y,w,h));return bounds.width>0&&bounds.height>0;
        }
        static bool TryKind(GameObject go,out ScreenElementKind kind)
        {
            if(go.GetComponent<ModularUIComposite>() is ModularUIComposite composite&&composite&&composite.ImageControl&&go.GetComponent<Image>())kind=ScreenElementKind.Image;
            else if(go.GetComponent<Button>())kind=ScreenElementKind.Button;
            else if(go.GetComponent<TMP_InputField>() is TMP_InputField input && input)kind=input.contentType==TMP_InputField.ContentType.Password?ScreenElementKind.Password:ScreenElementKind.Input;
            else if(go.GetComponent<TMP_Dropdown>())kind=ScreenElementKind.Dropdown;
            else if(go.GetComponent<Toggle>())kind=ScreenElementKind.Toggle;
            else if(go.GetComponent<Slider>() is Slider slider && slider)kind=slider.interactable?ScreenElementKind.Slider:ScreenElementKind.ProgressBar;
            else if(go.GetComponent<ScrollRect>())kind=ScreenElementKind.ScrollView;
            else if(go.GetComponent<TMP_Text>()||go.GetComponent<Text>())kind=ScreenElementKind.Label;
            else if(go.GetComponent<Image>())kind=ScreenElementKind.Image;
            else {kind=default;return false;}
            return true;
        }
        static Graphic FindText(GameObject go,ScreenElementKind kind)
        {
            if(kind==ScreenElementKind.Label)return (Graphic)go.GetComponent<TMP_Text>()??go.GetComponent<Text>();
            if(kind==ScreenElementKind.Input||kind==ScreenElementKind.Password)
            {
                var input=go.GetComponent<TMP_InputField>();return input?input.placeholder as Graphic:null;
            }
            if(kind!=ScreenElementKind.Button&&kind!=ScreenElementKind.Toggle)return null;
            var labels=go.GetComponentsInChildren<Graphic>(true).Where(x=>x.transform.parent==go.transform&&(x is TMP_Text||x is Text)).ToArray();
            return labels.Length==1?labels[0]:null;
        }
        internal static string ReadText(Graphic text)=>text is TMP_Text tmp?tmp.text:text is Text legacy?legacy.text:"";
        internal static ScreenShape ReadShape(Sprite sprite)
        {
            if(!sprite)return ScreenShape.Default;
            switch(sprite.name.Replace("_TintMask",""))
            {
                case "ShapeRectangle":case "Rectangle":case "RectangleOutline":return ScreenShape.Rectangle;
                case "ShapeRoundedRectangle":case "RoundedRectangle":case "SoftButton":case "SoftPanel":case "RoundedBevelButton":case "FramedPanel":case "InputField":return ScreenShape.RoundedRectangle;
                case "ShapePill":case "Pill":case "PillButton":return ScreenShape.Pill;
                case "CircleButton":case "OutlinedCircle":return ScreenShape.Circle;
                default:return ScreenShape.Default;
            }
        }
        static void ReadIcon(ScreenElement e,ScreenEditBinding binding)
        {
            var child=binding.Target.transform.Find("Material Symbol");
            if(!child){e.EditIconAllowed=!binding.Target.GetComponent<LayoutGroup>();return;}
            var icon=child.GetComponent<Image>();
            if(!icon||!icon.sprite||!AssetDatabase.GetAssetPath(icon.sprite).StartsWith(MaterialSymbolAssets.Folder+"/",StringComparison.Ordinal))return;
            var parts=icon.sprite.name.Split('_');
            if(parts.Length<4||!Enum.TryParse<MaterialSymbolStyle>(parts[0],out var style)||!int.TryParse(parts[parts.Length-1],out var resolution))return;
            e.EditIconAllowed=true;binding.Icon=icon;binding.IconResolution=resolution;
            e.EditIconStyle=style;e.EditIconFilled=parts[1]=="Filled";
            int nameLength=parts.Length-3;
            var suffix=parts[parts.Length-2];
            if(suffix.StartsWith("MUITheme",StringComparison.Ordinal)&&Enum.TryParse<BakedPalette>(suffix.Substring(8),out var preset))
            {e.IconPreset=preset;nameLength--;}
            e.Icon=string.Join("_",parts.Skip(2).Take(nameLength));
            e.IconEnabled=icon.enabled&&icon.gameObject.activeSelf;
            e.IconColor=icon.color;
            var rt=icon.rectTransform;e.IconOffset=rt.anchoredPosition;var center=(rt.anchorMin+rt.anchorMax)*.5f;
            e.IconPosition=center.x<.35f?MaterialSymbolPosition.Left:center.x>.65f?MaterialSymbolPosition.Right:center.y>.6f?MaterialSymbolPosition.Top:MaterialSymbolPosition.IconOnly;
            e.IconScale=Mathf.Clamp(rt.anchorMax.y-rt.anchorMin.y,.2f,.85f);
            e.ForceIcon=e.IconEnabled&&e.IconPosition==MaterialSymbolPosition.IconOnly;
            e.OverrideIconVariant=true;
        }
    }
}
