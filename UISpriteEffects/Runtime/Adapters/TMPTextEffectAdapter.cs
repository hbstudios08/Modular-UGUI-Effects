using TMPro;
using UnityEngine;

namespace ModularUIEffects
{
    internal sealed class TMPTextEffectAdapter
    {
        static readonly string[] FloatProperties = { "_GradientScale", "_FaceDilate", "_WeightNormal", "_WeightBold", "_OutlineSoftness", "_ScaleRatioA" };
        static readonly float[] Defaults = { 5f, 0f, 0f, .5f, 0f, 1f };

        TextMeshProUGUI mappedText;
        UISpriteEffects owner;

        public void Sync(UISpriteEffects effects)
        {
            var text = effects.TextTarget;
            var gradient = effects.Get<GradientEffect>();
            var shader = ResolveShader(effects.tmpShaderOverride);
            bool active = effects.ShouldRender && text != null && Supports(text.fontSharedMaterial)
                && shader != null && shader.isSupported && shader.name == "ModularUI/TMPUIEffects"
                && effects.GetComponent<UnityEngine.UI.Mask>() == null
                && gradient != null && gradient.enabled && gradient.strength > 0
                && gradient.ResolvedTextMapping != GradientMapping.EntireGraphic;
            if (!active) { Detach(); return; }
            if (mappedText != text)
            {
                Detach();
                mappedText = text;
                owner = effects;
                mappedText.OnPreRenderText += MapGradient;
            }
            var canvas = text.canvas;
            if (canvas != null) canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1;
        }

        public void Detach()
        {
            if (mappedText != null)
            {
                mappedText.OnPreRenderText -= MapGradient;
                mappedText.havePropertiesChanged = true;
                mappedText.SetVerticesDirty();
            }
            mappedText = null;
            owner = null;
        }

        void MapGradient(TMP_TextInfo info)
        {
            if (owner == null || !owner.ShouldRender) return;
            var gradient = owner.Get<GradientEffect>();
            if (gradient == null || !gradient.enabled) return;
            TMPGradientCoordinates.Apply(info, gradient.ResolvedTextMapping);
        }

        static Shader defaultShader;
        public Shader ResolveShader(Shader custom) => custom != null ? custom : (defaultShader != null ? defaultShader : (defaultShader = Resources.Load<Shader>("ModularUI/TMPUIEffects")));

        public bool Supports(Material source) => source != null && source.HasProperty("_GradientScale") && source.HasProperty("_MainTex");

        public void CopyFontState(Material source, Material destination)
        {
            destination.SetTexture("_MainTex", source.GetTexture("_MainTex"));
            destination.SetColor("_FaceColor", source.HasProperty("_FaceColor") ? source.GetColor("_FaceColor") : Color.white);
            for (int i = 0; i < FloatProperties.Length; i++)
            {
                string key = FloatProperties[i];
                if (destination.HasProperty(key)) destination.SetFloat(key, source.HasProperty(key) ? source.GetFloat(key) : Defaults[i]);
            }
        }

        public void ConfigureGeometry(TextMeshProUGUI text, Material material)
        {
            var b = text.textBounds;
            var r = text.rectTransform.rect;
            if (b.size.x > .001f && b.size.y > .001f)
                r = Rect.MinMaxRect(b.min.x, b.min.y, b.max.x, b.max.y);
            material.SetVector("_LocalRect", new Vector4(r.xMin, r.yMin, Mathf.Max(.001f,r.width), Mathf.Max(.001f,r.height)));
        }
    }
}
