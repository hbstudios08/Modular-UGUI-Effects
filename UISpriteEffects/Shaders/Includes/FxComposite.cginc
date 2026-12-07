#ifndef MODULAR_UI_FX_COMPOSITE
#define MODULAR_UI_FX_COMPOSITE
float4 _GlowColor,_GlowParams,_BlurParams,_OutlineColorFx,_OutlineParams,_ShadowColorFx,_ShadowParams;

float4 FxEvaluate(float2 uv,float2 localUV,float4 tint)
{
    float4 raw=FxBlur(uv,_BlurParams.x,_BlurParams.y,_BlurParams.z);
    float4 body=FxStyleBody(raw,localUV);
    float4 result=0;
    if(_SpatialAllowed>.5)
    {
        float sourceAlpha=FxAlpha(uv);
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
