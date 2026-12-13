#ifndef MODULAR_UI_TMP_SDF
#define MODULAR_UI_TMP_SDF
#include "FxBevel.cginc"
sampler2D _MainTex;
float4 _MainTex_TexelSize, _FaceColor;
float _GradientScale,_FaceDilate,_WeightNormal,_WeightBold,_OutlineSoftness,_ScaleRatioA;
float4 _GlowColor,_GlowParams,_BlurParams,_OutlineColorFx,_OutlineParams,_ShadowColorFx,_ShadowParams;

float TMPDistance(float2 uv) { return tex2D(_MainTex,uv).a; }
float TMPAlpha(float d,float edge,float aa) { return smoothstep(edge-aa,edge+aa,d)*smoothstep(.001,.035,d); }
float4 TMPOver(float4 dst,float3 rgb,float a) { a=saturate(a); return float4(rgb*a+dst.rgb*(1-a), a+dst.a*(1-a)); }
float TMPAtlasRadius(float pixels) { return min(max(pixels,0)/max(_GradientScale,1),.38); }

float4 TMPFxEvaluate(float2 uv,float2 localUV,float2 gradientUV,float4 tint,float weight)
{
    float d=TMPDistance(uv);
    float edge=clamp(.5-weight,.12,.88);
    float aa=clamp(fwidth(d)*.5,.002,.25);
    aa=max(aa,_OutlineSoftness*.25);
    float baseCoverage=TMPAlpha(d,edge,aa);
    float coverage=baseCoverage;
    if(_BlurParams.x>.001)
    {
        float r=TMPAtlasRadius(_BlurParams.x);
        if(_BlurParams.y>.5)
        {
            float2 off=float2(cos(_BlurParams.z),sin(_BlurParams.z))*abs(_MainTex_TexelSize.xy)*min(_BlurParams.x,max(1,_GradientScale*.35));
            coverage=(TMPAlpha(TMPDistance(uv-off),edge,aa)+2*baseCoverage+TMPAlpha(TMPDistance(uv+off),edge,aa))*.25;
        }
        else coverage=TMPAlpha(d,edge,max(aa,r));
    }
    float4 body=FxStyleBodyMapped(float4(_FaceColor.rgb,_FaceColor.a*coverage),localUV,gradientUV);
    float4 result=0;
    if(_ExtrudeParams.x>.001)
    {
        float2 offset=EdgeDirection(_ExtrudeParams.y)*abs(_MainTex_TexelSize.xy)*min(_ExtrudeParams.x,max(1,_GradientScale*.35));
        float a=0;
        [unroll] for(int j=1;j<=8;j++) a=max(a,TMPAlpha(TMPDistance(uv-offset*(j/8.0)),edge,aa));
        result=TMPOver(result,_ExtrudeColor.rgb,a*_ExtrudeColor.a);
    }
    if(_BezelParams.x>.001)
    {
        float r=max(.001,TMPAtlasRadius(_BezelParams.x));
        float t=saturate((d-edge)/r);
        float directional=clamp(-ddy(d)/max(fwidth(d),.001),-1,1);
        if(_BezelParams.y>=2) body.rgb=DoubleBezelContour(body.rgb,(d-edge)/r,min(.1,aa/r),directional);
        else body.rgb=lerp(body.rgb,BezelLit(t,directional), (1-smoothstep(.8,1,t))*_BezelColor.a);
    }
    if(_BevelParams.x>.001)
    {
        float r=max(.001,TMPAtlasRadius(_BevelParams.x));
        float2 off=EdgeDirection(_BevelAngle)*abs(_MainTex_TexelSize.xy)*min(_BevelParams.x,max(1,_GradientScale*.35));
        float light=clamp((TMPDistance(uv-off)-TMPDistance(uv+off))/max(r,.001),-1,1);
        float mode=_BevelParams.w;
        if(mode>4.5) light=-light;
        if(mode>2.5 && mode<3.5) light*=.5;
        float band=pow(saturate(1-(d-edge)/r),lerp(2,.5,_BevelParams.z));
        if(mode>3.5 && mode<4.5) { light=sign(light)*smoothstep(.02,.25,abs(light)); band=smoothstep(.15,.65,band); }
        if(mode<.5 || mode>1.5) body.rgb=EdgeLit(body.rgb,_BevelHighlight.rgb,_BevelShadow.rgb,light,band*_BevelParams.y);
        if(mode>.5 && mode<2.5) result=TMPOver(result,EdgeLit(_BevelShadow.rgb,_BevelHighlight.rgb,_BevelShadow.rgb,light,1),TMPAlpha(d,edge-r,aa)*(1-baseCoverage)*_BevelParams.y);
    }
    if(_ShadowParams.w>.5)
    {
        float2 offset=clamp(_ShadowParams.xy,-_GradientScale*.35,_GradientScale*.35)*abs(_MainTex_TexelSize.xy);
        float shadow=TMPAlpha(TMPDistance(uv-offset),edge,max(aa,TMPAtlasRadius(_ShadowParams.z)));
        result=TMPOver(result,_ShadowColorFx.rgb,shadow*_ShadowColorFx.a);
    }
    if(_GlowParams.x>.001)
    {
        float r=TMPAtlasRadius(_GlowParams.x);
        float halo=TMPAlpha(d,edge-r*.55,max(aa,r*.55));
        result=TMPOver(result,_GlowColor.rgb,saturate(halo*_GlowParams.y)*_GlowColor.a*(1-baseCoverage));
        float inner=(1-TMPAlpha(d,edge+r*.5,max(aa,r*.4)))*_GlowParams.z;
        body.rgb=lerp(body.rgb,_GlowColor.rgb,saturate(inner*_GlowColor.a));
    }
    if(_OutlineParams.x>.001)
    {
        float r=TMPAtlasRadius(_OutlineParams.x);
        float outer=TMPAlpha(d,edge-r,max(aa,r*_OutlineParams.y));
        result=TMPOver(result,_OutlineColorFx.rgb,outer*_OutlineColorFx.a);
    }
    result=TMPOver(result,body.rgb,body.a);
    if(_DissolveParams.x>0)
    {
        float n=FxHash(floor(localUV*_DissolveParams.z));
        float coverageD=step(_DissolveParams.x,n);
        float band=coverageD*(1-smoothstep(0,_DissolveParams.y,n-_DissolveParams.x));
        result.rgb=lerp(result.rgb,_DissolveColor.rgb*result.a,saturate(band*_DissolveColor.a));
        result*=coverageD;
    }
    result.rgb*=tint.rgb*_PulseParams.y;
    result*=saturate(tint.a*_FxOpacity*_PulseParams.x);
    return result;
}
#endif
