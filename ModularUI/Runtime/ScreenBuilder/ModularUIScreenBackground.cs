using UnityEngine;
using UnityEngine.UI;

namespace ModularUIEffects
{
    // Stores authored screen settings even for transparent and shared screens. Shared
    // means the host supplies a sibling behind the screen, not a persistent singleton.
    [DisallowMultipleComponent]
    public sealed class ModularUIScreenBackground : MonoBehaviour
    {
        [SerializeField] ScreenBackgroundSettings settings;
        [SerializeField] Sprite sourceSprite;
        [SerializeField] GameObject ownedVisual;
        public ScreenBackgroundSettings Settings=>settings;
        public Sprite SourceSprite=>sourceSprite;
        public GameObject OwnedVisual=>ownedVisual;
        public static ModularUIScreenBackground Create(RectTransform root,ScreenBackgroundSettings data,Sprite sprite)
        {
            if(data==null||!data.OverridesLegacy)return null;
            var marker=root.gameObject.AddComponent<ModularUIScreenBackground>();
            marker.settings=data.Copy();marker.sourceSprite=sprite;
            if(!data.HasVisual||data.Opacity<=0||data.Mode==ScreenBackgroundMode.CustomSprite&&!sprite)return marker;
            var node=new GameObject("Screen Background",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
            node.layer=root.gameObject.layer;node.transform.SetParent(root,false);node.transform.SetAsFirstSibling();
            RuntimeScreenInstance.SetRect((RectTransform)node.transform,new Rect(0,0,1,1));
            var image=node.GetComponent<Image>();image.raycastTarget=false;image.maskable=true;
            data.Colors(out var first,out var second);
            if(data.Mode==ScreenBackgroundMode.CustomSprite)
            {image.sprite=sprite;image.preserveAspect=data.SpriteFit==ScreenBackgroundSpriteFit.Fit;image.color=first;}
            else if(data.Mode==ScreenBackgroundMode.Gradient||data.Mode==ScreenBackgroundMode.Palette)
            {
                image.color=Color.white;
                var gradient=node.AddComponent<ScreenBackgroundGradient>();gradient.First=first;gradient.Second=second;gradient.Direction=data.Direction;
                image.SetVerticesDirty();
            }
            else image.color=first;
            marker.ownedVisual=node;return marker;
        }
    }
}
