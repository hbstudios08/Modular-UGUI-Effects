using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

namespace ModularUIEffects
{
    internal enum ScreenTemplate { MainMenu, Settings, Login, Profile, Shop, Leaderboard }
    internal enum ScreenSection { Header, NavigationBar, ListItem, SettingsRow, RewardGrid, FormFields }
    [Serializable]
    internal sealed class ScreenElement
    {
        public ScreenElementKind Kind;
        public string Group, Name, Text;
        public string ReferenceId;
        public UIReferenceSettings Reference;
        public AppNavigation Navigation=new AppNavigation();
        public ScrollListSettings ScrollList;
        public List<AppDataBinding> DataBindings=new List<AppDataBinding>();
        public string ContainerId;
        public Rect ContainerLocalBounds=new Rect(0,0,1,1);
        public Rect Bounds;
        public ScreenShape Shape;
        public ScreenFinish Finish;
        // A new draft snapshots the default; bound controls remain unchanged unless explicitly recolored.
        public bool PaletteAssigned,UseProjectPalette;
        public BakedPalette Palette;
        public ModularUIColorPalette CustomPalette,IconCustomPalette;
        // Explicit icon buttons are native Button elements, independent of the default icon toggle.
        public bool IconEnabled=true,ForceIcon,OverrideIconVariant;
        // Explicit background override is opt-in for older drafts.
        public bool IconBackgroundOverride,IconFill=true,IconOutline=true;
        public bool OverrideButtonTextVisibility,ButtonTextEnabled=true;
        public bool OverrideButtonInteraction,ButtonInteractionEnabled;
        public List<ScreenChildImage> ChildImages=new List<ScreenChildImage>();
        public string Icon="";
        public MaterialSymbolPosition IconPosition=MaterialSymbolPosition.Left;
        public float IconScale=.64f;
        public Vector2 IconOffset;
        public BakedPalette IconPreset;
        public bool CustomIconColor;
        public Color IconColor=Color.white;
        public bool CustomFont,CustomTextSize,CustomTextColor,TextAutoSize=true;
        public TMP_FontAsset TextFont,EditOriginalFont;
        public ScreenElementEffects Effects=new ScreenElementEffects();
        public float TextSize=30;
        public Color TextColor=Color.white;
        // Custom means no preset override; CustomTextColor selects a direct tint instead.
        public UIBakedText.TextPalette TextPreset;
        public float EditDefaultTextSize=30;
        public bool EditDefaultTextAutoSize=true;
        public bool CustomFill,CustomBottom,CustomBorder;
        public Color Fill=Color.white,Bottom=Color.white,Border=Color.white;
        public bool EditTypographyAllowed,EditUsesBakedText;
        // Editor draft identity, never a runtime component or scene marker.
        public string EditId;
        public bool EditStyleAllowed=true,EditIconAllowed=true,EditTextAllowed=true,EditChildImagesAllowed=true;
        public MaterialSymbolStyle EditIconStyle=MaterialSymbolStyle.Rounded;
        public bool EditIconFilled;
        public Color EditPreviewFill=Color.white,EditPreviewBottom=Color.white,EditPreviewBorder=Color.white,EditPreviewText=Color.white;
        public ScreenElement Snapshot()
        {
            var copy=(ScreenElement)MemberwiseClone();
            copy.Navigation=Navigation?.Copy()??new AppNavigation();
            copy.Reference=Reference?.Copy();
            copy.ScrollList=ScrollList?.Copy();
            copy.CustomPalette=CustomPalette?.Copy();copy.IconCustomPalette=IconCustomPalette?.Copy();
            copy.DataBindings=AppDataBinding.CopyList(DataBindings);
            copy.Effects=Effects==null?new ScreenElementEffects():Effects.Copy();
            copy.ChildImages=ChildImages==null?new List<ScreenChildImage>():ChildImages.ConvertAll(x=>x.Copy());
            return copy;
        }
        public ScreenElement Copy()
        {
            var copy=Snapshot();copy.EditId=null;copy.ContainerId=null;copy.ReferenceId=null;copy.Reference=null;copy.EditStyleAllowed=copy.EditIconAllowed=copy.EditTextAllowed=copy.EditChildImagesAllowed=true;return copy;
        }
    }
    [Serializable]
    internal sealed class ScreenLayout
    {
        public string Name;
        public UIReferenceSettings Reference;
        public Vector2 Size;
        public bool IsScreen;
        public List<ScreenElement> Elements = new List<ScreenElement>();
        public ScreenBackgroundSettings Background=new ScreenBackgroundSettings();
        public Sprite BackgroundSprite;
        public bool DrawLegacyBackground=>Background==null||!Background.OverridesLegacy;
        public List<ScreenContainer> Containers=new List<ScreenContainer>();
        public void Add(ScreenElementKind kind, string group, string name, string text, Rect bounds)
        {
            if (bounds.xMin < -.001f || bounds.yMin < -.001f || bounds.xMax > 1.001f || bounds.yMax > 1.001f || bounds.width <= 0 || bounds.height <= 0)
                throw new ArgumentException("Invalid layout bounds: " + name);
            Elements.Add(new ScreenElement { Kind = kind, Group = group, Name = name, Text = text, Bounds = bounds, TextSize=kind==ScreenElementKind.Title?52:30 });
        }
        public void Item(ScreenElementKind kind, string name, string text, Rect area, float x, float y, float w, float h, string group = "Content")
            => Add(kind, group, name, text, In(area,x,y,w,h));
        public static Rect In(Rect a,float x,float y,float w,float h) => new Rect(a.x+a.width*x,a.y+a.height*y,a.width*w,a.height*h);
        public static Rect Cell(Rect a,int index,int columns,int rows,float gap=.035f)
        {
            float w=(1-gap*(columns-1))/columns, h=(1-gap*(rows-1))/rows;
            return In(a,(index%columns)*(w+gap),(index/columns)*(h+gap),w,h);
        }
        public static string Nice(object value) => UnityEditor.ObjectNames.NicifyVariableName(value.ToString());
    }

