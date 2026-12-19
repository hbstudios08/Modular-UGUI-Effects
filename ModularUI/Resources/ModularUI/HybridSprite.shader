Shader "ModularUI/HybridSprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("UI Tint", Color) = (1,1,1,1)
        _HybridPulse ("Pulse", Vector) = (1,1,1,0)
        _DissolveParams ("Dissolve", Vector) = (0,.04,32,0)
        _DissolveColor ("Dissolve Color", Color) = (1,.5,.05,1)
        _HybridRect ("Local Rect", Vector) = (0,0,1,1)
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
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            sampler2D _MainTex;
            float4 _Color, _TextureSampleAdd, _ClipRect;
            float4 _HybridPulse,_DissolveParams,_DissolveColor,_HybridRect;
            float _UIMaskSoftnessX, _UIMaskSoftnessY;
            struct appdata { float4 vertex:POSITION; float4 color:COLOR; float4 uv:TEXCOORD0; float4 grad:TEXCOORD1; float4 controls:TEXCOORD2; float4 lighting:TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 vertex:SV_POSITION; half4 color:COLOR; float4 uv:TEXCOORD0; float4 grad:TEXCOORD1; float4 mask:TEXCOORD2; half4 controls:TEXCOORD3; half4 lighting:TEXCOORD4; float2 localUV:TEXCOORD5; UNITY_VERTEX_OUTPUT_STEREO };
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex=UnityObjectToClipPos(v.vertex);
                o.localUV=(v.vertex.xy-_HybridRect.xy)/max(_HybridRect.zw,float2(.0001,.0001));
                o.uv=v.uv; o.color=v.color*_Color; o.grad=v.grad; o.controls=v.controls; o.lighting=v.lighting;
                float4 r=clamp(_ClipRect,-2e10,2e10);
                float2 pixelSize=o.vertex.w/max(abs(mul((float2x2)UNITY_MATRIX_P,_ScreenParams.xy)),float2(.0001,.0001));
                o.mask=float4(v.vertex.xy*2-r.xy-r.zw,.25/(.25*float2(_UIMaskSoftnessX,_UIMaskSoftnessY)+max(abs(pixelSize),float2(.0001,.0001))));
                return o;
            }
            half4 frag(v2f i):SV_Target
            {
                half4 c=tex2D(_MainTex,i.uv.xy)+_TextureSampleAdd;
                half3 fill=i.color.rgb;
                half gray=dot(fill,half3(.2126,.7152,.0722));
                fill=saturate(lerp(gray.xxx,fill,max(0,abs(i.lighting.w)-1))*i.controls.w);
                float packedBorder=floor(i.grad.w+.5);
                bool outlineOnly=packedBorder<0;
                if(outlineOnly)packedBorder=-packedBorder-1;
                half borderWeight=floor(packedBorder/1024)/255;
                half borderBrightness=fmod(packedBorder,1024)/511.5;
                half3 border=lerp(fill,saturate(i.grad.rgb*borderBrightness),borderWeight);
                half strength=saturate(i.controls.x);
                if(i.lighting.w<0) strength*=lerp(.35,1,saturate(dot(fill,half3(.2126,.7152,.0722))));
                half3 rgb=c.r*fill+c.g*border+c.b*lerp(fill,i.lighting.rgb,strength);
                half total=c.r+c.g+c.b;
                if(i.controls.z<0 && total>.0001) rgb=(c.r*fill+c.g*border+c.b*fill)/total;

                if(i.controls.z>0 && total>.0001 && (abs(i.controls.z-1)>.0001 || i.controls.y<.9999))
                {
                    half shade=pow(saturate(total),max(.25,i.controls.z));
                    shade=lerp(1,shade,saturate(i.controls.y));
                    rgb*=shade/total;
                }
                // Keep only the pre-existing baked border role, with smooth coverage.
                // No UV offset samples, new textures or per-style materials.
                if(outlineOnly)
                {
                    c.a*=saturate(c.g/max(.0001,total))*borderWeight;
                    rgb=saturate(i.grad.rgb*borderBrightness);
                }
                float packed=floor(i.uv.w+.5);
                float power=fmod(packed,32)/31;
                if(power>0)
                {
                    float width=lerp(.03,.5,fmod(floor(packed/32),32)/31);
                    float duration=lerp(.25,4,fmod(floor(packed/1024),32)/31);
                    float period=max(duration,lerp(.5,12,fmod(floor(packed/32768),32)/31));
                    float phase=fmod(_Time.y,period)/duration;
                    float band=(1-smoothstep(0,1,abs(i.uv.z-lerp(-width,1+width,phase))/width))*step(phase,1);
                    float region=floor(packed/1048576);
                    float weight=1;
                    if(region==1)weight=(c.r+c.g*(1-borderWeight))/max(.0001,total);
                    if(region==2)weight=c.g*borderWeight/max(.0001,total);
                    if(region==3)weight=c.b/max(.0001,total);
                    rgb=lerp(rgb,i.lighting.rgb,saturate(power*band*weight));
                }
                float wave=.5+.5*sin(_Time.y*_HybridPulse.w*6.2831853);
                rgb*=lerp(_HybridPulse.y,_HybridPulse.z,wave);
                c.a*=lerp(_HybridPulse.x,1,wave);
                if(_DissolveParams.x>0)
                {
                    float2 cell=floor(i.localUV*_DissolveParams.z);
                    float n=frac(sin(dot(cell,float2(12.9898,78.233)))*43758.5453);
                    float coverage=step(_DissolveParams.x,n)*(1-step(1,_DissolveParams.x));
                    float edge=coverage*(1-smoothstep(0,_DissolveParams.y,n-_DissolveParams.x));
                    rgb=lerp(rgb,_DissolveColor.rgb,saturate(edge*_DissolveColor.a));
                    c.a*=coverage;
                }
                c.rgb=saturate(rgb);
                c.a*=i.color.a;
                #ifdef UNITY_UI_CLIP_RECT
                float2 mask=saturate((_ClipRect.zw-_ClipRect.xy-abs(i.mask.xy))*i.mask.zw);
                c.a*=mask.x*mask.y;
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(c.a-.001);
                #endif
                c.rgb*=c.a;
                return c;
            }
            ENDCG
        }
    }
    Fallback Off
}
