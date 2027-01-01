using System;
using UnityEngine;

namespace ModularUIEffects
{
    public sealed partial class ModularUIRuntimeDesigner
    {
        enum NewButtonShape { Default, RoundedRectangle, Pill, Rectangle }
        enum NewIconMode { Inherit, Hidden, SelectBakedIcon }
        bool newPaletteOverride,newStyleOverride,newAnimationOverride,newAnimationEnabled;
        BakedPalette newPalette=BakedPalette.Amethyst;
        ModularUIColorPalette newCustomPalette;
        BakedAppearanceStyle newStyle=BakedAppearanceStyle.VerticalGradient;
        NewButtonShape newButtonShape;
        NewIconMode newIconMode;
        string newIconTemplate;
        UIAnimationPreset newAnimation=UIAnimationPreset.Fade;

        RuntimeScreenPrototype ToolbarPrototype(ScreenElementKind kind)
        {
            string name=ScreenDesignerControls.Label(kind);
            if(kind==ScreenElementKind.Button)
            {
                if(newButtonShape==NewButtonShape.Pill)name="Pill Button";
                else if(newButtonShape==NewButtonShape.Rectangle)name="Rectangle Button";
            }
            RuntimeScreenPrototype best=null;
            int score=-1;
            foreach(var p in Definition.Prototypes)
            {
                if(p==null||!p.Prefab||p.Kind!=kind)continue;
                if(kind==ScreenElementKind.Button&&string.IsNullOrEmpty(p.DefaultText)&&RuntimeScreenInstance.IconSource(p.Prefab))continue;
                bool exact=string.Equals(p.Prefab.name,name,StringComparison.OrdinalIgnoreCase);
                bool starter=p.Id!=null&&p.Id.StartsWith("starter_",StringComparison.Ordinal);
                int priority=(exact?4:0)+(starter?2:0)+(p.Prefab.name==ScreenDesignerControls.Label(kind)?1:0);
                if(priority>score){best=p;score=priority;}
            }
            return best;
        }
        void DrawControlToolbar()
        {
            GUILayout.Label("Controls");
            GUILayout.Label("Tap to add or drag onto canvas.");
            var tools=ScreenDesignerControls.Toolbar;
            bool missing=false;
            for(int i=0;i<tools.Count;i+=2)
            {
                GUILayout.BeginHorizontal();
                for(int j=i;j<Mathf.Min(i+2,tools.Count);j++)
                {
                    var kind=tools[j];
                    var prototype=ToolbarPrototype(kind);
                    bool enabled=GUI.enabled;
                    GUI.enabled=enabled&&prototype!=null;
                    missing|=prototype==null;
                    DrawTool(prototype,ScreenDesignerControls.Label(kind));
                    GUI.enabled=enabled;
                }
                if(i+1==tools.Count)GUILayout.FlexibleSpace();
                GUILayout.EndHorizontal();
            }
            if(missing)GUILayout.Label("Disabled tools need a baked prototype. Export an app or Runtime Starter Toolbox in Unity.");
        }
        void DrawNewControlDefaults()
        {
            GUILayout.Label("New Controls Appearance");
            GUILayout.Label("Changes apply only to new controls.");
            newPaletteOverride=GUILayout.Toggle(newPaletteOverride,"Override default palette");
            if(newPaletteOverride)DesignerPaletteSelector.Runtime("Palette",ref newPalette,ref newCustomPalette);
            newButtonShape=Cycle("Button shape",newButtonShape);
            if(newButtonShape!=NewButtonShape.Default)
            {
                var chosen=ToolbarPrototype(ScreenElementKind.Button);
                string expected=newButtonShape==NewButtonShape.Pill?"Pill Button":newButtonShape==NewButtonShape.Rectangle?"Rectangle Button":"Button";
                if(chosen==null||!string.Equals(chosen.Prefab.name,expected,StringComparison.OrdinalIgnoreCase))
                    GUILayout.Label("Shape not in this catalog; using available button.");
            }
            newStyleOverride=GUILayout.Toggle(newStyleOverride,"Override default style");
            if(newStyleOverride)newStyle=Cycle("Style",newStyle);
            newIconMode=Cycle("Icons",newIconMode);
            if(newIconMode==NewIconMode.SelectBakedIcon)
            {
                var icons=Definition.Prototypes.FindAll(p=>p!=null&&RuntimeScreenInstance.IconSource(p.Prefab));
                if(icons.Count==0)GUILayout.Label("No baked icons in this catalog.");
                else
                {
                    int index=Mathf.Max(0,icons.FindIndex(p=>p.Id==newIconTemplate));
                    GUILayout.BeginHorizontal();
                    if(GUILayout.Button("‹",GUILayout.Width(30)))index=(index+icons.Count-1)%icons.Count;
                    GUILayout.Label(icons[index].Prefab.name);
                    if(GUILayout.Button("›",GUILayout.Width(30)))index=(index+1)%icons.Count;
                    GUILayout.EndHorizontal();
                    newIconTemplate=icons[index].Id;
                }
            }
            newAnimationOverride=GUILayout.Toggle(newAnimationOverride,"Override entrance animation");
            if(newAnimationOverride)
            {
                newAnimationEnabled=GUILayout.Toggle(newAnimationEnabled,"Enable animation");
                if(newAnimationEnabled)newAnimation=Cycle("Animation",newAnimation);
            }
        }
        void ApplyNewControlDefaults(RuntimeScreenElement item,RuntimeScreenPrototype tool)
        {
            string text=tool.Kind==ScreenElementKind.Button?"Button":tool.Kind==ScreenElementKind.Label?"Text":
                tool.Kind==ScreenElementKind.Input?"Enter text":tool.Kind==ScreenElementKind.Toggle?"Toggle":
                tool.Kind==ScreenElementKind.Dropdown?"Option 1":null;
            if(text!=null){item.Text=text;item.OverrideText=true;}
            if(newPaletteOverride){item.OverridePalette=true;item.Palette=newPalette;item.CustomPalette=newCustomPalette?.Copy();}
            if(newStyleOverride&&newStyle!=BakedAppearanceStyle.Custom){item.OverrideStyle=true;item.Style=newStyle;}
            if(tool.Kind==ScreenElementKind.Button)
            {
                if(newIconMode==NewIconMode.Hidden){item.OverrideIcon=true;item.IconEnabled=false;}
                else if(newIconMode==NewIconMode.SelectBakedIcon)
                {
                    var icon=Definition.Prototypes.Find(p=>p!=null&&p.Id==newIconTemplate&&RuntimeScreenInstance.IconSource(p.Prefab));
                    if(icon!=null)
                    {
                        item.OverrideIcon=true;item.IconEnabled=true;item.IconTemplateId=icon.Id;
                        item.IconPosition=RuntimeIconPosition.Left;item.IconScale=.55f;
                        item.OverrideButtonTextVisibility=true;item.ButtonTextEnabled=true;
                    }
                }
            }
            if(newAnimationOverride){item.OverrideAnimation=true;item.AnimationEnabled=newAnimationEnabled;item.AnimationPreset=newAnimation;}
        }
    }
}
