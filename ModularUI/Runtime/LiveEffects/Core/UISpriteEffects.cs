using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Sprites;
using TMPro;

namespace ModularUIEffects
{
    public enum EdgeRenderingMode { Automatic, LegacyQuality, OptimizedQuality }

    public enum EffectScalingMode { UILayoutUnits, TexturePixels, ScreenPixels, Relative }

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
        [Tooltip("Image spatial effects: local UI units, source texture pixels, screen pixels, or percent of the shorter side. TMP and PNG baking retain their native sampling.")]
        public EffectScalingMode effectScalingMode = EffectScalingMode.UILayoutUnits;
        [Tooltip("Use the shared lightweight vertex gradient renderer for compatible static Image gradients.")]
        public bool useVertexGradient = true;
        [Tooltip("Cache a layout-space distance field for compatible Image outline and glow effects. The first use may briefly cost CPU/GPU time.")]
        public bool useCachedEdgeField = true;
        [Tooltip("Automatic retains legacy bevel, bezel and extrusion shading. Optimized uses the cached edge field when supported.")]
        public EdgeRenderingMode edgeRenderingMode = EdgeRenderingMode.Automatic;
        EdgeRenderingMode lastEdgeRenderingMode;
        bool lastUseCachedEdgeField;
        [Tooltip("Animate shine from a shared GPU clock at runtime when no other animated material module needs the CPU timeline.")]
        public bool useGpuShine = true;
        [Tooltip("Share immutable rendering materials when shader, effects, geometry and textures are compatible. CPU-animated materials remain private.")]
        public bool useSharedEffectMaterials = true;
        [Tooltip("Use a common GPU shine phase across compatible objects. RestartAnimation will not restart synchronized shine independently.")]
        public bool synchronizeGpuShine;
        public Shader shaderOverride;
        public Shader tmpShaderOverride;
        public SpriteEffectPreset startupPreset;
        public Texture2D particleTextureOverride;
        public Texture glassBackdrop;
        [SerializeReference] public List<SpriteEffectModule> modules = SpriteEffectRegistry.Defaults();

