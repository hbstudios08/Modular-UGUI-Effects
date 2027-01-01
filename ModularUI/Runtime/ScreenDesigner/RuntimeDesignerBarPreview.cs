using System;
using UnityEngine;

namespace ModularUIEffects
{
    public sealed partial class ModularUIRuntimeDesigner
    {
        RuntimeScreenInstance designerBarPreview;
        RuntimeScreenLayout designerBarSource;
        RectTransform designerContentRoot;
        Rect lastDesignerContent,lastDesignerBarRect;
        // The full viewport stays the same; gestures address only the editable content area.
        Rect RefreshDesignerBar()
        {
            var full=new Rect(0,0,1,1);
            if(!AppMode||appProject==null||preview||instance==null)
            {
                ClearDesignerBar();return full;
            }
            var screen=appProject.Find(activeAppScreenId);
            bool show=appProject.ShowsNavigationBar(screen);
            var content=appProject.Settings.ContentRect(show);
            if(designerContentRoot!=instance.Root||lastDesignerContent!=content)
            {
                RuntimeScreenInstance.SetRect(instance.Root,content);
                designerContentRoot=instance.Root;lastDesignerContent=content;
            }
            if(!show){ClearDesignerBar();return content;}
            var bar=appProject.FindNavigationBar();var barRect=appProject.Settings.BarRect();
            if(designerBarSource!=bar.Layout)
            {
                ClearDesignerBar();
                designerBarSource=bar.Layout;
                try
                {
                    designerBarPreview=RuntimeScreenInstance.Build(AppDefinition.FindDefinition(bar.DefinitionId),previewFrame,bar.Layout,true,true,true);
                    var group=designerBarPreview.Root.gameObject.AddComponent<CanvasGroup>();
                    group.blocksRaycasts=false;group.interactable=false;
                    RuntimeScreenInstance.SetRect(designerBarPreview.Root,barRect);lastDesignerBarRect=barRect;
                }
                catch(Exception ex){designerBarPreview?.Dispose();designerBarPreview=null;status="Navigation bar preview: "+ex.Message;}
            }
            else if(designerBarPreview!=null&&lastDesignerBarRect!=barRect)
            {
                RuntimeScreenInstance.SetRect(designerBarPreview.Root,barRect);lastDesignerBarRect=barRect;
            }
            return content;
        }
        void ClearDesignerBar()
        {
            designerBarPreview?.Dispose();designerBarPreview=null;designerBarSource=null;
        }
    }
}
