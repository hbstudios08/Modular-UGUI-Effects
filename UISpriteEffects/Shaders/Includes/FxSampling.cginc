#ifndef MODULAR_UI_FX_SAMPLING
#define MODULAR_UI_FX_SAMPLING
#ifdef MODULAR_FX_LOW_SAMPLES
#define FX_DIRECTIONS 4
#else
#define FX_DIRECTIONS 8
#endif
sampler2D _MainTex;
float4 _MainTex_TexelSize, _SpriteBounds;
float4 _TextureSampleAdd;
float _SpatialAllowed;
float _FxLayoutMapping, _FxScalingMode;
float4 _FxLayoutSize, _FxInnerLayout, _FxInnerUV, _FxOuterUV;

float FxMapAxis(float p,float a,float b,float u0,float u1,float u2,float u3)
{
    if(p<a && a>0.000001) return lerp(u0,u1,saturate(p/a));
    if(p>b && b<0.999999) return lerp(u2,u3,saturate((p-b)/max(1-b,0.000001)));
    return lerp(u1,u2,saturate((p-a)/max(b-a,0.000001)));
}

float2 FxStep(float2 localUV)
{
    if(_FxLayoutMapping<.5) return abs(_MainTex_TexelSize.xy);
    float2 inv=1/max(_FxLayoutSize.xy,float2(.001,.001));
    if(_FxScalingMode>1.5 && _FxScalingMode<2.5)
    {
        float2 dx=ddx(localUV),dy=ddy(localUV);
        return sqrt(dx*dx+dy*dy);
    }
    if(_FxScalingMode>2.5) return inv*min(_FxLayoutSize.x,_FxLayoutSize.y)*.01;
    return inv;
}

float4 FxSample(float2 uv)
{
    float layoutCoverage=1;
    if(_FxLayoutMapping>.5)
    {
        float2 coverage=step(0,uv)*step(uv,1);
        layoutCoverage=coverage.x*coverage.y;
        uv=float2(FxMapAxis(uv.x,_FxInnerLayout.x,_FxInnerLayout.z,_FxOuterUV.x,_FxInnerUV.x,_FxInnerUV.z,_FxOuterUV.z),
                  FxMapAxis(uv.y,_FxInnerLayout.y,_FxInnerLayout.w,_FxOuterUV.y,_FxInnerUV.y,_FxInnerUV.w,_FxOuterUV.w));
    }
    float2 inside = step(_SpriteBounds.xy,uv) * step(uv,_SpriteBounds.zw);
    float2 halfTexel = min(abs(_MainTex_TexelSize.xy)*0.5,(_SpriteBounds.zw-_SpriteBounds.xy)*0.5);
    float2 safeUV = clamp(uv,_SpriteBounds.xy+halfTexel,_SpriteBounds.zw-halfTexel);
    float4 c = tex2D(_MainTex,safeUV) + _TextureSampleAdd;
    c.a *= inside.x*inside.y*layoutCoverage;
    return c;
}

float FxAlpha(float2 uv) { return FxSample(uv).a; }
float4 FxPremul(float4 c) { return float4(c.rgb*c.a,c.a); }
float4 FxStraight(float4 c) { return float4(c.rgb/max(c.a,0.00001),c.a); }
float4 FxOver(float4 below,float4 above) { return above+below*(1-saturate(above.a)); }

float2 FxDirection(int i)
{
    if(i==0) return float2(1,0);
    if(i==1) return float2(-1,0);
    if(i==2) return float2(0,1);
    if(i==3) return float2(0,-1);
    if(i==4) return float2(.70710678,.70710678);
    if(i==5) return float2(-.70710678,.70710678);
    if(i==6) return float2(.70710678,-.70710678);
    return float2(-.70710678,-.70710678);
}

float4 FxBlur(float2 uv,float radius,float directional,float angle,float2 sampleStep)
{
    if(radius<=.001 || _SpatialAllowed<.5) return FxSample(uv);
    float2 stepUV = sampleStep*radius;
    float4 result = FxPremul(FxSample(uv))*4;
    if(directional>.5)
    {
        float2 d=float2(cos(angle),sin(angle))*stepUV;
        result += (FxPremul(FxSample(uv+d*.5))+FxPremul(FxSample(uv-d*.5)))*2;
        result += FxPremul(FxSample(uv+d))+FxPremul(FxSample(uv-d));
        return FxStraight(result/10);
    }
    [unroll] for(int i=0;i<FX_DIRECTIONS;i++) result += FxPremul(FxSample(uv+FxDirection(i)*stepUV))*(i<4?2:1);
    return FxStraight(result/(FX_DIRECTIONS==4?12:16));
}

float2 FxNeighborhood(float2 uv,float radius,float2 sampleStep)
{
    float2 d=sampleStep*radius;
    float largest=0, sum=0;
    [unroll] for(int i=0;i<FX_DIRECTIONS;i++)
    {
        float a=FxAlpha(uv+FxDirection(i)*d);
        largest=max(largest,a);sum+=a;
    }
    return float2(largest,sum/FX_DIRECTIONS);
}
#endif