        readonly UIParticleEngine particleEngine = new UIParticleEngine();
        readonly AtmosphereRenderer atmosphere = new AtmosphereRenderer();
        Material renderedMaterial;
        SharedEffectMaterialCache.Entry sharedEffectMaterial;
        bool lastUseSharedEffectMaterials;
        public bool UsesSharedEffectMaterial => sharedEffectMaterial != null && sharedEffectMaterial.material != null;
        public int SharedEffectMaterialUsers => UsesSharedEffectMaterial ? sharedEffectMaterial.users : 0;
        VertexGradientMaterialCache.Entry gradientMaterial;
        SpriteEdgeFieldCache.Entry edgeField;
        SpriteEdgeFieldCache.Key edgeFieldKey;
        bool edgeFieldRequested, edgeFieldFailed;
        double edgeFieldSince;
        bool gpuShineActive, gpuShineUnscaled, gpuShineSynchronized;
        float gpuShineOrigin;
        static int gpuClockFrame=-1;
        public bool HasCachedEdgeField => edgeField!=null && edgeField.texture!=null;
        public bool UsesSharedGradient => gradientMaterial!=null;
        public bool UsesGpuShine => gpuShineActive;
        readonly List<SpriteEffectModule> appliedModules = new List<SpriteEffectModule>();
        bool dirty = true;
        bool needsRuntimeAnimation;
        double nextStatePoll;
        static readonly Unity.Profiling.ProfilerMarker pollMarker = new Unity.Profiling.ProfilerMarker("ModularUI.StatePoll");
        static readonly Unity.Profiling.ProfilerMarker tickMarker = new Unity.Profiling.ProfilerMarker("ModularUI.TickEffects");
        internal void ScheduleFirstPoll(double now, int index) { nextStatePoll = now + (index % 12) * (.2 / 12); }
        internal bool RuntimeNeedsTick(double now, bool qualityChanged)
        {
            return dirty || qualityChanged || needsRuntimeAnimation ||
                (edgeFieldRequested && !edgeFieldFailed && !HasCachedEdgeField) || now >= nextStatePoll;
        }
        internal void RuntimeTick(double now, bool qualityChanged)
        {
            if (!isActiveAndEnabled) return;
            bool poll = dirty || qualityChanged || now >= nextStatePoll;
            if (poll) nextStatePoll = now + .2;
            using (tickMarker.Auto()) TickEffects(poll);
        }
        bool hasAnimatedMaterial;
        float animationPending;
        UIEffectsQualityLevel lastQuality;
        bool visible => graphic != null && graphic.canvas != null && graphic.canvas.isActiveAndEnabled && !graphic.canvasRenderer.cull;
        public bool IsBaked => bakedSprite != null;
        [HideInInspector] public Sprite bakedSprite;
        [HideInInspector] public Sprite originalSprite;
        [HideInInspector] public Image.Type originalImageType;
        [HideInInspector] public Color originalImageColor;
        [HideInInspector] public bool originalPreserveAspect;
        [HideInInspector] public bool originalUseSpriteMesh;
        [HideInInspector] public bool originalExpand;
        [HideInInspector] public Material originalMaterial;
        public bool CanUseLite
        {
            get
            {
                if (IsTextTarget || shaderOverride != null) return false;
                if (modules != null) foreach (var m in modules)
                {
                    if (m == null || !m.enabled || !QualityAllows(m)) continue;
                    if (m is GradientEffect g) { if (g.preserveSourceEdge > 0) return false; continue; }
                    if (m is ColorEffect || m is PulseEffect || m is ShineEffect || m is DissolveEffect || m is ParticleEffect || m is LightningEffect || m is VolumetricLightEffect) continue;
                    return false;
                }
                return true;
            }
        }
        public bool CanUseEdgeOnly
        {
            get
            {
                if(IsTextTarget || shaderOverride!=null || EdgeRadius()<=0)return false;
                if(modules!=null)foreach(var m in modules)
                {
                    if(m==null || !m.enabled || !QualityAllows(m))continue;
                    if(m is GradientEffect g){if(g.preserveSourceEdge>0)return false;continue;}
                    if(HasCachedEdgeField && (m is ShadowEffect || m is BevelEffect || m is BezelEffect))continue;
                    if(m is ColorEffect || m is PulseEffect || m is ShineEffect || m is DissolveEffect || m is OutlineEffect || m is GlowEffect || m is ParticleEffect || m is LightningEffect || m is VolumetricLightEffect)continue;
                    return false;
                }
                return true;
            }
        }
        UIEffectsQualityLevel EffectiveQuality
        {
            get
            {
#if UNITY_EDITOR
                if (EditorSnapshotHighQuality) return UIEffectsQualityLevel.High;
#endif
                return UIEffectsQuality.Current;
            }
        }
        bool QualityAllows(SpriteEffectModule m) => EffectiveQuality != UIEffectsQualityLevel.Low || !(m is LiquidGlassEffect || m is BlurEffect);
        void SetQualityKeywords(Material material)
        {
            if (material.shader.name != "ModularUI/SpriteEffects") return;
            if (CanUseLite) material.EnableKeyword("MODULAR_FX_LITE"); else material.DisableKeyword("MODULAR_FX_LITE");
            if(CanUseEdgeOnly) material.EnableKeyword("MODULAR_FX_EDGE_ONLY"); else material.DisableKeyword("MODULAR_FX_EDGE_ONLY");
            var glass = Get<LiquidGlassEffect>();
            if (glass != null && glass.enabled && QualityAllows(glass)) material.EnableKeyword("MODULAR_FX_GLASS"); else material.DisableKeyword("MODULAR_FX_GLASS");
            if (EffectiveQuality != UIEffectsQualityLevel.High && edgeRenderingMode != EdgeRenderingMode.LegacyQuality && !(edgeRenderingMode == EdgeRenderingMode.Automatic && NeedsLegacyDepth())) material.EnableKeyword("MODULAR_FX_LOW_SAMPLES"); else material.DisableKeyword("MODULAR_FX_LOW_SAMPLES");
        }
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
        EffectScalingMode lastScalingMode;
        float lastPixelsPerUnitMultiplier;
        bool lastFillCenter;
        bool lastPreserveAspect;
        Vector2 lastScreenUnit;
        readonly ImageEffectGeometry imageGeometry = new ImageEffectGeometry();
        Material lastFontMaterial;
        Bounds lastTextBounds;
        readonly TMPTextEffectAdapter tmpAdapter = new TMPTextEffectAdapter();

