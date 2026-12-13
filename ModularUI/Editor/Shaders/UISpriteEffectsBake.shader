Shader "Hidden/ModularUI/SpriteEffectsBake"
{
    Properties
    {
        [HideInInspector] _GlassBackdrop ("Glass Backdrop", 2D) = "white" {}
        [HideInInspector] _GlassHasBackdrop ("Glass Has Backdrop", Float) = 0
        [HideInInspector] _GlassParams ("Glass Params", Vector) = (0,.72,12,5)
        [HideInInspector] _GlassEdge ("Glass Edge", Vector) = (.12,.18,.85,.2)
        [HideInInspector] _GlassMotion ("Glass Motion", Vector) = (0,0,1,0)
        [HideInInspector] _GlassTint ("Glass Tint", Color) = (.75,.88,1,1)

        [HideInInspector] _BevelLighting ("Bevel Lighting", Vector) = (0,.15,.75,.65)
        [HideInInspector] _BevelLightingShape ("Bevel Lighting Shape", Vector) = (.6981317,18,0,0)
        [HideInInspector] _BevelProfileParams ("Bevel Profile", Vector) = (0,.12,.5,.5)
        [HideInInspector] _BevelSpecular ("Bevel Specular", Float) = 0
        [HideInInspector] _BevelParams ("Bevel", Vector) = (0,0,0,0)
        [HideInInspector] _BevelAngle ("Bevel Angle", Float) = 2.35619
        [HideInInspector] _BevelHighlight ("Bevel Highlight", Color) = (1,1,1,1)
        [HideInInspector] _BevelShadow ("Bevel Shadow", Color) = (0,0,0,1)
        [HideInInspector] _BezelParams ("Bezel", Vector) = (0,0,0,0)
        [HideInInspector] _BezelColor ("Bezel Color", Color) = (1,.7,.2,1)
        [HideInInspector] _BezelHighlight ("Bezel Highlight", Color) = (1,1,1,1)
        [HideInInspector] _BezelShadow ("Bezel Shadow", Color) = (.3,.15,0,1)
        [HideInInspector] _ExtrudeParams ("Extrusion", Vector) = (0,0,0,0)
        [HideInInspector] _ExtrudeColor ("Extrusion Color", Color) = (.3,.15,0,1)

        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [HideInInspector] _TextureSampleAdd ("Texture Sample Add", Vector) = (0,0,0,0)
        _Color ("UI Tint", Color) = (1,1,1,1)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
        [HideInInspector] _SpriteBounds ("Sprite UV Bounds", Vector) = (0,0,1,1)
        [HideInInspector] _FxScalingMode ("Effect Scaling", Float) = 0
        [HideInInspector] _FxLayoutSize ("Layout Size", Vector) = (1,1,0,0)
        [HideInInspector] _FxInnerLayout ("Inner Layout", Vector) = (0,0,1,1)
        [HideInInspector] _FxOuterUV ("Outer UV", Vector) = (0,0,1,1)
        [HideInInspector] _FxInnerUV ("Inner UV", Vector) = (0,0,1,1)
        [HideInInspector] _FxLayoutMapping ("Layout Sampling", Float) = 0
        [HideInInspector] _LocalRect ("Local Rect", Vector) = (0,0,1,1)
        [HideInInspector] _SpatialAllowed ("Spatial Allowed", Float) = 1
        [HideInInspector] _FxTint ("Effect Tint", Color) = (1,1,1,1)
        [HideInInspector] _FxColorParams ("Color Params", Vector) = (0,1,1,1)
        [HideInInspector] _FxOpacity ("Opacity", Float) = 1
        [HideInInspector] _FxPreserveEdge ("Preserve Source Edge", Float) = 0
        [HideInInspector] _GradTop ("Gradient Top", Color) = (1,1,1,1)
        [HideInInspector] _GradBottom ("Gradient Bottom", Color) = (1,1,1,1)
        [HideInInspector] _GradDark ("Gradient Dark", Color) = (1,1,1,1)
        [HideInInspector] _GradReflection ("Gradient Reflection", Color) = (1,1,1,1)
        [HideInInspector] _GradParams ("Gradient Params", Vector) = (0,0,0,0)
        [HideInInspector] _GradBand ("Gradient Band", Vector) = (.5,.06,0,0)
        [HDR][HideInInspector] _GlowColor ("Glow Color", Color) = (1,.72,.12,1)
        [HideInInspector] _GlowParams ("Glow Params", Vector) = (0,1,0,0)
        [HideInInspector] _BlurParams ("Blur Params", Vector) = (0,0,0,0)
        [HideInInspector] _OutlineColorFx ("Outline Color", Color) = (1,1,1,1)
        [HideInInspector] _OutlineParams ("Outline Params", Vector) = (0,0,0,0)
        [HideInInspector] _ShadowColorFx ("Shadow Color", Color) = (0,0,0,.65)
        [HideInInspector] _ShadowParams ("Shadow Params", Vector) = (0,0,0,0)
        [HDR][HideInInspector] _ShineColor ("Shine Color", Color) = (1,1,1,1)
        [HideInInspector] _ShineParams ("Shine Params", Vector) = (0,.12,0,0)
        [HideInInspector] _DissolveColor ("Dissolve Color", Color) = (1,.5,0,1)
        [HideInInspector] _DissolveParams ("Dissolve Params", Vector) = (0,.04,32,0)
        [HideInInspector] _PulseParams ("Pulse Params", Vector) = (1,1,0,0)
        [HideInInspector] _BakeUV ("Bake UV", Vector) = (0,0,1,1)
        [HideInInspector] _BakeTint ("Bake Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always Blend Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "../../Shaders/Includes/FxLiquidGlass.cginc"
            #include "../../Shaders/Includes/FxSampling.cginc"
            #include "../../Shaders/Includes/FxColor.cginc"
            #include "../../Shaders/Includes/FxComposite.cginc"
            float4 _BakeUV,_BakeTint;
            float4 frag(v2f_img i):SV_Target
            {
                float2 uv=lerp(_BakeUV.xy,_BakeUV.zw,i.uv);
                float2 localUV=_FxLayoutMapping>.5 ? i.uv : (uv-_SpriteBounds.xy)/max(_SpriteBounds.zw-_SpriteBounds.xy,float2(.0001,.0001));
                return FxStraight(FxLiquidGlass(FxEvaluate(uv,localUV,_BakeTint),localUV,localUV));
            }
            ENDCG
        }
    }
    Fallback Off
}
