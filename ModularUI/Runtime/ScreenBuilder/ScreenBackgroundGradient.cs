using UnityEngine;
using UnityEngine.UI;

namespace ModularUIEffects
{
    // A four-vertex native uGUI image, no extra textures, materials or per-frame work.
    [DisallowMultipleComponent]
    public sealed class ScreenBackgroundGradient : BaseMeshEffect
    {
        public Color First=Color.white,Second=Color.black;
        public ScreenBackgroundDirection Direction;
        public override void ModifyMesh(VertexHelper vh)
        {
            if(!IsActive())return;
            var rect=graphic.rectTransform.rect;var v=new UIVertex();
            for(int i=0;i<vh.currentVertCount;i++)
            {
                vh.PopulateUIVertex(ref v,i);
                float t=Direction==ScreenBackgroundDirection.Horizontal?
                    Mathf.InverseLerp(rect.xMin,rect.xMax,v.position.x):Mathf.InverseLerp(rect.yMax,rect.yMin,v.position.y);
                v.color=Color.Lerp(First,Second,t);vh.SetUIVertex(v,i);
            }
        }
    }
}
