using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ModularUIEffects
{
    public sealed partial class ModularUIRuntimeDesigner
    {
        int selectedChildImage;
        sealed class ChildSource
        {
            public int Index=-1;
            public string TemplateId;
            public Sprite Sprite;
        }
        List<ChildSource> ChildSources()
        {
            var sources=new List<ChildSource>();
            if(Definition.ChildSprites!=null)
                for(int i=0;i<Definition.ChildSprites.Count;i++)
                    if(Definition.ChildSprites[i])sources.Add(new ChildSource{Index=i,Sprite=Definition.ChildSprites[i]});
            foreach(var proto in Definition.Prototypes)
            {
                if(proto==null)continue;
                var icon=RuntimeScreenInstance.IconSource(proto.Prefab);
                if(icon)sources.Add(new ChildSource{TemplateId=proto.Id,Sprite=icon.sprite});
            }
            return sources;
        }
        static void SetChildSource(RuntimeChildImage child,ChildSource source)
        {child.SpriteIndex=source.Index;child.SourcePrototypeId=source.TemplateId;}
        bool InitChildOverride(RuntimeScreenPrototype prototype,List<ChildSource> sources)
        {
            if(edit.OverrideChildImages)return true;
            var entries=new List<RuntimeChildImage>();var owner=prototype.Prefab.GetComponent<ModularUIComposite>();
            if(owner&&owner.ChildImages!=null)
                foreach(var image in owner.ChildImages)
                {
                    if(!image||!image.gameObject.activeSelf||image.transform.parent!=prototype.Prefab.transform)continue;
                    var source=sources.Find(x=>x.Sprite==image.sprite);
                    if(source==null){status="An inherited child sprite is missing from the toolbox. Re-export the definition.";return false;}
                    var child=new RuntimeChildImage{Bounds=ModularUIComposite.ChildBounds(image),Tint=image.color};
                    SetChildSource(child,source);entries.Add(child);
                }
            edit.ChildImages=entries;edit.OverrideChildImages=true;return true;
        }
        void SetGroupButtonInteraction(bool enabled)
        {
            var next=Clone(draft);bool changed=false;
            foreach(var item in next.Elements)
            {
                if(!selectedIds.Contains(item.Id))continue;
                var prototype=Prototype(item.TemplateId);
                if(prototype==null||!ModularUIComposite.Supports(prototype.Kind))continue;
                bool current=item.OverrideButtonInteraction?item.ButtonInteractionEnabled:ModularUIComposite.ButtonEnabled(prototype.Prefab);
                if(current==enabled)continue;
                item.OverrideButtonInteraction=true;item.ButtonInteractionEnabled=enabled;if(AppMode&&!enabled)item.Navigation=new AppNavigation();changed=true;
            }
            if(changed){Commit(next);status="Button interaction updated.";}
        }
        void DrawButtonInteraction(RuntimeScreenPrototype prototype)
        {
            bool button=edit.OverrideButtonInteraction?edit.ButtonInteractionEnabled:ModularUIComposite.ButtonEnabled(prototype.Prefab);
            bool nextButton=GUILayout.Toggle(button,"Enable Button");
            if(nextButton!=button){edit.OverrideButtonInteraction=true;edit.ButtonInteractionEnabled=nextButton;}
            if(edit.OverrideButtonInteraction&&GUILayout.Button("Use inherited button interaction"))edit.OverrideButtonInteraction=false;
        }
        void DrawChildImages(RuntimeScreenPrototype prototype)
        {
            GUILayout.Space(6);GUILayout.Label("Child Images / Icons");
            var sources=ChildSources();
            if(!edit.OverrideChildImages)
            {
                var owner=prototype.Prefab.GetComponent<ModularUIComposite>();
                int inherited=owner&&owner.ChildImages!=null?owner.ChildImages.FindAll(x=>x&&x.gameObject.activeSelf).Count:0;
                GUILayout.Label(inherited+" inherited child images");
                bool before=GUI.enabled;GUI.enabled=before&&sources.Count>0;
                if(GUILayout.Button("Customize Child Images"))InitChildOverride(prototype,sources);
                GUI.enabled=before&&sources.Count>0&&inherited<ModularUIComposite.MaxChildImages;
                if(GUILayout.Button("Add Child Image")&&InitChildOverride(prototype,sources))
                {
                    var addedChild=new RuntimeChildImage();SetChildSource(addedChild,sources[0]);edit.ChildImages.Add(addedChild);selectedChildImage=edit.ChildImages.Count-1;
                }
                GUI.enabled=before;
                if(sources.Count==0)GUILayout.Label("No baked child sprites in this toolbox.");
                return;
            }
            if(GUILayout.Button("Use inherited child images")){edit.OverrideChildImages=false;return;}
            if(edit.ChildImages==null)edit.ChildImages=new List<RuntimeChildImage>();
            var entries=edit.ChildImages;
            bool previous=GUI.enabled;GUI.enabled=previous&&sources.Count>0&&entries.Count<ModularUIComposite.MaxChildImages;
            if(GUILayout.Button("Add Child Image"))
            {
                var child=new RuntimeChildImage();SetChildSource(child,sources[0]);entries.Add(child);selectedChildImage=entries.Count-1;
            }
            GUI.enabled=previous;
            if(entries.Count==0)return;
            selectedChildImage=Mathf.Clamp(selectedChildImage,0,entries.Count-1);
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("‹",GUILayout.Width(30)))selectedChildImage=(selectedChildImage+entries.Count-1)%entries.Count;
            GUILayout.Label("Child "+(selectedChildImage+1)+" / "+entries.Count);
            if(GUILayout.Button("›",GUILayout.Width(30)))selectedChildImage=(selectedChildImage+1)%entries.Count;
            GUILayout.EndHorizontal();
            if(GUILayout.Button("Remove Selected Child")){entries.RemoveAt(selectedChildImage);selectedChildImage=Mathf.Max(0,selectedChildImage-1);return;}
            var item=entries[selectedChildImage];
            if(sources.Count>0)
            {
                int index=sources.FindIndex(x=>x.Index==item.SpriteIndex&&(x.Index>=0||x.TemplateId==item.SourcePrototypeId));
                if(index<0)index=sources.FindIndex(x=>x.TemplateId==item.SourcePrototypeId&&x.TemplateId!=null);
                // Keep inherited references unchanged until the user chooses a different source.
                GUILayout.BeginHorizontal();
                if(GUILayout.Button("‹",GUILayout.Width(30))){index=(Mathf.Max(0,index)+sources.Count-1)%sources.Count;SetChildSource(item,sources[index]);}
                GUILayout.Label(index>=0?sources[index].Sprite.name:"Select a baked sprite");
                if(GUILayout.Button("›",GUILayout.Width(30))){index=(index+1)%sources.Count;SetChildSource(item,sources[index]);}
                GUILayout.EndHorizontal();
            }
            var bounds=item.Bounds;
            bounds.x=Slider("Child X",bounds.x,0,1);bounds.y=Slider("Child Y",bounds.y,0,1);
            bounds.width=Slider("Width",bounds.width,.02f,1);bounds.height=Slider("Height",bounds.height,.02f,1);
            item.Bounds=Clamp(bounds);
            var previousPalette=item.Palette;var previousCustom=item.CustomPalette;
            DesignerPaletteSelector.Runtime("Child Palette",ref item.Palette,ref item.CustomPalette,false);
            if(previousPalette!=item.Palette||previousCustom!=item.CustomPalette)item.Tint=DesignerPaletteSelector.Accent(item.Palette,item.CustomPalette);
            GUILayout.Label("Child Tint");item.Tint=ColorSliders(item.Tint);
        }
    }
}
