#ifndef MODULAR_UI_FX_COMPOSITE
#define MODULAR_UI_FX_COMPOSITE
#include "FxBevel.cginc"
float _FxPreserveEdge;
#ifdef MODULAR_FX_EDGE_FIELD
sampler2D _FxEdgeField;
float4 _FxEdgeFieldUV;
float _FxEdgeFieldRange;
float FxDecodeDistance(float4 data) { return ((data.r*256.0+data.a)/257.0-.5)*2*_FxEdgeFieldRange; }
float2 FxSmoothBevelNormal(float2 fieldUV,float radius)
{
    float2 stepUV=radius*_FxEdgeFieldUV.xy/max(_FxLayoutSize.xy,float2(.001,.001));
    float dx=FxDecodeDistance(tex2D(_FxEdgeField,saturate(fieldUV+float2(stepUV.x,0))))-FxDecodeDistance(tex2D(_FxEdgeField,saturate(fieldUV-float2(stepUV.x,0))));
    float dy=FxDecodeDistance(tex2D(_FxEdgeField,saturate(fieldUV+float2(0,stepUV.y))))-FxDecodeDistance(tex2D(_FxEdgeField,saturate(fieldUV-float2(0,stepUV.y))));
    float2 n=-float2(dx,dy)/max(2*radius,.001);
    return n/max(1,length(n));
}

#endif
float4 _GlowColor,_GlowParams,_BlurParams,_OutlineColorFx,_OutlineParams,_ShadowColorFx,_ShadowParams;

