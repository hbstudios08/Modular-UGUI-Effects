using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Sprites;
using TMPro;

namespace ModularUIEffects
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    [AddComponentMenu("UI/Effects/Modular Sprite Effects")]
    public sealed class UISpriteEffects : BaseMeshEffect, IMaterialModifier
    {
        public bool previewInEditor = true;
        public bool animateInEditor;
        public bool useUnscaledTime = true;
        public bool expandSimpleMesh = true;
        public Shader shaderOverride;
        public Shader tmpShaderOverride;
        public SpriteEffectPreset startupPreset;
        public Texture2D particleTextureOverride;
        public Texture glassBackdrop;
        [SerializeReference] public List<SpriteEffectModule> modules = SpriteEffectRegistry.Defaults();

        readonly UIParticleEngine particleEngine = new UIParticleEngine();
        readonly AtmosphereRenderer atmosphere = new AtmosphereRenderer();
        Material renderedMaterial;
        readonly List<SpriteEffectModule> appliedModules = new List<SpriteEffectModule>();
        bool dirty = true;
        bool warned;
        bool wasPreview;
        float animationTime;
        double lastEditorTick;
        Sprite lastSprite;
        Texture lastTexture;
        Rect lastRect;
        Image.Type lastImageType;
        bool lastUseSpriteMesh;
        bool lastExpand;
        Material lastFontMaterial;
        Bounds lastTextBounds;
        readonly TMPTextEffectAdapter tmpAdapter = new TMPTextEffectAdapter();

        public Image Target => graphic as Image;
        public TextMeshProUGUI TextTarget => graphic as TextMeshProUGUI;
        public RectTransform TargetRect => graphic != null ? graphic.rectTransform : null;
        public bool IsTextTarget => TextTarget != null;
        public float AnimationTime => animationTime;
        public bool ShouldRender => isActiveAndEnabled && (Application.isPlaying || previewInEditor);
        public Sprite ActiveSprite => Target == null ? null : (Target.overrideSprite != null ? Target.overrideSprite : Target.sprite);
        public bool SpatialSupported
        {
            get
            {
                var sprite = ActiveSprite;
                return sprite != null && (!sprite.packed || (sprite.packingMode != SpritePackingMode.Tight && sprite.packingRotation == SpritePackingRotation.None));
            }
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            if (modules == null) modules = SpriteEffectRegistry.Defaults();
            dirty = true;
            lastEditorTick=Time.realtimeSinceStartupAsDouble;
            wasPreview = ShouldRender;
            if (Application.isPlaying && startupPreset != null) ApplyPreset(startupPreset);
            Refresh();
        }

        protected override void OnDisable()
        {
            particleEngine.Release();
            atmosphere.Release();
            tmpAdapter.Detach();
            base.OnDisable();
            if (graphic != null) graphic.SetMaterialDirty();
            ReleaseMaterial();
        }

        protected override void OnDestroy()
        {
            particleEngine.Release();
            atmosphere.Release();
            tmpAdapter.Detach();
            ReleaseMaterial();
            base.OnDestroy();
        }

#if UNITY_EDITOR
        protected override void OnValidate() { dirty = true; }
#endif
        protected override void OnDidApplyAnimationProperties() { base.OnDidApplyAnimationProperties(); dirty = true; }
        protected override void OnRectTransformDimensionsChange() { base.OnRectTransformDimensionsChange(); dirty = true; }

        void Update()
        {
            if (Target == null && TextTarget == null) return;
            var sprite = ActiveSprite;
            var tex = graphic.mainTexture;
            var rect = TargetRect.rect;
            bool targetChanged = Target != null
                ? lastImageType != Target.type || lastUseSpriteMesh != Target.useSpriteMesh
                : lastFontMaterial != TextTarget.fontSharedMaterial || lastTextBounds != TextTarget.textBounds;
            if (dirty || wasPreview != ShouldRender || lastSprite != sprite || lastTexture != tex || lastRect != rect || targetChanged || lastExpand != expandSimpleMesh)
                Refresh();
            double now=Time.realtimeSinceStartupAsDouble;
            float editorDelta=(float)Math.Min(.1,Math.Max(0,now-lastEditorTick));
            lastEditorTick=now;
            particleEngine.Tick(this,editorDelta);
            atmosphere.Tick(this,Application.isPlaying ? (useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime) : editorDelta);
            if (!ShouldRender || !(Application.isPlaying || animateInEditor)) return;
            bool animated = false;
            if (modules != null) foreach (var module in modules) if (module != null && module.enabled && module.Animated) { animated = true; break; }
            if (!animated) return;
            animationTime += Application.isPlaying ? (useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime) : editorDelta;
            if (renderedMaterial != null) ApplyModules(renderedMaterial, animationTime);
        }

        public void Refresh()
        {
            dirty = false;
            if (Target == null && TextTarget == null) return;
            particleEngine.Sync(this);
            atmosphere.Sync(this);
            tmpAdapter.Sync(this);
            wasPreview = ShouldRender;
            lastSprite = ActiveSprite;
            lastTexture = graphic.mainTexture;
            lastRect = TargetRect.rect;
            if (Target != null) { lastImageType = Target.type; lastUseSpriteMesh = Target.useSpriteMesh; }
            if (TextTarget != null) { lastFontMaterial = TextTarget.fontSharedMaterial; lastTextBounds = TextTarget.textBounds; }
            lastExpand = expandSimpleMesh;
            if (renderedMaterial != null)
            {
                ResetPreviouslyApplied(renderedMaterial);
                if (ShouldRender) { ConfigureGeometryUniforms(renderedMaterial); ApplyModules(renderedMaterial,animationTime); RememberModules(); }
            }
            if (TextTarget != null) TextTarget.havePropertiesChanged = true;
            graphic.SetVerticesDirty();
            graphic.SetMaterialDirty();
        }

        public void ApplySettings() => Refresh();
        public void RestartAnimation() { animationTime = 0; Refresh(); particleEngine.Restart(); atmosphere.Restart(); }

        public bool PlayParticles(string id)
        {
            var preset=ParticleSettings.Load(id);
            if(preset==null){Debug.LogWarning("Particle preset not found: "+id,this);return false;}
            var module=GetOrAdd<ParticleEffect>();module.enabled=true;module.settings=preset;Refresh();return true;
        }
        public void SetParticleTexture(Texture2D texture)
        {
            particleTextureOverride = texture;
            Refresh();
        }
        public void StopParticles()=>particleEngine.StopEmission();
        public void ClearParticles()=>particleEngine.Clear();
        public void PauseParticles()=>particleEngine.Pause();
        public void ResumeParticles()=>particleEngine.Resume();
        public void RestartParticles()=>particleEngine.Restart();

        Shader ResolveShader() => IsTextTarget ? tmpAdapter.ResolveShader(tmpShaderOverride) : (shaderOverride != null ? shaderOverride : Resources.Load<Shader>("ModularUI/UISpriteEffects"));

        public Material GetModifiedMaterial(Material baseMaterial)
        {
            if (!ShouldRender || (Target == null && TextTarget == null) || baseMaterial == null || GetComponent<Mask>() != null) return baseMaterial;
            if (IsTextTarget && !tmpAdapter.Supports(baseMaterial)) return baseMaterial;
            var shader = ResolveShader();
            if (shader == null || !shader.isSupported)
            {
                if (!warned) { warned = true; Debug.LogWarning("Modular UI Effects shader is missing or unsupported. Keep its Resources folder intact.",this); }
                return baseMaterial;
            }
            if (renderedMaterial == null || renderedMaterial.shader != shader)
            {
                ReleaseMaterial();
                renderedMaterial = new Material(shader) { name = "Modular UI Effects (instance)", hideFlags = HideFlags.HideAndDontSave };
            }
            ResetPreviouslyApplied(renderedMaterial);
            CopyUIState(baseMaterial, renderedMaterial);
            if (IsTextTarget) tmpAdapter.CopyFontState(baseMaterial, renderedMaterial);
            ConfigureGeometryUniforms(renderedMaterial);
            ApplyModules(renderedMaterial, animationTime);
            RememberModules();
            return renderedMaterial;
        }

        static readonly string[] StencilProperties = { "_StencilComp", "_Stencil", "_StencilOp", "_StencilWriteMask", "_StencilReadMask", "_ColorMask", "_UseUIAlphaClip" };
        static readonly float[] StencilDefaults = { 8,0,0,255,255,15,0 };
        static void CopyUIState(Material source, Material target)
        {
            for (int i=0; i<StencilProperties.Length; i++)
            {
                string p=StencilProperties[i];
                if (target.HasProperty(p)) target.SetFloat(p,source.HasProperty(p) ? source.GetFloat(p) : StencilDefaults[i]);
            }
            if (source.IsKeywordEnabled("UNITY_UI_ALPHACLIP") || (source.HasProperty("_UseUIAlphaClip") && source.GetFloat("_UseUIAlphaClip")>0)) target.EnableKeyword("UNITY_UI_ALPHACLIP");
            else target.DisableKeyword("UNITY_UI_ALPHACLIP");
            if (target.HasProperty("_Color")) target.SetColor("_Color",source.HasProperty("_Color") ? source.GetColor("_Color") : Color.white);
        }

        void ConfigureGeometryUniforms(Material m)
        {
            if (IsTextTarget) { tmpAdapter.ConfigureGeometry(TextTarget, m); return; }
            var s = ActiveSprite;
            var rect = Target.rectTransform.rect;
            m.SetVector("_SpriteBounds",s != null ? DataUtility.GetOuterUV(s) : new Vector4(0,0,1,1));
            m.SetVector("_LocalRect",new Vector4(rect.xMin,rect.yMin,Mathf.Max(.0001f,rect.width),Mathf.Max(.0001f,rect.height)));
            m.SetFloat("_SpatialAllowed",SpatialSupported ? 1 : 0);
        }

        public void SetGlassBackdrop(Texture texture)
        {
            glassBackdrop = texture;
            Refresh();
        }

        void ApplyModules(Material material,float time)
        {
            if(material.HasProperty("_GlassBackdrop"))
            {
                material.SetTexture("_GlassBackdrop",glassBackdrop != null ? glassBackdrop : Texture2D.whiteTexture);
                material.SetFloat("_GlassHasBackdrop",glassBackdrop != null ? 1 : 0);
            }
            if (modules == null) return;
            foreach (var module in modules) if (module != null) module.Apply(material,time,module.enabled);
        }
        void ResetPreviouslyApplied(Material material)
        {
            foreach (var module in appliedModules) if (module != null) module.Apply(material,0,false);
            appliedModules.Clear();
        }
        void RememberModules()
        {
            appliedModules.Clear();
            if (modules != null) appliedModules.AddRange(modules);
        }
        void ReleaseMaterial()
        {
            appliedModules.Clear();
            if (renderedMaterial == null) return;
            if (Application.isPlaying) Destroy(renderedMaterial); else DestroyImmediate(renderedMaterial);
            renderedMaterial = null;
        }

        public float RequiredPadding()
        {
            float pad = 0;
            if (modules != null) foreach (var module in modules) if (module != null && module.enabled) pad = Mathf.Max(pad,module.Padding);
            return Mathf.Clamp(pad,0,64);
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!ShouldRender || !expandSimpleMesh || !SpatialSupported || Target == null || Target.type != Image.Type.Simple || Target.useSpriteMesh || vh.currentVertCount != 4 || GetComponent<Mask>() != null) return;
            var shader=ResolveShader();
            if(shader==null||!shader.isSupported)return;
            float pad = RequiredPadding();
            if (pad <= 0) return;
            pad += 1;
            var tex = Target.mainTexture;
            if (tex == null) return;
            Vector2 min = new Vector2(float.MaxValue,float.MaxValue), max = new Vector2(float.MinValue,float.MinValue);
            Vector2 uvMin = min, uvMax = max;
            var v = new UIVertex();
            for (int i=0;i<4;i++)
            {
                vh.PopulateUIVertex(ref v,i);
                Vector2 p = v.position, uv = new Vector2(v.uv0.x,v.uv0.y);
                min = Vector2.Min(min,p); max = Vector2.Max(max,p); uvMin = Vector2.Min(uvMin,uv); uvMax = Vector2.Max(uvMax,uv);
            }
            Vector2 span = uvMax-uvMin;
            if (span.x <= 0 || span.y <= 0) return;
            var uvPad = new Vector2(pad/tex.width,pad/tex.height);
            var posPad = new Vector2((max.x-min.x)*uvPad.x/span.x,(max.y-min.y)*uvPad.y/span.y);
            for (int i=0;i<4;i++)
            {
                vh.PopulateUIVertex(ref v,i);
                var p=v.position; var uv=v.uv0;
                float sx=p.x<(min.x+max.x)*.5f ? -1 : 1, sy=p.y<(min.y+max.y)*.5f ? -1 : 1;
                p.x+=sx*posPad.x; p.y+=sy*posPad.y; uv.x+=sx*uvPad.x; uv.y+=sy*uvPad.y;
                v.position=p; v.uv0=uv; vh.SetUIVertex(v,i);
            }
        }

        public T Get<T>() where T:SpriteEffectModule
        {
            if (modules != null) foreach (var module in modules) if (module is T typed) return typed;
            return null;
        }
        public T GetOrAdd<T>() where T:SpriteEffectModule,new()
        {
            var existing=Get<T>(); if (existing!=null) return existing;
            if (modules==null) modules=new List<SpriteEffectModule>();
            var item=new T(); modules.Add(item); return item;
        }
        public bool Remove<T>() where T:SpriteEffectModule
        {
            var module=Get<T>(); if(module==null)return false;
            modules.Remove(module);Refresh();return true;
        }
        public void SetColor(Color color, bool replace=false) { var m=GetOrAdd<ColorEffect>();m.enabled=true;m.tint=color;m.replaceColor=replace?1:0;Refresh(); }
        public void SetBrightness(float value) {var m=GetOrAdd<ColorEffect>();m.enabled=true;m.brightness=value;Refresh();}
        public void SetSaturation(float value) {var m=GetOrAdd<ColorEffect>();m.enabled=true;m.saturation=value;Refresh();}
        public void SetOpacity(float value) {var m=GetOrAdd<ColorEffect>();m.enabled=true;m.opacity=value;Refresh();}
        public void SetGlow(Color color,float intensity,float radius=-1) {var m=GetOrAdd<GlowEffect>();m.enabled=intensity>0;m.color=color;m.intensity=intensity;if(radius>=0)m.radius=radius;Refresh();}
        public void SetBlur(float radius) {var m=GetOrAdd<BlurEffect>();m.enabled=radius>0;m.radius=radius;Refresh();}
        public void SetOutline(Color color,float width) {var m=GetOrAdd<OutlineEffect>();m.enabled=width>0;m.color=color;m.width=width;Refresh();}
        public void SetDissolve(float amount) {var m=GetOrAdd<DissolveEffect>();m.enabled=amount>0;m.amount=amount;Refresh();}
        public void ResetEffects() { modules=SpriteEffectRegistry.Defaults(); animationTime=0; Refresh(); }
        public string ExportJson() => EffectPresetData.Write(modules ?? new List<SpriteEffectModule>());
        public bool LoadJson(string json)
        {
            try { var next=EffectPresetData.Read(json); modules=next; animationTime=0; Refresh(); return true; }
            catch(Exception e) { Debug.LogWarning("Cannot load sprite effects: "+e.Message,this);return false; }
        }
        public bool ApplyPreset(SpriteEffectPreset preset) => preset!=null && LoadJson(preset.json);
        public bool ApplyPreset(string name)
        {
            var asset=Resources.Load<SpriteEffectPreset>("ModularUI/Presets/"+name);
            if(asset!=null)return ApplyPreset(asset);
            var text=Resources.Load<TextAsset>("ModularUI/Presets/"+name);
            if(text!=null)return LoadJson(text.text);
            Debug.LogWarning("Effect preset not found: "+name,this);return false;
        }
        public Material CreateSnapshotMaterial(float time)
        {
            var shader=ResolveShader();
            if(shader==null||!shader.isSupported||Target==null)return null;
            var material=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
            ConfigureGeometryUniforms(material);ApplyModules(material,time);
            material.SetColor("_BakeTint",Target.color);
            return material;
        }
    }
}
