using System;
using System.Collections.Generic;
using UnityEngine;

namespace ModularUIEffects
{
    public enum DesignerThemeMode { Dark, Light, UnityDefault }

    // Tool chrome only. Never applies a palette to a generated graphic or material.
    public static class DesignerTheme
    {
        const string Preference="ModularUI.DesignerTheme.Mode";
        static DesignerThemeMode? selected;
        public static event Action Changed;
        public static DesignerThemeMode Mode
        {
            get { if(!selected.HasValue)selected=(DesignerThemeMode)Mathf.Clamp(PlayerPrefs.GetInt(Preference,0),0,2);return selected.Value; }
            set { if(Mode==value)return;selected=value;PlayerPrefs.SetInt(Preference,(int)value);PlayerPrefs.Save();Changed?.Invoke(); }
        }
        public static readonly string[] Names={"Dark","Light","Unity Default"};
        static bool editorScope, nativeDark;
        static bool Light=>Mode==DesignerThemeMode.Light||(Mode==DesignerThemeMode.UnityDefault&&editorScope&&!nativeDark);
        public static Color Shell=>Light?new Color32(218,224,234,255):new Color32(32,33,36,255);
        // EditorGUI's native labels and object fields follow the Unity editor skin.
        public static Color Panel=>editorScope
            ? (nativeDark?new Color32(43,45,50,255):new Color32(226,228,233,255))
            : (Light?new Color32(242,244,248,255):new Color32(43,45,50,255));
        public static Color Accent=>Light?new Color32(62,91,146,255):new Color32(84,107,157,255);
        public static Color Line=>Light?new Color32(47,99,177,255):new Color32(117,177,255,255);
        static readonly Dictionary<Tuple<GUISkin,DesignerThemeMode,bool,bool>,GUISkin> skins=new Dictionary<Tuple<GUISkin,DesignerThemeMode,bool,bool>,GUISkin>();
        static readonly Dictionary<uint,Texture2D> textures=new Dictionary<uint,Texture2D>();
        static Texture2D Texture(Color32 c)
        {
            uint key=(uint)c.r|((uint)c.g<<8)|((uint)c.b<<16)|((uint)c.a<<24);
            if(textures.TryGetValue(key,out var existing)&&existing)return existing;
            var t=new Texture2D(1,1,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Point};
            t.SetPixel(0,0,c);t.Apply(false,true);textures[key]=t;return t;
        }
        static void State(GUIStyleState state,Color32 bg,Color text)
        {
            state.background=Texture(bg);state.textColor=text;
#if UNITY_EDITOR
            state.scaledBackgrounds=Array.Empty<Texture2D>();
#endif
        }
        static void Button(GUIStyle style,bool light)
        {
            Color ink=light?new Color32(32,38,51,255):new Color32(238,240,245,255);
            var normal=light?new Color32(219,225,235,255):new Color32(53,56,64,255);
            var hover=light?new Color32(196,208,229,255):new Color32(67,74,88,255);
            var active=(Color32)Accent;
            State(style.normal,normal,ink);State(style.hover,hover,ink);State(style.active,active,Color.white);
            State(style.focused,hover,ink);State(style.onNormal,active,Color.white);State(style.onHover,active,Color.white);
            State(style.onActive,active,Color.white);State(style.onFocused,active,Color.white);
            style.border=new RectOffset();style.padding=new RectOffset(6,6,4,4);
        }
        static GUISkin Skin(GUISkin source,bool editor)
        {
            var key=Tuple.Create(source,Mode,editor,nativeDark);
            if(skins.TryGetValue(key,out var cached)&&cached)return cached;
            var skin=UnityEngine.Object.Instantiate(source);skin.hideFlags=HideFlags.HideAndDontSave;
            bool light=Light;
            Button(skin.button,light);Button(skin.box,light);
            // Boxes are surfaces, not selected controls.
            State(skin.box.normal,(Color32)Panel,light?new Color32(34,40,52,255):new Color32(236,239,246,255));
            foreach(var style in skin.customStyles)
                if(style!=null&&!string.IsNullOrEmpty(style.name)&&(style.name.StartsWith("toolbarbutton",StringComparison.OrdinalIgnoreCase)||style.name.StartsWith("button",StringComparison.OrdinalIgnoreCase)))
                    Button(style,light);
            if(!editor)
            {
                Color ink=light?new Color32(34,40,52,255):new Color32(236,239,246,255);
                foreach(var style in new[]{skin.label,skin.toggle})
                    foreach(var state in new[]{style.normal,style.hover,style.active,style.focused,style.onNormal,style.onHover,style.onActive,style.onFocused})state.textColor=ink;
                var field=light?new Color32(255,255,255,255):new Color32(30,32,38,255);
                foreach(var s in new[]{skin.textField,skin.textArea})
                {State(s.normal,field,ink);State(s.hover,field,ink);State(s.active,field,ink);State(s.focused,field,ink);s.border=new RectOffset();}
            }
            skins[key]=skin;return skin;
        }
        public sealed class Scope:IDisposable
        {
            readonly GUISkin original;
            readonly bool priorEditor,priorDark;
            public Scope(bool editor=false,bool dark=true)
            {
                original=GUI.skin;priorEditor=editorScope;priorDark=nativeDark;editorScope=editor;nativeDark=dark;
                if(Mode!=DesignerThemeMode.UnityDefault)GUI.skin=Skin(original,editor);
            }
            public void Dispose(){GUI.skin=original;editorScope=priorEditor;nativeDark=priorDark;}
        }
        public static void Paint(Rect rect,Color color)
        {
            if(Event.current.type!=EventType.Repaint||rect.width<=0||rect.height<=0)return;
            var old=GUI.color;GUI.color=color;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=old;
        }
        public static bool PrimaryButton(Rect rect,string label)
        {
            if(Mode==DesignerThemeMode.UnityDefault)return GUI.Button(rect,label);
            var skin=GUI.skin;
            if(!primaryStyles.TryGetValue(skin,out var style))
            {
                style=new GUIStyle(skin.button){fontStyle=FontStyle.Bold};
                State(style.normal,(Color32)Accent,Color.white);
                State(style.hover,(Color32)Line,Color.white);
                State(style.active,(Color32)Accent,Color.white);
                primaryStyles[skin]=style;
            }
            return GUI.Button(rect,label,style);
        }
        // Fixed-width rail with readable captions: no dependency on project icon or font assets.
        public static readonly string[] Sections={"Screens","Controls","Layout","Shared","Settings","Look","Data"};
        // Small built-in monochrome icons, independent of Google icon assets and installed fonts.
        static readonly string[][] IconBits={
            new[]{"01111110","01000010","01111110","01000010","01111110","01000010","01111110","00000000"},
            new[]{"00011000","00011000","00011000","11111111","11111111","00011000","00011000","00011000"},
            new[]{"11101111","10101001","11101001","00001001","11101001","10101001","11101111","00000000"},
            new[]{"00100000","01100000","11111110","01100000","00000110","01111111","00000110","00000100"},
            new[]{"00011000","01011010","00111100","11100111","11100111","00111100","01011010","00011000"},
            new[]{"00011000","00111100","01111110","11111111","11111111","01111110","00111100","00011000"},
            new[]{"01111110","10000001","01111110","10000001","01111110","10000001","10000001","01111110"}
        };
        static readonly Texture2D[] icons=new Texture2D[7];
        static readonly Dictionary<GUISkin,GUIStyle> primaryStyles=new Dictionary<GUISkin,GUIStyle>();
        static readonly Dictionary<GUISkin,GUIStyle> railLabels=new Dictionary<GUISkin,GUIStyle>();
        static Texture2D Icon(int index)
        {
            if(icons[index])return icons[index];
            var t=new Texture2D(8,8,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Point};
            for(int y=0;y<8;y++)for(int x=0;x<8;x++)t.SetPixel(x,7-y,IconBits[index][y][x]=='1'?Color.white:Color.clear);
            t.Apply(false,true);return icons[index]=t;
        }
        public const float RailWidth=66;
        public static int Rail(Rect rect,int current)
        {
            Paint(rect,Panel);
            // Callers switch to a compact section selector when height is too short.
            float h=Mathf.Clamp((rect.height-8)/Sections.Length,24,48);
            for(int i=0;i<Sections.Length;i++)
            {
                var r=new Rect(rect.x+3,rect.y+4+i*h,rect.width-6,h-3);
                if(r.yMax>rect.yMax)break;
                bool active=i==current;
                if(h<40)
                {
                    if(GUI.Toggle(r,active,new GUIContent(Sections[i],Sections[i]),GUI.skin.button))current=i;
                    continue;
                }
                if(GUI.Toggle(r,active,new GUIContent("",Sections[i]),GUI.skin.button))current=i;
                if(Event.current.type!=EventType.Repaint)continue;
                var skin=GUI.skin;
                if(!railLabels.TryGetValue(skin,out var label))
                    railLabels[skin]=label=new GUIStyle(skin.label){alignment=TextAnchor.MiddleCenter,fontSize=10,clipping=TextClipping.Clip};
                Color ink=active&&Mode!=DesignerThemeMode.UnityDefault?Color.white:
                    (Mode==DesignerThemeMode.UnityDefault?skin.button.normal.textColor:(Color)(Light?new Color32(32,38,51,255):new Color32(238,240,245,255)));
                var originalColor=GUI.color;
                GUI.color=ink;
                GUI.DrawTexture(new Rect(r.center.x-8,r.y+5,16,16),Icon(i));
                GUI.color=originalColor;
                label.normal.textColor=ink;
                // GUIStyle.Draw is repaint-only, so this caption never intercepts pointer input.
                label.Draw(new Rect(r.x,r.y+23,r.width,16),new GUIContent(Sections[i]),false,false,false,false);
            }
            return current;
        }
        public static void ThemeSelector()
        {
            GUILayout.Label("Designer Theme");
            int next=GUILayout.SelectionGrid((int)Mode,Names,1);
            if(next!=(int)Mode)Mode=(DesignerThemeMode)next;
        }
        public static void Release()
        {
            foreach(var s in skins.Values)Destroy(s);
            foreach(var t in textures.Values)Destroy(t);
            foreach(var icon in icons)Destroy(icon);Array.Clear(icons,0,icons.Length);
            skins.Clear();textures.Clear();primaryStyles.Clear();railLabels.Clear();
        }
        static void Destroy(UnityEngine.Object obj)
        {if(!obj)return;if(Application.isPlaying)UnityEngine.Object.Destroy(obj);else UnityEngine.Object.DestroyImmediate(obj);}
    }
}
