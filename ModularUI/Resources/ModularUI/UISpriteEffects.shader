Shader "ModularUI/SpriteEffects"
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
        _Color ("UI Tint", Color) = (1,1,1,1)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
        [HideInInspector] _SpriteBounds ("Sprite UV Bounds", Vector) = (0,0,1,1)
        [HideInInspector] _FxMeshCoords ("Mesh Coordinates", Float) = 0
        [HideInInspector] _FxLayoutMapping ("Layout Sampling", Float) = 0
        [HideInInspector] _FxScalingMode ("Effect Scaling", Float) = 0
        [HideInInspector] _FxLayoutSize ("Layout Size", Vector) = (1,1,0,0)
        [HideInInspector] _FxInnerLayout ("Inner Layout", Vector) = (0,0,1,1)
        [HideInInspector] _FxOuterUV ("Outer UV", Vector) = (0,0,1,1)
        [HideInInspector] _FxInnerUV ("Inner UV", Vector) = (0,0,1,1)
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
        [HideInInspector] _FxEdgeField ("Cached edge field", 2D) = "white" {}
        [HideInInspector] _FxEdgeFieldUV ("Edge field UV", Vector) = (1,1,0,0)
        [HideInInspector] _FxEdgeFieldRange ("Edge field range", Float) = 1
        [HideInInspector] _GlowParams ("Glow Params", Vector) = (0,1,0,0)
        [HideInInspector] _BlurParams ("Blur Params", Vector) = (0,0,0,0)
        [HideInInspector] _OutlineColorFx ("Outline Color", Color) = (1,1,1,1)
        [HideInInspector] _OutlineParams ("Outline Params", Vector) = (0,0,0,0)
        [HideInInspector] _ShadowColorFx ("Shadow Color", Color) = (0,0,0,.65)
        [HideInInspector] _ShadowParams ("Shadow Params", Vector) = (0,0,0,0)
        [HDR][HideInInspector] _ShineColor ("Shine Color", Color) = (1,1,1,1)
        [HideInInspector] _FxShineClock ("GPU shine clock", Vector) = (0,0,0,0)
        [HideInInspector] _ShineParams ("Shine Params", Vector) = (0,.12,0,0)
        [HideInInspector] _DissolveColor ("Dissolve Color", Color) = (1,.5,0,1)
        [HideInInspector] _DissolveParams ("Dissolve Params", Vector) = (0,.04,32,0)
        [HideInInspector] _PulseParams ("Pulse Params", Vector) = (1,1,0,0)
        [HideInInspector] _BakeUV ("Bake UV", Vector) = (0,0,1,1)
        [HideInInspector] _BakeTint ("Bake Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            Name "UIEffects"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ MODULAR_FX_LITE MODULAR_FX_EDGE_ONLY
            #pragma multi_compile_local _ MODULAR_FX_LOW_SAMPLES
            #pragma multi_compile_local _ MODULAR_FX_GLASS
            #pragma multi_compile_local _ MODULAR_FX_EDGE_FIELD
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "../../Shaders/Includes/FxLiquidGlass.cginc"
            #include "UnityUI.cginc"
            #include "../../Shaders/Includes/FxSampling.cginc"
            #define MODULAR_FX_GPU_SHINE 1
            #include "../../Shaders/Includes/FxColor.cginc"
            #include "../../Shaders/Includes/FxComposite.cginc"
            float4 _Color,_ClipRect,_LocalRect;
            float _UIMaskSoftnessX,_UIMaskSoftnessY,_FxMeshCoords;
            struct appdata { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; float2 meshUV:TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 vertex:SV_POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; float2 localUV:TEXCOORD1; float4 mask:TEXCOORD2; float4 glassScreen:TEXCOORD5; UNITY_VERTEX_OUTPUT_STEREO };
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex=UnityObjectToClipPos(v.vertex);
                o.glassScreen=ComputeScreenPos(o.vertex);
                o.uv=v.uv; o.color=v.color*_Color;
                o.localUV=_FxMeshCoords>.5 ? v.meshUV : (v.vertex.xy-_LocalRect.xy)/max(_LocalRect.zw,float2(.0001,.0001));
                float4 r=clamp(_ClipRect,-2e10,2e10);
                float2 pixelSize=o.vertex.w/max(abs(mul((float2x2)UNITY_MATRIX_P,_ScreenParams.xy)),float2(.0001,.0001));
                o.mask=float4(v.vertex.xy*2-r.xy-r.zw,.25/(.25*float2(_UIMaskSoftnessX,_UIMaskSoftnessY)+max(abs(pixelSize),float2(.0001,.0001))));
                return o;
            }
            float4 frag(v2f i):SV_Target
            {
                #if defined(MODULAR_FX_LITE)
                float4 c=FxPremul(FxStyleBody((tex2D(_MainTex,i.uv)+_TextureSampleAdd),i.localUV));
                if(_DissolveParams.x>0)
                {
                    float n=FxHash(floor(i.localUV*_DissolveParams.z));
                    float coverage=step(_DissolveParams.x,n);
                    float edge=coverage*(1-smoothstep(0,_DissolveParams.y,n-_DissolveParams.x));
                    c.rgb=lerp(c.rgb,_DissolveColor.rgb*c.a,saturate(edge*_DissolveColor.a));
                    c*=coverage;
                }
                c.rgb*=i.color.rgb*_PulseParams.y;
                c*=saturate(i.color.a*_FxOpacity*_PulseParams.x);
                #else
                float4 c=FxEvaluate(i.uv,i.localUV,i.color);
                #ifdef MODULAR_FX_GLASS
                c=FxLiquidGlass(c,i.localUV,i.glassScreen.xy/max(i.glassScreen.w,.0001));
                #endif
                #endif
                #ifdef UNITY_UI_CLIP_RECT
                float2 mask=saturate((_ClipRect.zw-_ClipRect.xy-abs(i.mask.xy))*i.mask.zw);
                c*=mask.x*mask.y;
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(c.a-.001);
                #endif
                return c;
            }
            ENDCG
        }
    }
    Fallback Off
}