        public Image Target => graphic as Image;
        public TextMeshProUGUI TextTarget => graphic as TextMeshProUGUI;
        public RectTransform TargetRect => graphic != null ? graphic.rectTransform : null;
        public bool IsTextTarget => TextTarget != null;
        public float AnimationTime => gpuShineActive ? Mathf.Max(0,Clock(gpuShineUnscaled)-gpuShineOrigin) : animationTime;
        public bool ShouldRender => isActiveAndEnabled && !IsBaked && (Application.isPlaying || previewInEditor);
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
            if (Application.isPlaying && startupPreset != null && !IsBaked) ApplyPreset(startupPreset);
            Refresh();
            if (Application.isPlaying) UIEffectsRuntimeDriver.Register(this);
        }

        protected override void OnDisable()
        {
            UIEffectsRuntimeDriver.Unregister(this);
            particleEngine.Release();
            atmosphere.Release();
            tmpAdapter.Detach();
            ReleaseEdgeField(); ReleaseGradientMaterial(); StopGpuShine();
            base.OnDisable();
            if (graphic != null) graphic.SetMaterialDirty();
            ReleaseMaterial();
        }

        protected override void OnDestroy()
        {
            UIEffectsRuntimeDriver.Unregister(this);
            particleEngine.Release();
            atmosphere.Release();
            tmpAdapter.Detach();
            ReleaseEdgeField(); ReleaseGradientMaterial(); StopGpuShine();
            ReleaseMaterial();
            base.OnDestroy();
        }

#if UNITY_EDITOR
        protected override void OnValidate() { dirty = true; }
        public Vector2 EditorSnapshotScreenScale { get; set; }
        public bool EditorSnapshotHighQuality { get; set; }
        public void PrepareEditorSnapshot(float time)
        {
            StopGpuShine();animationTime=Mathf.Max(0,time);
            Refresh();
            if(edgeFieldRequested && !edgeFieldFailed && !HasCachedEdgeField)
            {
                edgeFieldSince=Time.realtimeSinceStartupAsDouble-1;
                TryBuildEdgeField();
                Refresh();
            }
        }
#endif
        protected override void OnDidApplyAnimationProperties() { base.OnDidApplyAnimationProperties(); dirty = true; }
        protected override void OnRectTransformDimensionsChange() { base.OnRectTransformDimensionsChange(); dirty = true; }
        protected override void OnCanvasHierarchyChanged() { base.OnCanvasHierarchyChanged(); dirty = true; }

#if UNITY_EDITOR
        void Update()
        {
            if (!Application.isPlaying) TickEffects(true);
        }
