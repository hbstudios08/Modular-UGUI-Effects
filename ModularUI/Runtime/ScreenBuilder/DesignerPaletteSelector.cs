using System;
using System.Collections.Generic;
using UnityEngine;

namespace ModularUIEffects
{
    // Serialized snapshots are independent of the Resources catalog after selection.
    public static class DesignerPaletteSelector
    {
        static readonly BakedPalette[] builtins=(BakedPalette[])Enum.GetValues(typeof(BakedPalette));
        static readonly System.Random rng=new System.Random();
        static TextAsset[] assets;
        public static void RefreshCatalog()=>assets=null;
        public static void Draw(string label,ref BakedPalette palette,ref ModularUIColorPalette custom,Func<string,int,string[],int> select,Func<string,Color,Color> color,Action openGenerator=null,bool editColors=true)
        {
            if(assets==null)assets=ModularUIColorPalette.Assets();
            var choices=new List<string>();
            foreach(var p in builtins)choices.Add(p==BakedPalette.Custom?"Custom/Manual Colors":p==BakedPalette.MetallicBlack?"Metallic Black":p==BakedPalette.LiquidGlass?"Liquid Glass":p==BakedPalette.FrostedGlass?"Frosted Glass":p.ToString());
            foreach(var asset in assets)choices.Add("Custom/"+asset.name);
            int generatorIndex=choices.Count;
            choices.Add(openGenerator!=null?"Custom/Open Palette Generator":"Custom/Generate Palette");
            int current=Mathf.Max(0,Array.IndexOf(builtins,palette));
            if(palette==BakedPalette.Custom&&custom!=null)
            {
                string customName=custom.name;
                int named=Array.FindIndex(assets,a=>a&&a.name==customName);
                if(named>=0)current=builtins.Length+named;
            }
            int next=openGenerator!=null?select(label,current,choices.ToArray()):RuntimePaletteMenu(label,current,choices.ToArray());
            if(next==generatorIndex)
            {
                if(openGenerator!=null)openGenerator();
                else
                {
                    var data=custom?.Copy()??new ModularUIColorPalette();
                    data.name="Custom";data.SetColors(ModularUIColorPalette.Generate(ModularPaletteHarmony.Analogous,data.Colors(),new bool[4],rng));
                    palette=BakedPalette.Custom;custom=data;GUI.changed=true;
                }
            }
            else if(next!=current&&next>=0&&next<generatorIndex)
            {
                GUI.changed=true;
                if(next<builtins.Length)
                {
                    palette=builtins[next];
                    custom=palette==BakedPalette.Custom?new ModularUIColorPalette():null;
                    if(custom!=null)custom.name="Custom";
                }
                else
                {
                    var data=ModularUIColorPalette.Load(assets[next-builtins.Length].name);
                    if(data!=null&&Valid(data)){palette=BakedPalette.Custom;custom=data;}
                }
            }
            if(palette!=BakedPalette.Custom||!editColors)return;
            if(custom==null){custom=new ModularUIColorPalette();custom.name="Custom";}
            var p0=custom;
            var b=color("Background",p0.background);
            var s=color("Surface",p0.surface);
            var p1=color("Primary",p0.primary);
            var a=color("Accent",p0.accent);
            var style=(ModularPaletteStyle)select("Palette finish",(int)p0.style,Enum.GetNames(typeof(ModularPaletteStyle)));
            if(b!=p0.background||s!=p0.surface||p1!=p0.primary||a!=p0.accent||style!=p0.style)
            {custom=p0.Copy();custom.name="Custom";custom.background=b;custom.surface=s;custom.primary=p1;custom.accent=a;custom.style=style;}
        }
        // Runtime IMGUI has no Editor popup. Expand a two-level palette menu
        // instead of cycling through an action that generates colors on selection.
        public sealed class PaletteMenuState { public bool Open; public bool CustomOpen; }
        static int RuntimePaletteMenu(string label,int index,string[] options)
        {
            int id=GUIUtility.GetControlID(label.GetHashCode(),FocusType.Passive);
            var state=(PaletteMenuState)GUIUtility.GetStateObject(typeof(PaletteMenuState),id);
            bool open=state.Open, customOpen=state.CustomOpen;
            GUILayout.Label(label);
            if(GUILayout.Button(options[index].Replace("/", " / ")+" ▾"))
            {state.Open=!open;state.CustomOpen=false;}
            if(!open)return index;
            int next=index;
            if(customOpen)
            {
                if(GUILayout.Button("‹ Custom"))state.CustomOpen=false;
                for(int i=0;i<options.Length;i++)
                    if(options[i].StartsWith("Custom/",StringComparison.Ordinal)&&GUILayout.Button(options[i].Substring(7)))
                    {next=i;state.Open=false;state.CustomOpen=false;}
            }
            else
            {
                for(int i=0;i<options.Length;i++)
                    if(!options[i].StartsWith("Custom/",StringComparison.Ordinal)&&GUILayout.Button(options[i]))
                    {next=i;state.Open=false;}
                if(GUILayout.Button("Custom ›"))state.CustomOpen=true;
            }
            return next;
        }
        public static int Cycle(string label,int index,string[] options)
        {
            GUILayout.Label(label);GUILayout.BeginHorizontal();
            if(GUILayout.Button("‹",GUILayout.Width(28)))index=(index+options.Length-1)%options.Length;
            GUILayout.Label(options[index]);
            if(GUILayout.Button("›",GUILayout.Width(28)))index=(index+1)%options.Length;
            GUILayout.EndHorizontal();return index;
        }
        public static Color RuntimeColor(string label,Color c)
        {
            GUILayout.Label(label+" (R / G / B / A)");
            c.r=GUILayout.HorizontalSlider(c.r,0,1);c.g=GUILayout.HorizontalSlider(c.g,0,1);c.b=GUILayout.HorizontalSlider(c.b,0,1);c.a=GUILayout.HorizontalSlider(c.a,0,1);return c;
        }
        public static void Runtime(string label,ref BakedPalette palette,ref ModularUIColorPalette custom,bool editColors=true)
            =>Draw(label,ref palette,ref custom,Cycle,RuntimeColor,null,editColors);
        public static bool Valid(ModularUIColorPalette p)
        {
            if(p==null)return true;
            if((p.name?.Length??0)>128||!Enum.IsDefined(typeof(ModularPaletteStyle),p.style))return false;
            foreach(var c in p.Colors())if(!Unit(c.r)||!Unit(c.g)||!Unit(c.b)||!Unit(c.a))return false;
            return true;
        }
        static bool Unit(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v)&&v>=0&&v<=1;
        public static Color Accent(BakedPalette palette,ModularUIColorPalette custom)
        {
            if(palette==BakedPalette.Custom)return custom?.accent??Color.white;
            BakedGradient.ApplyPalette(palette,new BakedGradient(),new BakedGradient(),out var top,out var edge);return top;
        }
        public static void ButtonColors(BakedPalette palette,ModularUIColorPalette custom,out Color top,out Color bottom,out Color text)
        {
            if(palette==BakedPalette.Custom&&custom!=null)
            {
                var role=custom.Build(ModularPaletteRole.Button);top=role.fill;bottom=role.fillGradient.mode==BakedGradientMode.Solid?top:role.fillGradient.bottom;text=custom.TextColor(ModularPaletteRole.Button);return;
            }
            var gradient=new BakedGradient();BakedGradient.ApplyPalette(palette,gradient,new BakedGradient(),out top,out _);bottom=gradient.bottom;
            text=palette==BakedPalette.Gold||palette==BakedPalette.Yellow||palette==BakedPalette.Silver||palette==BakedPalette.Bronze||palette==BakedPalette.LiquidGlass||palette==BakedPalette.FrostedGlass?new Color(.12f,.12f,.15f):Color.white;
        }
    }
}
