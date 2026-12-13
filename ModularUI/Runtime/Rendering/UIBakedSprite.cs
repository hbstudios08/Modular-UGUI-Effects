using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;

namespace ModularUIEffects
{
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Image))]
    [AddComponentMenu("UI/Effects/Baked Sprite")]
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, sourceNamespace: "ModularUIEffects", sourceAssembly: null, sourceClassName: "UITintableSprite")]
    public sealed class UIBakedSprite : BaseMeshEffect
    {
        [SerializeField] Color borderColor = new Color(1f,.8f,.3f,1f);
        [SerializeField, Range(0,1)] float highlightStrength = 1;
        [SerializeField] Color highlightColor = Color.white;
        [SerializeField, Range(0,1)] float shadowStrength = 1;
        [SerializeField, Range(0.25f,2)] float lightingContrast = 1;
        [SerializeField, Range(0,2)] float fillBrightness = 1;
        [SerializeField, Range(0,2)] float fillSaturation = 1;
        [SerializeField, Range(0,2)] float borderBrightness = 1;
        [SerializeField] bool adaptiveHighlights;
        [SerializeField] bool borderEnabled=true;
        [SerializeField, Range(0,1)] float borderStrength=1;
        [SerializeField] bool bevelLightingEnabled=true;
        public BakedShine shine=new BakedShine();
        public bool BorderEnabled { get=>borderEnabled; set {borderEnabled=value;Refresh();} }
        public float BorderStrength { get=>borderStrength; set {borderStrength=Mathf.Clamp01(value);Refresh();} }
        public bool BevelLightingEnabled { get=>bevelLightingEnabled; set {bevelLightingEnabled=value;Refresh();} }
        public void ApplyShinePreset(BakedShinePreset value){shine.Apply(value);Refresh();}

        public BakedGradient fillGradient = new BakedGradient();
        public BakedGradient borderGradient = new BakedGradient();
        [SerializeField] BakedPalette palette;
        [SerializeField, HideInInspector] BakedPalette appliedPalette;
        [SerializeField, HideInInspector] bool stylePaletteAssigned;
        [SerializeField, HideInInspector] string generatedPalette;
        public string GeneratedPalette => generatedPalette;
        public string AppliedStyleName => appliedStyleName;
        public BakedPalette SelectedPalette => !stylePaletteAssigned && palette == BakedPalette.Custom ? ModularPresetLibrary.StylePalette(null, appliedStyleName) : palette;
        public void ApplyPalette(BakedPalette value)
        {
            generatedPalette=null; stylePaletteAssigned=true; appliedStyleName=null; appliedStyleSnapshot=null;
            palette=appliedPalette=value;
            hasDefaultBorderSnapshot=false;
            if(value==BakedPalette.Custom)return;
            BakedGradient.ApplyPalette(value,fillGradient,borderGradient,out Color fill,out Color edge);
            FillColor=fill;BorderColor=edge;
            defaultBorderSnapshot=BakedBorderData.PaletteDefault(value);hasDefaultBorderSnapshot=true;
            ApplyBorderPreset(BakedBorderPreset.Default);
        }
        [ContextMenu("Reapply Selected Palette")]
        void ReapplyPalette()
        {
            if(!string.IsNullOrEmpty(generatedPalette))
            {
                var p=ModularUIColorPalette.Load(generatedPalette);
                if(p==null)return;
                var role=ModularPaletteRole.Panel;
                foreach(ModularPaletteRole r in System.Enum.GetValues(typeof(ModularPaletteRole)))
                    if(appliedStyleName==p.StyleName(r))role=r;
                ImportStyleJson(p.StyleJson(role),p.StyleName(role));return;
            }
            ApplyPalette(palette);
        }
        [System.Serializable]
        public sealed class StyleData
        {
            public int version=1;
            public string generatedPalette;
            public Color fill=Color.white,border=Color.white,highlightColor=Color.white;
            public float highlight=1,shadow=1,contrast=1,brightness=1,saturation=1,borderBrightness=1,borderStrength=1;
            public bool adaptive,borderEnabled=true,bevelLighting=true;
            public BakedGradient fillGradient=new BakedGradient(),borderGradient=new BakedGradient();
            public BakedShine shine=new BakedShine();
        }
        public string ExportStyleJson()
        {
            return JsonUtility.ToJson(new StyleData{fill=FillColor,border=borderColor,highlightColor=highlightColor,highlight=highlightStrength,shadow=shadowStrength,contrast=lightingContrast,brightness=fillBrightness,saturation=fillSaturation,borderBrightness=borderBrightness,borderStrength=borderStrength,adaptive=adaptiveHighlights,borderEnabled=borderEnabled,bevelLighting=bevelLightingEnabled,fillGradient=fillGradient,borderGradient=borderGradient,shine=shine},true);
        }
        [SerializeField, HideInInspector] string appliedStyleName;
        [SerializeField, HideInInspector] string appliedStyleSnapshot;
        [SerializeField, HideInInspector] BakedBorderData defaultBorderSnapshot;
        [SerializeField, HideInInspector] bool hasDefaultBorderSnapshot;
        BakedBorderData DefaultBorder()
        {
            if(hasDefaultBorderSnapshot && defaultBorderSnapshot != null && defaultBorderSnapshot.gradient != null) return defaultBorderSnapshot;
            if(!string.IsNullOrEmpty(appliedStyleSnapshot))
            {
                var data=JsonUtility.FromJson<StyleData>(appliedStyleSnapshot);
                if(data != null && data.borderGradient != null) return BakedBorderData.FromStyle(data);
            }
            return BakedBorderData.PaletteDefault(SelectedPalette);
        }
        public BakedBorderPreset CurrentBorderPreset => DefaultBorder().Identify(BakedBorderData.Capture(borderColor,borderGradient,borderStrength,borderBrightness));
        public void ApplyBorderPreset(BakedBorderPreset preset)
        {
            if(preset == BakedBorderPreset.Custom) return;
            var data=DefaultBorder().Resolve(preset);
            borderColor=data.color; borderGradient=data.gradient; borderStrength=data.strength; borderBrightness=data.brightness;
            Refresh();
        }
        bool SnapshotMatches()
        {
            if(string.IsNullOrEmpty(appliedStyleSnapshot))return false;
            if(appliedStyleSnapshot==ExportStyleJson())return true;
            try {return JsonUtility.ToJson(JsonUtility.FromJson<StyleData>(appliedStyleSnapshot),true)==ExportStyleJson();}
            catch(System.ArgumentException){return false;}
        }
        public string CurrentPreset => !string.IsNullOrEmpty(appliedStyleName) && SnapshotMatches() ? appliedStyleName : "Custom";
        public void ImportStyleJson(string json, string presetName = null)
        {
            var data=new StyleData();JsonUtility.FromJsonOverwrite(json,data);
            if(data.version!=1||data.fillGradient==null||data.borderGradient==null||data.shine==null)throw new System.ArgumentException("Invalid baked style.");
            generatedPalette=data.generatedPalette;stylePaletteAssigned=true;palette=appliedPalette=ModularPresetLibrary.StylePalette(json,presetName);FillColor=data.fill;borderColor=data.border;highlightColor=data.highlightColor;
            highlightStrength=Mathf.Clamp01(data.highlight);shadowStrength=Mathf.Clamp01(data.shadow);lightingContrast=Mathf.Clamp(data.contrast,.25f,2);fillBrightness=Mathf.Clamp(data.brightness,0,2);fillSaturation=Mathf.Clamp(data.saturation,0,2);borderBrightness=Mathf.Clamp(data.borderBrightness,0,2);borderStrength=Mathf.Clamp01(data.borderStrength);adaptiveHighlights=data.adaptive;borderEnabled=data.borderEnabled;bevelLightingEnabled=data.bevelLighting;
            defaultBorderSnapshot=BakedBorderData.FromStyle(data);hasDefaultBorderSnapshot=true;
            fillGradient=data.fillGradient;borderGradient=data.borderGradient;shine=data.shine;shine.SyncPreset();Refresh();
            appliedStyleName=presetName;appliedStyleSnapshot=string.IsNullOrEmpty(presetName)?null:ExportStyleJson();
        }
#if UNITY_EDITOR
        [ContextMenu("Save Baked Style JSON")]
        void SaveStyle()
        {
            var path=UnityEditor.EditorUtility.SaveFilePanel("Save baked style",Application.dataPath,gameObject.name+"_TintStyle","json");if(string.IsNullOrEmpty(path))return;var data=JsonUtility.FromJson<StyleData>(ExportStyleJson());data.generatedPalette=generatedPalette;System.IO.File.WriteAllText(path,ModularPresetLibrary.WithPalette(JsonUtility.ToJson(data,true),SelectedPalette));UnityEditor.AssetDatabase.Refresh();
        }
        [ContextMenu("Load Baked Style JSON")]
        void LoadStyle()
        {
            var path=UnityEditor.EditorUtility.OpenFilePanel("Load baked style",Application.dataPath,"json");if(string.IsNullOrEmpty(path))return;
            UnityEditor.Undo.RecordObjects(new UnityEngine.Object[]{this,graphic},"Load baked style");try{ImportStyleJson(System.IO.File.ReadAllText(path));UnityEditor.EditorUtility.SetDirty(this);UnityEditor.EditorUtility.SetDirty(graphic);}catch(System.Exception e){Debug.LogError(e.Message,this);}
        }
#endif
        [SerializeField, HideInInspector] Material previousMaterial;
        static Material sharedMaterial;
        static int users;
        bool registered;
        Material hybridMaterial;
        Vector4 hybridPulse, hybridDissolve, hybridRect;
        Color hybridEdge;
        public void ConfigureHybrid(PulseEffect pulse, DissolveEffect dissolve)
        {
            if (!registered || !graphic) return;
            var p = pulse != null && pulse.enabled ? new Vector4(Mathf.Clamp01(pulse.minimumOpacity), Mathf.Clamp(pulse.minimumBrightness,0,3), Mathf.Clamp(pulse.maximumBrightness,0,3), pulse.cyclesPerSecond) : new Vector4(1,1,1,0);
            var d = dissolve != null && dissolve.enabled ? new Vector4(Mathf.Clamp01(dissolve.amount), Mathf.Clamp(dissolve.edgeWidth,.005f,.3f), Mathf.Clamp(dissolve.cellCount,2,128),0) : new Vector4(0,.04f,32,0);
            var e = dissolve != null ? dissolve.edgeColor : Color.clear;
            var r = graphic.rectTransform.rect;
            var rect = new Vector4(r.xMin,r.yMin,r.width,r.height);
            if (hybridMaterial && p == hybridPulse && d == hybridDissolve && e == hybridEdge && rect == hybridRect) return;
            ClearHybrid();
            var shader = Resources.Load<Shader>("ModularUI/HybridSprite");
            if (!shader || !shader.isSupported) { Debug.LogWarning("Hybrid shader unavailable; using baked rendering.",this); return; }
            hybridPulse=p; hybridDissolve=d; hybridEdge=e; hybridRect=rect;
            hybridMaterial=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
            hybridMaterial.SetVector("_HybridPulse",p); hybridMaterial.SetVector("_DissolveParams",d);
            hybridMaterial.SetColor("_DissolveColor",e); hybridMaterial.SetVector("_HybridRect",rect);
            graphic.material=hybridMaterial; graphic.SetMaterialDirty();
        }
        public void ClearHybrid()
        {
            if (!hybridMaterial) return;
            if (graphic && graphic.material==hybridMaterial) { graphic.material=sharedMaterial; graphic.SetMaterialDirty(); }
            if(Application.isPlaying)Destroy(hybridMaterial);else DestroyImmediate(hybridMaterial);
            hybridMaterial=null;
        }
        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            if(hybridMaterial && graphic)
            {
                var owner=GetComponent<ModularUIImage>();
                if(owner && owner.isActiveAndEnabled) ConfigureHybrid(owner.pulse,owner.dissolve);
            }
        }
        public Color FillColor { get => graphic.color; set => graphic.color=value; }
        public Color BorderColor { get => borderColor; set { borderColor=value; Refresh(); } }
        public float HighlightStrength { get => highlightStrength; set { highlightStrength=Mathf.Clamp01(value); Refresh(); } }
        public Color HighlightColor { get => highlightColor; set { highlightColor=value; Refresh(); } }
        public float ShadowStrength { get => shadowStrength; set { shadowStrength=Mathf.Clamp01(value); Refresh(); } }
        public float LightingContrast { get => lightingContrast; set { lightingContrast=Mathf.Clamp(value,.25f,2); Refresh(); } }
        public float FillBrightness { get => fillBrightness; set { fillBrightness=Mathf.Clamp(value,0,2); Refresh(); } }
        public float FillSaturation { get => fillSaturation; set { fillSaturation=Mathf.Clamp(value,0,2); Refresh(); } }
        public float BorderBrightness { get => borderBrightness; set { borderBrightness=Mathf.Clamp(value,0,2); Refresh(); } }
        public bool AdaptiveHighlights { get => adaptiveHighlights; set { adaptiveHighlights=value; Refresh(); } }
        public void Refresh() { if(graphic!=null)graphic.SetVerticesDirty(); }
        void EnableChannels()
        {
            var canvas=graphic!=null?graphic.canvas:null;
            if(canvas!=null)
            {
                var channels=AdditionalCanvasShaderChannels.TexCoord1|AdditionalCanvasShaderChannels.TexCoord2|AdditionalCanvasShaderChannels.TexCoord3;
                canvas.additionalShaderChannels|=channels;
                if(canvas.rootCanvas!=null)canvas.rootCanvas.additionalShaderChannels|=channels;
            }
        }
        protected override void OnEnable()
        {
            base.OnEnable();
            var fx=GetComponent<UISpriteEffects>();
            if(fx!=null&&fx.enabled){Debug.LogWarning("Disable Modular Sprite Effects before enabling Baked Sprite.",this);enabled=false;return;}
            if(sharedMaterial==null)
            {
                var shader=Resources.Load<Shader>("ModularUI/BakedSprite");
                if(shader==null||!shader.isSupported){Debug.LogError("Baked Sprite shader unavailable.",this);enabled=false;return;}
                sharedMaterial=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
            }
            if(graphic.material!=sharedMaterial)previousMaterial=graphic.material;
            graphic.material=sharedMaterial;users++;registered=true;EnableChannels();Refresh();
            var owner=GetComponent<ModularUIImage>();
            if(owner && owner.Initialized && owner.isActiveAndEnabled && owner.ResolveMode()==ModularImageMode.Hybrid) ConfigureHybrid(owner.pulse,owner.dissolve);
        }
        protected override void OnDisable()
        {
            ClearHybrid();
            if(registered)
            {
                if(graphic!=null&&graphic.material==sharedMaterial)graphic.material=previousMaterial==graphic.defaultMaterial?null:previousMaterial;
                registered=false;users=Mathf.Max(0,users-1);
                if(users==0&&sharedMaterial!=null){if(Application.isPlaying)Destroy(sharedMaterial);else DestroyImmediate(sharedMaterial);sharedMaterial=null;}
            }
            base.OnDisable();
        }
        protected override void OnCanvasHierarchyChanged(){base.OnCanvasHierarchyChanged();EnableChannels();}
