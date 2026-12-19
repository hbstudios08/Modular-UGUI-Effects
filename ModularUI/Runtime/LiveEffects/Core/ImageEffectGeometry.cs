using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Sprites;

namespace ModularUIEffects
{
    internal sealed class ImageEffectGeometry
    {
        bool validCoords, validLayout;
        Vector2 size = Vector2.one;
        Vector4 innerLayout, innerUV, outerUV;

        internal (bool, bool, Vector2, Vector4, Vector4, Vector4) State => (validCoords, validLayout, size, innerLayout, innerUV, outerUV);

        public Vector2 ScreenUnits(Image image)
        {
            #if UNITY_EDITOR
            var preview=image.GetComponent<UISpriteEffects>();
            if(preview!=null && preview.EditorSnapshotScreenScale.x>0 && preview.EditorSnapshotScreenScale.y>0)return preview.EditorSnapshotScreenScale;
#endif
            var canvas = image.canvas;
            if (canvas == null) return Vector2.one;
            var root = canvas.rootCanvas;
            var camera = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : (root.worldCamera != null ? root.worldCamera : Camera.main);
            var rt = image.rectTransform;
            var origin = rt.rect.center;
            Vector2 a = RectTransformUtility.WorldToScreenPoint(camera, rt.TransformPoint(origin));
            Vector2 x = RectTransformUtility.WorldToScreenPoint(camera, rt.TransformPoint(origin + Vector2.right));
            Vector2 y = RectTransformUtility.WorldToScreenPoint(camera, rt.TransformPoint(origin + Vector2.up));
            return new Vector2(Mathf.Max(.001f, (x-a).magnitude), Mathf.Max(.001f, (y-a).magnitude));
        }

        public void Apply(Material m, EffectScalingMode mode)
        {
            if (!m.HasProperty("_FxLayoutMapping")) return;
            m.SetFloat("_FxMeshCoords", validCoords ? 1 : 0);
            m.SetFloat("_FxLayoutMapping", validLayout && mode != EffectScalingMode.TexturePixels ? 1 : 0);
            m.SetFloat("_FxScalingMode", (int)mode);
            m.SetVector("_FxLayoutSize", new Vector4(size.x,size.y,0,0));
            m.SetVector("_FxInnerLayout", innerLayout);
            m.SetVector("_FxInnerUV", innerUV);
            m.SetVector("_FxOuterUV", outerUV);
        }

        public bool TryEdgeFieldKey(Image image, Sprite sprite, EffectScalingMode mode, float radius, out SpriteEdgeFieldCache.Key key)
        {
            key=default;
            if(!validLayout || sprite==null || sprite.associatedAlphaSplitTexture!=null || image.mainTexture==null || radius<=0 || (mode!=EffectScalingMode.UILayoutUnits && mode!=EffectScalingMode.Relative))return false;
            float layoutRadius=mode==EffectScalingMode.Relative?radius*Mathf.Min(size.x,size.y)*.01f:radius;
            int padding=Mathf.Max(8,Mathf.CeilToInt(layoutRadius/8)*8);
            if(padding>128)return false;
            key=new SpriteEdgeFieldCache.Key{sprite=sprite,texture=image.mainTexture,size=size,innerLayout=innerLayout,innerUV=innerUV,outerUV=outerUV,bounds=DataUtility.GetOuterUV(sprite),padding=padding};
            return true;
        }

        static float FindAxis(VertexHelper vh, int axis, float uv, float min, float length, bool upper)
        {
            float best = float.MaxValue;
            float pos = upper ? 0 : 1;
            UIVertex v = default;
            for (int i=0; i<vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v,i);
                float d = Mathf.Abs(v.uv0[axis]-uv);
                float t = Mathf.Clamp01((v.position[axis]-min)/length);
                if (d < best-1e-7f) { best=d; pos=t; }
                else if (Mathf.Abs(d-best)<=1e-7f) pos=upper ? Mathf.Max(pos,t) : Mathf.Min(pos,t);
            }
            return pos;
        }

