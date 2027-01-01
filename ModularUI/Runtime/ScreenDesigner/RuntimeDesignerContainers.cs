using System;
using UnityEngine;

namespace ModularUIEffects
{
    public sealed partial class ModularUIRuntimeDesigner
    {
        enum LayoutPreview { Design, Landscape, Portrait }
        LayoutPreview layoutPreview;
        ScreenContainerMode newContainerMode=ScreenContainerMode.Horizontal;
        string activeContainerId;
        ScreenContainer containerEdit;
        bool previewPortrait;
        bool containerSelected;
        string dragContainerId;
        bool dragContainerPortrait;
        Vector2 PreviewSize()
        {
            var s=Definition.DesignSize;
            if(AppMode&&appProject!=null)
            {
                var screen=appProject.Find(preview&&appPreview?appPreview.CurrentScreenId:activeAppScreenId);
                if(screen!=null&&screen.Role==AppScreenRole.NavigationBar)
                {
                    var startup=appProject.Find(appProject.StartupScreenId);
                    var def=startup!=null?AppDefinition.FindDefinition(startup.DefinitionId):null;
                    if(def)s=def.DesignSize;
                    return new Vector2(s.x,Mathf.Max(1,s.y*(appProject.Settings?.BarHeight??.12f)));
                }
                if(preview&&appPreview&&screen!=null)
                {var d=AppDefinition.FindDefinition(screen.DefinitionId);if(d)s=d.DesignSize;}
            }
            float a=Mathf.Max(s.x,s.y),b=Mathf.Min(s.x,s.y);
            return layoutPreview==LayoutPreview.Landscape?new Vector2(a,b):layoutPreview==LayoutPreview.Portrait?new Vector2(b,a):s;
        }
        bool SelectionLayoutManaged=>draft.Elements.Exists(e=>selectedIds.Contains(e.Id)&&!string.IsNullOrEmpty(e.ContainerId));
        bool IsContainerMember(RuntimeScreenElement e)=>e!=null&&!string.IsNullOrEmpty(e.ContainerId);
        bool CanGroup(RuntimeScreenElement e)=>Prototype(e.TemplateId)?.Kind!=ScreenElementKind.Background;
        void RefreshLayoutPreview()
        {
            var size=PreviewSize();bool portrait=size.y>size.x;
            if(portrait==previewPortrait)return;
            previewPortrait=portrait;ScreenContainerLayout.Reflow(draft,portrait);
            if(IsContainerMember(edit))edit.Bounds=Find(edit.Id).Bounds;
        }
        void CreateContainer(bool group)
        {
            var next=Clone(draft);
            if(next.Containers.Count>=ScreenContainerLayout.MaxContainers)return;
            var members=next.Elements.FindAll(e=>selectedIds.Contains(e.Id)&&CanGroup(e));
            if(group&&members.Count==0)return;
            var c=new ScreenContainer{Id=Guid.NewGuid().ToString("N"),Name=newContainerMode+" Layout",Mode=newContainerMode};
            if(group)c.Bounds=ScreenContainerLayout.Clamp(ScreenLayoutGeometry.Bounds(members.ConvertAll(e=>e.Bounds).ToArray()));
            next.Containers.Add(c);
            if(group)foreach(var e in members)Attach(e,c);
            Commit(next);activeContainerId=c.Id;containerEdit=null;selectedIds.Clear();selectedId=null;SyncEdit();containerSelected=true;status="Created "+c.Name;
        }
        void Attach(RuntimeScreenElement e,ScreenContainer c)
        {
            if(e.ContainerId==c.Id)return;
            e.ContainerLocalBounds=ScreenContainerLayout.Relative(c.BoundsFor(previewPortrait),e.Bounds);e.ContainerId=c.Id;
        }
        void EditContainer(string action)
        {
            var next=Clone(draft);var current=next.Containers.Find(c=>c.Id==activeContainerId);
            if(current==null)return;
            if(action=="apply")
            {
                var changed=containerEdit.Copy();
                if(changed.Mode!=current.Mode&&changed.Name==current.Name&&current.Name==current.Mode+" Layout")changed.Name=changed.Mode+" Layout";
                if(changed.Mode==ScreenContainerMode.Free&&current.Mode!=ScreenContainerMode.Free)
                    foreach(var e in next.Elements.FindAll(e=>e.ContainerId==current.Id))e.ContainerLocalBounds=ScreenContainerLayout.Relative(current.BoundsFor(previewPortrait),e.Bounds);
                next.Containers[next.Containers.IndexOf(current)]=changed;
            }
            else if(action=="add"){foreach(var e in next.Elements.FindAll(e=>selectedIds.Contains(e.Id)&&CanGroup(e)))Attach(e,current);}
            else if(action=="ungroup"){foreach(var e in next.Elements.FindAll(e=>selectedIds.Contains(e.Id)))e.ContainerId=null;}
            else if(action=="remove"){foreach(var e in next.Elements.FindAll(e=>e.ContainerId==current.Id))e.ContainerId=null;next.Containers.Remove(current);containerSelected=false;}
            else if(action=="select")
            {
                containerSelected=false;selectedIds.Clear();foreach(var e in next.Elements.FindAll(e=>e.ContainerId==current.Id))selectedIds.Add(e.Id);
                SyncEdit();return;
            }
            Commit(next);status="Layout updated.";
        }
        void DrawContainerTools()
        {
            GUILayout.Space(6);GUILayout.Label("Layout Containers");
            newContainerMode=Cycle("Layout type",newContainerMode);
            if(GUILayout.Button("Create Empty Container"))Queue(()=>CreateContainer(false));
            if(GUILayout.Button("Group Selection into Layout"))Queue(()=>CreateContainer(true));
            layoutPreview=Cycle("Preview orientation",layoutPreview);
        }
        Rect LayoutRect(Rect b)
        {
            b.x=Slider("X",b.x,0,1);b.y=Slider("Y",b.y,0,1);
            b.width=Slider("Width",b.width,.02f,1);b.height=Slider("Height",b.height,.02f,1);
            return ScreenContainerLayout.Clamp(b);
        }
        void DrawContainerProperties()
        {
            if(draft.Containers==null||draft.Containers.Count==0)return;
            var list=draft.Containers;int index=list.FindIndex(c=>c.Id==activeContainerId);if(index<0)index=0;
            GUILayout.Label("Layout Containers");GUILayout.BeginHorizontal();
            if(GUILayout.Button("‹",GUILayout.Width(30))){index=(index+list.Count-1)%list.Count;selectedIds.Clear();selectedId=null;SyncEdit();containerSelected=true;}
            GUILayout.Label(list[index].Name);
            if(GUILayout.Button("›",GUILayout.Width(30))){index=(index+1)%list.Count;selectedIds.Clear();selectedId=null;SyncEdit();containerSelected=true;}
            GUILayout.EndHorizontal();
            var c=list[index];activeContainerId=c.Id;
            if(containerEdit==null||containerEdit.Id!=c.Id)containerEdit=c.Copy();
            var d=containerEdit;
            d.Name=GUILayout.TextField(d.Name??"",256);d.Mode=Cycle("Mode",d.Mode);d.Bounds=LayoutRect(d.Bounds);
            d.Responsive=GUILayout.Toggle(d.Responsive,"Responsive");
            if(d.Responsive)
            {
                d.OverridePortraitBounds=GUILayout.Toggle(d.OverridePortraitBounds,"Custom portrait bounds");
                if(d.OverridePortraitBounds){GUILayout.Label("Portrait position and size");d.PortraitBounds=LayoutRect(d.PortraitBounds);}
            }
            if(d.Mode!=ScreenContainerMode.Free)
            {
                d.Padding.x=Slider("Left padding",d.Padding.x,0,.25f);d.Padding.y=Slider("Top padding",d.Padding.y,0,.25f);
                d.Padding.z=Slider("Right padding",d.Padding.z,0,.25f);d.Padding.w=Slider("Bottom padding",d.Padding.w,0,.25f);
                d.Spacing=Slider("Spacing",d.Spacing,0,.2f);
                if(d.Mode==ScreenContainerMode.Horizontal&&d.Responsive)d.StackInPortrait=GUILayout.Toggle(d.StackInPortrait,"Stack in portrait");
                if(d.Mode==ScreenContainerMode.Grid)
                {
                    d.Columns=Mathf.RoundToInt(Slider("Columns",d.Columns,1,32));
                    if(d.Responsive)d.PortraitColumns=Mathf.RoundToInt(Slider("Portrait columns",d.PortraitColumns,1,32));
                }
            }
            if(GUILayout.Button("Apply Layout Changes"))Queue(()=>EditContainer("apply"));
            GUILayout.Label(draft.Elements.FindAll(e=>e.ContainerId==c.Id).Count+" controls");
            if(GUILayout.Button("Select Container")){selectedIds.Clear();selectedId=null;SyncEdit();containerSelected=true;}
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("Add Selected"))Queue(()=>EditContainer("add"));
            if(GUILayout.Button("Select Members"))Queue(()=>EditContainer("select"));
            GUILayout.EndHorizontal();GUILayout.BeginHorizontal();
            if(GUILayout.Button("Ungroup Selected"))Queue(()=>EditContainer("ungroup"));
            if(GUILayout.Button("Remove Container"))Queue(()=>EditContainer("remove"));
            GUILayout.EndHorizontal();GUILayout.Space(8);
        }
        void DrawContainerMember()
        {
            var c=draft.Containers.Find(v=>v.Id==edit.ContainerId);
            if(c==null)return;
            GUILayout.Label("Layout: "+c.Name);
            if(c.Mode==ScreenContainerMode.Free)
            {GUILayout.Label("Local position and size");edit.ContainerLocalBounds=LayoutRect(edit.ContainerLocalBounds);}
            else GUILayout.Label("Automatic position and size");
        }
        bool TryStartContainer(Vector2 point,int controlId,bool additive,bool childHit)
        {
            if(additive||boxSelect||draft.Containers==null)return false;
            var current=containerSelected?draft.Containers.Find(c=>c.Id==activeContainerId):null;
            bool scale=current!=null&&ScreenLayoutGeometry.ContainerHandle(PixelRect(current.BoundsFor(previewPortrait))).Contains(point);
            var hit=scale?current:draft.Containers.FindLast(c=>
            {
                var rect=PixelRect(c.BoundsFor(previewPortrait));
                return ScreenLayoutGeometry.ContainerBorder(rect,point)||(!childHit&&rect.Contains(point));
            });
            if(hit==null)return false;
            selectedIds.Clear();selectedId=null;SyncEdit();activeContainerId=hit.Id;containerSelected=true;containerEdit=null;
            dragContainerId=hit.Id;dragContainerPortrait=previewPortrait;dragBounds=hit.BoundsFor(dragContainerPortrait);dragStart=Normal(point);
            dragBefore=draft.ToJson(false);dragMoved=false;resizing=scale;gestureControl=controlId;GUIUtility.hotControl=controlId;GUIUtility.keyboardControl=0;
            return true;
        }
        void MoveContainer(Rect bounds)
        {
            var c=draft.Containers.Find(v=>v.Id==dragContainerId);
            if(c==null||c.BoundsFor(dragContainerPortrait)==bounds)return;
            instance.SetContainerBounds(c.Id,bounds,dragContainerPortrait);
            c.SetBoundsFor(dragContainerPortrait,bounds);ScreenContainerLayout.Reflow(draft,previewPortrait);
            dragMoved=bounds!=dragBounds;containerEdit=null;
        }
        void DrawContainerOutlines()
        {
            if(preview||draft.Containers==null)return;
            foreach(var c in draft.Containers)
            {
                var r=PixelRect(c.BoundsFor(previewPortrait));bool active=containerSelected&&c.Id==activeContainerId;var col=new Color(.25f,.85f,.60f,active?1:.65f);
                DrawRect(new Rect(r.x,r.y,r.width,1),col);DrawRect(new Rect(r.x,r.yMax-1,r.width,1),col);
                DrawRect(new Rect(r.x,r.y,1,r.height),col);DrawRect(new Rect(r.xMax-1,r.y,1,r.height),col);
                var grip=ScreenLayoutGeometry.ContainerGrip(r);
                DrawRect(grip,new Color(.08f,.18f,.13f,active ? .92f : .6f));
                if(Event.current.type==EventType.Repaint)GUI.Label(grip,c.Name);
                if(active)DrawRect(ScreenLayoutGeometry.ContainerHandle(r),col);
            }
        }
    }
}
