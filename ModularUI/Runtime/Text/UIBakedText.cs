using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ModularUIEffects
{
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(TextMeshProUGUI))]
    [AddComponentMenu("UI/Effects/Baked TMP Text")]
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "ModularUIEffects", sourceAssembly: null, sourceClassName: "UITintableText")]
    public sealed class UIBakedText : MonoBehaviour
    {
        public enum TextPalette { Custom, Gold, Yellow, Silver, Bronze, Platinum, Amethyst, Emerald, Ruby, Sapphire, [InspectorName("Deep Purple")] RoyalPurple, [InspectorName("Bright Gold")] CoinGold, [InspectorName("Radiant Gold")] VictoryGold, [InspectorName("Muted Gray")] DisabledGray, LightLabel, DarkLabel, Placeholder, MetallicLabel, [InspectorName("Metallic Black")] MetallicBlack, [InspectorName("Liquid Glass")] LiquidGlass, [InspectorName("Frosted Glass")] FrostedGlass }
        public TextPalette palette = TextPalette.Custom;
        [SerializeField, HideInInspector] TextPalette appliedPalette = TextPalette.Custom;
        public Color outlineColor = new Color(.3f,.15f,.04f,1);
        [Range(0,.4f)] public float outlineWidth=.12f;
        [Range(0,1)] public float metallicStrength=1;
        [Range(0,1)] public float bevelStrength=.55f;
        [Range(.1f,.9f)] public float reflectionPosition=.48f;
        [Range(.01f,.25f)] public float reflectionWidth=.06f;
        [Range(0,1)] public float shadowStrength=.4f;
        [Range(0,2)] public float shadowDepth=1;
        TextMeshProUGUI text;
        Material source, assigned;
        bool previousPadding;
        (Material,Color,float,float,float,float,float,float,float) key;
        sealed class Entry {public Material material;public int users;}
        static readonly Dictionary<(Material,Color,float,float,float,float,float,float,float),Entry> Cache=new Dictionary<(Material,Color,float,float,float,float,float,float,float),Entry>();
        public Color FillColor {get=>GetComponent<TextMeshProUGUI>().color;set=>GetComponent<TextMeshProUGUI>().color=value;}
        public void ApplyPreset(TextPalette value)
        {
            palette=value;
            appliedPalette=value;
            if(value==TextPalette.Custom)return;
            switch(value)
            {
                case TextPalette.Gold: SetPalette("E5B849","82501E",0.065f,0.850f,0.358f,0.480f,0.105f,0.300f,0.800f); break;
                case TextPalette.Yellow: SetPalette("FFD957","8A5A12",0.065f,0.840f,0.340f,0.470f,0.110f,0.285f,0.780f); break;
                case TextPalette.Silver: SetPalette("D5DDE8","505C70",0.065f,0.850f,0.303f,0.480f,0.105f,0.262f,0.800f); break;
                case TextPalette.Bronze: SetPalette("C98B52","61351B",0.065f,0.765f,0.358f,0.480f,0.105f,0.338f,0.800f); break;
                case TextPalette.Platinum: SetPalette("E8F3FF","637D95",0.065f,0.850f,0.248f,0.460f,0.105f,0.225f,0.600f); break;
                case TextPalette.Amethyst: SetPalette("BA86F0","482263",0.065f,0.722f,0.303f,0.480f,0.105f,0.300f,0.800f); break;
                case TextPalette.Emerald: SetPalette("55D991","175638",0.065f,0.722f,0.303f,0.480f,0.105f,0.300f,0.800f); break;
                case TextPalette.Ruby: SetPalette("F15D79","701D35",0.065f,0.722f,0.303f,0.480f,0.105f,0.300f,0.800f); break;
                case TextPalette.Sapphire: SetPalette("78B7FF","244D91",0.065f,0.722f,0.303f,0.480f,0.105f,0.300f,0.800f); break;
                case TextPalette.RoyalPurple: SetPalette("D4A4FF","4A236D",0.065f,0.637f,0.330f,0.480f,0.105f,0.338f,0.800f); break;
                case TextPalette.CoinGold: SetPalette("FFD05A","875018",0.065f,0.850f,0.275f,0.480f,0.105f,0.262f,0.600f); break;
                case TextPalette.VictoryGold: SetPalette("FFE28A","92501B",0.065f,0.850f,0.468f,0.450f,0.105f,0.413f,1.200f); break;
                case TextPalette.LightLabel: SetPalette("FFF3DA","26170A",0,0,0,.48f,.06f,0,0); break;
                case TextPalette.DarkLabel: SetPalette("292017","150C05",0,0,0,.48f,.06f,0,0); break;
                case TextPalette.Placeholder: SetPalette("CCC2B3","26170A",0,0,0,.48f,.06f,0,0); break;
                case TextPalette.MetallicLabel: SetPalette("FFF3DA","26170A",.025f,.35f,.15f,.48f,.06f,0,0); break;
                case TextPalette.DisabledGray: SetPalette("999999","454545",0.065f,0.000f,0.000f,0.480f,0.105f,0.150f,0.400f); break;
                case TextPalette.MetallicBlack: SetPalette("343D49","080A10",.055f,.72f,.40f,.48f,.095f,.25f,.65f); break;
                case TextPalette.LiquidGlass: SetPalette("D9F5FF","4C7891",.035f,.30f,.22f,.55f,.16f,.16f,.45f); break;
                case TextPalette.FrostedGlass: SetPalette("253540","253540",0,0,0,.48f,.06f,0,0); break;
            }
            Refresh();
        }
        void SetPalette(string fill,string outline,float width,float metal,float bevel,float position,float reflection,float shadow,float depth)
        {
            if(ColorUtility.TryParseHtmlString("#"+fill,out var c))FillColor=c;
            if(ColorUtility.TryParseHtmlString("#"+outline,out var o))outlineColor=o;
            outlineWidth=width;metallicStrength=metal;bevelStrength=bevel;reflectionPosition=position;reflectionWidth=reflection;shadowStrength=shadow;shadowDepth=depth;
        }
        [ContextMenu("Reapply Selected Palette")]
        void ReapplyPalette(){ApplyPreset(palette);}
        void ApplyPendingPalette()
        {
            if(palette!=appliedPalette)ApplyPreset(palette);
        }
        void OnEnable()
        {
            text=GetComponent<TextMeshProUGUI>();
            var fx=GetComponent<UISpriteEffects>();
            if(fx!=null&&fx.enabled){Debug.LogWarning("Disable Modular Sprite Effects before enabling Baked TMP Text.",this);enabled=false;return;}
            previousPadding=text.extraPadding;
            text.OnPreRenderText+=Map;
            ApplyPendingPalette();
            Refresh();
        }
        void OnDisable()
        {
            if(text!=null){text.OnPreRenderText-=Map;Release();text.extraPadding=previousPadding;text.UpdateMeshPadding();text.havePropertiesChanged=true;text.SetVerticesDirty();}
        }
        void OnTransformParentChanged(){if(isActiveAndEnabled)EnableChannels();}
        void EnableChannels()
        {
            if(text==null||text.canvas==null)return;
            text.canvas.additionalShaderChannels|=AdditionalCanvasShaderChannels.TexCoord1;
            if(text.canvas.rootCanvas!=null)text.canvas.rootCanvas.additionalShaderChannels|=AdditionalCanvasShaderChannels.TexCoord1;
        }
        void Release()
        {
            if(assigned==null)return;
            if(text!=null&&text.fontSharedMaterial==assigned&&source!=null)text.fontSharedMaterial=source;
            if(Cache.TryGetValue(key,out var entry)&&--entry.users==0){Cache.Remove(key);if(entry.material!=null){if(Application.isPlaying)Destroy(entry.material);else DestroyImmediate(entry.material);}}
            assigned=null;
        }
        public void Refresh()
        {
            if(this==null||!isActiveAndEnabled)return;
            if(text==null)text=GetComponent<TextMeshProUGUI>();
            if(text.fontSharedMaterial!=assigned||source==null)source=text.fontSharedMaterial;
            if(source==null||!source.HasProperty("_GradientScale"))return;
            var next=(source,outlineColor,Mathf.Clamp(outlineWidth,0,.4f),Mathf.Clamp01(metallicStrength),Mathf.Clamp01(bevelStrength),Mathf.Clamp(reflectionPosition,.1f,.9f),Mathf.Clamp(reflectionWidth,.01f,.25f),Mathf.Clamp01(shadowStrength),Mathf.Clamp(shadowDepth,0,2));
            if(assigned!=null&&key.Equals(next)){EnableChannels();return;}
            Release();
            var shader=Resources.Load<Shader>("ModularUI/BakedTextSDF");
            if(shader==null||!shader.isSupported){Debug.LogWarning("Baked TMP shader unavailable.",this);return;}
            key=next;
            if(!Cache.TryGetValue(key,out var e))
            {
                var m=new Material(shader){hideFlags=HideFlags.HideAndDontSave,name="ModularUI Baked TMP Shared"};
                m.SetTexture("_MainTex",source.GetTexture("_MainTex"));
                foreach(var p in new[]{"_GradientScale","_WeightNormal","_WeightBold","_FaceDilate","_ScaleRatioA","_ScaleRatioB","_ScaleRatioC","_TextureWidth","_TextureHeight"})if(source.HasProperty(p))m.SetFloat(p,source.GetFloat(p));
                m.SetColor("_OutlineColor",outlineColor);m.SetFloat("_OutlineWidth",next.Item3);m.SetVector("_Style",new Vector4(next.Item4,next.Item5,next.Item6,next.Item7));m.SetVector("_Depth",new Vector4(next.Item8,next.Item9,0,0));
                Cache[key]=e=new Entry{material=m};
            }
            assigned=e.material;e.users++;text.fontSharedMaterial=assigned;EnableChannels();text.extraPadding=true;text.UpdateMeshPadding();text.havePropertiesChanged=true;text.SetVerticesDirty();
        }
        void Map(TMP_TextInfo info)
        {
            if(assigned==null||text.fontSharedMaterial!=assigned||info==null)return;
            for(int i=0;i<info.characterCount;i++)
            {
                var c=info.characterInfo[i];if(!c.isVisible||c.elementType!=TMP_TextElementType.Character||c.materialReferenceIndex!=0)continue;
                var uv=info.meshInfo[0].uvs2;int v=c.vertexIndex;if(v<0||v+3>=uv.Length)continue;
                for(int j=0;j<4;j++){var p=uv[v+j];p.x=(j==1||j==2)?3:2;uv[v+j]=p;}
            }
        }
#if UNITY_EDITOR
        void OnValidate(){UnityEditor.EditorApplication.delayCall-=ValidatePalette;UnityEditor.EditorApplication.delayCall+=ValidatePalette;}
        void ValidatePalette()
        {
            if(this==null)return;
            if(palette!=appliedPalette)
            {
                UnityEditor.Undo.RecordObjects(new UnityEngine.Object[]{this,GetComponent<TextMeshProUGUI>()},"Apply TMP Palette");
                ApplyPendingPalette();
                UnityEditor.EditorUtility.SetDirty(this);
                UnityEditor.EditorUtility.SetDirty(GetComponent<TextMeshProUGUI>());
                if(!Application.isPlaying)
                {
                    UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(this);
                    UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(GetComponent<TextMeshProUGUI>());
                }
            }
            Refresh();
        }
        void OnDestroy(){UnityEditor.EditorApplication.delayCall-=ValidatePalette;}
#endif
    }
}
