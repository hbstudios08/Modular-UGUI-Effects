using System;
using System.Collections.Generic;
using UnityEngine;

namespace ModularUIEffects
{
    public static class ScrollListAuthoringGUI
    {
        public static void Draw(ScrollListSettings s,AppProjectSettings project,Func<string,int,string[],int> select,Func<string,Color,Color> color=null,Action openGenerator=null)
        {
            s.Enabled=GUILayout.Toggle(s.Enabled,"Enable Scroll List");
            if(!s.Enabled)return;
            s.Layout=(ScrollListLayout)select("Layout",(int)s.Layout,new[]{"Vertical","Horizontal","Grid"});
            s.Capacity=Whole("Total Capacity",s.Capacity,1,ScrollListSettings.MaxItems);
            s.Count=Whole("Total Items",s.Count,0,s.Capacity);
            s.ShowCapacity=GUILayout.Toggle(s.ShowCapacity,"Show Capacity Bar");
            s.Clickable=GUILayout.Toggle(s.Clickable,"Clickable Items");
            if(s.Layout==ScrollListLayout.Grid)s.Columns=Whole("Columns",s.Columns,1,12);
            s.ItemHeight=Whole("Item Height",(int)s.ItemHeight,20,1000);
            if(s.Layout==ScrollListLayout.Horizontal)s.ItemWidth=Whole("Item Width",(int)s.ItemWidth,20,1000);
            s.Spacing=Whole("Spacing",(int)s.Spacing,0,100);s.Padding=Whole("Padding",(int)s.Padding,0,100);
            s.FontSize=Whole("Font Size",(int)s.FontSize,8,100);
            GUILayout.Label("Default Label Prefix");s.LabelPrefix=GUILayout.TextField(s.LabelPrefix??"",100);
            GUILayout.Label("Custom Labels (one per line)");s.Labels=GUILayout.TextArea(s.Labels??"",8192,GUILayout.MinHeight(52));
            Func<string,Color,Color> field=color??RGBA;
            s.UseItemPalette=GUILayout.Toggle(s.UseItemPalette,"Use Item Palette");
            if(s.UseItemPalette)DesignerPaletteSelector.Draw("Item Palette",ref s.ItemPalette,ref s.CustomItemPalette,select,field,openGenerator);
            else {s.ItemColor=field("Item Color",s.ItemColor);s.TextColor=field("Text Color",s.TextColor);}
            s.CapacityColor=field("Capacity Bar Color",s.CapacityColor);
            if(project==null){GUILayout.Label("App Project mode enables variable binding.");return;}
            s.CountKey=Key("Items Variable",s.CountKey,AppVariableType.Integer,project,select);
            s.CapacityKey=Key("Capacity Variable",s.CapacityKey,AppVariableType.Integer,project,select);
            if(s.Clickable)
            {
                s.SelectedIndexKey=Key("Selected Index (zero-based)",s.SelectedIndexKey,AppVariableType.Integer,project,select);
                s.SelectedLabelKey=Key("Selected Label",s.SelectedLabelKey,AppVariableType.String,project,select);
            }
        }
        static int Whole(string label,int value,int min,int max)
        {
            GUILayout.Label(label+": "+value);
            GUILayout.BeginHorizontal();
            if(GUILayout.Button("−",GUILayout.Width(28)))value--;
            value=Mathf.RoundToInt(GUILayout.HorizontalSlider(Mathf.Clamp(value,min,max),min,max));
            if(GUILayout.Button("+",GUILayout.Width(28)))value++;
            string entered=GUILayout.TextField(value.ToString(),4,GUILayout.Width(54));
            if(int.TryParse(entered,out int number))value=number;
            GUILayout.EndHorizontal();return Mathf.Clamp(value,min,max);
        }
        static Color RGBA(string label,Color c)
        {
            GUILayout.Label(label);
            GUILayout.Label("R / G / B / A");
            c.r=GUILayout.HorizontalSlider(c.r,0,1);c.g=GUILayout.HorizontalSlider(c.g,0,1);c.b=GUILayout.HorizontalSlider(c.b,0,1);c.a=GUILayout.HorizontalSlider(c.a,0,1);return c;
        }
        static string Key(string label,string key,AppVariableType type,AppProjectSettings project,Func<string,int,string[],int> select)
        {
            var keys=new List<string>{""};var labels=new List<string>{"Manual / None"};
            if(project.State!=null)foreach(var v in project.State)if(v!=null&&v.Type==type){keys.Add(v.Key);labels.Add(v.Key);}
            int index=keys.IndexOf(key??"");if(index<0){index=keys.Count;keys.Add(key);labels.Add("Missing: "+key);}
            return keys[select(label,index,labels.ToArray())];
        }
    }
}
