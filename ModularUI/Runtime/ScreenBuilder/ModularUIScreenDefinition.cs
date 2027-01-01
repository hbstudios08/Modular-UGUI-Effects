using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

namespace ModularUIEffects
{
    // Shared with the editor designer. Keep enum ordering stable.
    public enum ScreenElementKind { Background, Panel, Label, Title, Button, Input, Password, Slider, Toggle, Image, Dropdown, ProgressBar, ScrollView, IconButton }

    public static class ScreenDesignerControls
    {
        public static readonly IReadOnlyList<ScreenElementKind> Toolbar=Array.AsReadOnly(new[]{
            ScreenElementKind.Button,ScreenElementKind.Label,ScreenElementKind.Image,ScreenElementKind.Input,
            ScreenElementKind.Toggle,ScreenElementKind.Slider,ScreenElementKind.Dropdown,ScreenElementKind.ProgressBar,ScreenElementKind.ScrollView
        });
        public static string Label(ScreenElementKind kind)=>kind==ScreenElementKind.ProgressBar?"Progress Bar":kind==ScreenElementKind.ScrollView?"Scroll View":kind.ToString();
        public static Vector2 DefaultSize(ScreenElementKind kind)
        {
            switch(kind)
            {
                case ScreenElementKind.Panel:case ScreenElementKind.ScrollView:return new Vector2(.45f,.35f);
                case ScreenElementKind.Image:return new Vector2(.22f,.22f);
                case ScreenElementKind.Label:case ScreenElementKind.Title:return new Vector2(.35f,.09f);
                case ScreenElementKind.Slider:case ScreenElementKind.ProgressBar:return new Vector2(.26f,.07f);
                default:return new Vector2(.26f,.11f);
            }
        }
    }

    public enum RuntimeIconPosition { Left, Right, Top, IconOnly }

    [Serializable]
    public sealed class RuntimeChildImage
    {
        public BakedPalette Palette=BakedPalette.Custom;
        public ModularUIColorPalette CustomPalette;
        public int SpriteIndex=-1;
        public string SourcePrototypeId;
        public Rect Bounds=new Rect(.3f,.3f,.4f,.4f);
        public Color Tint=Color.white;
    }

    [Serializable]
    public sealed class RuntimeScreenElement
    {
        public string Id,TemplateId,Name,Text;
        public UIReferenceSettings Reference;
        public AppNavigation Navigation=new AppNavigation();
        public ScrollListSettings ScrollList;
        public List<AppDataBinding> DataBindings=new List<AppDataBinding>();
        public string ContainerId;
        public Rect ContainerLocalBounds=new Rect(0,0,1,1);
        // Normalized top-left coordinates relative to the screen root.
        public Rect Bounds;
        public bool Visible=true,OverrideText,OverridePalette;
        public BakedPalette Palette;
        public ModularUIColorPalette CustomPalette,IconCustomPalette;
        public BakedPalette IconPalette=BakedPalette.Custom;
        // Optional designer overrides. False leaves the exported prototype untouched.
        public bool OverrideStyle,OverrideBackground,FillEnabled=true,OutlineEnabled=true;
        public bool OverrideButtonTextVisibility,ButtonTextEnabled=true;
        public bool OverrideButtonInteraction,ButtonInteractionEnabled;
        public bool OverrideChildImages;
        public List<RuntimeChildImage> ChildImages=new List<RuntimeChildImage>();
        public BakedAppearanceStyle Style;
        public bool OverrideFill,OverrideGradient,OverrideBorder,OverrideTextSize,OverrideTextColor,OverrideAnimation,AnimationEnabled;
        public Color Fill=Color.white,Gradient=Color.white,Border=Color.white,TextColor=Color.white;
        public float TextSize=30;
        public UIAnimationPreset AnimationPreset=UIAnimationPreset.Pop;
        public bool OverrideFont,OverrideIcon,IconEnabled=true;
        public bool OverrideTextPreset;
        public UIBakedText.TextPalette TextPreset;
        public int FontIndex;
        public string IconTemplateId;
        public RuntimeIconPosition IconPosition=RuntimeIconPosition.IconOnly;
        public float IconScale=.7f;
        public Vector2 IconOffset;
        public Color IconTint=Color.white;
        public bool OverrideAnimationTiming,AnimationLoop;
        public float AnimationDuration=.3f,AnimationDelay,AnimationLoopInterval=.3f;
        public UIAnimationEase AnimationEase=UIAnimationEase.EaseOut;
        public RuntimeElementEffects Effects;
    }

    [Serializable]
    public sealed class RuntimeScreenLayout
    {
        public int Version=1;
        public string DefinitionId,Name;
        public UIReferenceSettings Reference;
        public List<RuntimeScreenElement> Elements=new List<RuntimeScreenElement>();
        public ScreenBackgroundSettings Background=new ScreenBackgroundSettings();
        public List<ScreenContainer> Containers=new List<ScreenContainer>();
        public string ToJson(bool pretty=true)=>JsonUtility.ToJson(this,pretty);
        public static RuntimeScreenLayout FromJson(string json)
        {
            if(string.IsNullOrWhiteSpace(json)||json.Length>2000000)throw new ArgumentException("Invalid screen JSON.");
            var result=JsonUtility.FromJson<RuntimeScreenLayout>(json);
            if(result==null||result.Version!=1||result.Elements==null)throw new ArgumentException("Unsupported screen layout.");
            if(result.Background==null)result.Background=new ScreenBackgroundSettings();
            if(result.Containers==null)result.Containers=new List<ScreenContainer>();
            return result;
        }
    }

    [Serializable]
    public sealed class RuntimeScreenPrototype
    {
        public string Id;
        public ScreenElementKind Kind;
        public Rect DefaultBounds;
        public string DefaultText;
        // Reference to a baked control inside the exported prefab asset. No Resources lookup.
        public GameObject Prefab;
    }

    public sealed class ModularUIScreenDefinition : ScriptableObject
    {
        public string DefinitionId;
        public Vector2 DesignSize=new Vector2(1920,1080);
        public bool FullScreen=true;
        public bool EntranceAnimation;
        public UIAnimationPreset EntrancePreset=UIAnimationPreset.Fade;
        public GameObject SourcePrefab;
        public RuntimeScreenLayout Layout=new RuntimeScreenLayout();
        public List<RuntimeScreenPrototype> Prototypes=new List<RuntimeScreenPrototype>();
        public List<TMP_FontAsset> Fonts=new List<TMP_FontAsset>();
        public List<Sprite> ChildSprites=new List<Sprite>();
        public List<Sprite> BackgroundSprites=new List<Sprite>();

        public RuntimeScreenLayout CopyLayout()=>RuntimeScreenLayout.FromJson(Layout.ToJson(false));
    }
}
