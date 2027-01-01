using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

namespace ModularUIEffects
{
    // Standalone runtime visual workspace. IMGUI tools surround a real uGUI preview.
    // No UnityEditor references and no scene modifications outside this designer's owned canvas.
    [DisallowMultipleComponent]
    [AddComponentMenu("UI/Modular UI Runtime Designer")]
    public sealed partial class ModularUIRuntimeDesigner : MonoBehaviour
    {
        public ModularUIScreenDefinition Definition;
        public bool OpenOnEnable=true;
        public bool RunCustomActionsInPreview;
        [Range(.5f,3f)] public float UiScale=1;
        public UnityEvent<string> OnPublish=new UnityEvent<string>();
        RuntimeScreenLayout draft;
        RuntimeScreenInstance instance;
        RectTransform previewFrame;
        GameObject ownedCanvas,blocker;
        string selectedId,status="",jsonInput="";
        RuntimeScreenElement edit;
        readonly HashSet<string> selectedIds=new HashSet<string>();
        Vector2 toolScroll,propertyScroll;
        bool opened,preview,showJson;
        readonly Stack<string> undo=new Stack<string>(),redo=new Stack<string>();
        const int HistoryLimit=24;
        static Color Shell=>DesignerTheme.Shell;
        static Color Panel=>DesignerTheme.Panel;
        static Color Line=>DesignerTheme.Line;

