using UnityEngine;
using UnityEngine.UI;

namespace ModularUIEffects
{
    // Native layout groups own slots, not animated control roots. Responsive
    // recalculation is event-driven, never an Update loop.
    [ExecuteAlways,DisallowMultipleComponent,RequireComponent(typeof(RectTransform))]
    public sealed class ModularUILayoutContainer : MonoBehaviour
    {
        [SerializeField] ScreenContainer settings;
        [SerializeField] LayoutGroup group;
        bool refreshing;
        Rect lastBounds=new Rect(-1,-1,0,0);
        public ScreenContainer Settings=>settings;
        public void Setup(ScreenContainer data)
        {
            settings=data.Copy();
            if(settings.Mode==ScreenContainerMode.Free){Refresh();return;}
            // Responsive horizontal layouts use native Grid to switch between
            // one row and one column without destroying/recreating components.
            if(settings.Mode==ScreenContainerMode.Grid||settings.Mode==ScreenContainerMode.Horizontal&&settings.Responsive&&settings.StackInPortrait)
                group=gameObject.AddComponent<GridLayoutGroup>();
            else if(settings.Mode==ScreenContainerMode.Horizontal)group=gameObject.AddComponent<HorizontalLayoutGroup>();
            else group=gameObject.AddComponent<VerticalLayoutGroup>();
            if(group is HorizontalOrVerticalLayoutGroup linear)
            {
                linear.childControlWidth=true;linear.childControlHeight=true;
                linear.childForceExpandWidth=true;linear.childForceExpandHeight=true;
                linear.childScaleWidth=false;linear.childScaleHeight=false;
            }
            group.childAlignment=TextAnchor.UpperLeft;Refresh();
        }
        internal void SetAuthoredBounds(bool portrait,Rect bounds)
        {
            settings.SetBoundsFor(portrait,bounds);Refresh();
        }
        void OnEnable()=>Refresh();
        void OnRectTransformDimensionsChange()=>Refresh();
        void OnTransformChildrenChanged()=>Refresh();
        public void Refresh()
        {
            if(refreshing||settings==null)return;
            refreshing=true;
            try
            {
                var root=transform.parent as RectTransform;
                bool portrait=root&&root.rect.height>root.rect.width;
                var bounds=settings.BoundsFor(portrait);
                if(lastBounds!=bounds){lastBounds=bounds;RuntimeScreenInstance.SetRect((RectTransform)transform,bounds);}
                if(!group)return;
                var size=((RectTransform)transform).rect.size;
                if(size.x<1||size.y<1)return;
                int count=0;
                foreach(Transform child in transform)if(child.gameObject.activeSelf)count++;
                count=Mathf.Max(1,count);
                int cols=ScreenContainerLayout.ColumnCount(settings,count,portrait),rows=Mathf.Max(1,Mathf.CeilToInt((float)count/cols));
                var pad=new RectOffset(Mathf.RoundToInt(size.x*settings.Padding.x),Mathf.RoundToInt(size.x*settings.Padding.z),
                    Mathf.RoundToInt(size.y*settings.Padding.y),Mathf.RoundToInt(size.y*settings.Padding.w));
                if(group.padding.left!=pad.left||group.padding.right!=pad.right||group.padding.top!=pad.top||group.padding.bottom!=pad.bottom)group.padding=pad;
                float innerW=Mathf.Max(.01f,size.x-pad.horizontal),innerH=Mathf.Max(.01f,size.y-pad.vertical);
                float gx=ScreenContainerLayout.Gap(innerW,cols,size.x*settings.Spacing),gy=ScreenContainerLayout.Gap(innerH,rows,size.y*settings.Spacing);
                if(group is GridLayoutGroup grid)
                {
                    grid.constraint=GridLayoutGroup.Constraint.FixedColumnCount;grid.constraintCount=cols;
                    grid.startAxis=GridLayoutGroup.Axis.Horizontal;grid.startCorner=GridLayoutGroup.Corner.UpperLeft;
                    grid.spacing=new Vector2(gx,gy);
                    grid.cellSize=new Vector2((innerW-gx*(cols-1))/cols,(innerH-gy*(rows-1))/rows);
                }
                else if(group is HorizontalOrVerticalLayoutGroup linear)linear.spacing=settings.Mode==ScreenContainerMode.Horizontal?gx:gy;
            }
            finally{refreshing=false;}
        }
        public RectTransform CreateSlot(Rect local,bool visible=true)
        {
            var node=new GameObject("Layout Slot",typeof(RectTransform));
            node.layer=gameObject.layer;node.transform.SetParent(transform,false);
            var rect=(RectTransform)node.transform;
            if(settings.Mode==ScreenContainerMode.Free)RuntimeScreenInstance.SetRect(rect,local);
            else
            {
                var layout=node.AddComponent<LayoutElement>();
                layout.minWidth=layout.minHeight=layout.preferredWidth=layout.preferredHeight=0;
                layout.flexibleWidth=layout.flexibleHeight=1;layout.layoutPriority=100;
            }
            node.SetActive(visible);Refresh();return rect;
        }
    }
}
