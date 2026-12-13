Shader "ModularUI/BakedTextSDF"
{
    Properties
    {
        _MainTex ("Font Atlas", 2D) = "white" {}
        _FaceColor ("Face Color", Color) = (1,1,1,1)
        _Color ("Tint", Color) = (1,1,1,1)
        _GradientScale ("Gradient Scale", Float) = 5
        _FaceDilate ("Face Dilate", Float) = 0
        _WeightNormal ("Weight Normal", Float) = 0
        _WeightBold ("Weight Bold", Float) = .5
        _ScaleRatioA ("Scale Ratio A", Float) = 1
        _ScaleRatioB ("Scale Ratio B", Float) = 1
        _ScaleRatioC ("Scale Ratio C", Float) = 1
        _TextureWidth ("Texture Width", Float) = 512
        _TextureHeight ("Texture Height", Float) = 512
        _OutlineColor ("Outline", Color) = (.3,.15,.04,1)
        _OutlineWidth ("Outline Width", Range(0,.4)) = .12
        _OutlineSoftness ("Outline Softness", Float) = 0
        _Style ("Style", Vector) = (1,.55,.48,.06)
        _Depth ("Depth", Vector) = (.4,1,0,0)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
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
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            
            #include "UnityUI.cginc"
            
            
            sampler2D _MainTex;
            float4 _MainTex_TexelSize,_FaceColor,_OutlineColor,_Style,_Depth;
            float _GradientScale,_WeightNormal,_WeightBold,_FaceDilate,_ScaleRatioA,_OutlineWidth;
            float4 _Color,_ClipRect,_LocalRect;
            float _UIMaskSoftnessX,_UIMaskSoftnessY;
            struct appdata { float4 vertex:POSITION; float4 color:COLOR; float4 uv:TEXCOORD0; float2 uv1:TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 vertex:SV_POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; float2 localUV:TEXCOORD1; float4 mask:TEXCOORD2; float weight:TEXCOORD3; float2 gradientUV:TEXCOORD4; float4 glassScreen:TEXCOORD5; UNITY_VERTEX_OUTPUT_STEREO };
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex=UnityObjectToClipPos(v.vertex);
                o.glassScreen=ComputeScreenPos(o.vertex);
                o.uv=v.uv.xy; o.color=v.color*_Color;
                bool mapped=v.uv1.x>=1.99 && v.uv1.x<=3.01;
                float sdfScale=abs(v.uv.w)>.0001?v.uv.w:v.uv1.y;
                o.weight=(lerp(_WeightNormal,_WeightBold,step(sdfScale,-.0001))*.25+_FaceDilate*.5)*_ScaleRatioA;
                o.localUV=0;
                o.gradientUV=float2(0,mapped?saturate(v.uv1.x-2):.5);
                float4 r=clamp(_ClipRect,-2e10,2e10);
                float2 pixelSize=o.vertex.w/max(abs(mul((float2x2)UNITY_MATRIX_P,_ScreenParams.xy)),float2(.0001,.0001));
                o.mask=float4(v.vertex.xy*2-r.xy-r.zw,.25/(.25*float2(_UIMaskSoftnessX,_UIMaskSoftnessY)+max(abs(pixelSize),float2(.0001,.0001))));
                return o;
            }
            float4 frag(v2f i):SV_Target
            {
                float d=tex2D(_MainTex,i.uv).a;
                float edge=clamp(.5-i.weight,.12,.88);
                float aa=clamp(fwidth(d)*.5,.002,.25);
                float face=smoothstep(edge-aa,edge+aa,d);
                float outer=smoothstep(edge-_OutlineWidth*.5-aa,edge-_OutlineWidth*.5+aa,d);
                float y=i.gradientUV.y;
                float width=max(.045,_Style.w);
                float band=1-smoothstep(0,width*2,abs(y-(_Style.z-width)));
                float spec=1-smoothstep(0,width*1.5,abs(y-_Style.z));
                float shade=lerp(.78,1,smoothstep(0,1,y))*(1-.16*band);
                float3 metal=lerp(i.color.rgb*shade,float3(1,1,1),spec*.26);
                float3 body=lerp(i.color.rgb,metal,saturate(_Style.x));
                float rim=saturate(1-(d-edge)/.12)*face;
                float light=clamp(ddy(d)/max(fwidth(d),.001),-1,1);
                body=lerp(body,light>0?float3(1,1,1):body*.72,rim*abs(light)*_Style.y*.55);
                float shadowD=tex2D(_MainTex,i.uv+float2(0,_Depth.y)*_MainTex_TexelSize.xy).a;
                float shadow=smoothstep(edge-aa,edge+aa,shadowD)*_Depth.x;
                float a=outer*_OutlineColor.a;
                float4 c=float4(_OutlineColor.rgb*a,a+shadow*(1-a));
                c=float4(saturate(body)*face+c.rgb*(1-face),face+c.a*(1-face));
                c*=i.color.a;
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