        void OnEnable(){if(Application.isPlaying&&OpenOnEnable)Open();}
        void OnDisable(){Close();}
        public void Open()
        {
            if(!Application.isPlaying||opened)return;
            try
            {
                LoadDesignerScale();
                PrepareApp();
                if(!Definition){Debug.LogWarning("Assign a screen or app definition to the runtime designer.",this);return;}
                ownedCanvas=new GameObject("ModularUI Design Preview",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));
                var canvas=ownedCanvas.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=30000;
                // Raycast background prevents gameplay beneath the designer from receiving preview clicks.
                var backdrop=CreateImage("Workspace Input Shield",ownedCanvas.transform,new Color(0,0,0,0));
                RuntimeScreenInstance.SetRect(backdrop.rectTransform,new Rect(0,0,1,1));
                previewFrame=CreateImage("Preview Frame",ownedCanvas.transform,new Color(.10f,.115f,.15f)).rectTransform;
                previewFrame.gameObject.AddComponent<RectMask2D>();CreatePreviewChecker();lastFrameRect=new Rect(-1,-1,0,0);
                var initial=draft!=null&&draft.DefinitionId==Definition.DefinitionId?draft:Definition.CopyLayout();
                Rebuild(initial,false);appBackgroundEdit=null;RefreshDesignerAppBackground();opened=true;status="Choose a tool or select a control.";
            }
            catch(Exception e){Debug.LogException(e,this);Close();}
        }
        public void Close()
        {
            SaveDesignerScale();SyncAppScreen();ClearAppPreview();ClearDesignerBar();ClearDesignerAppBackground();appBackgroundEdit=null;CancelGesture();deferred=null;instance?.Dispose();instance=null;
            if(ownedCanvas){ownedCanvas.SetActive(false);Destroy(ownedCanvas);}
            if(checkerTexture)Destroy(checkerTexture);checkerTexture=null;
            ownedCanvas=null;blocker=null;previewFrame=null;opened=false;preview=false;
        }
        static Image CreateImage(string name,Transform parent,Color color)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
            go.transform.SetParent(parent,false);var image=go.GetComponent<Image>();image.color=color;image.raycastTarget=true;return image;
        }
        void Rebuild(RuntimeScreenLayout next,bool live)
        {
            var built=RuntimeScreenInstance.Build(Definition,previewFrame,next,!live,true);
            try
            {
                // Frame is already constrained to the authored aspect ratio.
                RuntimeScreenInstance.SetRect(built.Root,new Rect(0,0,1,1));
                GameObject newBlocker=null;
                if(!live)
                {
                    var image=CreateImage("Designer Input Shield",built.Root,new Color(0,0,0,0));
                    RuntimeScreenInstance.SetRect(image.rectTransform,new Rect(0,0,1,1));newBlocker=image.gameObject;
                }
                instance?.Dispose();instance=built;blocker=newBlocker;draft=next;var design=PreviewSize();previewPortrait=design.y>design.x;ScreenContainerLayout.Reflow(draft,previewPortrait);containerEdit=null;backgroundEdit=null;preview=live;screenName=next.Name??"";
                selectedIds.RemoveWhere(id=>Find(id)==null||IsBackground(Find(id)));
                if(!draft.Containers.Exists(c=>c.Id==activeContainerId))containerSelected=false;
                SyncEdit();
            }
            catch{built.Dispose();throw;}
        }
        RuntimeScreenElement Find(string id)=>draft?.Elements.Find(e=>e.Id==id);
        RuntimeScreenPrototype Prototype(string id)=>Definition.Prototypes.Find(p=>p.Id==id);
        static RuntimeScreenLayout Clone(RuntimeScreenLayout value)=>RuntimeScreenLayout.FromJson(value.ToJson(false));
        static RuntimeScreenElement Clone(RuntimeScreenElement value)=>value==null?null:JsonUtility.FromJson<RuntimeScreenElement>(JsonUtility.ToJson(value));
        void SyncEdit()
        {
            if(!selectedIds.Contains(selectedId))selectedId=draft?.Elements.FindLast(e=>selectedIds.Contains(e.Id))?.Id;
            edit=selectedIds.Count==1?Clone(Find(selectedId)):null;
        }
        void Select(string id)
        {
            containerSelected=false;selectedIds.Clear();if(id!=null&&Find(id)!=null&&!IsBackground(Find(id)))selectedIds.Add(id);
            selectedId=id;SyncEdit();
        }
        void ToggleSelection(string id)
        {
            containerSelected=false;
            if(id==null)return;
            if(!selectedIds.Remove(id)){selectedIds.Add(id);selectedId=id;}
            SyncEdit();
        }
        void SelectAll()
        {
            containerSelected=false;
            selectedIds.Clear();
            foreach(var item in draft.Elements)if(!IsBackground(item))selectedIds.Add(item.Id);
            SyncEdit();
        }
        Rect SelectedBounds()
        {
            bool first=true;Rect bounds=new Rect();
            foreach(var item in draft.Elements)
            {
                if(!selectedIds.Contains(item.Id))continue;
                var b=item.Bounds;
                bounds=first?b:Rect.MinMaxRect(Mathf.Min(bounds.xMin,b.xMin),Mathf.Min(bounds.yMin,b.yMin),Mathf.Max(bounds.xMax,b.xMax),Mathf.Max(bounds.yMax,b.yMax));
                first=false;
            }
            return bounds;
        }
        void Try(Action action)
        {
            try{action();}
            catch(Exception e){status=e.Message;Debug.LogWarning("Runtime Screen Designer: "+e.Message,this);}
        }
        void Push(Stack<string> stack,string json)
        {
            if(stack.Count>=HistoryLimit){var items=stack.ToArray();stack.Clear();for(int i=HistoryLimit-2;i>=0;i--)stack.Push(items[i]);}
            stack.Push(json);
        }
        void ApplyGroupLayout(ScreenLayoutOperation operation)
        {
            if(SelectionLayoutManaged){status="Ungroup controls before manual arrangement.";return;}
            var next=Clone(draft);var targets=next.Elements.FindAll(e=>selectedIds.Contains(e.Id));
            if(!ScreenLayoutGeometry.TryApply(targets.ConvertAll(e=>e.Bounds).ToArray(),operation,out var result))
            {status="Not enough space to distribute without overlap.";return;}
            bool changed=false;
            for(int i=0;i<targets.Count;i++){changed|=targets[i].Bounds!=result[i];targets[i].Bounds=result[i];}
            if(changed){Commit(next);status="Selection arranged.";}else status="Already arranged.";
        }
        void Commit(RuntimeScreenLayout next,string selection=null)
        {
            if(AppMode&&preview)throw new InvalidOperationException("Return to Edit before changing app screens.");
            string previous=draft.ToJson(false);
            if(next.ToJson(false)==previous)return;
            Rebuild(next,false);Push(undo,previous);redo.Clear();if(selection!=null)Select(selection);
        }
        void UndoOrRedo(bool backwards)
        {
            var from=backwards?undo:redo;var to=backwards?redo:undo;if(from.Count==0)return;
            string previous=draft.ToJson(false);var next=RuntimeScreenLayout.FromJson(from.Peek());
            Rebuild(next,false);from.Pop();Push(to,previous);
        }
        public string ExportJson(){if(AppMode&&appProject!=null){SyncAppScreen();return appProject.ToJson();}return draft?.ToJson()??"";}
        public void LoadJson(string json)
        {
            if(!opened)throw new InvalidOperationException("Open the runtime designer first.");
            if(AppMode){LoadAppJson(json);return;}Commit(RuntimeScreenLayout.FromJson(json));
        }
        string SaveKey=>AppMode?"ModularUI.RuntimeAppDesigner."+AppDefinition.Project.Id:"ModularUI.RuntimeDesigner."+Definition.DefinitionId;
        void SaveLocal(){PlayerPrefs.SetString(SaveKey,ExportJson());PlayerPrefs.Save();status="Saved on this device.";}
        void LoadLocal()
        {
            if(!PlayerPrefs.HasKey(SaveKey)){status="No saved layout for this definition.";return;}
            LoadJson(PlayerPrefs.GetString(SaveKey));status="Loaded saved layout.";
        }
        void NewLayout()
        {
            var next=Definition.CopyLayout();next.Elements.Clear();next.Containers.Clear();next.Background=new ScreenBackgroundSettings{Mode=ScreenBackgroundMode.Transparent};next.Name=AppMode?draft.Name:"Untitled Screen";Commit(next);Select(null);
        }
        void AddPrototype(RuntimeScreenPrototype tool,Vector2 center,bool attach=false)
        {
            if(tool==null||tool.Kind==ScreenElementKind.Background||draft.Elements.Count>=RuntimeScreenInstance.MaxElements)return;
            var next=Clone(draft);
            var original=Definition.Layout.Elements.Find(e=>e.TemplateId==tool.Id);
            var item=original!=null?Clone(original):new RuntimeScreenElement{TemplateId=tool.Id,Name=tool.Prefab.name,Text=tool.DefaultText,Visible=true,Bounds=tool.DefaultBounds.width>0&&tool.DefaultBounds.height>0?tool.DefaultBounds:new Rect(0,0,.25f,.11f)};
            item.Reference=null;item.ContainerId=null;if(AppMode){item.Navigation=new AppNavigation();item.DataBindings=new List<AppDataBinding>();}item.Id=Guid.NewGuid().ToString("N");item.TemplateId=tool.Id;item.Visible=true;item.Name=ScreenDesignerControls.Label(tool.Kind);
            ApplyNewControlDefaults(item,tool);
            var size=ScreenDesignerControls.DefaultSize(tool.Kind);
            if(tool.Kind==ScreenElementKind.Background)size=Vector2.one;
            item.Bounds=Clamp(new Rect(center-size*.5f,size));
            if(snap){var b=item.Bounds;b.x=Mathf.Round(b.x/.02f)*.02f;b.y=Mathf.Round(b.y/.02f)*.02f;item.Bounds=Clamp(b);}
            if(tool.Kind==ScreenElementKind.Background)next.Elements.Insert(0,item);else next.Elements.Add(item);
            if(attach&&tool.Kind!=ScreenElementKind.Background){var c=next.Containers.FindLast(v=>v.BoundsFor(previewPortrait).Contains(center));if(c!=null)Attach(item,c);}
            Commit(next,item.Id);status="Added "+item.Name;
        }
        void ApplyEdit()
        {
            if(edit==null)return;var next=Clone(draft);int index=next.Elements.FindIndex(e=>e.Id==edit.Id);
            if(index<0)return;
            if(edit.Reference?.Enabled==true)
            {
                var candidate=edit.Reference.Copy();var prior=next.Elements[index].Reference;
                if(prior!=null&&UIReferenceNames.Valid(prior.Name)&&prior.Name!=candidate.Name)
                {var name=candidate.Name;candidate.Name=prior.Name;candidate.Rename(name);}
                var references=next.Elements.FindAll(e=>e.Id!=edit.Id).ConvertAll(e=>e.Reference);references.Add(candidate);UIReferenceNames.Validate(references);edit.Reference=candidate;
            }
            if(AppMode&&appProject!=null)
            {
                var dataPrototype=Prototype(edit.TemplateId);
                if(dataPrototype!=null)AppDataBinding.Validate(edit.DataBindings,dataPrototype.Kind,appProject.Settings,edit.Name);
                edit.ScrollList?.ValidateVariables(appProject.Settings,edit.Name);
                AppVariableRoutes.Validate(edit.Navigation,appProject.Settings,edit.Name);
                if(edit.Navigation!=null&&edit.Navigation.Action==AppNavigationAction.CustomScript&&!edit.Navigation.Valid)
                    throw new ArgumentException("Choose a registered script and method before applying.");
            }
            if(!IsContainerMember(edit))edit.Bounds=Clamp(edit.Bounds);else if(Prototype(edit.TemplateId)?.Kind==ScreenElementKind.Background){status="Background cannot belong to a layout.";return;}if(AppMode){var proto=Prototype(edit.TemplateId);if(proto==null||!proto.Prefab||!ScrollListSettings.Clicks(edit.ScrollList)&&!(edit.OverrideButtonInteraction?edit.ButtonInteractionEnabled:ModularUIComposite.ButtonEnabled(proto.Prefab)))edit.Navigation=new AppNavigation();}next.Elements[index]=Clone(edit);Commit(next,edit.Id);status="Properties applied.";
        }
        void Duplicate()
        {
            if(selectedIds.Count==0)return;
            if(draft.Elements.Count+selectedIds.Count>RuntimeScreenInstance.MaxElements){status="Not enough room to duplicate selection.";return;}
            var next=Clone(draft);
            var bounds=SelectedBounds();
            var offset=new Vector2(bounds.xMax+.025f<=1?.025f:-Mathf.Min(.025f,bounds.xMin),
                                   bounds.yMax+.025f<=1?.025f:-Mathf.Min(.025f,bounds.yMin));
            var copies=new List<string>();
            foreach(var source in draft.Elements)
            {
                if(!selectedIds.Contains(source.Id))continue;
                var item=Clone(source);item.Reference=null;item.ContainerId=null;item.Id=Guid.NewGuid().ToString("N");
                if(source.Reference?.Enabled==true)item.Reference=new UIReferenceSettings{Enabled=true,Name=UIReferenceNames.Unique(source.Reference.Name+"Copy",next.Elements.ConvertAll(e=>e.Reference))};
                string name=item.Name??"Control";item.Name=name.Substring(0,Mathf.Min(name.Length,251))+" Copy";
                var b=item.Bounds;b.position+=offset;item.Bounds=b;
                next.Elements.Add(item);copies.Add(item.Id);
            }
            Commit(next);selectedIds.Clear();foreach(var id in copies)selectedIds.Add(id);
            selectedId=copies[copies.Count-1];SyncEdit();status="Duplicated "+copies.Count+" elements.";
        }
        void Remove()
        {
            if(selectedIds.Count==0)return;
            var next=Clone(draft);int count=next.Elements.RemoveAll(e=>selectedIds.Contains(e.Id));
            Commit(next);Select(null);status="Deleted "+count+" elements.";
        }
        void MoveLayer(int delta)
        {
            var next=Clone(draft);bool changed=false;int count=next.Elements.Count;
            for(int i=delta<0?1:count-2;delta<0?i<count:i>=0;i-=delta)
            {
                var current=next.Elements[i];
                if(!selectedIds.Contains(current.Id))continue;
                int j=i+delta;
                if(!string.IsNullOrEmpty(current.ContainerId))
                    while(j>=0&&j<count&&next.Elements[j].ContainerId!=current.ContainerId)j+=delta;
                if(j<0||j>=count||selectedIds.Contains(next.Elements[j].Id)||next.Elements[j].ContainerId!=current.ContainerId)continue;
                if(Prototype(next.Elements[j].TemplateId)?.Kind==ScreenElementKind.Background||Prototype(current.TemplateId)?.Kind==ScreenElementKind.Background)continue;
                next.Elements[i]=next.Elements[j];next.Elements[j]=current;changed=true;
            }
            if(changed)Commit(next);
        }
        GameObject ButtonSource(RuntimeScreenElement item)
        {
            var proto=Prototype(item.TemplateId);
            if(proto==null||proto.Kind!=ScreenElementKind.Button)return null;
            var original=Find(item.Id);
            return original!=null&&original.TemplateId==item.TemplateId?instance?.Find(item.Id):proto.Prefab;
        }
        bool CanEditButtonPart(RuntimeScreenElement item,int part)
        {
            var go=ButtonSource(item);
            if(!go)return false;
            if(part==0)return RuntimeScreenInstance.ButtonLabel(go)!=null;
            var owner=go.GetComponent<ModularUIImage>();
            return owner&&owner.Baked&&owner.ResolveMode()==ModularImageMode.Baked;
        }
        bool ButtonPartValue(RuntimeScreenElement item,int part)
        {
            var go=ButtonSource(item);
            if(part==0)
            {
                if(item.OverrideButtonTextVisibility)return item.ButtonTextEnabled;
                var label=RuntimeScreenInstance.ButtonLabel(go);
                return label&&label.enabled;
            }
            if(item.OverrideBackground)return part==1?item.FillEnabled:item.OutlineEnabled;
            var owner=go?go.GetComponent<ModularUIImage>():null;
            return owner&&owner.Baked&&(part==1?!owner.Baked.OutlineOnly:owner.Baked.BorderEnabled&&owner.Baked.BorderStrength>0);
        }
        void SetButtonPart(RuntimeScreenElement item,int part,bool enabled)
        {
            if(part==0){item.OverrideButtonTextVisibility=true;item.ButtonTextEnabled=enabled;}
            else
            {
                bool fill=ButtonPartValue(item,1),outline=ButtonPartValue(item,2);
                item.OverrideBackground=true;item.FillEnabled=part==1?enabled:fill;item.OutlineEnabled=part==2?enabled:outline;
            }
        }
        void SetGroupButtonPart(int part,bool enabled)
        {
            var next=Clone(draft);bool changed=false;
            foreach(var item in next.Elements)
            {
                if(!selectedIds.Contains(item.Id)||!CanEditButtonPart(item,part))continue;
                SetButtonPart(item,part,enabled);changed=true;
            }
            if(changed){Commit(next);status="Selected buttons updated.";}
        }
        void SetGroupVisibility(bool visible)
        {
            var next=Clone(draft);bool changed=false;
            foreach(var item in next.Elements)
                if(selectedIds.Contains(item.Id)&&item.Visible!=visible){item.Visible=visible;changed=true;}
            if(changed)Commit(next);
        }
        static float Finite(float v,float fallback)=>float.IsNaN(v)||float.IsInfinity(v)?fallback:v;
        static Rect Clamp(Rect b)
        {
            b.width=Mathf.Clamp(Finite(b.width,.25f),.02f,1);b.height=Mathf.Clamp(Finite(b.height,.12f),.02f,1);
            b.x=Mathf.Clamp(Finite(b.x,0),0,1-b.width);b.y=Mathf.Clamp(Finite(b.y,0),0,1-b.height);return b;
        }
    }
}
