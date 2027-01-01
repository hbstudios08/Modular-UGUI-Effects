using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ModularUIEffects
{
    // Bakes all starter prototypes through the existing editor factory, never at runtime.
    internal static class ScreenRuntimeToolbox
    {
        internal static ModularUIScreenDefinition Create(GameObject parent,BakedPalette palette,bool projectPalette,MaterialSymbolStyle iconStyle,bool filledIcons,string folder=null,ModularUIColorPalette custom=null)
        {
            var layout=new ScreenLayout{Name="Runtime Starter Toolbox",Size=new Vector2(1920,1080),IsScreen=true};
            layout.Add(ScreenElementKind.Background,"Background","Background","",new Rect(0,0,1,1));
            var items=new List<(ScreenElementKind kind,string name,string text,ScreenShape shape,string icon)>
            {
                (ScreenElementKind.Button,"Button","Button",ScreenShape.RoundedRectangle,""),
                (ScreenElementKind.Button,"Pill Button","Button",ScreenShape.Pill,""),
                (ScreenElementKind.Button,"Rectangle Button","Button",ScreenShape.Rectangle,""),
                (ScreenElementKind.Panel,"Panel","",ScreenShape.RoundedRectangle,""),
                (ScreenElementKind.Label,"Label","Label",ScreenShape.Default,""),
                (ScreenElementKind.Title,"Title","Title",ScreenShape.Default,""),
                (ScreenElementKind.Image,"Image","",ScreenShape.Rectangle,""),
                (ScreenElementKind.Input,"Input","Enter text",ScreenShape.RoundedRectangle,""),
                (ScreenElementKind.Password,"Password","Password",ScreenShape.RoundedRectangle,""),
                (ScreenElementKind.Toggle,"Toggle","Toggle",ScreenShape.Default,""),
                (ScreenElementKind.Slider,"Slider","",ScreenShape.Default,""),
                (ScreenElementKind.Dropdown,"Dropdown","Option 1",ScreenShape.RoundedRectangle,""),
                (ScreenElementKind.ProgressBar,"Progress Bar","",ScreenShape.Default,""),
                (ScreenElementKind.ScrollView,"Scroll View","",ScreenShape.Default,""),
                (ScreenElementKind.Button,"Home Icon","",ScreenShape.Circle,"home"),
                (ScreenElementKind.Button,"Settings Icon","",ScreenShape.RoundedRectangle,"settings"),
                (ScreenElementKind.Button,"Back Icon","",ScreenShape.Circle,"arrow_back"),
                (ScreenElementKind.Button,"Close Icon","",ScreenShape.RoundedRectangle,"close"),
                (ScreenElementKind.Button,"Play Icon","",ScreenShape.Circle,"play_arrow"),
                (ScreenElementKind.Button,"Profile Icon","",ScreenShape.RoundedRectangle,"person")
            };
            var area=new Rect(.03f,.03f,.94f,.94f);
            for(int i=0;i<items.Count;i++)
            {
                var item=items[i];var bounds=ScreenLayout.Cell(area,i,4,5,.025f);
                layout.Add(item.kind,"Content",item.name,item.text,bounds);
                var element=layout.Elements[layout.Elements.Count-1];element.Shape=item.shape;
                element.IconEnabled=!string.IsNullOrEmpty(item.icon);
                if(element.IconEnabled)
                {element.ForceIcon=true;element.Icon=item.icon;element.IconPosition=MaterialSymbolPosition.IconOnly;element.IconScale=.7f;element.IconBackgroundOverride=true;}
            }
            ScreenAppearance.AssignNewPalettes(layout,palette,projectPalette,custom);
            var root=ModularUICreateMenu.GenerateScreen(layout,parent,palette,projectPalette,false,UIAnimationPreset.Fade,true,iconStyle,filledIcons);
            if(!root)return null;
            // Keep only the exported catalog; generated scene controls are temporary.
            var definition=ScreenRuntimeExport.Export(root,layout,true,folder);
            Undo.DestroyObjectImmediate(root);
            Selection.activeObject=definition;EditorGUIUtility.PingObject(definition);
            return definition;
        }
    }
}
