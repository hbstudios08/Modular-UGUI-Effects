#ifndef MODULAR_UI_FX_COMPOSITE
#define MODULAR_UI_FX_COMPOSITE
#include "FxBevel.cginc"
float4 _GlowColor,_GlowParams,_BlurParams,_OutlineColorFx,_OutlineParams,_ShadowColorFx,_ShadowParams;

float4 FxEvaluate(float2 uv,float2 localUV,float4 tint)
{
    float4 raw=FxBlur(uv,_BlurParams.x,_BlurParams.y,_BlurParams.z);
    float4 body=FxStyleBody(raw,localUV);
    float4 result=0;
    if(_SpatialAllowed>.5)
    {
        float sourceAlpha=FxAlpha(uv);
        float2 texel=abs(_MainTex_TexelSize.xy);
        if(_ExtrudeParams.x>.001)
        {
            float a=0; float2 off=EdgeDirection(_ExtrudeParams.y)*texel*_ExtrudeParams.x;
            [unroll] for(int j=1;j<=8;j++) a=max(a,FxAlpha(uv-off*(j/8.0)));
            result=FxOver(result,FxPremul(float4(_ExtrudeColor.rgb,a*_ExtrudeColor.a)));
        }
        if(_BezelParams.x>.001)
        {
            float2 off=texel*_BezelParams.x;
            float nearAlpha=1; float midAlpha=1; float quarterAlpha=1; float threeQuarterAlpha=1;
            [unroll] for(int j=0;j<8;j++) { nearAlpha=min(nearAlpha,FxAlpha(uv+FxDirection(j)*off)); midAlpha=min(midAlpha,FxAlpha(uv+FxDirection(j)*off*.5)); if(_BezelParams.y>.5) { quarterAlpha=min(quarterAlpha,FxAlpha(uv+FxDirection(j)*off*.25)); threeQuarterAlpha=min(threeQuarterAlpha,FxAlpha(uv+FxDirection(j)*off*.75)); } }
            float directional=FxAlpha(uv-float2(0,off.y))-FxAlpha(uv+float2(0,off.y));
            body.rgb=lerp(body.rgb,BezelLit(_BezelParams.y>.5 ? (.08+.22*(quarterAlpha+midAlpha+threeQuarterAlpha)) : (.25+.5*midAlpha),directional),saturate(1-nearAlpha)*_BezelColor.a);
        }
        if(_BevelParams.x>.001)
        {
            float2 off=texel*_BevelParams.x;
            float2 l=EdgeDirection(_BevelAngle)*off;
            float light=FxAlpha(uv-l)-FxAlpha(uv+l);
            float minA=1, maxA=0;
            [unroll] for(int j=0;j<8;j++) { float a=FxAlpha(uv+FxDirection(j)*off); minA=min(minA,a); maxA=max(maxA,a); }
            float mode=_BevelParams.w;
            if(mode>4.5) light=-light;
            if(mode>2.5 && mode<3.5) light*=.5;
            float edge=pow(saturate(1-minA),lerp(2,.5,_BevelParams.z));
            if(mode>3.5 && mode<4.5) { light=sign(light)*smoothstep(.02,.25,abs(light)); edge=smoothstep(.15,.65,edge); }
            if(mode<.5 || mode>1.5) body.rgb=EdgeLit(body.rgb,_BevelHighlight.rgb,_BevelShadow.rgb,light,edge*_BevelParams.y);
            if(mode>.5 && mode<2.5)
            {
                float3 outer=EdgeLit(_BevelShadow.rgb,_BevelHighlight.rgb,_BevelShadow.rgb,light,1);
                result=FxOver(result,FxPremul(float4(outer,maxA*(1-sourceAlpha)*_BevelParams.y)));
            }
        }
        if(_ShadowParams.w>.5 && _ShadowColorFx.a>0)
        {
            float2 offsetUV=_ShadowParams.xy*abs(_MainTex_TexelSize.xy);
            float2 shadowUV=uv-offsetUV;
            float a=FxAlpha(shadowUV);
            if(_ShadowParams.z>.001) a=(a+FxNeighborhood(shadowUV,_ShadowParams.z).y)*.5;
            result=FxOver(result,FxPremul(float4(_ShadowColorFx.rgb,saturate(a*_ShadowColorFx.a))));
        }
        if(_GlowParams.x>.001 && (_GlowParams.y>0 || _GlowParams.z>0))
        {
            float2 nearTap=FxNeighborhood(uv,_GlowParams.x*.45);
            float2 farTap=FxNeighborhood(uv,_GlowParams.x);
            float halo=saturate((nearTap.y*.72+farTap.y*.28)*_GlowParams.y);
            result=FxOver(result,FxPremul(float4(_GlowColor.rgb,halo*_GlowColor.a*(1-sourceAlpha))));
            float inner=saturate((1-nearTap.y)*_GlowParams.z)*_GlowColor.a;
            body.rgb=lerp(body.rgb,_GlowColor.rgb,saturate(inner));
        }
        if(_OutlineParams.x>.001 && _OutlineColorFx.a>0)
        {
            float2 n=FxNeighborhood(uv,_OutlineParams.x);
            float a=lerp(n.x,n.y,_OutlineParams.y)*(1-sourceAlpha);
            result=FxOver(result,FxPremul(float4(_OutlineColorFx.rgb,saturate(a*_OutlineColorFx.a))));
        }
    }
    result=FxOver(result,FxPremul(body));
    if(_DissolveParams.x>0)
    {
        float n=FxHash(floor(localUV*_DissolveParams.z));
        float coverage=step(_DissolveParams.x,n);
        float edge=coverage*(1-smoothstep(0,_DissolveParams.y,n-_DissolveParams.x));
        result.rgb=lerp(result.rgb,_DissolveColor.rgb*result.a,saturate(edge*_DissolveColor.a));
        result*=coverage;
    }
    result.rgb*=tint.rgb*_PulseParams.y;
    result*=saturate(tint.a*_FxOpacity*_PulseParams.x);
    return result;
}
#endif
