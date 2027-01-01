using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    internal sealed partial class ScreenDesignerCanvas
    {
        string containerId;
        ScreenContainerMode createMode=ScreenContainerMode.Horizontal;
        bool showContainers=true;
        bool containerSelected;
        internal bool ContainerSelected=>containerSelected;
        ScreenContainer draggingContainer;
        bool draggingPortrait;
        int orientationPreview;
        internal Vector2 PreviewSize(ScreenLayout layout)
        {
            var size=layout.Size;
            if(!layout.IsScreen||orientationPreview==0)return size;
            float a=Mathf.Max(size.x,size.y),b=Mathf.Min(size.x,size.y);
            return orientationPreview==1?new Vector2(a,b):new Vector2(b,a);
        }
        ScreenContainer FindContainer(ScreenLayout layout,string id)=>string.IsNullOrEmpty(id)?null:layout.Containers?.Find(c=>c.Id==id);
        internal ScreenContainer ContainerFor(ScreenElement e)=>activeLayout==null?null:FindContainer(activeLayout,e.ContainerId);
        internal bool SelectionLayoutManaged=>selection.Any(e=>ContainerFor(e)!=null);
        internal Rect ContainerBounds(ScreenLayout layout,ScreenContainer c)=>c.BoundsFor(PreviewSize(layout).y>PreviewSize(layout).x);
        internal void ReflowContainers(ScreenLayout layout)
        {
            if(layout==null||layout.Containers==null)return;
            foreach(var container in layout.Containers)
            {
                var members=layout.Elements.FindAll(e=>e.ContainerId==container.Id);
                for(int i=0;i<members.Count;i++)
                {
                    var child=members[i];
                    var local=container.Mode==ScreenContainerMode.Free?child.ContainerLocalBounds:ScreenContainerLayout.Slot(container,i,members.Count,PreviewSize(layout).y>PreviewSize(layout).x);
                    child.Bounds=ScreenContainerLayout.Absolute(ContainerBounds(layout,container),local);
                }
            }
        }
        void AttachToContainer(ScreenLayout layout,ScreenElement item,ScreenContainer target)
        {
            if(item.Kind==ScreenElementKind.Background||item.ContainerId==target.Id)return;
            item.ContainerId=target.Id;item.ContainerLocalBounds=ScreenContainerLayout.Relative(ContainerBounds(layout,target),item.Bounds);
            containerId=target.Id;
        }
        internal void AttachDropped(ScreenLayout layout,ScreenElement item,Vector2 point)
        {
            var container=layout.Containers?.FindLast(c=>ContainerBounds(layout,c).Contains(point));
            if(container!=null){AttachToContainer(layout,item,container);ReflowContainers(layout);}
        }
        void CreateContainer(ScreenLayout layout,bool selected)
        {
            if(layout.Containers==null)layout.Containers=new System.Collections.Generic.List<ScreenContainer>();
            if(layout.Containers.Count>=ScreenContainerLayout.MaxContainers)return;
            var targets=layout.Elements.FindAll(e=>selection.Contains(e)&&e.Kind!=ScreenElementKind.Background);
            if(selected&&targets.Count==0)return;
            RecordChange("Create Layout Container");
            var data=new ScreenContainer{Id=Guid.NewGuid().ToString("N"),Mode=createMode,Name=createMode+" Layout"};
            if(selected)data.Bounds=ScreenContainerLayout.Clamp(ScreenLayoutGeometry.Bounds(targets.ConvertAll(x=>x.Bounds).ToArray()));
            layout.Containers.Add(data);containerId=data.Id;showContainers=true;
            if(selected)foreach(var member in targets)AttachToContainer(layout,member,data);
            selection.Clear();containerSelected=true;ReflowContainers(layout);
        }
        internal void DrawContainerTools(ScreenLayout layout,Action repaint)
        {
            EditorGUILayout.Space(6);EditorGUILayout.LabelField("Layout Containers",EditorStyles.boldLabel);
            createMode=(ScreenContainerMode)ModularUIEffects.DesignerDropdown.EnumPopup("Layout Type",createMode);
            if(layout.IsScreen)
            {
                int next=ModularUIEffects.DesignerDropdown.Popup("Preview Orientation",orientationPreview,new[]{"Design","Landscape","Portrait"});
                if(next!=orientationPreview){orientationPreview=next;ReflowContainers(layout);repaint?.Invoke();}
            }
            using(new EditorGUI.DisabledScope((layout.Containers?.Count??0)>=ScreenContainerLayout.MaxContainers))
            {
                if(GUILayout.Button("Create Empty Container")){CreateContainer(layout,false);repaint?.Invoke();}
                using(new EditorGUI.DisabledScope(!selection.Any(e=>e.Kind!=ScreenElementKind.Background)))
                    if(GUILayout.Button("Group Selection into Layout")){CreateContainer(layout,true);repaint?.Invoke();}
            }
        }
        internal void DrawContainerProperties(ScreenLayout layout,Action repaint)
        {
            if(layout.Containers==null||layout.Containers.Count==0)return;
            showContainers=EditorGUILayout.Foldout(showContainers,"Layout Containers",true);if(!showContainers)return;
            int chosen=layout.Containers.FindIndex(c=>c.Id==containerId);
            if(chosen<0)chosen=0;
            int picked=ModularUIEffects.DesignerDropdown.Popup("Container",chosen,layout.Containers.Select(c=>c.Name).ToArray());
            if(picked!=chosen){selection.Clear();containerSelected=true;repaint?.Invoke();}
            chosen=picked;
            var current=layout.Containers[chosen];containerId=current.Id;
            var next=current.Copy();
            EditorGUI.BeginChangeCheck();
            next.Name=EditorGUILayout.TextField("Name",next.Name);
            next.Mode=(ScreenContainerMode)ModularUIEffects.DesignerDropdown.EnumPopup("Mode",next.Mode);
            var rect=next.Bounds;rect.position=EditorGUILayout.Vector2Field("Position (X, Y)",rect.position);
            rect.size=EditorGUILayout.Vector2Field("Size (W, H)",rect.size);next.Bounds=ScreenContainerLayout.Clamp(rect);
            next.Responsive=EditorGUILayout.Toggle("Responsive",next.Responsive);
            if(next.Responsive)
            {
                next.OverridePortraitBounds=EditorGUILayout.Toggle("Custom Portrait Bounds",next.OverridePortraitBounds);
                if(next.OverridePortraitBounds)
                {
                    rect=next.PortraitBounds;rect.position=EditorGUILayout.Vector2Field("Portrait Position",rect.position);
                    rect.size=EditorGUILayout.Vector2Field("Portrait Size",rect.size);next.PortraitBounds=ScreenContainerLayout.Clamp(rect);
                }
            }
            if(next.Mode!=ScreenContainerMode.Free)
            {
                next.Padding.x=EditorGUILayout.Slider("Left Padding",next.Padding.x,0,.25f);
                next.Padding.y=EditorGUILayout.Slider("Top Padding",next.Padding.y,0,.25f);
                next.Padding.z=EditorGUILayout.Slider("Right Padding",next.Padding.z,0,.25f);
                next.Padding.w=EditorGUILayout.Slider("Bottom Padding",next.Padding.w,0,.25f);
                next.Spacing=EditorGUILayout.Slider("Spacing",next.Spacing,0,.2f);
                if(next.Mode==ScreenContainerMode.Grid)
                {
                    next.Columns=EditorGUILayout.IntSlider("Columns",next.Columns,1,32);
                    if(next.Responsive)next.PortraitColumns=EditorGUILayout.IntSlider("Portrait Columns",next.PortraitColumns,1,32);
                }
                if(next.Mode==ScreenContainerMode.Horizontal&&next.Responsive)next.StackInPortrait=EditorGUILayout.Toggle("Stack in Portrait",next.StackInPortrait);
            }
            if(EditorGUI.EndChangeCheck())
            {
                RecordChange("Edit Layout Container");
                if(next.Mode!=current.Mode&&next.Name==current.Name&&current.Name==current.Mode+" Layout")next.Name=next.Mode+" Layout";
                if(next.Mode==ScreenContainerMode.Free&&current.Mode!=ScreenContainerMode.Free)
                    foreach(var member in layout.Elements.Where(e=>e.ContainerId==current.Id))member.ContainerLocalBounds=ScreenContainerLayout.Relative(ContainerBounds(layout,current),member.Bounds);
                layout.Containers[chosen]=next;current=next;ReflowContainers(layout);repaint?.Invoke();
            }
            EditorGUILayout.LabelField(layout.Elements.Count(e=>e.ContainerId==current.Id)+" controls");
            if(GUILayout.Button("Select Container")){selection.Clear();containerSelected=true;repaint?.Invoke();}
            EditorGUILayout.BeginHorizontal();
            using(new EditorGUI.DisabledScope(!selection.Any(e=>e.Kind!=ScreenElementKind.Background&&e.ContainerId!=current.Id)))
                if(GUILayout.Button("Add Selected"))
                {RecordChange("Add Controls to Layout");foreach(var e in selection)AttachToContainer(layout,e,current);ReflowContainers(layout);repaint?.Invoke();}
            if(GUILayout.Button("Select Members"))
            {Select(null);foreach(var e in layout.Elements.Where(e=>e.ContainerId==current.Id))selection.Add(e);repaint?.Invoke();}
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            using(new EditorGUI.DisabledScope(!selection.Any(e=>!string.IsNullOrEmpty(e.ContainerId))))
                if(GUILayout.Button("Ungroup Selected"))
                {RecordChange("Ungroup Controls");foreach(var e in selection)e.ContainerId=null;ReflowContainers(layout);repaint?.Invoke();}
            if(GUILayout.Button("Remove Container"))
            {RecordChange("Remove Layout Container");foreach(var e in layout.Elements.Where(e=>e.ContainerId==current.Id))e.ContainerId=null;layout.Containers.Remove(current);containerId=null;containerSelected=false;repaint?.Invoke();}
            EditorGUILayout.EndHorizontal();
        }
        bool TryStartContainer(ScreenLayout layout,Rect frame,Vector2 point,int id,bool additive,bool childHit)
        {
            if(additive||BoxSelect||layout.Containers==null)return false;
            var current=containerSelected?FindContainer(layout,containerId):null;
            bool scale=current!=null&&ScreenLayoutGeometry.ContainerHandle(PixelRect(frame,ContainerBounds(layout,current))).Contains(point);
            var hit=scale?current:layout.Containers.FindLast(c=>
            {
                var rect=PixelRect(frame,ContainerBounds(layout,c));
                return ScreenLayoutGeometry.ContainerBorder(rect,point)||(!childHit&&rect.Contains(point));
            });
            if(hit==null)return false;
            selection.Clear();containerId=hit.Id;containerSelected=true;showContainers=true;
            draggingContainer=hit;draggingPortrait=PreviewSize(layout).y>PreviewSize(layout).x;
            startBounds=hit.BoundsFor(draggingPortrait);startMouse=Normalize(frame,point);resizing=scale;
            dragOriginals.Clear();dragControl=id;GUIUtility.hotControl=id;
            LayoutStatus=null;return true;
        }
        void MoveContainer(ScreenLayout layout,Vector2 delta)
        {
            draggingContainer.SetBoundsFor(draggingPortrait,ScreenLayoutGeometry.DragRect(startBounds,delta,resizing,Snap));
            ReflowContainers(layout);
        }
        void FinishContainer(ScreenLayout layout,bool cancel)
        {
            if(draggingContainer==null)return;
            var final=draggingContainer.BoundsFor(draggingPortrait);
            draggingContainer.SetBoundsFor(draggingPortrait,startBounds);ReflowContainers(layout);
            if(!cancel&&final!=startBounds)
            {
                recordUndo?.Invoke(resizing?"Resize Layout Container":"Move Layout Container");
                draggingContainer.SetBoundsFor(draggingPortrait,final);ReflowContainers(layout);
            }
            draggingContainer=null;
        }
        internal void DrawContainerMember(ScreenElement element,Action repaint)
        {
            var container=ContainerFor(element);
            if(container==null)return;
            EditorGUILayout.LabelField("Layout: "+container.Name,EditorStyles.boldLabel);
            if(container.Mode==ScreenContainerMode.Free)
            {
                var bounds=element.ContainerLocalBounds;
                bounds.position=EditorGUILayout.Vector2Field("Local Position",bounds.position);
                bounds.size=EditorGUILayout.Vector2Field("Local Size",bounds.size);
                bounds=ScreenContainerLayout.Clamp(bounds);
                if(bounds!=element.ContainerLocalBounds){RecordChange("Move Layout Child");element.ContainerLocalBounds=bounds;ReflowContainers(activeLayout);repaint?.Invoke();}
            }
            else EditorGUILayout.HelpBox("Position and size are controlled by the layout. Reorder or ungroup to move manually.",MessageType.None);
        }
    }
}
