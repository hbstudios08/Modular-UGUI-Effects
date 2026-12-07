#ifndef MODULAR_UI_FX_SAMPLING
#define MODULAR_UI_FX_SAMPLING
sampler2D _MainTex;
float4 _MainTex_TexelSize, _SpriteBounds;
float4 _TextureSampleAdd;
float _SpatialAllowed;

float4 FxSample(float2 uv)
{
    float2 inside = step(_SpriteBounds.xy,uv) * step(uv,_SpriteBounds.zw);
    float2 halfTexel = min(abs(_MainTex_TexelSize.xy)*0.5,(_SpriteBounds.zw-_SpriteBounds.xy)*0.5);
    float2 safeUV = clamp(uv,_SpriteBounds.xy+halfTexel,_SpriteBounds.zw-halfTexel);
    float4 c = tex2D(_MainTex,safeUV) + _TextureSampleAdd;
    c.a *= inside.x*inside.y;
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

float4 FxBlur(float2 uv,float radius,float directional,float angle)
{
    if(radius<=.001 || _SpatialAllowed<.5) return FxSample(uv);
    float2 stepUV = abs(_MainTex_TexelSize.xy)*radius;
    float4 result = FxPremul(FxSample(uv))*4;
    if(directional>.5)
    {
        float2 d=float2(cos(angle),sin(angle))*stepUV;
        result += (FxPremul(FxSample(uv+d*.5))+FxPremul(FxSample(uv-d*.5)))*2;
        result += FxPremul(FxSample(uv+d))+FxPremul(FxSample(uv-d));
        return FxStraight(result/10);
    }
    [unroll] for(int i=0;i<8;i++) result += FxPremul(FxSample(uv+FxDirection(i)*stepUV))*(i<4?2:1);
    return FxStraight(result/16);
}

float2 FxNeighborhood(float2 uv,float radius)
{
    float2 d=abs(_MainTex_TexelSize.xy)*radius;
    float largest=0, sum=0;
    [unroll] for(int i=0;i<8;i++)
    {
        float a=FxAlpha(uv+FxDirection(i)*d);
        largest=max(largest,a);sum+=a;
    }
    return float2(largest,sum/8);
}
#endif
