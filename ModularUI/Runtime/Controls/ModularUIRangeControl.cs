using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ModularUIEffects
{
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Slider)), AddComponentMenu("UI/Modular UI Range Control")]
    public sealed class ModularUIRangeControl : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, IInitializePotentialDragHandler
    {
        [SerializeField] Image track;
        [SerializeField] Image progress;
        [SerializeField] RectTransform knob;
        [SerializeField] bool radial;
        [SerializeField] bool clockwise = true;
        [SerializeField, Range(30,360)] float arcDegrees = 360;
        [SerializeField] Vector2 linearSize;
        [SerializeField] Vector2 fillMin, fillMax, knobMin, knobMax, knobSize;
        [SerializeField] Vector2 fillAreaAnchorMin, fillAreaAnchorMax, knobAreaAnchorMin, knobAreaAnchorMax;
        [SerializeField] Vector2 fillSize, fillPosition, fillPivot, knobPosition;
        [SerializeField] float radialKnobSize;
        [SerializeField] Sprite appliedShape, initialTrack, initialFill;
        float lastPointerAngle, dragAngle;
        bool pointerStarted;
        [SerializeField] bool configured;
        Slider nativeSlider;
        Slider subscribedSlider;
        float drawnValue = float.NaN;
        bool drawing;
        bool refreshing;
        bool canvasSubscribed;
        public Slider NativeSlider => nativeSlider ? nativeSlider : (nativeSlider = GetComponent<Slider>());
        public bool IsRadial => radial;
        public Image Track => track;
        public Image Progress => progress;
        public RectTransform Knob => knob;
        public bool Clockwise { get => clockwise; set { clockwise=value; RefreshGeometry(); } }
        public float ArcDegrees { get => arcDegrees; set { arcDegrees=Mathf.Clamp(value,30,360); RefreshGeometry(); } }
        RectTransform Root => (RectTransform)transform;
        RectTransform FillArea => progress ? progress.rectTransform.parent as RectTransform : null;
        RectTransform KnobArea => knob ? knob.parent as RectTransform : null;

        public static bool IsRadialShape(Sprite sprite)
        {
            if(!sprite)return false;
            var name=sprite.name.ToLowerInvariant();
            return name.Contains("circle") || name.Contains("arcring");
        }
        static int RadialKind(Sprite sprite)
        {
            if(!IsRadialShape(sprite))return 0;
            string name=sprite.name;
            if(name.IndexOf("ArcRing",System.StringComparison.OrdinalIgnoreCase)>=0)return 3;
            if(name.IndexOf("CircleRing",System.StringComparison.OrdinalIgnoreCase)>=0)return 2;
            return 1;
        }
        public void Configure(Image background, Image fill, RectTransform handle)
        {
            track=background; progress=fill; knob=handle;
            if(!track || !progress || !NativeSlider)return;
            configured=true; radial=false; appliedShape=initialTrack=track.sprite; initialFill=progress.sprite;
            NativeSlider.fillRect=progress.rectTransform; NativeSlider.handleRect=knob;
            if(IsRadialShape(track.sprite)){appliedShape=null;SynchronizeBakedShape(track.sprite);}
            else RefreshGeometry();
        }
        public void SetBakedShape(Sprite sprite)
        {
            if(!configured || !sprite || !track || !progress)return;
            var owner=track.GetComponent<ModularUIImage>();
            if(owner && owner.Initialized)owner.SetSource(sprite,true);
            else { track.sprite=sprite; SynchronizeBakedShape(sprite); }
        }
        internal void SynchronizeBakedShape(Sprite sprite)
        {
            if(!configured || !sprite || !track || !progress)return;
            if(appliedShape==sprite)
            {
                if(radial && track.type!=Image.Type.Filled)RefreshGeometry();
                return;
            }
            bool next=IsRadialShape(sprite);
            bool entering=next && !radial, leaving=!next && radial;
            if(entering)
            {
                linearSize=Root.sizeDelta;
                if(FillArea){fillMin=FillArea.offsetMin;fillMax=FillArea.offsetMax;fillAreaAnchorMin=FillArea.anchorMin;fillAreaAnchorMax=FillArea.anchorMax;}
                if(KnobArea){knobMin=KnobArea.offsetMin;knobMax=KnobArea.offsetMax;knobAreaAnchorMin=KnobArea.anchorMin;knobAreaAnchorMax=KnobArea.anchorMax;}
                fillSize=progress.rectTransform.sizeDelta;fillPosition=progress.rectTransform.anchoredPosition;fillPivot=progress.rectTransform.pivot;
                if(knob){knobSize=knob.sizeDelta;knobPosition=knob.anchoredPosition;radialKnobSize=Mathf.Max(1,Mathf.Min(knob.rect.width,knob.rect.height));}
            }
            int previousKind=RadialKind(appliedShape),nextKind=RadialKind(sprite);
            appliedShape=sprite;radial=next;
            if(entering && Root.anchorMin==Root.anchorMax)
            {
                float size=Mathf.Max(Root.rect.width,Root.rect.height);
                Root.sizeDelta=new Vector2(size,size);
            }
            if(leaving)
            {
                if(Root.anchorMin==Root.anchorMax)Root.sizeDelta=linearSize;
                if(FillArea){FillArea.anchorMin=fillAreaAnchorMin;FillArea.anchorMax=fillAreaAnchorMax;FillArea.offsetMin=fillMin;FillArea.offsetMax=fillMax;}
                if(KnobArea){KnobArea.anchorMin=knobAreaAnchorMin;KnobArea.anchorMax=knobAreaAnchorMax;KnobArea.offsetMin=knobMin;KnobArea.offsetMax=knobMax;}
            }
            // A finish change within one radial geometry must not reset a custom arc.
            if(radial&&(entering||previousKind!=nextKind))arcDegrees=nextKind==3?270:360;
            var fillSource=sprite==initialTrack && initialFill?initialFill:sprite;
            var fillOwner=progress.GetComponent<ModularUIImage>();
            if(fillOwner && fillOwner.Initialized)fillOwner.SetSource(fillSource,true);
            else progress.sprite=fillSource;
            RefreshGeometry();
            if(leaving)
            {
                progress.rectTransform.pivot=fillPivot;progress.rectTransform.sizeDelta=fillSize;progress.rectTransform.anchoredPosition=fillPosition;
                if(knob){knob.sizeDelta=knobSize;knob.anchoredPosition=knobPosition;}
            }
        }
        static void Stretch(RectTransform rect)
        {
            if(!rect)return;
            rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;
            rect.offsetMin=Vector2.zero;rect.offsetMax=Vector2.zero;
        }
        static void RadialImage(Image image, bool cw, float amount)
        {
            image.type=Image.Type.Filled; image.fillMethod=Image.FillMethod.Radial360;
            image.fillOrigin=(int)Image.Origin360.Top;image.fillClockwise=cw;
            image.preserveAspect=true;image.fillAmount=amount;
        }
        public void RefreshGeometry()
        {
            if(!configured || !track || !progress || !NativeSlider || refreshing)return;
            refreshing=true;
            UpdateCanvasSubscription();
            try
            {
            if(radial)
            {
                if(NativeSlider.fillRect)NativeSlider.fillRect=null;
                if(NativeSlider.handleRect)NativeSlider.handleRect=null;
                Stretch(FillArea);progress.rectTransform.pivot=Root.pivot;Stretch(progress.rectTransform);Stretch(KnobArea);
                DrawRadial();
            }
            else
            {
                track.type=track.sprite && track.sprite.border.sqrMagnitude>0?Image.Type.Sliced:Image.Type.Simple;
                progress.type=progress.sprite && progress.sprite.border.sqrMagnitude>0?Image.Type.Sliced:Image.Type.Simple;
                track.preserveAspect=false;progress.preserveAspect=false;
                if(NativeSlider.fillRect!=progress.rectTransform)NativeSlider.fillRect=progress.rectTransform;
                if(NativeSlider.handleRect!=knob)NativeSlider.handleRect=knob;
            }
            }
            finally { refreshing=false; }
        }
        Vector2 CircleCenter()
        {
            var rect=Root.rect;float side=Mathf.Min(rect.width,rect.height);
            return rect.center+Vector2.Scale(new Vector2(rect.width-side,rect.height-side),Root.pivot-new Vector2(.5f,.5f));
        }
        void DrawRadial()
        {
            if(!configured || !radial || !track || !progress || !NativeSlider || drawing)return;
            drawing=true;
            try
            {
            float normalizedValue=NativeSlider.normalizedValue;
            drawnValue=normalizedValue;
            float arc=Mathf.Clamp(arcDegrees,30,360);
            RadialImage(track,clockwise,arc/360f);
            RadialImage(progress,clockwise,arc/360f*normalizedValue);
            if(!knob)return;
            float radians=arc*normalizedValue*(clockwise?1:-1)*Mathf.Deg2Rad;
            float side=Mathf.Min(Root.rect.width,Root.rect.height);
            knob.anchorMin=knob.anchorMax=new Vector2(.5f,.5f);
            if(radialKnobSize>0)knob.sizeDelta=Vector2.one*radialKnobSize;
            knob.anchoredPosition=CircleCenter()-Root.rect.center+new Vector2(Mathf.Sin(radians),Mathf.Cos(radians))*side*.39f;
            }
            finally { drawing=false; }
        }
        void OnEnable()
        {
            subscribedSlider=NativeSlider;
            if(subscribedSlider)subscribedSlider.onValueChanged.AddListener(OnNativeValueChanged);
            RefreshGeometry();
        }
        void OnDisable()
        {
            if(subscribedSlider)subscribedSlider.onValueChanged.RemoveListener(OnNativeValueChanged);
            subscribedSlider=null;
            if(canvasSubscribed)Canvas.preWillRenderCanvases-=SyncSilentValue;
            canvasSubscribed=false;
            pointerStarted=false;
        }
        void OnNativeValueChanged(float unused) { DrawRadial(); }
        void UpdateCanvasSubscription()
        {
            bool needed=radial && configured && isActiveAndEnabled;
            if(needed==canvasSubscribed)return;
            if(needed)Canvas.preWillRenderCanvases+=SyncSilentValue;
            else Canvas.preWillRenderCanvases-=SyncSilentValue;
            canvasSubscribed=needed;
        }
        void SyncSilentValue()
        {
            if(!radial || !configured || !NativeSlider)return;
            if(NativeSlider.fillRect || NativeSlider.handleRect)RefreshGeometry();
            else if(drawnValue!=NativeSlider.normalizedValue)DrawRadial();
        }
        void OnRectTransformDimensionsChange()
        {
            if(isActiveAndEnabled && !refreshing)DrawRadial();
        }
        void OnDidApplyAnimationProperties() { DrawRadial(); }
        void ReadPointer(PointerEventData data,bool dragging)
        {
            if(!radial || !isActiveAndEnabled || !NativeSlider || !NativeSlider.IsActive() || !NativeSlider.IsInteractable() || data.button!=PointerEventData.InputButton.Left)return;
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(Root,data.position,data.pressEventCamera,out var local))return;
            local-=CircleCenter();
            if(local.sqrMagnitude<.001f)return;
            float angle=Mathf.Repeat(Mathf.Atan2(local.x,local.y)*Mathf.Rad2Deg*(clockwise?1:-1),360);
            float arc=Mathf.Clamp(arcDegrees,30,360);
            if(!dragging || !pointerStarted)
            {
                dragAngle=angle;
                if(arc<360 && angle>arc)dragAngle=(angle-arc<360-angle)?arc:0;
                if(arc>=359.99f && angle<1f && NativeSlider.normalizedValue>.5f)dragAngle=arc;
                pointerStarted=true;
            }
            else dragAngle=Mathf.Clamp(dragAngle+Mathf.DeltaAngle(lastPointerAngle,angle),0,arc);
            lastPointerAngle=angle;
            NativeSlider.normalizedValue=Mathf.Clamp01(dragAngle/arc);
        }
        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            if(radial)eventData.useDragThreshold=false;
        }
        public void OnPointerDown(PointerEventData eventData)
        {
            pointerStarted=false;
            if(radial)ReadPointer(eventData,false);
        }
        public void OnPointerUp(PointerEventData eventData) { pointerStarted=false; }
        public void OnDrag(PointerEventData eventData)
        {
            if(radial)ReadPointer(eventData,true);
        }
    }
}