    internal static partial class ScreenTemplates
    {
        public static ScreenLayout Create(ScreenTemplate template,bool portrait,bool header,bool back,bool navigation)
        {
            var layout=new ScreenLayout{Name=ScreenLayout.Nice(template),Size=portrait?new Vector2(1080,1920):new Vector2(1920,1080),IsScreen=true,Background=new ScreenBackgroundSettings{Mode=ScreenBackgroundMode.SolidColor}};
            if(header)
                Header(layout,new Rect(.035f,.025f,.93f,.105f),layout.Name,back);
            float top=header? .16f:.055f, bottom=navigation? .85f:.945f;
            var area=new Rect(.065f,top,.87f,bottom-top);
            switch(template)
            {
                case ScreenTemplate.MainMenu: MainMenu(layout,area,portrait);break;
                case ScreenTemplate.Settings: Settings(layout,area);break;
                case ScreenTemplate.Login: Login(layout,area,portrait);break;
                case ScreenTemplate.Profile: Profile(layout,area,portrait);break;
                case ScreenTemplate.Shop: Shop(layout,area,portrait);break;
                case ScreenTemplate.Leaderboard: Leaderboard(layout,area);break;
            }
            if(navigation) Navigation(layout,new Rect(.035f,.87f,.93f,.105f));
            return layout;
        }
        public static ScreenLayout Create(ScreenSection section)
        {
            var layout=new ScreenLayout{Name=ScreenLayout.Nice(section),Size=new Vector2(860,180),Background=new ScreenBackgroundSettings{Mode=ScreenBackgroundMode.Transparent}};
            var a=new Rect(.015f,.025f,.97f,.95f);
            switch(section)
            {
                case ScreenSection.Header: Header(layout,a,"Screen Title",true);break;
                case ScreenSection.NavigationBar: Navigation(layout,a);break;
                case ScreenSection.ListItem: Row(layout,a,"Player name","View");break;
                case ScreenSection.SettingsRow: Setting(layout,a,"Music",ScreenElementKind.Slider);break;
                case ScreenSection.RewardGrid: layout.Size=new Vector2(860,300);Shop(layout,a,false);break;
                case ScreenSection.FormFields: layout.Size=new Vector2(650,420);Login(layout,a,true);break;
            }
            return layout;
        }
        static void Header(ScreenLayout l,Rect a,string title,bool back)
        {
            l.Add(ScreenElementKind.Panel,"Header","Header Panel","",a);
            l.Item(ScreenElementKind.Title,"Title",title,a,back? .23f:.04f,.08f,back? .73f:.92f,.84f,"Header");
            if(back) l.Item(ScreenElementKind.Button,"Back","Back",a,.02f,.14f,.19f,.72f,"Header");
        }
        static void Navigation(ScreenLayout l,Rect a)
        {
            l.Add(ScreenElementKind.Panel,"Navigation","Navigation Panel","",a);
            var names=new[]{"Home","Profile","Shop","Settings"};
            for(int i=0;i<names.Length;i++)
                l.Add(ScreenElementKind.Button,"Navigation",names[i],names[i],ScreenLayout.Cell(ScreenLayout.In(a,.02f,.12f,.96f,.76f),i,4,1,.025f));
        }
        static void Row(ScreenLayout l,Rect a,string title,string action)
        {
            l.Add(ScreenElementKind.Panel,"Content",title+" Panel","",a);
            l.Item(ScreenElementKind.Label,title,title,a,.04f,.1f,.64f,.8f);
            l.Item(ScreenElementKind.Button,action,action,a,.72f,.12f,.25f,.76f);
        }
        static void Setting(ScreenLayout l,Rect a,string title,ScreenElementKind kind)
        {
            l.Add(ScreenElementKind.Panel,"Content",title+" Row","",a);
            l.Item(ScreenElementKind.Label,title,title,a,.035f,.08f,.43f,.84f);
            l.Item(kind,title+" Control",kind==ScreenElementKind.Toggle?"On":"",a,.52f,.23f,.43f,.54f);
        }
    }
}