#endif
        internal static void TickSharedClock() => UpdateGpuClock();
        void TickEffects(bool poll)
        {
            if (Target == null && TextTarget == null) return;
            if (IsBaked) { if(dirty || renderedMaterial != null) Refresh(); return; }
            if (poll)
            using (pollMarker.Auto())
            {
            var sprite = ActiveSprite;
            var tex = graphic.mainTexture;
            var rect = TargetRect.rect;
            bool targetChanged = Target != null
                ? lastImageType != Target.type || lastUseSpriteMesh != Target.useSpriteMesh || lastPixelsPerUnitMultiplier != Target.pixelsPerUnitMultiplier || lastFillCenter != Target.fillCenter || lastPreserveAspect != Target.preserveAspect || (effectScalingMode == EffectScalingMode.ScreenPixels && (lastScreenUnit - imageGeometry.ScreenUnits(Target)).sqrMagnitude > .0001f)
                : lastFontMaterial != TextTarget.fontSharedMaterial || lastTextBounds != TextTarget.textBounds;
            if(targetChanged && Target!=null) ReleaseEdgeField();
            if (dirty || lastQuality != EffectiveQuality || wasPreview != ShouldRender || lastSprite != sprite || lastTexture != tex || lastRect != rect || targetChanged || lastExpand != expandSimpleMesh || lastScalingMode != effectScalingMode || lastUseSharedEffectMaterials != useSharedEffectMaterials || lastEdgeRenderingMode != edgeRenderingMode || lastUseCachedEdgeField != useCachedEdgeField)
                Refresh();
            }
            if (!Application.isPlaying && gpuShineActive) UpdateGpuClock();
            if(ShouldRender && visible) TryBuildEdgeField();
#if UNITY_EDITOR
            if(!Application.isPlaying && ShouldRender && visible && edgeFieldRequested && !edgeFieldFailed && !HasCachedEdgeField) UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
#endif
            double now=Time.realtimeSinceStartupAsDouble;
            float editorDelta=(float)Math.Min(.1,Math.Max(0,now-lastEditorTick));
            lastEditorTick=now;
            if (!ShouldRender || !visible || !(Application.isPlaying || animateInEditor)) { animationPending = 0; return; }
            if (!needsRuntimeAnimation) return;
            particleEngine.Tick(this,editorDelta);
            float dt=Application.isPlaying ? (useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime) : editorDelta;
            atmosphere.Tick(this,dt);
            if (!hasAnimatedMaterial) return;
            animationTime += dt;
            animationPending += dt;
            if (animationPending < UIEffectsQuality.Interval) return;
            animationPending = 0;
            if (renderedMaterial != null && modules != null)
                foreach(var module in modules) if(module!=null && module.enabled && QualityAllows(module) && module.Animated) module.Apply(renderedMaterial,animationTime,true);
        }

        public void Refresh()
        {
            dirty = false;
            lastQuality = EffectiveQuality;
            SyncGpuShine();
            hasAnimatedMaterial = false;
            if (modules != null) foreach (var m in modules) if (m != null && m.enabled && QualityAllows(m) && m.Animated && !(gpuShineActive && m is ShineEffect)) { hasAnimatedMaterial = true; break; }
            if(!ShouldRender || !CanUseVertexGradient()) ReleaseGradientMaterial();
            if(!ShouldRender || !WantsEdgeField() || lastSprite!=ActiveSprite || (graphic!=null && lastTexture!=graphic.mainTexture) || (TargetRect!=null && lastRect!=TargetRect.rect) || lastScalingMode!=effectScalingMode) ReleaseEdgeField();
            if (Target == null && TextTarget == null) return;
            if (IsBaked) { needsRuntimeAnimation = false; particleEngine.Release(); atmosphere.Release(); tmpAdapter.Detach(); ReleaseMaterial(); graphic.SetVerticesDirty(); graphic.SetMaterialDirty(); return; }
            particleEngine.Sync(this);
            atmosphere.Sync(this);
            needsRuntimeAnimation = hasAnimatedMaterial || (Get<ParticleEffect>()?.enabled == true && GetComponent<ModularUIParticles>()==null) || Get<LightningEffect>()?.enabled == true || Get<VolumetricLightEffect>()?.enabled == true;
            tmpAdapter.Sync(this);
            wasPreview = ShouldRender;
            lastSprite = ActiveSprite;
            lastTexture = graphic.mainTexture;
            lastRect = TargetRect.rect;
            if (Target != null) { lastImageType = Target.type; lastUseSpriteMesh = Target.useSpriteMesh; lastPixelsPerUnitMultiplier = Target.pixelsPerUnitMultiplier; lastFillCenter = Target.fillCenter; lastPreserveAspect = Target.preserveAspect; lastScreenUnit = effectScalingMode==EffectScalingMode.ScreenPixels ? imageGeometry.ScreenUnits(Target) : Vector2.one; if (ShouldRender && Target.canvas != null && UsesLayoutShader()) { Target.canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1; Target.canvas.rootCanvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1; } }
            if (TextTarget != null) { lastFontMaterial = TextTarget.fontSharedMaterial; lastTextBounds = TextTarget.textBounds; }
            lastExpand = expandSimpleMesh;
            lastScalingMode = effectScalingMode;
            lastUseSharedEffectMaterials = useSharedEffectMaterials;
            lastEdgeRenderingMode = edgeRenderingMode;
            lastUseCachedEdgeField = useCachedEdgeField;
            if (renderedMaterial != null)
            {
                ResetPreviouslyApplied(renderedMaterial);
                if (ShouldRender) { SetQualityKeywords(renderedMaterial); ConfigureGeometryUniforms(renderedMaterial); ApplyModules(renderedMaterial,AnimationTime); ConfigureGpuShine(renderedMaterial); ConfigureEdgeField(renderedMaterial); RememberModules(); }
            }
            if (TextTarget != null) TextTarget.havePropertiesChanged = true;
            graphic.SetVerticesDirty();
            graphic.SetMaterialDirty();
        }

        public void ApplySettings() => Refresh();
        public void RestartAnimation() { ResetAnimationClock(); Refresh(); particleEngine.Restart(); atmosphere.Restart(); }

        public bool PlayParticles(string id)
        {
            var separate=GetComponent<ModularUIParticles>();
            if(separate!=null)return separate.PlayPreset(id);
            var preset=ParticleSettings.Load(id);
            if(preset==null){Debug.LogWarning("Particle preset not found: "+id,this);return false;}
            var module=GetOrAdd<ParticleEffect>();module.enabled=true;module.settings=preset;Refresh();return true;
        }
        public void SetParticleTexture(Texture2D texture)
        {
            var separate=GetComponent<ModularUIParticles>();
            if(separate!=null){separate.SetTexture(texture);return;}
            particleTextureOverride = texture;
            Refresh();
        }
        public void StopParticles(){var separate=GetComponent<ModularUIParticles>();if(separate!=null)separate.StopEmission();else particleEngine.StopEmission();}
        public void ClearParticles(){var separate=GetComponent<ModularUIParticles>();if(separate!=null)separate.Clear();else particleEngine.Clear();}
        public void PauseParticles(){var separate=GetComponent<ModularUIParticles>();if(separate!=null)separate.Pause();else particleEngine.Pause();}
        public void ResumeParticles(){var separate=GetComponent<ModularUIParticles>();if(separate!=null)separate.Resume();else particleEngine.Resume();}
        public void RestartParticles(){var separate=GetComponent<ModularUIParticles>();if(separate!=null)separate.Restart();else particleEngine.Restart();}

        static Shader defaultImageShader;
        Shader ResolveShader() => IsTextTarget ? tmpAdapter.ResolveShader(tmpShaderOverride) : (shaderOverride != null ? shaderOverride : (defaultImageShader != null ? defaultImageShader : (defaultImageShader = Resources.Load<Shader>("ModularUI/UISpriteEffects"))));

        public Material GetModifiedMaterial(Material baseMaterial)
        {
            if (!ShouldRender || (Target == null && TextTarget == null) || baseMaterial == null || GetComponent<Mask>() != null) { ReleaseGradientMaterial(); ReleaseSharedEffectMaterial(); return baseMaterial; }
            if(CanUseVertexGradient() && baseMaterial.shader.name=="UI/Default")
            {
                ReleaseMaterial();
                if(gradientMaterial==null || gradientMaterial.key!=baseMaterial || gradientMaterial.material==null)
                {
                    ReleaseGradientMaterial();
                    gradientMaterial=VertexGradientMaterialCache.Acquire(baseMaterial,CopyUIState);
                }
                else CopyUIState(baseMaterial,gradientMaterial.material);
                return gradientMaterial.material;
            }
            ReleaseGradientMaterial();
            if (IsTextTarget && !tmpAdapter.Supports(baseMaterial)) { ReleaseSharedEffectMaterial(); return baseMaterial; }
            var shader = ResolveShader();
            if (shader == null || !shader.isSupported)
            {
                if (!warned) { warned = true; Debug.LogWarning("Modular UI Effects shader is missing or unsupported. Keep its Resources folder intact.",this); }
                ReleaseSharedEffectMaterial();
                return baseMaterial;
            }
            if (renderedMaterial == null || renderedMaterial.shader != shader)
            {
                ReleaseMaterial();
                renderedMaterial = new Material(shader) { name = "Modular UI Effects (instance)", hideFlags = HideFlags.HideAndDontSave };
            }
            ResetPreviouslyApplied(renderedMaterial);
            CopyUIState(baseMaterial, renderedMaterial);
            SetQualityKeywords(renderedMaterial);
            if (IsTextTarget) tmpAdapter.CopyFontState(baseMaterial, renderedMaterial);
            ConfigureGeometryUniforms(renderedMaterial);
            ApplyModules(renderedMaterial, AnimationTime);
            ConfigureGpuShine(renderedMaterial);
            ConfigureEdgeField(renderedMaterial);
            RememberModules();
            if (!CanShareEffectMaterial(baseMaterial)) { ReleaseSharedEffectMaterial(); return renderedMaterial; }
            var key = SharedEffectMaterialCache.CreateKey(renderedMaterial);
            if (sharedEffectMaterial != null && sharedEffectMaterial.material != null && sharedEffectMaterial.key.Equals(key)) return sharedEffectMaterial.material;
            var next = SharedEffectMaterialCache.Acquire(key, renderedMaterial);
            ReleaseSharedEffectMaterial();
            sharedEffectMaterial = next;
            return next.material;
        }

        bool CanShareEffectMaterial(Material source)
        {
            if (!useSharedEffectMaterials || hasAnimatedMaterial || shaderOverride != null || tmpShaderOverride != null || renderedMaterial == null) return false;
            if (Target != null && (Target.GetType() != typeof(Image) || source.shader.name != "UI/Default")) return false;
            if (Target != null && ActiveSprite != null && ActiveSprite.associatedAlphaSplitTexture != null) return false;
            if (IsTextTarget)
            {
                var g = Get<GradientEffect>();
                if (g != null && g.enabled && g.ResolvedTextMapping == GradientMapping.EntireGraphic) return false;
                if (Get<ShineEffect>()?.enabled == true || Get<DissolveEffect>()?.enabled == true || Get<LiquidGlassEffect>()?.enabled == true) return false;
            }
            var name = renderedMaterial.shader.name;
            return name == "ModularUI/SpriteEffects" || name == "ModularUI/TMPUIEffects";
        }
        void ReleaseSharedEffectMaterial()
        {
            SharedEffectMaterialCache.Release(sharedEffectMaterial);
            sharedEffectMaterial = null;
        }
        void CheckSharedGeometry()
        {
            if (sharedEffectMaterial != null && renderedMaterial != null && !sharedEffectMaterial.key.Equals(SharedEffectMaterialCache.CreateKey(renderedMaterial))) dirty = true;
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
            imageGeometry.Apply(m, effectScalingMode);
        }

        bool CanUseVertexGradient()
        {
            var image=Target;
            if(!useVertexGradient || image==null || image.GetType()!=typeof(Image) || shaderOverride!=null || image.material==null || image.material.shader.name!="UI/Default" || !VertexGradientMaterialCache.Supported) return false;
            if(image.type!=Image.Type.Simple && image.type!=Image.Type.Sliced) return false;
            var sprite=ActiveSprite;
            if(sprite!=null && sprite.associatedAlphaSplitTexture!=null)return false;
            var g=Get<GradientEffect>();
            if(g==null || !g.enabled || g.strength<=0 || g.preserveSourceEdge>0 || (g.style!=GradientStyle.Vertical && g.style!=GradientStyle.Horizontal)) return false;
            if(modules!=null)foreach(var m in modules)
            {
                if(m==null || !m.enabled || !QualityAllows(m) || m==g)continue;
                if(m is ParticleEffect || m is LightningEffect || m is VolumetricLightEffect)continue;
                if(m is ColorEffect c && c.tint==Color.white && c.replaceColor==0 && c.saturation==1 && c.brightness==1 && c.contrast==1 && c.opacity==1)continue;
                return false;
            }
            foreach(var behaviour in GetComponents<MonoBehaviour>())
                if(behaviour!=null && behaviour!=this && behaviour!=image && behaviour.isActiveAndEnabled && (behaviour is IMaterialModifier || behaviour is IMeshModifier))return false;
            return true;
        }
        void WriteVertexGradient(VertexHelper vh)
        {
            var g=Get<GradientEffect>();if(g==null || vh.currentVertCount==0)return;
            int axis=g.style==GradientStyle.Horizontal?0:1;
            UIVertex v=default;
            float min=float.MaxValue,max=float.MinValue;
            for(int i=0;i<vh.currentVertCount;i++){vh.PopulateUIVertex(ref v,i);min=Mathf.Min(min,v.position[axis]);max=Mathf.Max(max,v.position[axis]);}
            Color bottom=g.bottom,top=g.top;
            if(QualitySettings.activeColorSpace==ColorSpace.Linear){bottom=bottom.linear;top=top.linear;}
            float strength=Mathf.Clamp01(g.strength)*(g.replaceTextureColor?1:-1);
            for(int i=0;i<vh.currentVertCount;i++)
            {
                vh.PopulateUIVertex(ref v,i);
                var c=Color.Lerp(bottom,top,Mathf.Clamp01((v.position[axis]-min)/Mathf.Max(max-min,.0001f)));
                v.uv1=new Vector4(c.r,c.g,c.b,strength);vh.SetUIVertex(v,i);
            }
        }
        void ReleaseGradientMaterial()
        {
            VertexGradientMaterialCache.Release(gradientMaterial);gradientMaterial=null;
        }
        float EdgeRadius()
        {
            var o=Get<OutlineEffect>();var g=Get<GlowEffect>();
            float a=o!=null && o.enabled && o.color.a>0?Mathf.Clamp(o.width,0,16):0;
            float b=g!=null && g.enabled && g.color.a>0 && (g.intensity>0 || g.innerIntensity>0)?Mathf.Clamp(g.radius,0,24):0;
            var shadow=Get<ShadowEffect>();var bevel=Get<BevelEffect>();var bezel=Get<BezelEffect>();
            float c=shadow!=null && shadow.enabled && shadow.color.a>0 ? shadow.Padding : 0;
            float d=bevel!=null && bevel.enabled && bevel.depth>0 ? Mathf.Clamp(bevel.thickness,0,32) : 0;
            float e=bezel!=null && bezel.enabled && bezel.color.a>0 ? bezel.TotalThickness : 0;
            return Mathf.Max(Mathf.Max(a,b),Mathf.Max(c,Mathf.Max(d,e)));
        }
        bool WantsEdgeField() => useCachedEdgeField && edgeRenderingMode != EdgeRenderingMode.LegacyQuality && (Get<ExtrusionEffect>()?.enabled != true) && Target!=null && shaderOverride==null && (effectScalingMode==EffectScalingMode.UILayoutUnits || effectScalingMode==EffectScalingMode.Relative) && EdgeRadius()>0;
        bool NeedsLegacyDepth() => Get<BevelEffect>()?.enabled == true || Get<BezelEffect>()?.enabled == true || Get<ExtrusionEffect>()?.enabled == true;
        void RequestEdgeField()
        {
            if(!WantsEdgeField() || !imageGeometry.TryEdgeFieldKey(Target,ActiveSprite,effectScalingMode,EdgeRadius(),out var key)){ReleaseEdgeField();return;}
            if(edgeFieldRequested && edgeFieldKey.Equals(key))return;
            ReleaseEdgeField();edgeFieldKey=key;edgeFieldRequested=true;edgeFieldSince=Time.realtimeSinceStartupAsDouble;
#if UNITY_EDITOR
            if(!Application.isPlaying)UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
#endif
        }
        void TryBuildEdgeField()
        {
            if(!edgeFieldRequested || edgeFieldFailed || HasCachedEdgeField || Time.realtimeSinceStartupAsDouble-edgeFieldSince<.08)return;
            var result=SpriteEdgeFieldCache.Acquire(edgeFieldKey,out edgeField);
            if(result==SpriteEdgeFieldCache.Result.Unsupported)edgeFieldFailed=true;
            if(result==SpriteEdgeFieldCache.Result.Success)
            {
                if(renderedMaterial!=null)ConfigureEdgeField(renderedMaterial);
                dirty = true;
#if UNITY_EDITOR
                if(!Application.isPlaying)UnityEditor.SceneView.RepaintAll();
#endif
            }
        }
        void ReleaseEdgeField()
        {
            SpriteEdgeFieldCache.Release(edgeField);edgeField=null;edgeFieldRequested=false;edgeFieldFailed=false;
            if(renderedMaterial!=null)ConfigureEdgeField(renderedMaterial);
        }
        void ConfigureEdgeField(Material m)
        {
            if(!m.HasProperty("_FxEdgeField"))return;
            if(HasCachedEdgeField && WantsEdgeField() && imageGeometry.TryEdgeFieldKey(Target,ActiveSprite,effectScalingMode,EdgeRadius(),out var key) && key.Equals(edgeFieldKey))
            {
                m.SetTexture("_FxEdgeField",edgeField.texture);m.SetVector("_FxEdgeFieldUV",edgeField.uv);m.SetFloat("_FxEdgeFieldRange",edgeField.range);
                m.EnableKeyword("MODULAR_FX_EDGE_FIELD");
                SetQualityKeywords(m);
            }
            else {m.DisableKeyword("MODULAR_FX_EDGE_FIELD");m.SetTexture("_FxEdgeField",Texture2D.whiteTexture);
                if(m.shader.name=="ModularUI/SpriteEffects" && (Get<ShadowEffect>()?.enabled==true || Get<BevelEffect>()?.enabled==true || Get<BezelEffect>()?.enabled==true))m.DisableKeyword("MODULAR_FX_EDGE_ONLY");}
        }
        static float Clock(bool unscaled)=>unscaled?Time.unscaledTime:Time.time;
        static void UpdateGpuClock()
        {
            if(gpuClockFrame==Time.frameCount)return;
            gpuClockFrame=Time.frameCount;Shader.SetGlobalVector("_ModularUIFxTime",new Vector4(Time.time,Time.unscaledTime,0,0));
        }
        void StopGpuShine(){if(gpuShineActive)animationTime=AnimationTime;gpuShineActive=false;}
        void ResetAnimationClock(){animationTime=0;if(gpuShineActive)gpuShineOrigin=gpuShineSynchronized?0:Clock(gpuShineUnscaled);}
        void SyncGpuShine()
        {
            var shine=Get<ShineEffect>();
            bool active=useGpuShine && Application.isPlaying && ShouldRender && shaderOverride==null && tmpShaderOverride==null && shine!=null && shine.enabled && shine.Animated;
            if(active && modules!=null)foreach(var m in modules)if(m!=null && m!=shine && m.enabled && QualityAllows(m) && m.Animated){active=false;break;}
            if(gpuShineActive && (!active || gpuShineUnscaled!=useUnscaledTime || gpuShineSynchronized!=synchronizeGpuShine))StopGpuShine();
            if(active && !gpuShineActive){gpuShineUnscaled=useUnscaledTime;gpuShineSynchronized=synchronizeGpuShine;gpuShineOrigin=gpuShineSynchronized?0:Clock(gpuShineUnscaled)-animationTime;gpuShineActive=true;}
            if(gpuShineActive)UpdateGpuClock();
        }
        void ConfigureGpuShine(Material m)
        {
            if(!m.HasProperty("_FxShineClock"))return;
            var shine=Get<ShineEffect>();
            m.SetVector("_FxShineClock",gpuShineActive && shine!=null?new Vector4(1,shine.cyclesPerSecond,shine.phase-gpuShineOrigin*shine.cyclesPerSecond,gpuShineUnscaled?1:0):Vector4.zero);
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
            foreach (var module in modules) if (module != null) module.Apply(material,time,module.enabled && QualityAllows(module));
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
            ReleaseSharedEffectMaterial();
            appliedModules.Clear();
            if (renderedMaterial == null) return;
            if (Application.isPlaying) Destroy(renderedMaterial); else DestroyImmediate(renderedMaterial);
            renderedMaterial = null;
        }

        public float RequiredPadding()
        {
            float pad = 0;
            if (modules != null) foreach (var module in modules) if (module != null && module.enabled && QualityAllows(module)) pad = Mathf.Max(pad,module.Padding);
            return Mathf.Clamp(pad,0,64);
        }

        bool UsesLayoutShader()
        {
            var shader = ResolveShader();
            return shader != null && shader.isSupported && shader.name == "ModularUI/SpriteEffects";
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!ShouldRender || Target == null || GetComponent<Mask>() != null) return;
            if(CanUseVertexGradient()) { ReleaseEdgeField(); imageGeometry.Build(Target,vh,SpatialSupported,effectScalingMode,false,0); WriteVertexGradient(vh); return; }
            if (UsesLayoutShader())
            {
                var previousGeometry = imageGeometry.State;
                var previousEdge = edgeField;
                imageGeometry.Build(Target, vh, SpatialSupported, effectScalingMode, expandSimpleMesh, RequiredPadding());
                RequestEdgeField();
                if (renderedMaterial != null && (!previousGeometry.Equals(imageGeometry.State) || previousEdge != edgeField)) { imageGeometry.Apply(renderedMaterial, effectScalingMode); ConfigureEdgeField(renderedMaterial); CheckSharedGeometry(); }
                return;
            }
            ReleaseEdgeField();
            ModifyLegacyMesh(vh);
        }

        void ModifyLegacyMesh(VertexHelper vh)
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
        public void ResetEffects() { modules=SpriteEffectRegistry.Defaults(); ResetAnimationClock(); Refresh(); }
        public string ExportJson() => EffectPresetData.Write(modules ?? new List<SpriteEffectModule>());
        [SerializeField, HideInInspector] string appliedEffectName;
        [SerializeField, HideInInspector] string appliedEffectSnapshot;
        public string CurrentPreset => !string.IsNullOrEmpty(appliedEffectName) && appliedEffectSnapshot == ExportJson() ? appliedEffectName : "Custom";
        public bool LoadJson(string json, string presetName = null)
        {
            try { var next=EffectPresetData.Read(json); modules=next; ResetAnimationClock(); Refresh(); appliedEffectName=presetName; appliedEffectSnapshot=string.IsNullOrEmpty(presetName)?null:ExportJson(); return true; }
            catch(Exception e) { Debug.LogWarning("Cannot load sprite effects: "+e.Message,this);return false; }
        }
        public bool ApplyPreset(SpriteEffectPreset preset) => preset!=null && LoadJson(preset.json, preset.name);
        public bool ApplyPreset(string name)
        {
            string original=name;name=PresetNames.Canonical(name);
            var asset=Resources.Load<SpriteEffectPreset>("ModularUI/Presets/"+name);
            if(asset!=null)return ApplyPreset(asset);
            var text=Resources.Load<TextAsset>("ModularUI/Presets/"+name);
            if(text!=null)return LoadJson(text.text, name);
            if(original!=name)
            {
                asset=Resources.Load<SpriteEffectPreset>("ModularUI/Presets/"+original);if(asset!=null)return ApplyPreset(asset);
                text=Resources.Load<TextAsset>("ModularUI/Presets/"+original);if(text!=null)return LoadJson(text.text, name);
            }
            Debug.LogWarning("Effect preset not found: "+name,this);return false;
        }
        public Material CreateSnapshotMaterial(float time, bool layout = false)
        {
            var shader=ResolveShader();
            if(shader==null||!shader.isSupported||Target==null)return null;
            var material=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
            ConfigureGeometryUniforms(material);ApplyModules(material,time);
            if (!layout && material.HasProperty("_FxLayoutMapping")) material.SetFloat("_FxLayoutMapping",0);
            material.SetColor("_BakeTint",Target.color);
            return material;
        }
    }
}
