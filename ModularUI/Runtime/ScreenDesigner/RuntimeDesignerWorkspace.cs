using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ModularUIEffects
{
    public sealed partial class ModularUIRuntimeDesigner
    {
        Action deferred;
        Rect canvasRect,lastFrameRect;
        float logicalWidth,logicalHeight;
        RuntimeScreenPrototype pendingTool;
        bool toolMoved,dragMoved,resizing;
        string dragId,dragBefore;
        Rect dragBounds;
        Vector2 dragStart,toolStart;
        int gestureControl;
        readonly List<RectTransform> selectionVisuals=new List<RectTransform>();
        readonly List<Rect> selectionVisualBounds=new List<Rect>();
        RectTransform groupSelectionVisual;
        Rect lastGroupBounds;
        Color lastSelectionInk;
        readonly Dictionary<string,Rect> dragOriginals=new Dictionary<string,Rect>();
        bool multiSelect,boxSelect,marquee,marqueeAdd;
        Vector2 marqueeStart,marqueeEnd;
        bool snap=true;
        string screenName="";
        int compactPane;
        int runtimeToolsSection;
        int elementPropertyTab=1;
        static readonly string[] PropertyTabs={"Layout","Style","Text","Icons","Effects","On Click","Data","Script"};
        static readonly string[] PaneTabs={"Tools & Screen","Element Properties"};
        bool hierarchy;
        void Queue(Action action)=>deferred=action;
        void OnGUI()
        {
            if(!opened||!previewFrame||draft==null)return;
            using(var theme=new DesignerTheme.Scope())DrawThemedGUI();
        }
        void DrawThemedGUI()
        {
            var original=GUI.matrix;bool originalEnabled=GUI.enabled;float scale=DesignerScaleForFrame(out var safe);
            GUI.matrix=original*Matrix4x4.TRS(new Vector3(safe.x,Screen.height-safe.yMax,0),Quaternion.identity,new Vector3(scale,scale,1));
            try
            {
                logicalWidth=safe.width/scale;logicalHeight=safe.height/scale;
                if(logicalWidth<100||logicalHeight<100)return;
                bool wide=logicalWidth>=960,sideBySide=logicalWidth>=720;
                float header=logicalWidth<460?78:52,footer=logicalWidth<640?54:32;
                float availableHeight=Mathf.Max(1,logicalHeight-header-footer);
                Rect workspace,sidebar,properties=new Rect();
                if(wide)
                {
                    float right=Mathf.Clamp(logicalWidth*.28f,310,410);
                    float left=Mathf.Clamp(logicalWidth*.28f,310,370);
                    sidebar=new Rect(0,header,left,availableHeight);
                    workspace=new Rect(sidebar.xMax,header,logicalWidth-left-right,availableHeight);
                    properties=new Rect(workspace.xMax,header,right,workspace.height);
                }
                else if(sideBySide)
                {
                    float right=Mathf.Clamp(logicalWidth*.40f,300,410);
                    workspace=new Rect(0,header,logicalWidth-right,availableHeight);
                    sidebar=new Rect(workspace.xMax,header,right,workspace.height);
                }
                else
                {
                    float narrowHeight=availableHeight*.45f;
                    workspace=new Rect(0,header,logicalWidth,narrowHeight);
                    sidebar=new Rect(0,workspace.yMax,logicalWidth,Mathf.Max(1,logicalHeight-workspace.yMax-footer));
                }
                var inner=new Rect(workspace.x+10,workspace.y+10,Mathf.Max(1,workspace.width-20),Mathf.Max(1,workspace.height-20));
                RefreshLayoutPreview();var design=PreviewSize();float aspect=design.x/Mathf.Max(1,design.y);
                float w=Mathf.Min(inner.width,inner.height*aspect),h=w/aspect;
                var fullCanvasRect=new Rect(inner.center-new Vector2(w,h)*.5f,new Vector2(w,h));
                var normalized=new Rect((safe.x+fullCanvasRect.x*scale)/Screen.width,(Screen.height-safe.yMax+fullCanvasRect.y*scale)/Screen.height,fullCanvasRect.width*scale/Screen.width,fullCanvasRect.height*scale/Screen.height);
                if(lastFrameRect!=normalized||previewFrame.anchorMin==Vector2.zero&&previewFrame.anchorMax==Vector2.one){RuntimeScreenInstance.SetRect(previewFrame,normalized);lastFrameRect=normalized;}
                var contentRect=RefreshDesignerBar();
                canvasRect=new Rect(fullCanvasRect.x+contentRect.x*fullCanvasRect.width,fullCanvasRect.y+contentRect.y*fullCanvasRect.height,
                    contentRect.width*fullCanvasRect.width,contentRect.height*fullCanvasRect.height);
                int controlId=GUIUtility.GetControlID(FocusType.Passive);
                HandleGestures(controlId);
                // IMGUI must not paint over the real uGUI viewport.
                DrawRect(new Rect(0,0,logicalWidth,header),Shell);
                DrawRect(new Rect(0,logicalHeight-footer,logicalWidth,footer),Shell);
                DrawRect(sidebar,Panel);
                if(wide)DrawRect(properties,Panel);
                DrawRect(new Rect(workspace.x,workspace.y,workspace.width,Mathf.Max(0,fullCanvasRect.y-workspace.y)),Shell);
                DrawRect(new Rect(workspace.x,fullCanvasRect.yMax,workspace.width,Mathf.Max(0,workspace.yMax-fullCanvasRect.yMax)),Shell);
                DrawRect(new Rect(workspace.x,fullCanvasRect.y,Mathf.Max(0,fullCanvasRect.x-workspace.x),fullCanvasRect.height),Shell);
                DrawRect(new Rect(fullCanvasRect.xMax,fullCanvasRect.y,Mathf.Max(0,workspace.xMax-fullCanvasRect.xMax),fullCanvasRect.height),Shell);
                DrawHeader(new Rect(4,3,logicalWidth-8,header-6));
                if(wide)
                {
                    DrawToolsPane(sidebar);
                    DrawPropertiesPane(properties);
                }
                else
                {
                    int shown=Mathf.Clamp(compactPane,0,1);
                    compactPane=GUI.Toolbar(new Rect(sidebar.x+5,sidebar.y+5,Mathf.Max(1,sidebar.width-10),24),shown,PaneTabs);
                    var body=new Rect(sidebar.x,sidebar.y+32,sidebar.width,Mathf.Max(1,sidebar.height-32));
                    if(shown==0)DrawToolsPane(body);else DrawPropertiesPane(body);
                }
                DrawScaleFooter(new Rect(4,logicalHeight-footer,logicalWidth-8,footer),scale,safe);
                if(pendingTool!=null&&toolMoved)
                {
                    var m=Event.current.mousePosition;GUI.Box(new Rect(m.x+12,m.y+12,155,26),"Drop "+pendingTool.Prefab.name);
                }
                DrawContainerOutlines();UpdateSelectionVisual();
                if(marquee)DrawMarquee();
            }
            finally{GUI.matrix=original;GUI.enabled=originalEnabled;}
            if(deferred!=null){var action=deferred;deferred=null;Try(action);}
        }
        static void DrawRect(Rect r,Color color)
        {
            if(Event.current.type!=EventType.Repaint||r.width<=0||r.height<=0)return;
            var previous=GUI.color;GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=previous;
        }
        void DrawHeader(Rect r)
        {
            GUILayout.BeginArea(r);
            try
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("ModularUI",GUILayout.Width(76));
                if(GUILayout.Button(preview?"Edit":AppMode?"App Preview":"Preview",GUILayout.Width(AppMode?90:72)))
                    Queue(()=>{if(AppMode){ToggleAppPreview();return;}Rebuild(Clone(draft),!preview);status=preview?"Live preview: native controls are interactive.":"Design mode.";});
                bool narrow=r.width<460;
                if(narrow){GUILayout.FlexibleSpace();if(GUILayout.Button("Close",GUILayout.Width(50)))Queue(Close);GUILayout.EndHorizontal();GUILayout.BeginHorizontal();}
                GUI.enabled=!preview&&undo.Count>0;
                if(GUILayout.Button("Undo",GUILayout.Width(51)))Queue(()=>UndoOrRedo(true));
                GUI.enabled=!preview&&redo.Count>0;
                if(GUILayout.Button("Redo",GUILayout.Width(51)))Queue(()=>UndoOrRedo(false));
                GUI.enabled=true;
                if(GUILayout.Button("Save",GUILayout.Width(50)))Queue(SaveLocal);
                if(GUILayout.Button("Load",GUILayout.Width(50)))Queue(LoadLocal);
                GUILayout.FlexibleSpace();
                if(!narrow&&GUILayout.Button("Close",GUILayout.Width(50)))Queue(Close);
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                GUILayout.Label(appPreview?(appProject.Find(appPreview.CurrentScreenId)?.Name??draft.Name):(draft.Name??"Untitled Screen"));
                GUILayout.FlexibleSpace();GUILayout.Label(preview?"Live Preview":draft.Elements.Count+" elements");
                GUILayout.EndHorizontal();
            }
            finally{GUILayout.EndArea();}
        }
        void DrawToolsPane(Rect r)
        {
            int shown=Mathf.Clamp(runtimeToolsSection,0,DesignerTheme.Sections.Length-1);
            bool useRail=r.height>=DesignerTheme.Sections.Length*24+12&&r.width>=260&&!preview;
            float rail=useRail?DesignerTheme.RailWidth:0;
            if(useRail)
            {
                runtimeToolsSection=DesignerTheme.Rail(new Rect(r.x,r.y,rail,r.height),shown);
                if(runtimeToolsSection!=shown)toolScroll=Vector2.zero;
            }
            GUILayout.BeginArea(new Rect(r.x+5+rail,r.y+5,Mathf.Max(1,r.width-10-rail),Mathf.Max(1,r.height-10)),GUI.skin.box);
            try
            {
                if(!useRail&&!preview)
                {
                    GUILayout.BeginHorizontal();
                    if(GUILayout.Button("‹",GUILayout.Width(26)))runtimeToolsSection=(shown+DesignerTheme.Sections.Length-1)%DesignerTheme.Sections.Length;
                    GUILayout.Label(DesignerTheme.Sections[shown]);
                    if(GUILayout.Button("›",GUILayout.Width(26)))runtimeToolsSection=(shown+1)%DesignerTheme.Sections.Length;
                    GUILayout.EndHorizontal();
                    if(runtimeToolsSection!=shown)toolScroll=Vector2.zero;
                }
                else GUILayout.Label(preview?"Preview":DesignerTheme.Sections[shown]);
                toolScroll=GUILayout.BeginScrollView(toolScroll);
                try
                {
                    if(preview&&AppMode)
                    {
                        GUILayout.Label("App preview — use the screen buttons to navigate.");
                        if(appPreview)
                        {
                            if(appPreview.CurrentOverlayId!=null)GUILayout.Label("Overlay: "+(appProject.Find(appPreview.CurrentOverlayId)?.Name??""));
                            GUILayout.Label("Live App State");
                            foreach(var variable in appPreview.StateSnapshot())GUILayout.Label(variable.Key+" = "+variable.Value);
                        }
                        return;
                    }
                    if(shown==0)
                    {
                    if(!preview&&AppMode)DrawAppScreens();
                    GUILayout.Label("Screen");
                    if(screenName!=draft.Name&&string.IsNullOrEmpty(screenName))screenName=draft.Name??"";
                    screenName=GUILayout.TextField(screenName??"",256);
                    GUILayout.BeginHorizontal();
                    if(GUILayout.Button("Rename"))Queue(()=>{var next=Clone(draft);next.Name=screenName;Commit(next);});
                    if(GUILayout.Button("New / Clear"))Queue(()=>{NewLayout();screenName=draft.Name;});
                    GUILayout.EndHorizontal();
                    GUILayout.BeginHorizontal();
                    if(GUILayout.Button("JSON"))showJson=!showJson;
                    if(GUILayout.Button("Publish"))Queue(()=>{OnPublish.Invoke(ExportJson());status="Layout published to OnPublish event.";});
                    GUILayout.EndHorizontal();
                    if(showJson)
                    {
                        GUILayout.BeginHorizontal();
                        if(GUILayout.Button("Copy JSON"))Queue(()=>{jsonInput=ExportJson();GUIUtility.systemCopyBuffer=jsonInput;status="JSON copied.";});
                        if(GUILayout.Button("Paste"))Queue(()=>jsonInput=GUIUtility.systemCopyBuffer??"");
                        GUILayout.EndHorizontal();
                        jsonInput=GUILayout.TextArea(jsonInput??"",2000000,GUILayout.Height(100));
                        if(GUILayout.Button("Import JSON"))Queue(()=>{LoadJson(jsonInput);screenName=draft.Name;});
                    }
                    }
                    if(!preview&&shown==2)DrawContainerTools();
                    if(!preview&&shown==3)
                    {
                        if(AppMode)DrawRuntimeShared();else GUILayout.Label("Shared components require an app definition.");
                    }
                    if(!preview&&shown==4){DesignerTheme.ThemeSelector();DrawScreenBackground();}
                    if(!preview&&shown==5)DrawNewControlDefaults();
                    if(!preview&&shown==6)
                    {
                        if(AppMode&&appProject!=null)runtimeDataAuthoring.DrawVariables(appProject.Settings);
                        else GUILayout.Label("Variables are available in App Project mode.");
                    }
                    if(!preview&&shown==1)
                    {
                        DrawControlToolbar();
                        DrawSelectionTools();
                        DrawGroupTools();
                    }
                }
                finally{GUILayout.EndScrollView();}
            }
            finally{GUILayout.EndArea();}
        }
        void DrawPropertiesPane(Rect r)
        {
            GUILayout.BeginArea(new Rect(r.x+5,r.y+5,Mathf.Max(1,r.width-10),Mathf.Max(1,r.height-10)),GUI.skin.box);
            try
            {
                GUILayout.Label("Element Properties");
                propertyScroll=GUILayout.BeginScrollView(propertyScroll);
                try
                {
                    if(!preview)
                    {
                        if(containerSelected||runtimeToolsSection==2||elementPropertyTab==0)
                        {
                            DrawContainerProperties();
                            if(containerSelected)return;
                        }
                        DrawProperties();
                    }
                    else GUILayout.Label("Live preview. Return to Edit to change controls.");
                }
                finally{GUILayout.EndScrollView();}
            }
            finally{GUILayout.EndArea();}
        }
        void DrawSelectionTools()
        {
            GUILayout.Space(8);GUILayout.Label("Selection");
            snap=GUILayout.Toggle(snap,"Snap to 2% grid");
            GUILayout.BeginHorizontal();
            multiSelect=GUILayout.Toggle(multiSelect,"Multi-select");
            boxSelect=GUILayout.Toggle(boxSelect,"Box select");
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("Select All"))Queue(SelectAll);
            if(GUILayout.Button("Deselect"))Queue(()=>Select(null));
            GUILayout.EndHorizontal();
            GUILayout.Label(boxSelect?"Drag a box around controls.":"Ctrl / Shift + click to select more.");
            hierarchy=GUILayout.Toggle(hierarchy,"Show element list");
            if(hierarchy)
                foreach(var item in draft.Elements)
                {
                    bool additive=Additive(Event.current);
                    if(!IsBackground(item)&&GUILayout.Button((selectedIds.Contains(item.Id)?"● ":"")+item.Name+(item.Visible?"":" (hidden)")))
                        Queue(()=>{if(additive)ToggleSelection(item.Id);else Select(item.Id);});
                }
        }
        void DrawTool(RuntimeScreenPrototype tool,string label)
        {
            var rect=GUILayoutUtility.GetRect(new GUIContent(label),GUI.skin.button,GUILayout.Height(28),GUILayout.ExpandWidth(true));
            var evt=Event.current;
            if(evt.type==EventType.Repaint)GUI.skin.button.Draw(rect,new GUIContent(label),rect.Contains(evt.mousePosition),tool!=null&&pendingTool==tool,false,false);
            if(GUI.enabled&&tool!=null&&evt.type==EventType.MouseDown&&evt.button==0&&rect.Contains(evt.mousePosition))
            {
                pendingTool=tool;toolMoved=false;toolStart=globalMouse;GUIUtility.hotControl=gestureControlId;evt.Use();
            }
        }
        void DrawProperties()
        {
            if(selectedIds.Count>1){DrawGroupProperties();return;}
            if(edit==null){GUILayout.Label("Select an element on the canvas or in Controls.");return;}
            GUILayout.Label("Name");edit.Name=GUILayout.TextField(edit.Name??"",256);
            edit.Visible=GUILayout.Toggle(edit.Visible,"Visible");
            var currentPrototype=Prototype(edit.TemplateId);
            var tabs=currentPrototype!=null&&currentPrototype.Kind==ScreenElementKind.ScrollView?new[]{"Layout","Style","Text","Icons","Effects","On Click","Data","Script","Content"}:PropertyTabs;
            int shown=Mathf.Clamp(elementPropertyTab,0,tabs.Length-1);
            elementPropertyTab=GUILayout.SelectionGrid(shown,tabs,3);
            GUILayout.Space(6);
            switch(shown)
            {
                case 7:
                    if(currentPrototype?.Kind==ScreenElementKind.Background){GUILayout.Label("Backgrounds use screen settings.");break;}
                    if(edit.Reference==null)edit.Reference=new UIReferenceSettings();
                    edit.Reference.Enabled=GUILayout.Toggle(edit.Reference.Enabled,"Expose to Scripts");
                    if(edit.Reference.Enabled)
                    {
                        if(string.IsNullOrEmpty(edit.Reference.Name))edit.Reference.Name=UIReferenceNames.Unique(edit.Name,draft.Elements.FindAll(e=>e.Id!=edit.Id).ConvertAll(e=>e.Reference));
                        GUILayout.Label("Reference Name");edit.Reference.Name=GUILayout.TextField(edit.Reference.Name,64);
                        if(edit.Reference.Aliases!=null&&edit.Reference.Aliases.Count>0)
                        {GUILayout.Label("Previous names: "+string.Join(", ",edit.Reference.Aliases.ToArray()));if(GUILayout.Button("Clear previous aliases"))edit.Reference.Aliases.Clear();}
                        GUILayout.Label("Use the runtime app registry. Apply to save.");
                    }
                    break;
                case 8:
                    if(edit.ScrollList==null)edit.ScrollList=new ScrollListSettings();
                    ScrollListAuthoringGUI.Draw(edit.ScrollList,AppMode?appProject?.Settings:null,ScrollListSelect);
                    break;
                case 0:DrawElementGeometry();DrawSingleActions();break;
                case 1:DrawElementStyle(currentPrototype);break;
                case 2:DrawElementTextProperties(currentPrototype);break;
                case 3:DrawElementIcons(currentPrototype);break;
                case 4:DrawElementEffects();break;
                case 5:DrawElementClickProperties(currentPrototype);break;
                case 6:
                    if(!AppMode||appProject==null||currentPrototype==null)GUILayout.Label("Data bindings require an app project and a valid control.");
                    else
                    {
                        if(edit.DataBindings==null)edit.DataBindings=new List<AppDataBinding>();
                        AppDataAuthoringGUI.DrawBindings(edit.DataBindings,currentPrototype.Kind,appProject.Settings);
                    }
                    break;
            }
            if(GUILayout.Button("Apply Properties",GUILayout.Height(31)))Queue(ApplyEdit);
        }
        int ScrollListSelect(string label,int index,string[] options)
        {
            GUILayout.Label(label);GUILayout.BeginHorizontal();
            if(GUILayout.Button("‹",GUILayout.Width(28)))index=(index+options.Length-1)%options.Length;
            GUILayout.Label(options[index]);
            if(GUILayout.Button("›",GUILayout.Width(28)))index=(index+1)%options.Length;
            GUILayout.EndHorizontal();return index;
        }
        void DrawSingleActions()
        {
            GUILayout.Space(6);
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("Duplicate"))Queue(Duplicate);
            if(GUILayout.Button("Delete"))Queue(Remove);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("Send Back"))Queue(()=>MoveLayer(-1));
            if(GUILayout.Button("Bring Forward"))Queue(()=>MoveLayer(1));
            GUILayout.EndHorizontal();
        }
        void DrawElementTextProperties(RuntimeScreenPrototype proto)
        {
            GUILayout.Label("Text / Placeholder");edit.OverrideText=GUILayout.Toggle(edit.OverrideText,"Override text");
            string text=GUILayout.TextField(edit.Text??"",4096);
            if(text!=edit.Text){edit.Text=text;edit.OverrideText=true;}
            if(proto!=null&&proto.Kind==ScreenElementKind.Button)
            {
                if(CanEditButtonPart(edit,0))
                {
                    bool visible=ButtonPartValue(edit,0),nextVisible=GUILayout.Toggle(visible,"Enable text");
                    if(nextVisible!=visible)SetButtonPart(edit,0,nextVisible);
                    if(edit.OverrideButtonTextVisibility&&GUILayout.Button("Use inherited text visibility"))edit.OverrideButtonTextVisibility=false;
                }
            }
            GUILayout.Space(5);GUILayout.Label("Typography");
            edit.OverrideTextSize=GUILayout.Toggle(edit.OverrideTextSize,"Override text size");
            edit.TextSize=Slider("Font size",edit.TextSize,1,150);
            edit.OverrideTextPreset=GUILayout.Toggle(edit.OverrideTextPreset,"Override text preset");
            if(edit.OverrideTextPreset)
            {
                var previousPreset=edit.TextPreset;
                edit.TextPreset=Cycle("Text preset",edit.TextPreset);
                if(previousPreset!=edit.TextPreset&&edit.TextPreset!=UIBakedText.TextPalette.Custom)edit.OverrideTextColor=false;
            }
            edit.OverrideTextColor=GUILayout.Toggle(edit.OverrideTextColor,"Custom text color");
            if(edit.OverrideTextColor)edit.TextColor=ColorSliders(edit.TextColor);
            if(Definition.Fonts!=null&&Definition.Fonts.Count>0)
            {
                edit.OverrideFont=GUILayout.Toggle(edit.OverrideFont,"Override font");
                edit.FontIndex=Mathf.Clamp(edit.FontIndex,0,Definition.Fonts.Count-1);
                GUILayout.BeginHorizontal();
                if(GUILayout.Button("‹",GUILayout.Width(30)))edit.FontIndex=(edit.FontIndex+Definition.Fonts.Count-1)%Definition.Fonts.Count;
                GUILayout.Label(Definition.Fonts[edit.FontIndex]?Definition.Fonts[edit.FontIndex].name:"Missing font");
                if(GUILayout.Button("›",GUILayout.Width(30)))edit.FontIndex=(edit.FontIndex+1)%Definition.Fonts.Count;
                GUILayout.EndHorizontal();
            }
        }
        void DrawElementGeometry()
        {
            GUILayout.Label("Control / Shape / Icon preset");
            var tools=Definition.Prototypes;
            int index=tools.FindIndex(p=>p.Id==edit.TemplateId);
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("‹",GUILayout.Width(30))&&tools.Count>0)edit.TemplateId=tools[(Mathf.Max(0,index)+tools.Count-1)%tools.Count].Id;
            var proto=Prototype(edit.TemplateId);GUILayout.Label(proto!=null&&proto.Prefab?proto.Prefab.name:"Missing prototype");
            if(GUILayout.Button("›",GUILayout.Width(30))&&tools.Count>0)edit.TemplateId=tools[(Mathf.Max(0,index)+1)%tools.Count].Id;
            GUILayout.EndHorizontal();
            proto=Prototype(edit.TemplateId);
            if(proto!=null&&!ModularUIComposite.Supports(proto.Kind)){edit.OverrideChildImages=false;edit.OverrideButtonInteraction=false;}
            if(proto!=null&&edit.Effects!=null)
            {
                if(!RuntimeElementEffects.SupportsBaked(proto.Prefab))
                    edit.Effects.OverrideShine=edit.Effects.OverrideBevel=edit.Effects.OverrideOutlineStrength=false;
                if(!RuntimeElementEffects.SupportsParticles(proto.Prefab))edit.Effects.OverrideParticles=false;
            }
            if(IsContainerMember(edit))DrawContainerMember();else edit.Bounds=LayoutRect(edit.Bounds);
        }
        void DrawElementStyle(RuntimeScreenPrototype proto)
        {
            GUILayout.Space(5);GUILayout.Label("Appearance");
            edit.OverridePalette=GUILayout.Toggle(edit.OverridePalette,"Override palette");
            if(edit.OverridePalette)DesignerPaletteSelector.Runtime("Palette",ref edit.Palette,ref edit.CustomPalette);
            edit.OverrideStyle=GUILayout.Toggle(edit.OverrideStyle,"Override style");
            edit.Style=Cycle("Style",edit.Style);
            if(proto!=null&&proto.Kind==ScreenElementKind.Button)
            {
                if(CanEditButtonPart(edit,1))
                {
                    bool fill=ButtonPartValue(edit,1),outline=ButtonPartValue(edit,2);
                    bool nextFill=GUILayout.Toggle(fill,"Enable fill"),nextOutline=GUILayout.Toggle(outline,"Enable outline");
                    if(nextFill!=fill)SetButtonPart(edit,1,nextFill);
                    if(nextOutline!=outline)SetButtonPart(edit,2,nextOutline);
                    if(edit.OverrideBackground&&GUILayout.Button("Use inherited background"))edit.OverrideBackground=false;
                }
            }
            else
            {
                edit.OverrideBackground=GUILayout.Toggle(edit.OverrideBackground,"Override fill / outline");
                edit.FillEnabled=GUILayout.Toggle(edit.FillEnabled,"Enable fill");
                edit.OutlineEnabled=GUILayout.Toggle(edit.OutlineEnabled,"Enable outline");
            }
            edit.OverrideFill=GUILayout.Toggle(edit.OverrideFill,"Custom fill color");
            if(edit.OverrideFill)edit.Fill=ColorSliders(edit.Fill);
            edit.OverrideGradient=GUILayout.Toggle(edit.OverrideGradient,"Custom gradient color");
            if(edit.OverrideGradient)edit.Gradient=ColorSliders(edit.Gradient);
            edit.OverrideBorder=GUILayout.Toggle(edit.OverrideBorder,"Custom outline color");
            if(edit.OverrideBorder)edit.Border=ColorSliders(edit.Border);
            if(proto!=null&&ModularUIComposite.Supports(proto.Kind))DrawButtonInteraction(proto);
        }
        void DrawElementIcons(RuntimeScreenPrototype proto)
        {
            if(proto!=null&&proto.Kind==ScreenElementKind.Button)
            {
                GUILayout.Space(5);GUILayout.Label("Google Icon");
                edit.OverrideIcon=GUILayout.Toggle(edit.OverrideIcon,"Override baked icon");
                edit.IconEnabled=GUILayout.Toggle(edit.IconEnabled,"Show icon");
                var icons=Definition.Prototypes.FindAll(x=>x!=null&&RuntimeScreenInstance.IconSource(x.Prefab));
                if(icons.Count>0)
                {
                    int n=icons.FindIndex(x=>x.Id==edit.IconTemplateId);if(n<0){n=0;edit.IconTemplateId=icons[0].Id;}
                    GUILayout.BeginHorizontal();
                    if(GUILayout.Button("‹",GUILayout.Width(30)))n=(n+icons.Count-1)%icons.Count;
                    GUILayout.Label(icons[n].Prefab.name);
                    if(GUILayout.Button("›",GUILayout.Width(30)))n=(n+1)%icons.Count;
                    GUILayout.EndHorizontal();edit.IconTemplateId=icons[n].Id;
                }
                else GUILayout.Label("No baked icons in this toolbox.");
                edit.IconPosition=Cycle("Position",edit.IconPosition);
                edit.IconScale=Slider("Icon size",edit.IconScale,.2f,.85f);
                edit.IconOffset.x=Slider("Offset X",edit.IconOffset.x,-100,100);edit.IconOffset.y=Slider("Offset Y",edit.IconOffset.y,-100,100);
                var previousIcon=edit.IconPalette;var previousCustom=edit.IconCustomPalette;
                DesignerPaletteSelector.Runtime("Icon Palette",ref edit.IconPalette,ref edit.IconCustomPalette,false);
                if(previousIcon!=edit.IconPalette||previousCustom!=edit.IconCustomPalette)edit.IconTint=DesignerPaletteSelector.Accent(edit.IconPalette,edit.IconCustomPalette);
                GUILayout.Label("Icon tint");edit.IconTint=ColorSliders(edit.IconTint);
            }
            if(proto!=null&&ModularUIComposite.Supports(proto.Kind))DrawChildImages(proto);
        }
        void DrawElementEffects()
        {
            GUILayout.Space(5);GUILayout.Label("Animation");
            edit.OverrideAnimation=GUILayout.Toggle(edit.OverrideAnimation,"Override animation");
            edit.AnimationEnabled=GUILayout.Toggle(edit.AnimationEnabled,"Enable animation");
            edit.AnimationPreset=Cycle("Preset",edit.AnimationPreset);
            edit.OverrideAnimationTiming=GUILayout.Toggle(edit.OverrideAnimationTiming,"Override timing");
            edit.AnimationDuration=Slider("Duration",edit.AnimationDuration,.01f,5);
            edit.AnimationDelay=Slider("Delay",edit.AnimationDelay,0,5);
            edit.AnimationEase=Cycle("Easing",edit.AnimationEase);
            edit.AnimationLoop=GUILayout.Toggle(edit.AnimationLoop,"Loop animation");
            edit.AnimationLoopInterval=Slider("Interval",edit.AnimationLoopInterval,0,5);
            DrawSingleRuntimeEffects(Prototype(edit.TemplateId));
        }
        void DrawElementClickProperties(RuntimeScreenPrototype proto)
        {
            if(!AppMode||appProject==null){GUILayout.Label("On Click navigation is available in App Project mode.");return;}
            if(proto==null||!proto.Prefab){GUILayout.Label("Select a valid control.");return;}
            bool enabled=ScrollListSettings.Clicks(edit.ScrollList)||(edit.OverrideButtonInteraction?edit.ButtonInteractionEnabled:ModularUIComposite.ButtonEnabled(proto.Prefab));
            if(!enabled&&(edit.Navigation==null||edit.Navigation.Action==AppNavigationAction.None))
            {
                GUILayout.Label(ModularUIComposite.Supports(proto.Kind)?"Enable Button in the Style tab before setting navigation.":"This element does not support button navigation.");
                return;
            }
            DrawAppNavigation(proto);
            if(!enabled)GUILayout.Label("Enable Button before testing navigation.");
        }
        void DrawGroupTools()
        {
            if(selectedIds.Count<2)return;
            GUILayout.Label(selectedIds.Count+" elements selected");
            GUILayout.Label("Turn off Multi-select and Box select to drag the group or its bottom-right resize handle.");
            if(!SelectionLayoutManaged)DrawGroupArrangement();else GUILayout.Label("Use layout order or ungroup to arrange manually.");
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("Duplicate All"))Queue(Duplicate);
            if(GUILayout.Button("Delete All"))Queue(Remove);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("Send Back"))Queue(()=>MoveLayer(-1));
            if(GUILayout.Button("Bring Forward"))Queue(()=>MoveLayer(1));
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("Show All"))Queue(()=>SetGroupVisibility(true));
            if(GUILayout.Button("Hide All"))Queue(()=>SetGroupVisibility(false));
            GUILayout.EndHorizontal();
        }
        void DrawGroupProperties()
        {
            GUILayout.Label(selectedIds.Count+" elements selected");
            DrawGroupAppearance();
            GUILayout.Space(6);GUILayout.Label("Button Interaction");
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("Enable"))Queue(()=>SetGroupButtonInteraction(true));
            if(GUILayout.Button("Disable"))Queue(()=>SetGroupButtonInteraction(false));
            GUILayout.EndHorizontal();
            GUILayout.Space(6);GUILayout.Label("Selected Buttons");
            DrawGroupPart("Text",0);DrawGroupPart("Fill",1);DrawGroupPart("Outline",2);
            DrawGroupColorOverrides();
            GUILayout.Label("Select one element for detailed properties.");
        }
        void DrawGroupArrangement()
        {
            GUILayout.Label("Arrange Selection");
            void Button(string label,ScreenLayoutOperation operation)
            {if(GUILayout.Button(label))Queue(()=>ApplyGroupLayout(operation));}
            GUILayout.BeginHorizontal();
            Button("Left",ScreenLayoutOperation.AlignLeft);Button("Center",ScreenLayoutOperation.AlignCenter);Button("Right",ScreenLayoutOperation.AlignRight);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            Button("Top",ScreenLayoutOperation.AlignTop);Button("Middle",ScreenLayoutOperation.AlignMiddle);Button("Bottom",ScreenLayoutOperation.AlignBottom);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            Button("Match Width",ScreenLayoutOperation.EqualWidth);Button("Match Height",ScreenLayoutOperation.EqualHeight);
            GUILayout.EndHorizontal();
            GUILayout.Label("Match largest selected size");
            bool wasEnabled=GUI.enabled;GUI.enabled=wasEnabled&&selectedIds.Count>=3;
            GUILayout.BeginHorizontal();
            Button("Space Horiz.",ScreenLayoutOperation.DistributeHorizontal);Button("Space Vert.",ScreenLayoutOperation.DistributeVertical);
            GUILayout.EndHorizontal();GUI.enabled=wasEnabled;
        }
        void DrawGroupPart(string label,int part)
        {
            int count=draft.Elements.FindAll(e=>selectedIds.Contains(e.Id)&&CanEditButtonPart(e,part)).Count;
            if(count==0)return;
            GUILayout.BeginHorizontal();
            GUILayout.Label(label+" ("+count+")",GUILayout.Width(80));
            if(GUILayout.Button("Enable"))Queue(()=>SetGroupButtonPart(part,true));
            if(GUILayout.Button("Disable"))Queue(()=>SetGroupButtonPart(part,false));
            GUILayout.EndHorizontal();
        }
        static float Slider(string label,float value,float min,float max)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label,GUILayout.Width(67));
            value=GUILayout.HorizontalSlider(Mathf.Clamp(value,min,max),min,max);
            GUILayout.Label(value.ToString(max<=1?"0.00":"0"),GUILayout.Width(43));
            GUILayout.EndHorizontal();
            return value;
        }
        static Color ColorSliders(Color c)
        {c.r=Slider("R",c.r,0,1);c.g=Slider("G",c.g,0,1);c.b=Slider("B",c.b,0,1);c.a=Slider("Alpha",c.a,0,1);return c;}
        static T Cycle<T>(string label,T value) where T:struct
        {
            var values=(T[])Enum.GetValues(typeof(T));int i=Mathf.Max(0,Array.IndexOf(values,value));
            GUILayout.BeginHorizontal();GUILayout.Label(label,GUILayout.Width(67));
            if(GUILayout.Button("‹",GUILayout.Width(28)))i=(i+values.Length-1)%values.Length;
            GUILayout.Label(typeof(T)==typeof(UIBakedText.TextPalette)?TextPresetLabel((UIBakedText.TextPalette)(object)values[i]):values[i].ToString());
            if(GUILayout.Button("›",GUILayout.Width(28)))i=(i+1)%values.Length;
            GUILayout.EndHorizontal();return values[i];
        }
        static string TextPresetLabel(UIBakedText.TextPalette preset)
        {
            switch(preset)
            {
                case UIBakedText.TextPalette.CoinGold:return "Bright Gold";
                case UIBakedText.TextPalette.VictoryGold:return "Radiant Gold";
                case UIBakedText.TextPalette.RoyalPurple:return "Deep Purple";
                case UIBakedText.TextPalette.DisabledGray:return "Muted Gray";
                default:return preset.ToString();
            }
        }
        Vector2 globalMouse;
        int gestureControlId;
        Rect PixelRect(Rect b)=>new Rect(canvasRect.x+b.x*canvasRect.width,canvasRect.y+b.y*canvasRect.height,b.width*canvasRect.width,b.height*canvasRect.height);
        Vector2 Normal(Vector2 p)=>new Vector2((p.x-canvasRect.x)/canvasRect.width,(p.y-canvasRect.y)/canvasRect.height);
        void HandleGestures(int controlId)
        {
            var evt=Event.current;globalMouse=evt.mousePosition;gestureControlId=controlId;
            if(preview)return;
            if(evt.type==EventType.KeyDown&&(evt.control||evt.command)&&GUIUtility.keyboardControl==0&&dragId==null&&dragContainerId==null&&pendingTool==null&&!marquee)
            {
                if(evt.keyCode==KeyCode.Z||evt.keyCode==KeyCode.Y)
                {bool backwards=evt.keyCode==KeyCode.Z&&!evt.shift;Queue(()=>UndoOrRedo(backwards));evt.Use();return;}
            }
            if(dragContainerId!=null)
            {
                if(evt.type==EventType.MouseDrag){MoveContainer(ScreenLayoutGeometry.DragRect(dragBounds,Normal(globalMouse)-dragStart,resizing,snap));evt.Use();}
                else if(evt.type==EventType.MouseUp&&evt.button==0)
                {if(dragMoved){Push(undo,dragBefore);redo.Clear();}CancelGesture();evt.Use();}
                else if(evt.type==EventType.KeyDown&&evt.keyCode==KeyCode.Escape)
                {MoveContainer(dragBounds);CancelGesture();evt.Use();}
                return;
            }
            if(pendingTool!=null)
            {
                if(evt.type==EventType.MouseDrag){toolMoved|=(globalMouse-toolStart).sqrMagnitude>9;evt.Use();}
                else if(evt.type==EventType.MouseUp&&evt.button==0)
                {
                    var tool=pendingTool;bool drop=canvasRect.Contains(globalMouse),click=!toolMoved;var pos=drop?Normal(globalMouse):new Vector2(.5f,.5f);
                    pendingTool=null;GUIUtility.hotControl=0;evt.Use();
                    if(drop||click)Queue(()=>AddPrototype(tool,pos,drop&&!click));
                }
                else if(evt.type==EventType.KeyDown&&evt.keyCode==KeyCode.Escape){pendingTool=null;GUIUtility.hotControl=0;evt.Use();}
                return;
            }
            if(marquee)
            {
                if(evt.type==EventType.MouseDrag){marqueeEnd=ClampedNormal(globalMouse);evt.Use();}
                else if(evt.type==EventType.MouseUp&&evt.button==0)
                {
                    marqueeEnd=ClampedNormal(globalMouse);
                    Rect box=MarqueeBounds();
                    if(!marqueeAdd)selectedIds.Clear();
                    if((PixelRect(box).size).sqrMagnitude>16)
                        foreach(var item in draft.Elements)
                        {
                            var b=item.Bounds;
                            if(!IsBackground(item)&&item.Visible&&b.xMin>=box.xMin-.0001f&&b.yMin>=box.yMin-.0001f&&b.xMax<=box.xMax+.0001f&&b.yMax<=box.yMax+.0001f)
                                selectedIds.Add(item.Id);
                        }
                    SyncEdit();CancelGesture();evt.Use();
                }
                else if(evt.type==EventType.KeyDown&&evt.keyCode==KeyCode.Escape){CancelGesture();evt.Use();}
                return;
            }
            if(evt.type==EventType.MouseDown&&evt.button==0&&canvasRect.Contains(globalMouse))
            {
                bool additive=Additive(evt);
                var current=Find(selectedId);
                Rect handle=current!=null?PixelRect(SelectedBounds()):new Rect();
                resizing=!SelectionLayoutManaged&&!boxSelect&&!additive&&current!=null&&(selectedIds.Count>1||current.Visible)&&new Rect(handle.xMax-16,handle.yMax-16,16,16).Contains(globalMouse);
                var hit=resizing?current:draft.Elements.FindLast(e=>!IsBackground(e)&&e.Visible&&PixelRect(e.Bounds).Contains(globalMouse));
                if(!resizing&&TryStartContainer(globalMouse,controlId,additive,hit!=null)){evt.Use();return;}
                containerSelected=false;GUIUtility.keyboardControl=0;
                if(boxSelect||hit==null)
                {
                    marquee=true;marqueeAdd=additive;marqueeStart=marqueeEnd=ClampedNormal(globalMouse);
                    gestureControl=controlId;GUIUtility.hotControl=controlId;
                }
                else if(additive)ToggleSelection(hit.Id);
                else
                {
                    if(!selectedIds.Contains(hit.Id))Select(hit.Id);
                    if(SelectionLayoutManaged){evt.Use();return;}
                    dragId=hit.Id;dragBounds=SelectedBounds();dragStart=Normal(globalMouse);
                    dragOriginals.Clear();
                    foreach(var item in draft.Elements)
                        if(selectedIds.Contains(item.Id))dragOriginals.Add(item.Id,item.Bounds);
                    dragBefore=draft.ToJson(false);dragMoved=false;gestureControl=controlId;GUIUtility.hotControl=controlId;
                }
                evt.Use();
            }
            else if(dragId!=null&&evt.type==EventType.MouseDrag)
            {
                var delta=Normal(globalMouse)-dragStart;
                if(resizing&&dragOriginals.Count>1)
                {
                    var originals=new List<Rect>(dragOriginals.Values).ToArray();
                    var resizeScale=ScreenLayoutGeometry.ResizeScale(originals,dragBounds,delta,snap);
                    foreach(var pair in dragOriginals)ApplyDragBounds(pair.Key,ScreenLayoutGeometry.ResizeMember(pair.Value,dragBounds,resizeScale));
                }
                else if(resizing)
                {
                    ApplyDragBounds(dragId,ScreenLayoutGeometry.DragRect(dragOriginals[dragId],delta,true,snap));
                }
                else
                {
                    delta=ScreenLayoutGeometry.DragDelta(dragBounds,delta,snap);
                    foreach(var pair in dragOriginals)
                    {
                        var b=pair.Value;b.position+=delta;ApplyDragBounds(pair.Key,b);
                    }
                }
                evt.Use();
            }
            else if(dragId!=null&&evt.type==EventType.MouseUp&&evt.button==0)
            {
                if(dragMoved){Push(undo,dragBefore);redo.Clear();}
                CancelGesture();evt.Use();
            }
            else if(dragId!=null&&evt.type==EventType.KeyDown&&evt.keyCode==KeyCode.Escape)
            {
                foreach(var pair in dragOriginals)ApplyDragBounds(pair.Key,pair.Value);
                SyncEdit();CancelGesture();evt.Use();
            }
        }
        bool Additive(Event evt)=>multiSelect||evt.control||evt.command||evt.shift;
        Vector2 ClampedNormal(Vector2 point)
        {
            var p=Normal(point);return new Vector2(Mathf.Clamp01(p.x),Mathf.Clamp01(p.y));
        }
        Rect MarqueeBounds()=>Rect.MinMaxRect(Mathf.Min(marqueeStart.x,marqueeEnd.x),Mathf.Min(marqueeStart.y,marqueeEnd.y),Mathf.Max(marqueeStart.x,marqueeEnd.x),Mathf.Max(marqueeStart.y,marqueeEnd.y));
        void DrawMarquee()
        {
            var r=PixelRect(MarqueeBounds());
            DrawRect(r,new Color(Line.r,Line.g,Line.b,.12f));
            DrawRect(new Rect(r.x,r.y,r.width,1),Line);
            DrawRect(new Rect(r.x,r.yMax-1,r.width,1),Line);
            DrawRect(new Rect(r.x,r.y,1,r.height),Line);
            DrawRect(new Rect(r.xMax-1,r.y,1,r.height),Line);
        }
        void ApplyDragBounds(string id,Rect b)
        {
            var item=Find(id);
            if(item==null||item.Bounds==b)return;
            instance.SetBounds(id,b);item.Bounds=b;dragMoved=true;
            if(edit!=null&&edit.Id==id)edit.Bounds=b;
        }
        void CancelGesture()
        {
            if((gestureControl!=0&&GUIUtility.hotControl==gestureControl)||pendingTool!=null)GUIUtility.hotControl=0;
            dragId=null;dragContainerId=null;dragBefore=null;gestureControl=0;pendingTool=null;dragMoved=false;toolMoved=false;
            dragOriginals.Clear();marquee=false;resizing=false;
        }
        void UpdateSelectionVisual()
        {
            if(!blocker)return;
            if(lastSelectionInk!=Line)
            {
                lastSelectionInk=Line;
                foreach(var visual in selectionVisuals)
                    if(visual)foreach(var edge in visual.GetComponentsInChildren<Image>(true))edge.color=Line;
                if(groupSelectionVisual)foreach(var edge in groupSelectionVisual.GetComponentsInChildren<Image>(true))edge.color=Line;
            }
            if(selectionVisuals.Count>0&&(!selectionVisuals[0]||selectionVisuals[0].parent!=blocker.transform))
            {selectionVisuals.Clear();selectionVisualBounds.Clear();}
            int used=0;
            foreach(var item in draft.Elements)
            {
                if(!selectedIds.Contains(item.Id))continue;
                if(used==selectionVisuals.Count){selectionVisuals.Add(CreateSelectionVisual());selectionVisualBounds.Add(new Rect(-1,-1,0,0));}
                var view=selectionVisuals[used];
                if(!view.gameObject.activeSelf)view.gameObject.SetActive(true);
                if(selectionVisualBounds[used]!=item.Bounds)
                {RuntimeScreenInstance.SetRect(view,item.Bounds);selectionVisualBounds[used]=item.Bounds;}
                used++;
                var grip=view.GetChild(4).gameObject;bool showGrip=selectedIds.Count==1&&item.Visible&&!IsContainerMember(item);
                if(grip.activeSelf!=showGrip)grip.SetActive(showGrip);
            }
            for(int i=used;i<selectionVisuals.Count;i++)
                if(selectionVisuals[i].gameObject.activeSelf)selectionVisuals[i].gameObject.SetActive(false);
            if(used>1)
            {
                if(!groupSelectionVisual||groupSelectionVisual.parent!=blocker.transform)
                {groupSelectionVisual=CreateSelectionVisual();groupSelectionVisual.name="Group Selection";lastGroupBounds=new Rect(-1,-1,0,0);}
                if(!groupSelectionVisual.gameObject.activeSelf)groupSelectionVisual.gameObject.SetActive(true);
                if(groupSelectionVisual.GetSiblingIndex()!=blocker.transform.childCount-1)groupSelectionVisual.SetAsLastSibling();
                groupSelectionVisual.GetChild(4).gameObject.SetActive(!SelectionLayoutManaged);
                var groupBounds=SelectedBounds();
                if(lastGroupBounds!=groupBounds){RuntimeScreenInstance.SetRect(groupSelectionVisual,groupBounds);lastGroupBounds=groupBounds;}
            }
            else if(groupSelectionVisual&&groupSelectionVisual.gameObject.activeSelf)groupSelectionVisual.gameObject.SetActive(false);
        }
        RectTransform CreateSelectionVisual()
        {
            var view=new GameObject("Selection",typeof(RectTransform)).GetComponent<RectTransform>();
            view.SetParent(blocker.transform,false);
            AddEdge(view,"Top",new Vector2(0,1),new Vector2(1,1),new Vector2(0,-2),Vector2.zero);
            AddEdge(view,"Bottom",new Vector2(0,0),new Vector2(1,0),Vector2.zero,new Vector2(0,2));
            AddEdge(view,"Left",new Vector2(0,0),new Vector2(0,1),Vector2.zero,new Vector2(2,0));
            AddEdge(view,"Right",new Vector2(1,0),new Vector2(1,1),new Vector2(-2,0),Vector2.zero);
            AddEdge(view,"Resize",new Vector2(1,0),new Vector2(1,0),new Vector2(-14,0),new Vector2(0,14));
            return view;
        }
        void AddEdge(RectTransform parent,string name,Vector2 min,Vector2 max,Vector2 offsetMin,Vector2 offsetMax)
        {
            var image=CreateImage(name,parent,Line);image.raycastTarget=false;
            var rt=image.rectTransform;rt.anchorMin=min;rt.anchorMax=max;rt.offsetMin=offsetMin;rt.offsetMax=offsetMax;
        }
    }
}
