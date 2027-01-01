using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    internal sealed partial class ScreenDesignerCanvas : IDisposable
    {
        const string DragKey="ModularUI.ScreenDesigner.Element";
        static readonly IReadOnlyList<ScreenElementKind> Tools=ScreenDesignerControls.Toolbar;
        readonly Dictionary<string,Texture2D> gradients=new Dictionary<string,Texture2D>();
        readonly Dictionary<string,Texture2D> icons=new Dictionary<string,Texture2D>();
        string iconVariant;
        readonly ScreenDesignerTextPresetPreview textPreview=new ScreenDesignerTextPresetPreview();
        internal readonly ScreenDesignerAnimationPreview AnimationPreview=new ScreenDesignerAnimationPreview();
        readonly HashSet<ScreenElement> selection=new HashSet<ScreenElement>();
        readonly Dictionary<ScreenElement,Rect> dragOriginals=new Dictionary<ScreenElement,Rect>();
        readonly Action<string> recordUndo;
        ScreenLayout activeLayout;
        public int Selected=>selection.Count==1&&activeLayout!=null?activeLayout.Elements.FindIndex(e=>selection.Contains(e)):-1;
        internal int SelectionCount=>selection.Count;
        internal string LayoutStatus {get;private set;}
        public bool Snap=true,MultiSelect,BoxSelect;
        internal bool ShowElementList;
        Rect startBounds;
        Vector2 startMouse,boxStart,boxEnd;
        bool resizing,marquee,marqueeAdd;
        int dragControl;
        internal ScreenDesignerCanvas(Action<string> recordUndo){this.recordUndo=recordUndo;}
        internal void Bind(ScreenLayout layout)
        {
            if(!ReferenceEquals(activeLayout,layout)){Reset();orientationPreview=0;activeLayout=layout;}
            if(layout!=null){selection.RemoveWhere(e=>!layout.Elements.Contains(e)||!layout.DrawLegacyBackground&&e.Kind==ScreenElementKind.Background);ReflowContainers(layout);}
        }
        internal bool IsSelected(ScreenElement item)=>selection.Contains(item);
        internal void Select(ScreenElement item)
        {
            AnimationPreview.Stop();LayoutStatus=null;containerSelected=false;selection.Clear();if(item!=null)selection.Add(item);
        }
        internal void ToggleSelection(ScreenElement item)
        {
            AnimationPreview.Stop();LayoutStatus=null;containerSelected=false;
            if(item==null||item.Kind==ScreenElementKind.Background)return;
            selection.RemoveWhere(e=>e.Kind==ScreenElementKind.Background);
            if(!selection.Remove(item))selection.Add(item);
        }
        internal void SelectAll(ScreenLayout layout)
        {
            Select(null);
            foreach(var item in layout.Elements)if(item.Kind!=ScreenElementKind.Background)selection.Add(item);
        }
        internal bool Additive(Event evt)=>MultiSelect||evt.control||evt.command||evt.shift;
        internal void Reset()
        {
            AnimationPreview.Stop();
            foreach(var pair in dragOriginals)pair.Key.Bounds=pair.Value;
            FinishContainer(activeLayout,true);EndGesture();selection.Clear();containerId=null;containerSelected=false;
        }
        void EndGesture()
        {
            if(dragControl!=0&&GUIUtility.hotControl==dragControl)GUIUtility.hotControl=0;
            dragControl=0;dragOriginals.Clear();draggingContainer=null;marquee=false;resizing=false;
        }
        static Rect GroupBounds(IEnumerable<ScreenElement> elements)
        {
            bool first=true;Rect result=new Rect();
            foreach(var item in elements)
            {
                var b=item.Bounds;
                result=first?b:Rect.MinMaxRect(Mathf.Min(result.xMin,b.xMin),Mathf.Min(result.yMin,b.yMin),Mathf.Max(result.xMax,b.xMax),Mathf.Max(result.yMax,b.yMax));first=false;
            }
            return result;
        }
        internal void RecordChange(string label){recordUndo?.Invoke(label);AnimationPreview.Stop();}
        internal void ApplyLayout(ScreenLayout layout,ScreenLayoutOperation operation)
        {
            if(SelectionLayoutManaged){LayoutStatus="Ungroup layout children before manual arrangement.";return;}
            var targets=layout.Elements.FindAll(e=>selection.Contains(e));
            if(!ScreenLayoutGeometry.TryApply(targets.ConvertAll(e=>e.Bounds).ToArray(),operation,out var result))
            {LayoutStatus="Not enough space to distribute the selected elements without overlap.";return;}
            LayoutStatus=null;bool changed=false;
            for(int i=0;i<targets.Count;i++)changed|=targets[i].Bounds!=result[i];
            if(!changed)return;
            recordUndo?.Invoke("Arrange UI elements");AnimationPreview.Stop();
            for(int i=0;i<targets.Count;i++)targets[i].Bounds=result[i];
        }
        internal void Duplicate(ScreenLayout layout)
        {
            var sources=layout.Elements.FindAll(e=>selection.Contains(e)&&e.Kind!=ScreenElementKind.Background);
            if(sources.Count==0)return;
            var b=GroupBounds(sources);
            var offset=new Vector2(b.xMax+.03f<=1?.03f:-Mathf.Min(.03f,b.xMin),b.yMax+.03f<=1?.03f:-Mathf.Min(.03f,b.yMin));
            recordUndo?.Invoke("Duplicate UI elements");Select(null);
            foreach(var source in sources)
            {
                var copy=source.Copy();copy.Name=source.Name+" Copy";
                if(source.Reference?.Enabled==true)
                {
                    copy.Reference=new UIReferenceSettings{Enabled=true,Name=UIReferenceNames.Unique(source.Reference.Name+"Copy",layout.Elements.ConvertAll(x=>x.Reference))};
                    copy.ReferenceId=System.Guid.NewGuid().ToString("N");
                }
                var bounds=copy.Bounds;bounds.position+=offset;copy.Bounds=bounds;
                layout.Elements.Insert(layout.Elements.IndexOf(source)+1,copy);selection.Add(copy);
            }
        }
        internal void Delete(ScreenLayout layout)
        {
            if(!layout.Elements.Exists(e=>selection.Contains(e)&&e.Kind!=ScreenElementKind.Background))return;
            recordUndo?.Invoke("Remove UI elements");
            layout.Elements.RemoveAll(e=>selection.Contains(e)&&e.Kind!=ScreenElementKind.Background);Select(null);
        }
        internal void SetInteraction(ScreenLayout layout,bool enabled)
        {
            var targets=layout.Elements.FindAll(e=>selection.Contains(e)&&ModularUIComposite.Supports(e.Kind)&&ScreenChildImages.ButtonEnabled(e)!=enabled);
            if(targets.Count==0)return;
            RecordChange("Set Button Interaction");
            foreach(var e in targets){e.OverrideButtonInteraction=true;e.ButtonInteractionEnabled=enabled;}
        }
        internal void SetButtonPart(ScreenLayout layout,int part,bool enabled,ScreenFinish fallback)
        {
            var targets=layout.Elements.FindAll(e=>selection.Contains(e)&&(part==0?ScreenAppearance.CanEditButtonText(e):ScreenAppearance.CanEditIconBackground(e)));
            if(targets.Count==0)return;
            recordUndo?.Invoke("Edit Button Visibility");AnimationPreview.Stop();
            foreach(var e in targets)
            {
                if(part==0){e.OverrideButtonTextVisibility=true;e.ButtonTextEnabled=enabled;}
                else ScreenAppearance.SetButtonBackground(e,string.IsNullOrEmpty(e.EditId)?fallback:ScreenFinish.Default,part==1,enabled);
            }
        }
        internal bool CanMoveLayer(ScreenLayout layout,int delta)
        {
            for(int i=0;i<layout.Elements.Count;i++)
            {
                int j=LayerNeighbor(layout,i,delta);
                if(j>=0&&j<layout.Elements.Count&&CanSwap(layout.Elements[i],layout.Elements[j]))return true;
            }
            return false;
        }
        int LayerNeighbor(ScreenLayout layout,int i,int delta)
        {
            var source=layout.Elements[i];
            if(string.IsNullOrEmpty(source.ContainerId))return i+delta;
            for(int j=i+delta;j>=0&&j<layout.Elements.Count;j+=delta)
                if(layout.Elements[j].ContainerId==source.ContainerId)return j;
            return -1;
        }
        bool CanSwap(ScreenElement a,ScreenElement b)=>selection.Contains(a)&&!selection.Contains(b)&&a.ContainerId==b.ContainerId&&(a.Group==b.Group||!string.IsNullOrEmpty(a.ContainerId))&&a.Kind!=ScreenElementKind.Background&&b.Kind!=ScreenElementKind.Background;
        internal void MoveLayer(ScreenLayout layout,int delta)
        {
            if(!CanMoveLayer(layout,delta))return;
            recordUndo?.Invoke("Reorder UI elements");AnimationPreview.Stop();
            int count=layout.Elements.Count;
            for(int i=delta<0?1:count-2;delta<0?i<count:i>=0;i-=delta)
            {
                int j=LayerNeighbor(layout,i,delta);
                if(j<0||j>=count||!CanSwap(layout.Elements[i],layout.Elements[j]))continue;
                var item=layout.Elements[i];layout.Elements[i]=layout.Elements[j];layout.Elements[j]=item;
            }
        }
        public void Dispose(){Reset();AnimationPreview.Dispose();textPreview.Dispose();ClearIcons();ClearGradients();}
        void ClearGradients(){foreach(var t in gradients.Values)if(t)UnityEngine.Object.DestroyImmediate(t);gradients.Clear();}
        void ClearIcons(){foreach(var image in icons.Values)if(image)UnityEngine.Object.DestroyImmediate(image);icons.Clear();}
        internal ScreenElement Add(ScreenLayout layout,ScreenElementKind kind,Vector2 center)
        {
            AnimationPreview.Stop();
            bool iconButton=kind==ScreenElementKind.IconButton;
            var size=ScreenDesignerControls.DefaultSize(kind);
            float w=size.x,h=size.y;
            if(iconButton){float d=.12f*Mathf.Min(layout.Size.x,layout.Size.y);w=d/layout.Size.x;h=d/layout.Size.y;}
            var name=ScreenLayout.Nice(kind);
            var bounds=ScreenAppearance.Clamp(new Rect(center.x-w/2,center.y-h/2,w,h));
            if(Snap)bounds=SnapRect(bounds,false);
            var text=kind==ScreenElementKind.Button?"Button":kind==ScreenElementKind.Label?"Text":kind==ScreenElementKind.Title?"Title":kind==ScreenElementKind.Password?"Password":kind==ScreenElementKind.Input?"Enter text":kind==ScreenElementKind.Toggle?"Toggle":kind==ScreenElementKind.Dropdown?"Option 1":"";
            // IconButton is a toolbar action, not a new generated control type.
            recordUndo?.Invoke("Add UI element");
            layout.Add(iconButton?ScreenElementKind.Button:kind,"Content",name,iconButton?"":text,bounds);
            var element=layout.Elements[layout.Elements.Count-1];Select(element);
            if(iconButton){element.ForceIcon=true;element.IconEnabled=true;element.IconBackgroundOverride=true;element.Icon="home";element.IconPosition=MaterialSymbolPosition.IconOnly;element.IconScale=.70f;}
            return element;
        }
        public void DrawToolbar(ScreenLayout layout,Action repaint,int columns=3)
        {
            EditorGUILayout.LabelField("Controls",EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Drag onto canvas or click to add",EditorStyles.miniLabel);
            for(int i=0;i<Tools.Count;i+=columns)
            {
                EditorGUILayout.BeginHorizontal();
                for(int j=i;j<Mathf.Min(i+columns,Tools.Count);j++)
                {
                    var kind=Tools[j];var rect=GUILayoutUtility.GetRect(new GUIContent(ScreenLayout.Nice(kind)),GUI.skin.button,GUILayout.Height(24),GUILayout.ExpandWidth(true));
                    int id=GUIUtility.GetControlID(FocusType.Passive,rect);var e=Event.current;
                    if(e.type==EventType.Repaint)GUI.skin.button.Draw(rect,new GUIContent(ScreenLayout.Nice(kind)),rect.Contains(e.mousePosition),GUIUtility.hotControl==id,false,false);
                    if(e.type==EventType.MouseDown && e.button==0 && rect.Contains(e.mousePosition)){GUIUtility.hotControl=id;e.Use();}
                    else if(e.type==EventType.MouseDrag && GUIUtility.hotControl==id)
                    {
                        GUIUtility.hotControl=0;DragAndDrop.PrepareStartDrag();DragAndDrop.SetGenericData(DragKey,kind);DragAndDrop.StartDrag(ScreenLayout.Nice(kind));e.Use();
                    }
                    else if(e.type==EventType.MouseUp && GUIUtility.hotControl==id)
                    {GUIUtility.hotControl=0;if(rect.Contains(e.mousePosition))Add(layout,kind,new Vector2(.5f,.5f));e.Use();repaint();}
                }
                EditorGUILayout.EndHorizontal();
            }
        }
        internal void DrawSelectionTools(ScreenLayout layout,Action repaint)
        {
            Snap=GUILayout.Toggle(Snap,"Snap to 2% grid");
            EditorGUILayout.BeginHorizontal();
            MultiSelect=GUILayout.Toggle(MultiSelect,"Multi-select");
            BoxSelect=GUILayout.Toggle(BoxSelect,"Box select");
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            if(GUILayout.Button("Select All")){SelectAll(layout);repaint();}
            if(GUILayout.Button("Deselect")){Select(null);repaint();}
            EditorGUILayout.EndHorizontal();
            ShowElementList=GUILayout.Toggle(ShowElementList,"Show element list");
            if(ShowElementList)
                foreach(var item in layout.Elements)
                {
                    if(!layout.DrawLegacyBackground&&item.Kind==ScreenElementKind.Background)continue;
                    bool additive=Additive(Event.current);
                    if(GUILayout.Button((IsSelected(item)?"● ":"")+item.Name))
                    {if(additive)ToggleSelection(item);else Select(item);repaint();}
                }
        }
        static Rect SnapRect(Rect r,bool resize)
        {
            const float grid=.02f;
            if(resize){r.width=Mathf.Round(r.width/grid)*grid;r.height=Mathf.Round(r.height/grid)*grid;}
            else {r.x=Mathf.Round(r.x/grid)*grid;r.y=Mathf.Round(r.y/grid)*grid;}
            return ScreenAppearance.Clamp(r);
        }
        static Rect PixelRect(Rect frame,Rect r)=>new Rect(frame.x+r.x*frame.width,frame.y+r.y*frame.height,r.width*frame.width,r.height*frame.height);
        static Vector2 Normalize(Rect frame,Vector2 p)=>new Vector2((p.x-frame.x)/frame.width,(p.y-frame.y)/frame.height);
        static Rect Handle(Rect r)=>new Rect(r.xMax-10,r.yMax-10,10,10);
        internal void Draw(Rect bounds,ScreenLayout layout,BakedPalette palette,ScreenShape shape,ScreenFinish finish,bool useIcons,MaterialSymbolStyle iconStyle,bool filled,Action repaint,ScreenLayout sharedBar=null,AppProjectSettings appSettings=null,Sprite appBackgroundSprite=null)
        {
            var design=PreviewSize(layout);
            float scale=Mathf.Max(.001f,Mathf.Min((bounds.width-18)/design.x,(bounds.height-18)/design.y));
            Vector2 size=design*scale;Rect wholeFrame=new Rect(bounds.center-size*.5f,size);
            bool showBar=sharedBar!=null&&appSettings!=null;
            Rect frame=showBar?PixelRect(wholeFrame,appSettings.ContentRect(true)):wholeFrame;
            int id=GUIUtility.GetControlID(FocusType.Passive,bounds);var evt=Event.current;
            if(layout.Containers!=null&&!AnimationPreview.Playing)foreach(var c in layout.Containers)
            {
                var r=PixelRect(frame,ContainerBounds(layout,c));
                EditorGUIUtility.AddCursorRect(ScreenLayoutGeometry.ContainerGrip(r),MouseCursor.Pan);
                if(containerSelected&&c.Id==containerId)EditorGUIUtility.AddCursorRect(ScreenLayoutGeometry.ContainerHandle(r),MouseCursor.ResizeUpLeft);
            }
            if(evt.type==EventType.Repaint)
            {
                EditorGUI.DrawRect(bounds,DesignerTheme.Shell);EditorGUI.DrawRect(wholeFrame,new Color(.17f,.17f,.19f));
                var appBg=appSettings?.Background;
                bool hasAppBackground=appBg!=null&&appBg.HasVisual&&appBg.Opacity>0&&(appBg.Mode!=ScreenBackgroundMode.CustomSprite||appBackgroundSprite);
                if(hasAppBackground)ScreenBackgroundEditor.DrawPreview(wholeFrame,appBg,appBackgroundSprite);
                var project=layout.Elements.Exists(e=>e.PaletteAssigned&&e.UseProjectPalette)?ModularUIThemeGenerator.DefaultPalette():null;
                string variant=iconStyle+"|"+filled;
                if(iconVariant!=variant){ClearIcons();iconVariant=variant;}
                bool playing=AnimationPreview.Playing;
                var pose=AnimationPreview.Current();
                if(playing)GUI.BeginGroup(frame);
                var drawFrame=playing?new Rect(Vector2.zero,frame.size):frame;
                ScreenBackgroundEditor.DrawPreview(drawFrame,layout,!hasAppBackground);
                var originalMatrix=GUI.matrix;
                try
                {
                foreach(var element in layout.Elements)
                {
                    if(element.Kind==ScreenElementKind.Background&&!layout.DrawLegacyBackground)continue;
                    var gradient=new BakedGradient();
                    var elementPalette=ScreenAppearance.PaletteFor(element,palette);
                    BakedGradient.ApplyPalette(elementPalette,gradient,new BakedGradient(),out var top,out var edge);
                    var textColor=Color.white;
                    if(elementPalette==BakedPalette.LiquidGlass||elementPalette==BakedPalette.FrostedGlass)textColor=new Color(.09f,.17f,.23f);
                    else if(element.Kind==ScreenElementKind.Button&&(elementPalette==BakedPalette.Gold||elementPalette==BakedPalette.Yellow||elementPalette==BakedPalette.Silver||elementPalette==BakedPalette.Bronze))textColor=new Color(.16f,.13f,.09f);
                    var bottom=gradient.bottom;
                    var chosen=ScreenAppearance.GeneratedFor(element,project);
                    if(chosen!=null)
                    {
                        var data=chosen.Build(ScreenAppearance.PaletteRole(element.Kind));
                        top=data.fill;bottom=data.fillGradient.bottom;edge=data.border;textColor=chosen.TextColor(ScreenAppearance.PaletteRole(element.Kind));
                    }
                    var r=PixelRect(drawFrame,element.Bounds);
                    bool animated=AnimationPreview.ScreenPlaying||AnimationPreview.Targets(element);
                    if(animated&&(pose.Alpha<=0||pose.Scale<=0))continue;
                    try
                    {
                        if(animated)GUI.matrix=originalMatrix*pose.Matrix(AnimationPreview.ScreenPlaying?drawFrame.center:r.center,scale);
                        DrawElement(element,r,top,bottom,edge,textColor,shape,finish,useIcons,iconStyle,filled,scale,animated?pose.Alpha:1);
                    }
                    finally{GUI.matrix=originalMatrix;}
                }
                }
                finally{GUI.matrix=originalMatrix;if(playing)GUI.EndGroup();}
                if(showBar)DrawSharedBar(PixelRect(wholeFrame,appSettings.BarRect()),sharedBar,palette,shape,finish,useIcons,iconStyle,filled,scale,!hasAppBackground);
                if(!playing)
                {
                    var ink=DesignerTheme.Line;
                    if(layout.Containers!=null)foreach(var container in layout.Containers)
                    {
                        var containerRect=PixelRect(frame,ContainerBounds(layout,container));
                        bool active=containerSelected&&container.Id==containerId;
                        var green=new Color(.42f,.86f,.61f,active?1:.65f);
                        DrawOutline(containerRect,green,active?2:1);
                        var grip=ScreenLayoutGeometry.ContainerGrip(containerRect);
                        EditorGUI.DrawRect(grip,new Color(.08f,.18f,.13f,active ? .92f : .6f));
                        GUI.Label(new Rect(grip.x+3,grip.y,Mathf.Max(1,grip.width-6),grip.height),container.Name,EditorStyles.miniBoldLabel);
                        if(active)EditorGUI.DrawRect(ScreenLayoutGeometry.ContainerHandle(containerRect),green);
                    }
                    foreach(var item in layout.Elements)
                    {
                        if(!selection.Contains(item))continue;
                        var rect=PixelRect(frame,item.Bounds);DrawOutline(rect,ink,2);
                        if(selection.Count==1&&!SelectionLayoutManaged)EditorGUI.DrawRect(Handle(rect),ink);
                    }
                    if(selection.Count>1)
                    {
                        var groupRect=PixelRect(frame,GroupBounds(selection));
                        DrawOutline(groupRect,new Color(ink.r,ink.g,ink.b,.65f),1);
                        if(!SelectionLayoutManaged)EditorGUI.DrawRect(Handle(groupRect),ink);
                    }
                    if(marquee)
                    {
                        var rect=PixelRect(frame,BoxBounds());
                        EditorGUI.DrawRect(rect,new Color(ink.r,ink.g,ink.b,.12f));DrawOutline(rect,ink,1);
                    }
                }
            }
            if(evt.type==EventType.KeyDown&&evt.keyCode==KeyCode.Escape&&AnimationPreview.Playing){AnimationPreview.Stop();evt.Use();return;}
            if((evt.type==EventType.DragUpdated || evt.type==EventType.DragPerform) && frame.Contains(evt.mousePosition) && DragAndDrop.GetGenericData(DragKey) is ScreenElementKind kind)
            {
                DragAndDrop.visualMode=DragAndDropVisualMode.Copy;
                if(evt.type==EventType.DragPerform){DragAndDrop.AcceptDrag();var point=Normalize(frame,evt.mousePosition);var item=Add(layout,kind,point);AttachDropped(layout,item,point);DragAndDrop.SetGenericData(DragKey,null);repaint();}
                evt.Use();return;
            }
            if(evt.type==EventType.MouseDown && evt.button==0 && frame.Contains(evt.mousePosition))
            {
                AnimationPreview.Stop();GUI.FocusControl(null);
                bool additive=Additive(evt);
                int hit=-1;resizing=false;
                if(!additive&&!BoxSelect&&selection.Count>0&&!SelectionLayoutManaged&&Handle(PixelRect(frame,GroupBounds(selection))).Contains(evt.mousePosition)){hit=layout.Elements.FindIndex(e=>selection.Contains(e));resizing=hit>=0;}
                else for(int i=layout.Elements.Count-1;i>=0;i--)if(layout.Elements[i].Kind!=ScreenElementKind.Background&&PixelRect(frame,layout.Elements[i].Bounds).Contains(evt.mousePosition)){hit=i;break;}
                if(!resizing&&TryStartContainer(layout,frame,evt.mousePosition,id,additive,hit>=0)){evt.Use();repaint();return;}
                containerSelected=false;
                if(BoxSelect||hit<0)
                {
                    marquee=true;marqueeAdd=additive;boxStart=boxEnd=ClampedNormal(frame,evt.mousePosition);
                    dragControl=id;GUIUtility.hotControl=id;
                }
                else if(additive)ToggleSelection(layout.Elements[hit]);
                else
                {
                    if(!selection.Contains(layout.Elements[hit]))Select(layout.Elements[hit]);
                    if(!SelectionLayoutManaged)
                    {
                        startBounds=GroupBounds(selection);startMouse=Normalize(frame,evt.mousePosition);
                        dragOriginals.Clear();foreach(var item in selection)dragOriginals.Add(item,item.Bounds);
                        dragControl=id;GUIUtility.hotControl=id;
                    }
                }
                evt.Use();repaint();
            }
            else if(evt.type==EventType.MouseDrag&&dragControl!=0&&GUIUtility.hotControl==dragControl)
            {
                if(draggingContainer!=null)MoveContainer(layout,Normalize(frame,evt.mousePosition)-startMouse);
                else if(marquee)boxEnd=ClampedNormal(frame,evt.mousePosition);
                else if(dragOriginals.Count>0)
                {
                    var delta=Normalize(frame,evt.mousePosition)-startMouse;
                    if(resizing&&dragOriginals.Count>1)
                    {
                        var originals=new List<Rect>(dragOriginals.Values).ToArray();
                        var resizeScale=ScreenLayoutGeometry.ResizeScale(originals,startBounds,delta,Snap);
                        foreach(var pair in dragOriginals)pair.Key.Bounds=ScreenLayoutGeometry.ResizeMember(pair.Value,startBounds,resizeScale);
                    }
                    else if(resizing)
                    {
                        foreach(var pair in dragOriginals)pair.Key.Bounds=ScreenLayoutGeometry.DragRect(pair.Value,delta,true,Snap);
                    }
                    else
                    {
                        delta=ScreenLayoutGeometry.DragDelta(startBounds,delta,Snap);
                        foreach(var pair in dragOriginals){var rect=pair.Value;rect.position+=delta;pair.Key.Bounds=rect;}
                    }
                }
                evt.Use();repaint();
            }
            else if(evt.type==EventType.MouseUp&&evt.button==0&&dragControl!=0&&GUIUtility.hotControl==dragControl)
            {
                if(draggingContainer!=null)FinishContainer(layout,false);
                else if(marquee)
                {
                    boxEnd=ClampedNormal(frame,evt.mousePosition);var box=BoxBounds();
                    LayoutStatus=null;if(!marqueeAdd)selection.Clear();else selection.RemoveWhere(e=>e.Kind==ScreenElementKind.Background);
                    if(PixelRect(frame,box).size.sqrMagnitude>16)
                        foreach(var item in layout.Elements)
                        {
                            var b=item.Bounds;
                            if(item.Kind!=ScreenElementKind.Background&&b.xMin>=box.xMin-.0001f&&b.yMin>=box.yMin-.0001f&&b.xMax<=box.xMax+.0001f&&b.yMax<=box.yMax+.0001f)
                                selection.Add(item);
                        }
                }
                else if(dragOriginals.Count>0)
                {
                    // Register one draft-only Unity Undo at gesture completion.
                    var final=new Dictionary<ScreenElement,Rect>();bool changed=false;
                    foreach(var pair in dragOriginals)
                    {
                        final.Add(pair.Key,pair.Key.Bounds);changed|=pair.Key.Bounds!=pair.Value;pair.Key.Bounds=pair.Value;
                    }
                    if(changed)recordUndo?.Invoke(resizing?"Resize UI elements":"Move UI elements");
                    foreach(var pair in final)pair.Key.Bounds=pair.Value;
                }
                EndGesture();evt.Use();repaint();
            }
            else if(evt.type==EventType.KeyDown&&evt.keyCode==KeyCode.Escape&&dragControl!=0&&GUIUtility.hotControl==dragControl)
            {
                FinishContainer(layout,true);foreach(var pair in dragOriginals)pair.Key.Bounds=pair.Value;
                EndGesture();evt.Use();repaint();
            }
        }
        static Vector2 ClampedNormal(Rect frame,Vector2 p)
        {var v=Normalize(frame,p);return new Vector2(Mathf.Clamp01(v.x),Mathf.Clamp01(v.y));}
        Rect BoxBounds()=>Rect.MinMaxRect(Mathf.Min(boxStart.x,boxEnd.x),Mathf.Min(boxStart.y,boxEnd.y),Mathf.Max(boxStart.x,boxEnd.x),Mathf.Max(boxStart.y,boxEnd.y));
        static void DrawOutline(Rect r,Color c,float width)
        {
            EditorGUI.DrawRect(new Rect(r.x,r.y,r.width,width),c);EditorGUI.DrawRect(new Rect(r.x,r.yMax-width,r.width,width),c);
            EditorGUI.DrawRect(new Rect(r.x,r.y,width,r.height),c);EditorGUI.DrawRect(new Rect(r.xMax-width,r.y,width,r.height),c);
        }
        // Render the shared bar without selection, drag handlers or draft mutations.
        void DrawSharedBar(Rect barFrame,ScreenLayout bar,BakedPalette palette,ScreenShape shape,ScreenFinish finish,bool useIcons,MaterialSymbolStyle iconStyle,bool filled,float scale,bool checker)
        {
            GUI.BeginGroup(barFrame);
            try
            {
                var frame=new Rect(Vector2.zero,barFrame.size);
                ScreenBackgroundEditor.DrawPreview(frame,bar,checker);
                var project=bar.Elements.Exists(e=>e.PaletteAssigned&&e.UseProjectPalette)?ModularUIThemeGenerator.DefaultPalette():null;
                foreach(var e in bar.Elements)
                {
                    if(e.Kind==ScreenElementKind.Background&&!bar.DrawLegacyBackground)continue;
                    var gradient=new BakedGradient();var p=ScreenAppearance.PaletteFor(e,palette);
                    BakedGradient.ApplyPalette(p,gradient,new BakedGradient(),out var top,out var edge);
                    var bottom=gradient.bottom;var text=Color.white;
                    if(p==BakedPalette.LiquidGlass||p==BakedPalette.FrostedGlass)text=new Color(.09f,.17f,.23f);
                    else if(e.Kind==ScreenElementKind.Button&&(p==BakedPalette.Gold||p==BakedPalette.Yellow||p==BakedPalette.Silver||p==BakedPalette.Bronze))text=new Color(.16f,.13f,.09f);
                    var chosen=ScreenAppearance.GeneratedFor(e,project);
                    if(chosen!=null)
                    {
                        var data=chosen.Build(ScreenAppearance.PaletteRole(e.Kind));top=data.fill;bottom=data.fillGradient.bottom;edge=data.border;text=chosen.TextColor(ScreenAppearance.PaletteRole(e.Kind));
                    }
                    var bounds=e.Bounds;
                    var container=string.IsNullOrEmpty(e.ContainerId)?null:bar.Containers?.Find(c=>c.Id==e.ContainerId);
                    if(container!=null)
                    {
                        var members=bar.Elements.FindAll(x=>x.ContainerId==container.Id);
                        bool portrait=barFrame.height>barFrame.width;
                        var local=container.Mode==ScreenContainerMode.Free?e.ContainerLocalBounds:ScreenContainerLayout.Slot(container,members.IndexOf(e),members.Count,portrait);
                        bounds=ScreenContainerLayout.Absolute(container.BoundsFor(portrait),local);
                    }
                    DrawElement(e,PixelRect(frame,bounds),top,bottom,edge,text,shape,finish,useIcons,iconStyle,filled,scale,1);
                }
            }
            finally{GUI.EndGroup();}
            DrawOutline(barFrame,new Color(.3f,.68f,.94f,.9f),1);
        }
        void DrawScrollListPreview(Rect r,ScrollListSettings list,float scale,float alpha)
        {
            if(r.width<2||r.height<2)return;
            int total=Mathf.Clamp(list.Count,0,Mathf.Clamp(list.Capacity,1,ScrollListSettings.MaxItems));
            var style=new GUIStyle(EditorStyles.miniLabel){alignment=TextAnchor.MiddleCenter,clipping=TextClipping.Clip,fontSize=Mathf.Clamp(Mathf.RoundToInt(list.FontSize*scale),8,22)};
            list.ItemColors(out var rowTop,out var rowBottom,out var rowText);
            style.normal.textColor=WithAlpha(rowText,alpha);
            GUI.BeginGroup(r);
            try
            {
                float header=list.ShowCapacity?Mathf.Min(r.height,36*scale):0;
                if(header>0)
                {
                    EditorGUI.DrawRect(new Rect(0,0,r.width,header),WithAlpha(new Color(.08f,.09f,.12f),alpha));
                    EditorGUI.DrawRect(new Rect(0,0,r.width*total/Mathf.Max(1,list.Capacity),header),WithAlpha(list.CapacityColor,alpha));
                    style.normal.textColor=WithAlpha(list.TextColor,alpha);
                    GUI.Label(new Rect(0,0,r.width,header),total+" / "+list.Capacity,style);
                    style.normal.textColor=WithAlpha(rowText,alpha);
                }
                var labels=list.LabelLines();float pad=list.Padding*scale,gap=list.Spacing*scale;
                bool horizontal=list.Layout==ScrollListLayout.Horizontal;
                int cols=list.Layout==ScrollListLayout.Grid?Mathf.Clamp(list.Columns,1,12):1;
                float width=horizontal?list.ItemWidth*scale:Mathf.Max(1,(r.width-pad*2-gap*(cols-1))/cols);
                float height=horizontal?Mathf.Max(1,r.height-header-pad*2):Mathf.Max(1,list.ItemHeight*scale);
                for(int index=0;index<total;index++)
                {
                    float x=pad+(horizontal?index:index%cols)*(width+gap);
                    float y=header+pad+(horizontal?0:index/cols)*(height+gap);
                    if(x>=r.width||y>=r.height)break;
                    var cell=new Rect(x,y,width,height);
                    if(rowTop==rowBottom)EditorGUI.DrawRect(cell,WithAlpha(rowTop,alpha));
                    else GUI.DrawTexture(cell,PreviewGradient(rowTop,rowBottom,ScreenFinish.VerticalGradient),ScaleMode.StretchToFill,true,0,WithAlpha(Color.white,alpha),0,0);
                    GUI.Label(cell,list.Label(index,labels),style);
                }
            }
            finally{GUI.EndGroup();}
        }
        void DrawElement(ScreenElement e,Rect r,Color top,Color bottom,Color edge,Color textColor,ScreenShape shape,ScreenFinish finish,bool useIcons,MaterialSymbolStyle iconStyle,bool filled,float scale,float alpha)
        {
            bool editing=!string.IsNullOrEmpty(e.EditId);
            if(editing){shape=ScreenShape.Default;finish=ScreenFinish.Default;if(!e.PaletteAssigned){top=e.EditPreviewFill;bottom=e.EditPreviewBottom;edge=e.EditPreviewBorder;}iconStyle=e.EditIconStyle;filled=e.EditIconFilled;}
            bool title=e.Kind==ScreenElementKind.Title, textOnly=title||e.Kind==ScreenElementKind.Label;
            var resolved=ScreenAppearance.ResolvedShape(e,shape);var appearance=ScreenAppearance.ResolvedFinish(e,finish);
            if(e.CustomFill)top=e.Fill;
            if(e.CustomBottom){bottom=e.Bottom;if(appearance==ScreenFinish.Default||appearance==ScreenFinish.Flat)appearance=ScreenFinish.VerticalGradient;}
            if(e.CustomBorder)edge=e.Border;
            if(resolved==ScreenShape.Circle && ScreenAppearance.Supports(e.Kind))
            {
                float d=Mathf.Min(r.width,r.height);r=new Rect(r.center-new Vector2(d,d)*.5f,new Vector2(d,d));
            }
            if(!textOnly)
            {
                Color color=e.Kind==ScreenElementKind.Background?Color.Lerp(bottom,Color.black,.58f):e.Kind==ScreenElementKind.Button?top:Color.Lerp(bottom,top,.2f);
                if(editing||e.CustomFill||appearance==ScreenFinish.Flat)color=top;
                float radius=resolved==ScreenShape.Circle||resolved==ScreenShape.Pill?Mathf.Min(r.width,r.height)*.5f:resolved==ScreenShape.RoundedRectangle?Mathf.Min(8,r.height*.24f):0;
                bool customBackground=ScreenAppearance.HasIconBackground(e);
                bool border=customBackground?e.IconOutline:ScreenAppearance.DefaultOutline(appearance);
                bool fillVisible=customBackground?e.IconFill:appearance!=ScreenFinish.Outline;
                if(!fillVisible)
                {
                    if(border)GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,WithAlpha(edge,alpha),2,radius);
                }
                else
                {
                    var fill=PreviewGradient(color,bottom,appearance==ScreenFinish.Outline?ScreenFinish.Default:appearance);
                    GUI.DrawTexture(r,fill?fill:Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,WithAlpha(fill?Color.white:color,alpha),0,radius);
                    if(border)GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,WithAlpha(edge,alpha),1,radius);
                    if(appearance==ScreenFinish.SoftBevel||appearance==ScreenFinish.DeepBevel||appearance==ScreenFinish.Glossy||appearance==ScreenFinish.Metallic)
                        GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,WithAlpha(Color.Lerp(color,Color.white,.3f),alpha),1,radius);
                }
                if(e.Kind==ScreenElementKind.Slider||e.Kind==ScreenElementKind.ProgressBar)EditorGUI.DrawRect(new Rect(r.x+2,r.y+2,Mathf.Max(0,(r.width-4)*.65f),Mathf.Max(0,r.height-4)),WithAlpha(top,alpha));
                if(e.Kind==ScreenElementKind.Toggle)EditorGUI.DrawRect(new Rect(r.x+3,r.y+3,Mathf.Max(0,Mathf.Min(r.width*.2f,r.height-6)),Mathf.Max(0,r.height-6)),WithAlpha(top,alpha));
            }
            if(e.Kind==ScreenElementKind.ScrollView&&e.ScrollList!=null&&e.ScrollList.Enabled)
            {
                DrawScrollListPreview(r,e.ScrollList,scale,alpha);return;
            }
            var textRect=r;
            var iconPosition=ScreenAppearance.EffectiveIconPosition(e);
            if(ScreenAppearance.ShowIcon(e,useIcons))
            {
                var icon=PreviewIcon(ScreenAppearance.IconName(e),ScreenAppearance.IconStyleFor(e,iconStyle),ScreenAppearance.IconFilledFor(e,filled),e.IconPreset);
                float d=Mathf.Min(r.width*.26f,r.height*e.IconScale);Vector2 center=new Vector2(r.x+r.width*.14f,r.center.y);
                if(iconPosition==MaterialSymbolPosition.Right){center.x=r.x+r.width*.86f;textRect.width*=.72f;}
                else if(iconPosition==MaterialSymbolPosition.Left){textRect.x+=r.width*.28f;textRect.width*=.72f;}
                else if(iconPosition==MaterialSymbolPosition.Top){d=Mathf.Min(r.width*.64f,r.height*.46f);center=new Vector2(r.center.x,r.y+r.height*.27f);textRect.y+=r.height*.53f;textRect.height*=.47f;}
                else {d=Mathf.Min(r.width,r.height)*e.IconScale;center=r.center;textRect.width=0;}
                center+=new Vector2(e.IconOffset.x,-e.IconOffset.y)*scale;
                var tint=e.CustomIconColor?e.IconColor:editing?e.IconColor:ScreenElementDetails.IconTint(e,ScreenElementDetails.PreviewText(e,textColor));
                if(editing&&!e.CustomIconColor&&e.IconPreset!=BakedPalette.Custom)tint=Color.white;
                if(icon && d>0)GUI.DrawTexture(new Rect(center-new Vector2(d,d)*.5f,new Vector2(d,d)),icon,ScaleMode.ScaleToFit,true,0,WithAlpha(tint,alpha),0,0);
            }
            if(!string.IsNullOrEmpty(e.Text)&&textRect.width>0&&(e.Kind!=ScreenElementKind.Button||ScreenAppearance.ButtonTextVisible(e,useIcons)))
            {
                var label=new GUIStyle(EditorStyles.miniLabel){alignment=TextAnchor.MiddleCenter,clipping=TextClipping.Clip,fontStyle=title?FontStyle.Bold:FontStyle.Normal,fontSize=Mathf.Clamp(Mathf.RoundToInt(textRect.height*.48f),8,title?15:11)};
                if(e.CustomTextSize||editing&&e.EditTypographyAllowed)
                    label.fontSize=Mathf.Clamp(Mathf.RoundToInt(e.TextSize*scale),1,300);
                if(e.TextAutoSize)label.fontSize=Mathf.Max(1,Mathf.Min(label.fontSize,Mathf.FloorToInt(textRect.height*.9f)));
                var previewFont=ScreenDesignerFontPreview.Resolve(e.TextFont?e.TextFont:TMPro.TMP_Settings.defaultFontAsset);
                if(previewFont)label.font=previewFont;
                int presetSize=Mathf.Clamp(Mathf.RoundToInt(e.TextSize*scale),1,300);
                if(!textPreview.TryDraw(textRect,e,presetSize,title,alpha))
                {
                    label.normal.textColor=WithAlpha(ScreenElementDetails.PreviewText(e,editing?e.EditPreviewText:textColor),alpha);GUI.Label(textRect,e.Text,label);
                }
            }
            if(e.ChildImages!=null)
                foreach(var child in e.ChildImages)
                {
                    if(child==null)continue;
                    Texture texture=child.UseSprite?(child.Sprite?AssetPreview.GetAssetPreview(child.Sprite):null):PreviewIcon(child.Symbol,child.Style,child.Filled,child.Preset);
                    if(!texture&&child.UseSprite&&child.Sprite)texture=AssetPreview.GetMiniThumbnail(child.Sprite);
                    if(texture)GUI.DrawTexture(PixelRect(r,child.Bounds),texture,ScaleMode.ScaleToFit,true,0,WithAlpha(child.Tint,alpha),0,0);
                }
        }
        static Color WithAlpha(Color color,float alpha){color.a*=alpha;return color;}
        Texture2D PreviewGradient(Color top,Color bottom,ScreenFinish style)
        {
            if(style==ScreenFinish.Default||style==ScreenFinish.Flat||style==ScreenFinish.SolidBorder||style==ScreenFinish.MetallicBorder)return null;
            string key=ColorUtility.ToHtmlStringRGBA(top)+"|"+ColorUtility.ToHtmlStringRGBA(bottom)+"|"+style;
            if(gradients.TryGetValue(key,out var cached))return cached;
            if(gradients.Count>=64)ClearGradients();
            var gradient=new BakedGradient{bottom=bottom,mode=BakedGradientMode.Vertical};
            if(style==ScreenFinish.HorizontalGradient)gradient.mode=BakedGradientMode.Horizontal;
            else if(style==ScreenFinish.DiagonalGradient){gradient.mode=BakedGradientMode.Angled;gradient.angle=45;}
            else if(style==ScreenFinish.Metallic||style==ScreenFinish.Glossy)gradient.mode=BakedGradientMode.Metallic;
            var tex=new Texture2D(32,32,TextureFormat.RGBA32,false,false){hideFlags=HideFlags.HideAndDontSave,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var pixels=new Color[32*32];
            for(int y=0;y<32;y++)for(int x=0;x<32;x++)pixels[y*32+x]=gradient.EvaluateFill(top,new Vector2(x/31f,y/31f));
            tex.SetPixels(pixels);tex.Apply(false,true);gradients[key]=tex;return tex;
        }
        Texture2D PreviewIcon(string name,MaterialSymbolStyle style,bool filled,BakedPalette preset)
        {
            string key=style+"|"+filled+"|"+name+"|"+preset;
            if(icons.TryGetValue(key,out var tex))return tex;
            try
            {
                if(icons.Count>=96)ClearIcons();
                var paths=MaterialSymbolCatalog.Load(style,filled).Get(name);
                tex=paths==null?null:MaterialSymbolRasterizer.Render(paths,64);
                if(tex&&preset!=BakedPalette.Custom)MaterialSymbolAssets.Colorize(tex,preset);
                icons[key]=tex;return tex;
            }
            catch{return null;}
        }
    }
}