#if UNITY_EDITOR
        protected override void OnValidate(){base.OnValidate();if(palette!=appliedPalette && graphic!=null)ApplyPalette(palette);if(shine!=null)shine.SyncPreset();Refresh();}
#endif
        readonly List<UIVertex> stream=new List<UIVertex>();
        readonly List<UIVertex> low=new List<UIVertex>(8);
        readonly List<UIVertex> high=new List<UIVertex>(8);
        readonly List<UIVertex> parts=new List<UIVertex>();
        Vector2 Local(UIVertex v,Rect r)=>new Vector2((v.position.x-r.xMin)/Mathf.Max(.0001f,r.width),(v.position.y-r.yMin)/Mathf.Max(.0001f,r.height));
        static UIVertex Interpolate(UIVertex a,UIVertex b,float t)
        {
            a.position=Vector3.LerpUnclamped(a.position,b.position,t);a.color=Color32.Lerp(a.color,b.color,t);
            a.uv0=Vector4.LerpUnclamped(a.uv0,b.uv0,t);a.uv1=Vector4.LerpUnclamped(a.uv1,b.uv1,t);
            a.uv2=Vector4.LerpUnclamped(a.uv2,b.uv2,t);a.uv3=Vector4.LerpUnclamped(a.uv3,b.uv3,t);
            a.normal=Vector3.LerpUnclamped(a.normal,b.normal,t);a.tangent=Vector4.LerpUnclamped(a.tangent,b.tangent,t);return a;
        }
        void Split(List<UIVertex> input,List<UIVertex> result,BakedGradient g,Rect r,float stop)
        {
            result.Clear();
            for(int i=0;i<input.Count;i+=3)
            {
                low.Clear();high.Clear();
                for(int j=0;j<3;j++)
                {
                    var a=input[i+j];var b=input[i+(j+1)%3];float da=g.Position(Local(a,r))-stop,db=g.Position(Local(b,r))-stop;
                    if(da<=0)low.Add(a);if(da>=0)high.Add(a);
                    if((da<0&&db>0)||(da>0&&db<0)){var v=Interpolate(a,b,da/(da-db));low.Add(v);high.Add(v);}
                }
                Triangulate(low,result);Triangulate(high,result);
            }
        }
        static void Triangulate(List<UIVertex> p,List<UIVertex> result){for(int i=1;i+1<p.Count;i++){result.Add(p[0]);result.Add(p[i]);result.Add(p[i+1]);}}
        UIVertex Shade(UIVertex v,Rect r,Color c,Color h,bool linear)
        {
            Vector2 pos=Local(v,r);
            if(fillGradient.mode!=BakedGradientMode.Solid)v.color=fillGradient.Evaluate(v.color,pos);
            var edge=borderGradient.Evaluate(c,pos,linear);
            v.uv1=new Vector4(edge.r,edge.g,edge.b,BakedShine.PackBorder(borderBrightness,borderEnabled?borderStrength:0));
            v.uv2=new Vector4(highlightStrength,shadowStrength,bevelLightingEnabled?lightingContrast:-lightingContrast,fillBrightness);
            v.uv0=new Vector4(v.uv0.x,v.uv0.y,shine!=null?shine.Position(pos):0,shine!=null?shine.Pack():0);
            v.uv3=new Vector4(h.r,h.g,h.b,(adaptiveHighlights?-1f:1f)*(1+fillSaturation));return v;
        }
        public override void ModifyMesh(VertexHelper vh)
        {
            if(!IsActive()||!registered)return;
            EnableChannels();
            var c=borderColor;var h=highlightColor;bool linear=QualitySettings.activeColorSpace==ColorSpace.Linear;
            if(linear){c=c.linear;h=h.linear;}
            Rect r=graphic.rectTransform.rect;
            if((fillGradient.Metallic||borderGradient.Metallic)&&vh.currentVertCount<=256)
            {
                stream.Clear();vh.GetUIVertexStream(stream);
                foreach(var g in new[]{fillGradient,borderGradient})if(g.Metallic)foreach(float stop in BakedGradient.Stops)
                {
                    Split(stream,parts,g,r,stop);
                    if(parts.Count>12000)break;
                    stream.Clear();stream.AddRange(parts);
                }
                for(int i=0;i<stream.Count;i++)stream[i]=Shade(stream[i],r,c,h,linear);
                vh.Clear();vh.AddUIVertexTriangleStream(stream);return;
            }
            var v=new UIVertex();
            for(int i=0;i<vh.currentVertCount;i++){vh.PopulateUIVertex(ref v,i);v=Shade(v,r,c,h,linear);vh.SetUIVertex(v,i);}
        }
    }
}