        public void Build(Image image, VertexHelper vh, bool spatial, EffectScalingMode mode, bool expand, float padding)
        {
            validCoords = validLayout = false;
            if (vh.currentVertCount == 0 || image.canvas == null) return;
            UIVertex v = default;
            Vector2 min = new Vector2(float.MaxValue,float.MaxValue), max = new Vector2(float.MinValue,float.MinValue);
            Vector2 uvMin=min, uvMax=max;
            for (int i=0;i<vh.currentVertCount;i++)
            {
                vh.PopulateUIVertex(ref v,i);
                Vector2 pos=v.position, uv=new Vector2(v.uv0.x,v.uv0.y);
                min=Vector2.Min(min,pos); max=Vector2.Max(max,pos);
                uvMin=Vector2.Min(uvMin,uv); uvMax=Vector2.Max(uvMax,uv);
            }
            size=max-min;
            if (size.x<.001f || size.y<.001f) return;
            validCoords=true;
            bool simple=image.type==Image.Type.Simple && !image.useSpriteMesh && vh.currentVertCount==4;
            var sprite=image.overrideSprite != null ? image.overrideSprite : image.sprite;
            bool sliced=image.type==Image.Type.Sliced && image.fillCenter && sprite!=null;
            Vector2 span=uvMax-uvMin;
            validLayout=spatial && (simple||sliced) && span.x>0 && span.y>0;
            innerLayout=new Vector4(0,0,1,1);
            outerUV=new Vector4(uvMin.x,uvMin.y,uvMax.x,uvMax.y);
            innerUV=outerUV;
            if (validLayout && sliced && sprite.border.sqrMagnitude>0)
            {
                innerUV=DataUtility.GetInnerUV(sprite);
                innerLayout=new Vector4(
                    FindAxis(vh,0,innerUV.x,min.x,size.x,false),
                    FindAxis(vh,1,innerUV.y,min.y,size.y,false),
                    FindAxis(vh,0,innerUV.z,min.x,size.x,true),
                    FindAxis(vh,1,innerUV.w,min.y,size.y,true));
                if(innerUV.x<=uvMin.x+1e-7f) innerLayout.x=0;
                if(innerUV.y<=uvMin.y+1e-7f) innerLayout.y=0;
                if(innerUV.z>=uvMax.x-1e-7f) innerLayout.z=1;
                if(innerUV.w>=uvMax.y-1e-7f) innerLayout.w=1;
            }
            bool layout=validLayout && mode!=EffectScalingMode.TexturePixels;
            Vector2 posPad=Vector2.zero, uvPad=Vector2.zero;
            if (expand && spatial && padding>0 && (layout || simple))
            {
                float pad=padding+1;
                if(layout)
                {
                    posPad=Vector2.one*pad;
                    if(mode==EffectScalingMode.Relative) posPad*=Mathf.Min(size.x,size.y)*.01f;
                    if(mode==EffectScalingMode.ScreenPixels)
                    {
                        var scale=ScreenUnits(image);
                        posPad=new Vector2(pad/scale.x,pad/scale.y);
                    }
                }
                else if(image.mainTexture!=null && span.x>0 && span.y>0)
                {
                    uvPad=new Vector2(pad/image.mainTexture.width,pad/image.mainTexture.height);
                    posPad=new Vector2(size.x*uvPad.x/span.x,size.y*uvPad.y/span.y);
                }
            }
            Vector2 gradientMin=min, gradientSize=size;
            if (!simple && !sliced)
            {
                var rect=image.GetPixelAdjustedRect();
                gradientMin=rect.min;
                gradientSize=new Vector2(Mathf.Max(.001f,rect.width),Mathf.Max(.001f,rect.height));
            }
            for(int i=0;i<vh.currentVertCount;i++)
            {
                vh.PopulateUIVertex(ref v,i);
                var pos=v.position; var uv=v.uv0;
                if(Mathf.Abs(pos.x-min.x)<.0001f) { pos.x-=posPad.x; uv.x-=uvPad.x; }
                else if(Mathf.Abs(pos.x-max.x)<.0001f) { pos.x+=posPad.x; uv.x+=uvPad.x; }
                if(Mathf.Abs(pos.y-min.y)<.0001f) { pos.y-=posPad.y; uv.y-=uvPad.y; }
                else if(Mathf.Abs(pos.y-max.y)<.0001f) { pos.y+=posPad.y; uv.y+=uvPad.y; }
                v.position=pos; v.uv0=uv;
                v.uv1=new Vector4((pos.x-gradientMin.x)/gradientSize.x,(pos.y-gradientMin.y)/gradientSize.y,0,0);
                vh.SetUIVertex(v,i);
            }
        }
    }
}
