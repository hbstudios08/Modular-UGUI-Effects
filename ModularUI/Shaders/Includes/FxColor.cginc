#ifndef MODULAR_UI_FX_COLOR
#define MODULAR_UI_FX_COLOR
float4 _FxTint,_FxColorParams,_GradTop,_GradBottom,_GradDark,_GradReflection,_GradParams,_GradBand;
float4 _ShineColor,_ShineParams,_DissolveColor,_DissolveParams,_PulseParams;
float _FxOpacity;
#ifdef MODULAR_FX_GPU_SHINE
float4 _FxShineClock,_ModularUIFxTime;
#endif

float3 FxGradient(float2 localUV)
{
    float t=saturate(localUV.y);
    if(_GradParams.y>.5 && _GradParams.y<1.5) t=saturate(localUV.x);
    else if(_GradParams.y>1.5 && _GradParams.y<2.5) t=saturate(length((localUV-.5)*2));
    else if(_GradParams.y>3.5) t=saturate(dot(localUV-.5,float2(sin(_GradParams.w),cos(_GradParams.w)))+.5);
    if(_GradParams.y>2.5 && _GradParams.y<3.5)
    {
        float p=_GradBand.x, edge=min(.99,p+_GradBand.y);
        if(t<p) return lerp(_GradBottom.rgb,_GradReflection.rgb,t/max(p,.001));
        if(t<edge) return lerp(_GradReflection.rgb,_GradDark.rgb,(t-p)/max(edge-p,.001));
        return lerp(_GradDark.rgb,_GradTop.rgb,(t-edge)/max(1-edge,.001));
    }
    return lerp(_GradBottom.rgb,_GradTop.rgb,t);
}

float4 FxStyleBodyMasked(float4 c,float2 localUV,float2 gradientUV,float gradientWeight)
{
    if(_GradParams.x>0)
    {
        float3 gradient=FxGradient(gradientUV);
        c.rgb=lerp(c.rgb,lerp(c.rgb*gradient,gradient,_GradParams.z),_GradParams.x*gradientWeight);
    }
    c.rgb=lerp(c.rgb*_FxTint.rgb,_FxTint.rgb,_FxColorParams.x);
    c.a*=_FxTint.a;
    float lum=dot(c.rgb,float3(.2126,.7152,.0722));
    c.rgb=lerp(float3(lum,lum,lum),c.rgb,_FxColorParams.y);
    c.rgb=max(0,(c.rgb-.5)*_FxColorParams.w+.5)*_FxColorParams.z;
    if(_ShineParams.x>0)
    {
        float position=_ShineParams.w;
        #ifdef MODULAR_FX_GPU_SHINE
        if(_FxShineClock.x>.5)position=lerp(-.8,.8,frac(lerp(_ModularUIFxTime.x,_ModularUIFxTime.y,_FxShineClock.w)*_FxShineClock.y+_FxShineClock.z));
        #endif
        float d=dot(localUV-.5,float2(cos(_ShineParams.z),sin(_ShineParams.z)))-position;
        float band=1-smoothstep(0,max(.001,_ShineParams.y),abs(d));
        c.rgb+=_ShineColor.rgb*band*_ShineParams.x*_ShineColor.a;
    }
    return c;
}

float4 FxStyleBodyMapped(float4 c,float2 localUV,float2 gradientUV)
{
    return FxStyleBodyMasked(c,localUV,gradientUV,1);
}

float4 FxStyleBody(float4 c,float2 localUV)
{
    return FxStyleBodyMapped(c,localUV,localUV);
}

float FxHash(float2 p)
{
    float3 p3=frac(float3(p.x,p.y,p.x)*.1031);
    p3+=dot(p3,p3.yzx+33.33);
    return frac((p3.x+p3.y)*p3.z);
}
#endif
