Shader "Hidden/ModularUI/SpriteEffectsBake"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("UI Tint", Color) = (1,1,1,1)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
        [HideInInspector] _SpriteBounds ("Sprite UV Bounds", Vector) = (0,0,1,1)
        [HideInInspector] _LocalRect ("Local Rect", Vector) = (0,0,1,1)
        [HideInInspector] _SpatialAllowed ("Spatial Allowed", Float) = 1
        [HideInInspector] _FxTint ("Effect Tint", Color) = (1,1,1,1)
        [HideInInspector] _FxColorParams ("Color Params", Vector) = (0,1,1,1)
        [HideInInspector] _FxOpacity ("Opacity", Float) = 1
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
            #include "../../Shaders/Includes/FxSampling.cginc"
            #include "../../Shaders/Includes/FxColor.cginc"
            #include "../../Shaders/Includes/FxComposite.cginc"
            float4 _BakeUV,_BakeTint;
            float4 frag(v2f_img i):SV_Target
            {
                float2 uv=lerp(_BakeUV.xy,_BakeUV.zw,i.uv);
                float2 localUV=(uv-_SpriteBounds.xy)/max(_SpriteBounds.zw-_SpriteBounds.xy,float2(.0001,.0001));
                return FxStraight(FxEvaluate(uv,localUV,_BakeTint));
            }
            ENDCG
        }
    }
    Fallback Off
}
