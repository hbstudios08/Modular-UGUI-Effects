using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ModularUIEffects
{
    [DisallowMultipleComponent,RequireComponent(typeof(ScrollRect))]
    [AddComponentMenu("UI/Modular UI Scroll List")]
    public sealed class ModularUIScrollList : MonoBehaviour
    {
        public ScrollListSettings Settings=new ScrollListSettings();
        [Tooltip("Optional custom row Button prefab. The first TMP label receives the row label.")]
        public Button ItemTemplate;
        public UnityEvent<int> OnItemClicked=new UnityEvent<int>();
        public event Action<int,string> ItemClicked;
        [SerializeField] List<Button> rows=new List<Button>();
        [SerializeField] RectTransform header;
        [SerializeField] Image capacityFill;
        [SerializeField] TMP_Text capacityText;
        [SerializeField] bool viewportCaptured;
        [SerializeField] Vector2 originalViewportMax;
        readonly Dictionary<Button,UnityAction> handlers=new Dictionary<Button,UnityAction>();
        string[] labels;
        int count,capacity,requestedCount;
        bool initialized;
        public int Count=>count;
        public Button GetItem(int index)=>index>=0&&index<count&&index<rows.Count?rows[index]:null;
        public T GetItem<T>(int index) where T:Component
        {var row=GetItem(index);return row?row.GetComponentInChildren<T>(true):null;}
        public bool SetItemActive(int index,bool active)
        {var row=GetItem(index);if(!row)return false;row.gameObject.SetActive(active);return true;}
        public int Capacity=>capacity;
        public int SelectedIndex{get;private set;}=-1;
        public string SelectedLabel{get;private set;}="";
        void OnEnable()
        {
            if(Settings==null||!Settings.Enabled)return;
            if(!initialized)Configure(Settings);
            else Refresh();
        }
        void OnDestroy()=>UnbindRows();
        void UnbindRows()
        {
            foreach(var entry in handlers)if(entry.Key)entry.Key.onClick.RemoveListener(entry.Value);
            handlers.Clear();
        }
        public void Configure(ScrollListSettings settings)
        {
            if(settings==null)return;
            settings.Validate();Settings=settings.Copy();
            if(!Settings.Enabled)
            {
                foreach(var row in rows)if(row)row.gameObject.SetActive(false);
                if(header)header.gameObject.SetActive(false);
                var scroll=GetComponent<ScrollRect>();
                if(scroll&&scroll.viewport&&viewportCaptured)scroll.viewport.offsetMax=originalViewportMax;
                initialized=false;return;
            }
            labels=Settings.LabelLines();capacity=Settings.Capacity;requestedCount=Settings.Count;count=requestedCount;initialized=true;Refresh();
        }
        public void SetCount(int value)
        {
            if(!initialized)Configure(Settings);
            if(!initialized)return;
            requestedCount=Mathf.Clamp(value,0,ScrollListSettings.MaxItems);count=Mathf.Min(requestedCount,capacity);Refresh();
        }
        public void SetCapacity(int value)
        {
            if(!initialized)Configure(Settings);
            if(!initialized)return;
            capacity=Mathf.Clamp(value,1,ScrollListSettings.MaxItems);count=Mathf.Min(requestedCount,capacity);Refresh();
        }
        public void SetItems(IReadOnlyList<string> values)
        {
            if(!initialized)Configure(Settings);
            if(!initialized)return;
            int length=Mathf.Min(values?.Count??0,ScrollListSettings.MaxItems);
            labels=new string[length];
            for(int i=0;i<length;i++)labels[i]=values[i]??"";
            requestedCount=length;count=Mathf.Min(length,capacity);Refresh();
        }
        static RectTransform Node(string name,Transform parent)
        {
            var go=new GameObject(name,typeof(RectTransform));go.layer=parent.gameObject.layer;go.transform.SetParent(parent,false);return (RectTransform)go.transform;
        }
        static TMP_Text Text(RectTransform parent)
        {
            var r=Node("Label",parent);r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=new Vector2(4,0);r.offsetMax=new Vector2(-4,0);
            var text=r.gameObject.AddComponent<TextMeshProUGUI>();text.alignment=TextAlignmentOptions.Center;text.raycastTarget=false;text.overflowMode=TextOverflowModes.Ellipsis;return text;
        }
        Button CreateRow(RectTransform content)
        {
            if(ItemTemplate)return Instantiate(ItemTemplate,content,false);
            var r=Node("Item",content);var image=r.gameObject.AddComponent<Image>();var button=r.gameObject.AddComponent<Button>();button.targetGraphic=image;Text(r);return button;
        }
        void Bind(Button row,int index)
        {
            if(!Application.isPlaying||handlers.ContainsKey(row))return;
            UnityAction action=()=>Click(index);
            handlers.Add(row,action);row.onClick.AddListener(action);
        }
        void Click(int index)
        {
            if(!Settings.Enabled||!Settings.Clickable||index<0||index>=count)return;
            SelectedIndex=index;SelectedLabel=Settings.Label(index,labels);
            ItemClicked?.Invoke(index,SelectedLabel);OnItemClicked?.Invoke(index);
        }
        void RefreshHeader(ScrollRect scroll)
        {
            if(!scroll.viewport)return;
            if(!viewportCaptured){originalViewportMax=scroll.viewport.offsetMax;viewportCaptured=true;}
            scroll.viewport.offsetMax=originalViewportMax-new Vector2(0,Settings.ShowCapacity?36:0);
            if(!Settings.ShowCapacity){if(header)header.gameObject.SetActive(false);return;}
            if(!header)
            {
                header=Node("Capacity",transform);header.anchorMin=new Vector2(0,1);header.anchorMax=Vector2.one;header.pivot=new Vector2(.5f,1);
                header.sizeDelta=new Vector2(0,36);header.anchoredPosition=Vector2.zero;
                var bg=header.gameObject.AddComponent<Image>();bg.color=new Color(.08f,.09f,.12f,.9f);bg.raycastTarget=false;
                var fill=Node("Fill",header);capacityFill=fill.gameObject.AddComponent<Image>();capacityFill.raycastTarget=false;
                capacityText=Text(header);
            }
            header.gameObject.SetActive(true);
            var f=capacityFill.rectTransform;f.anchorMin=Vector2.zero;f.anchorMax=new Vector2((float)count/capacity,1);f.offsetMin=f.offsetMax=Vector2.zero;
            capacityFill.color=Settings.CapacityColor;capacityText.text=count+" / "+capacity;capacityText.fontSize=22;capacityText.color=Settings.TextColor;
        }
        void Refresh()
        {
            var scroll=GetComponent<ScrollRect>();if(!scroll||!scroll.content)return;
            var content=scroll.content;bool horizontal=Settings.Layout==ScrollListLayout.Horizontal;
            int columns=Settings.Layout==ScrollListLayout.Grid?Settings.Columns:1;
            scroll.horizontal=horizontal;scroll.vertical=!horizontal;
            // AutoHideAndExpandViewport can drive viewport offsets, overriding the reserved header.
            scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
            if(scroll.verticalScrollbar)scroll.verticalScrollbar.gameObject.SetActive(!horizontal);
            content.anchorMin=horizontal?new Vector2(0,0):new Vector2(0,1);
            content.anchorMax=horizontal?new Vector2(0,1):Vector2.one;content.pivot=new Vector2(0,1);
            int lineCount=horizontal?count:Mathf.CeilToInt((float)count/columns);
            float length=Settings.Padding*2+lineCount*(horizontal?Settings.ItemWidth:Settings.ItemHeight)+Mathf.Max(0,lineCount-1)*Settings.Spacing;
            content.sizeDelta=horizontal?new Vector2(length,0):new Vector2(0,length);
            if(!Application.isPlaying)content.anchoredPosition=Vector2.zero;
            Settings.ItemColors(out var rowTop,out var rowBottom,out var rowText);
            for(int i=0;i<count;i++)
            {
                Button row;
                if(i>=rows.Count){row=CreateRow(content);rows.Add(row);}
                else if(!rows[i]){row=CreateRow(content);rows[i]=row;}
                else row=rows[i];
                row.gameObject.SetActive(true);row.name="Item "+(i+1);row.interactable=Settings.Clickable;
                var r=(RectTransform)row.transform;r.pivot=new Vector2(0,1);
                if(horizontal)
                {
                    r.anchorMin=new Vector2(0,0);r.anchorMax=new Vector2(0,1);
                    float x=Settings.Padding+i*(Settings.ItemWidth+Settings.Spacing);
                    r.offsetMin=new Vector2(x,Settings.Padding);r.offsetMax=new Vector2(x+Settings.ItemWidth,-Settings.Padding);
                }
                else
                {
                    int col=i%columns;float top=Settings.Padding+(i/columns)*(Settings.ItemHeight+Settings.Spacing);
                    r.anchorMin=new Vector2((float)col/columns,1);r.anchorMax=new Vector2((float)(col+1)/columns,1);
                    float gap=Settings.Spacing*.5f;
                    r.offsetMin=new Vector2(col==0?Settings.Padding:gap,-top-Settings.ItemHeight);
                    r.offsetMax=new Vector2(col==columns-1?-Settings.Padding:-gap,-top);
                }
                if(!ItemTemplate&&row.targetGraphic)
                {
                    var g=row.targetGraphic.GetComponent<ScreenBackgroundGradient>();
                    if(Settings.UseItemPalette&&rowTop!=rowBottom)
                    {
                        if(!g)g=row.targetGraphic.gameObject.AddComponent<ScreenBackgroundGradient>();
                        g.enabled=true;g.First=rowTop;g.Second=rowBottom;g.Direction=ScreenBackgroundDirection.Vertical;row.targetGraphic.color=Color.white;row.targetGraphic.SetVerticesDirty();
                    }
                    else {if(g)g.enabled=false;row.targetGraphic.color=rowTop;}
                }
                var text=row.GetComponentInChildren<TMP_Text>(true);
                if(text){text.text=Settings.Label(i,labels);if(!ItemTemplate){text.color=rowText;text.fontSize=Settings.FontSize;}}
                Bind(row,i);
            }
            for(int i=count;i<rows.Count;i++)if(rows[i])rows[i].gameObject.SetActive(false);
            if(SelectedIndex>=count){SelectedIndex=-1;SelectedLabel="";}
            RefreshHeader(scroll);
        }
    }
}
