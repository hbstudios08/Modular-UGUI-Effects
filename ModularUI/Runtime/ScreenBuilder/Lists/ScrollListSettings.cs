using System;
using UnityEngine;

namespace ModularUIEffects
{
    public enum ScrollListLayout { Vertical, Horizontal, Grid }
    [Serializable]
    public sealed class ScrollListSettings
    {
        public const int MaxItems=500;
        public bool Enabled,Clickable=true,ShowCapacity=true;
        public int Count=5,Capacity=20,Columns=2;
        public ScrollListLayout Layout;
        public float ItemHeight=96,ItemWidth=180,Spacing=8,Padding=8,FontSize=28;
        public bool UseItemPalette;
        public BakedPalette ItemPalette=BakedPalette.Amethyst;
        public ModularUIColorPalette CustomItemPalette;
        public Color ItemColor=new Color(.22f,.24f,.32f,1),TextColor=Color.white,CapacityColor=new Color(.35f,.72f,.55f,1);
        public string LabelPrefix="Item",Labels="",CountKey="",CapacityKey="",SelectedIndexKey="",SelectedLabelKey="";
        public ScrollListSettings Copy(){var copy=(ScrollListSettings)MemberwiseClone();copy.CustomItemPalette=CustomItemPalette?.Copy();return copy;}
        public void ItemColors(out Color top,out Color bottom,out Color text)
        {
            if(UseItemPalette)DesignerPaletteSelector.ButtonColors(ItemPalette,CustomItemPalette,out top,out bottom,out text);
            else {top=bottom=ItemColor;text=TextColor;}
        }
        public string Label(int index,string[] labels)
        {
            string text=labels!=null&&index<labels.Length&&!string.IsNullOrEmpty(labels[index])?labels[index]:(LabelPrefix??"Item")+" "+(index+1);
            return text.Length>1024?text.Substring(0,1024):text;
        }
        public string[] LabelLines()=>(Labels??"").Replace("\r","").Split('\n');
        public static bool Clicks(ScrollListSettings s)=>s!=null&&s.Enabled&&s.Clickable;
        static bool Range(float n,float low,float high)=>!float.IsNaN(n)&&!float.IsInfinity(n)&&n>=low&&n<=high;
        static bool ColorValid(Color c)=>Range(c.r,0,1)&&Range(c.g,0,1)&&Range(c.b,0,1)&&Range(c.a,0,1);
        public void Validate()
        {
            if(!Enabled)return;
            if(!Enum.IsDefined(typeof(BakedPalette),ItemPalette)||!DesignerPaletteSelector.Valid(CustomItemPalette)||!Enum.IsDefined(typeof(ScrollListLayout),Layout)||Count<0||Capacity<1||Capacity>MaxItems||Count>Capacity||Columns<1||Columns>12||
                !Range(ItemHeight,20,1000)||!Range(ItemWidth,20,1000)||!Range(Spacing,0,100)||!Range(Padding,0,100)||!Range(FontSize,8,100)||
                !ColorValid(ItemColor)||!ColorValid(TextColor)||!ColorValid(CapacityColor)||(LabelPrefix?.Length??0)>100||(Labels?.Length??0)>8192)
                throw new ArgumentException("Invalid Scroll View list settings.");
        }
        public void ValidateVariables(AppProjectSettings settings,string name)
        {
            Validate();if(!Enabled)return;
            Check(settings,CountKey,AppVariableType.Integer,name);
            Check(settings,CapacityKey,AppVariableType.Integer,name);
            if(!Clickable)return;
            Check(settings,SelectedIndexKey,AppVariableType.Integer,name);
            Check(settings,SelectedLabelKey,AppVariableType.String,name);
            if(!string.IsNullOrEmpty(SelectedIndexKey)&&(SelectedIndexKey==CountKey||SelectedIndexKey==CapacityKey))
                throw new ArgumentException("Selected index needs its own variable on "+name+".");
        }
        static void Check(AppProjectSettings settings,string key,AppVariableType type,string name)
        {
            if(string.IsNullOrEmpty(key))return;
            if(settings?.FindVariable(key)?.Type!=type)throw new ArgumentException("Scroll View variable "+key+" has the wrong type or is missing on "+name+".");
        }
    }
}