float4 FxEvaluate(float2 uv,float2 localUV,float4 tint)
{
    float2 sampleStep=FxStep(localUV);
    if(_FxLayoutMapping>.5) uv=localUV;
    #ifdef MODULAR_FX_EDGE_ONLY
    float4 raw=FxSample(uv);
    #else
    float4 raw=FxBlur(uv,_BlurParams.x,_BlurParams.y,_BlurParams.z,sampleStep);
    #endif
    float gradientWeight=1;
    #ifndef MODULAR_FX_EDGE_ONLY
    if(_FxPreserveEdge>.001 && _SpatialAllowed>.5 && _GradParams.x>0)
    {
        [unroll] for(int k=0;k<FX_DIRECTIONS;k++) gradientWeight=min(gradientWeight,FxAlpha(uv+FxDirection(k)*sampleStep*_FxPreserveEdge));
    }
    #endif
    float4 body=FxStyleBodyMasked(raw,localUV,localUV,saturate(gradientWeight));
    float4 result=0;
    if(_SpatialAllowed>.5)
    {
        #ifdef MODULAR_FX_EDGE_ONLY
        float sourceAlpha=raw.a;
        #else
        float sourceAlpha=_BlurParams.x>.001 ? FxAlpha(uv) : raw.a;
        #endif
        float2 texel=sampleStep;
        #ifndef MODULAR_FX_EDGE_ONLY
        if(_ExtrudeParams.x>.001)
        {
            float a=0; float2 off=EdgeDirection(_ExtrudeParams.y)*texel*_ExtrudeParams.x;
            [unroll] for(int j=1;j<=8;j++) a=max(a,FxAlpha(uv-off*(j/8.0)));
            result=FxOver(result,FxPremul(float4(_ExtrudeColor.rgb,a*_ExtrudeColor.a)));
        }
        #ifndef MODULAR_FX_EDGE_FIELD
        if(_BezelParams.x>.001)
        {
            float2 off=texel*_BezelParams.x;
            float nearAlpha=1; float midAlpha=1; float quarterAlpha=1; float threeQuarterAlpha=1;
            float outerEnd=_BezelParams.y>=2?_BezelParams.z:.5;
            float innerStart=_BezelParams.y>=2?_BezelParams.w:.5;
            [unroll] for(int j=0;j<FX_DIRECTIONS;j++) { nearAlpha=min(nearAlpha,FxAlpha(uv+FxDirection(j)*off)); midAlpha=min(midAlpha,FxAlpha(uv+FxDirection(j)*off*outerEnd)); if(_BezelParams.y>.5) { quarterAlpha=min(quarterAlpha,FxAlpha(uv+FxDirection(j)*off*(outerEnd*.5))); threeQuarterAlpha=min(threeQuarterAlpha,FxAlpha(uv+FxDirection(j)*off*(_BezelParams.y>=2?innerStart:.75))); } }
            float directional=FxAlpha(uv-float2(0,off.y))-FxAlpha(uv+float2(0,off.y));
            if(_BezelParams.y>.5)
            {
                float outer=saturate(1-midAlpha);
                float inner=saturate((_BezelParams.y>=2?threeQuarterAlpha:midAlpha)-nearAlpha);
                float3 outerLit=DoubleBezelLit(.5*quarterAlpha,directional);
                float3 innerLit=DoubleBezelLit(.5+.5*threeQuarterAlpha,directional);
                body.rgb=lerp(body.rgb,outerLit,outer*_BezelColor.a);
                body.rgb=lerp(body.rgb,innerLit,inner*_BezelColor.a*(_BezelParams.y>=2?saturate(_BezelParams.y-2):1));
            }
            else
            {
                float2 direction=float2(FxAlpha(uv-float2(off.x,0))-FxAlpha(uv+float2(off.x,0)),directional);
                direction/=max(length(direction),1);
                float depth=saturate(.5*midAlpha+.5*nearAlpha);
                float3 styled=SingleBezelContour(body.rgb,depth,.08,direction);
                body.rgb=lerp(body.rgb,styled,saturate(1-nearAlpha));
            }
        }
        if(_BevelParams.x>.001)
        {
            float2 off=texel*_BevelParams.x;
            float2 l=EdgeDirection(_BevelAngle)*off;
            float light=FxAlpha(uv-l)-FxAlpha(uv+l);
            float minA=1, maxA=0;
            [unroll] for(int j=0;j<FX_DIRECTIONS;j++) { float a=FxAlpha(uv+FxDirection(j)*off); minA=min(minA,a); maxA=max(maxA,a); }
            float mode=_BevelParams.w;
            if(mode>4.5) light=-light;
            if(mode>2.5 && mode<3.5) light*=.5;
            float edge=pow(saturate(1-minA),lerp(2,.5,_BevelParams.z));
            if(mode>3.5 && mode<4.5) { light=sign(light)*smoothstep(.02,.25,abs(light)); edge=smoothstep(.15,.65,edge); }
            if(mode<.5 || mode>1.5)
            {
                if(_BezelParams.x>.001 && _BezelParams.y>.5) body.rgb=EdgeLit(body.rgb,_BevelHighlight.rgb,_BevelShadow.rgb,light,edge*_BevelParams.y);
                else body.rgb=SmoothBevelLit(body.rgb,light,edge);
            }
            if(mode>.5 && mode<2.5)
            {
                float3 outer=EdgeLit(_BevelShadow.rgb,_BevelHighlight.rgb,_BevelShadow.rgb,light,1);
                result=FxOver(result,FxPremul(float4(outer,maxA*(1-sourceAlpha)*_BevelParams.y)));
            }
        }
        if(_ShadowParams.w>.5 && _ShadowColorFx.a>0)
        {
            float2 offsetUV=_ShadowParams.xy*sampleStep;
            float2 shadowUV=uv-offsetUV;
            float a=FxAlpha(shadowUV);
            if(_ShadowParams.z>.001) a=(a+FxNeighborhood(shadowUV,_ShadowParams.z,sampleStep).y)*.5;
            result=FxOver(result,FxPremul(float4(_ShadowColorFx.rgb,saturate(a*_ShadowColorFx.a))));
        }
        #endif
        #endif
        #ifdef MODULAR_FX_EDGE_FIELD
        float4 edgeData=tex2D(_FxEdgeField,localUV*_FxEdgeFieldUV.xy+_FxEdgeFieldUV.zw);
        float edgeDistance=FxDecodeDistance(edgeData);
        float units=_FxScalingMode>2.5 ? min(_FxLayoutSize.x,_FxLayoutSize.y)*.01 : 1;
        float aa=max(fwidth(edgeDistance)*.75,.08);
        float outside=max(0,-edgeDistance);
        float2 normal=-(edgeData.gb*2-1);
        normal /= max(length(normal),.15);
        if(_BezelParams.x>.001)
        {
            float width=max(.001,_BezelParams.x*units);
            if(_BezelParams.y>.5) body.rgb=DoubleBezelContour(body.rgb,max(0,edgeDistance)/width,min(.05,aa/width),normal.y);
            else body.rgb=SingleBezelContour(body.rgb,max(0,edgeDistance)/width,min(.2,aa/width),normal);
        }
        if(_BevelParams.x>.001)
        {
            float width=max(.001,_BevelParams.x*units);
            float mode=_BevelParams.w;
            float limit=_BevelProfileParams.y;
            float innerWidth=limit>0 ? min(width,max(.001,min(_FxLayoutSize.x,_FxLayoutSize.y)*limit)) : width;
            float softness=saturate(_BevelParams.z);
            float2 fieldUV=localUV*_FxEdgeFieldUV.xy+_FxEdgeFieldUV.zw;
            if((mode<.5 || mode>1.5) && edgeDistance<innerWidth && sourceAlpha>.001)
            {
                float radius=max(.5,innerWidth*lerp(.22,.5,softness)*lerp(.5,1.5,_BevelProfileParams.z));
                float2 smoothNormal=FxSmoothBevelNormal(fieldUV,radius);
                float light=dot(smoothNormal,EdgeDirection(_BevelAngle));
                if(mode>4.5) light=-light;
                if(mode>2.5 && mode<3.5) light*=.5;
                float t=saturate(max(0,edgeDistance)/innerWidth);
                float relief=FxBevelProfileRelief(t,softness);
                light=FxBevelProfileLight(light);
                if(mode>3.5 && mode<4.5) relief=lerp(relief,1-smoothstep(.25,.95,t),.35);
                if(_BevelLighting.x>.5)
                {
                    float orientation=(mode>4.5?-1:1)*(_BevelProfileParams.x>5.5?-1:1);
                    if(mode>2.5 && mode<3.5) orientation*=.5;
                    if(_BevelProfileParams.x>4.5 && _BevelProfileParams.x<5.5) orientation*=.65;
                    body.rgb=FxAdvancedBevel(body.rgb,smoothNormal,EdgeDirection(_BevelAngle),t,relief,orientation);
                }
                else
                {
                    body.rgb=SmoothBevelLit(body.rgb,light,relief);
                    if(_BevelSpecular>0) body.rgb=FxBevelSpecular(body.rgb,light,t,relief);
                }
            }
            if(mode>.5 && mode<2.5 && outside<width+aa && sourceAlpha<.999)
            {
                float radius=max(.5,min(width,innerWidth)*lerp(.22,.5,softness)*lerp(.5,1.5,_BevelProfileParams.z));
                float2 smoothNormal=FxSmoothBevelNormal(fieldUV,radius);
                float light=dot(smoothNormal,EdgeDirection(_BevelAngle));
                float coverage=1-smoothstep(max(0,width-aa),width+aa,outside);
                float t=saturate(outside/max(.001,width));
                float relief=_BevelProfileParams.x<.5 ? 1-smoothstep(0,max(.001,width),outside) : FxBevelProfileRelief(t,softness);
                light=FxBevelProfileLight(light);
                float3 outer;
                if(_BevelLighting.x>.5)
                {
                    float orientation=_BevelProfileParams.x>5.5?-1:1;
                    outer=FxAdvancedBevel(_BevelShadow.rgb,smoothNormal,EdgeDirection(_BevelAngle),t,relief,orientation);
                }
                else
                {
                    outer=SmoothBevelLit(_BevelShadow.rgb,light,relief);
                    if(_BevelSpecular>0) outer=FxBevelSpecular(outer,light,t,relief);
                }
                result=FxOver(result,FxPremul(float4(outer,coverage*(1-sourceAlpha)*_BevelParams.y)));
            }
        }
        if(_ShadowParams.w>.5 && _ShadowColorFx.a>0)
        {
            float2 shadowLocal=localUV-_ShadowParams.xy*units/max(_FxLayoutSize.xy,float2(.001,.001));
            float2 shadowFieldUV=shadowLocal*_FxEdgeFieldUV.xy+_FxEdgeFieldUV.zw;
            float sd=FxDecodeDistance(tex2D(_FxEdgeField,shadowFieldUV));
            if(any(shadowFieldUV<0) || any(shadowFieldUV>1)) sd=-_FxEdgeFieldRange;
            float soft=max(aa,_ShadowParams.z*units);
            float a=smoothstep(-soft,soft,sd);
            result=FxOver(result,FxPremul(float4(_ShadowColorFx.rgb,a*_ShadowColorFx.a)));
        }

        if(_GlowParams.x>.001 && (_GlowParams.y>0 || _GlowParams.z>0))
        {
            float radius=max(.001,_GlowParams.x*units);
            float falloff=saturate(1-outside/radius);
            float halo=saturate(falloff*falloff*_GlowParams.y);
            result=FxOver(result,FxPremul(float4(_GlowColor.rgb,halo*_GlowColor.a*(1-sourceAlpha))));
            float inner=(1-smoothstep(0,max(.001,radius*.45),max(0,edgeDistance)))*_GlowParams.z*_GlowColor.a;
            body.rgb=lerp(body.rgb,_GlowColor.rgb,saturate(inner));
        }
        if(_OutlineParams.x>.001 && _OutlineColorFx.a>0)
        {
            float radius=max(.001,_OutlineParams.x*units);
            float soft=max(aa,radius*_OutlineParams.y);
            float a=(1-smoothstep(max(0,radius-soft),radius+aa,outside))*(1-sourceAlpha);
            result=FxOver(result,FxPremul(float4(_OutlineColorFx.rgb,saturate(a*_OutlineColorFx.a))));
        }
        #else
        if(_GlowParams.x>.001 && (_GlowParams.y>0 || _GlowParams.z>0))
        {
            float2 nearTap=FxNeighborhood(uv,_GlowParams.x*.45,sampleStep);
            float2 farTap=FxNeighborhood(uv,_GlowParams.x,sampleStep);
            float halo=saturate((nearTap.y*.72+farTap.y*.28)*_GlowParams.y);
            result=FxOver(result,FxPremul(float4(_GlowColor.rgb,halo*_GlowColor.a*(1-sourceAlpha))));
            float inner=saturate((1-nearTap.y)*_GlowParams.z)*_GlowColor.a;
            body.rgb=lerp(body.rgb,_GlowColor.rgb,saturate(inner));
        }
        if(_OutlineParams.x>.001 && _OutlineColorFx.a>0)
        {
            float2 n=FxNeighborhood(uv,_OutlineParams.x,sampleStep);
            float a=lerp(n.x,n.y,_OutlineParams.y)*(1-sourceAlpha);
            result=FxOver(result,FxPremul(float4(_OutlineColorFx.rgb,saturate(a*_OutlineColorFx.a))));
        }
        #endif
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
