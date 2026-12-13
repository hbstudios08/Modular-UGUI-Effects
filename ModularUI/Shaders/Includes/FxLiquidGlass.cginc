#ifndef MODULAR_UI_LIQUID_GLASS
#define MODULAR_UI_LIQUID_GLASS
sampler2D _GlassBackdrop;
float4 _GlassBackdrop_TexelSize, _GlassParams, _GlassEdge, _GlassMotion, _GlassTint;
float _GlassHasBackdrop;
float GlassDistance(float2 uv)
{
    float r=_GlassEdge.y;
    float2 q=abs(uv-.5)-(.5-r);
    return length(max(q,0))+min(max(q.x,q.y),0)-r;
}
float4 FxLiquidGlass(float4 c,float2 localUV,float2 screenUV)
{
    if(_GlassParams.x<=.0001 || c.a<=.0001) return c;
    float2 uv=saturate(localUV);
    float d=GlassDistance(uv);
    float rim=1-smoothstep(0,_GlassEdge.x,max(0,-d));
    float2 n=float2(GlassDistance(uv+float2(.002,0))-GlassDistance(uv-float2(.002,0)),GlassDistance(uv+float2(0,.002))-GlassDistance(uv-float2(0,.002)));
    n=n/max(length(n),.0001);
    float2 wave=float2(sin(uv.y*18+_GlassMotion.y),cos(uv.x*15-_GlassMotion.y));
    float2 b=lerp(uv,screenUV,_GlassMotion.z);
    if(_GlassMotion.w>.5) b.y=1-b.y;
    float2 texel=abs(_GlassBackdrop_TexelSize.xy);
    b+=(n*rim*_GlassParams.z+wave*_GlassMotion.x)*texel;
    float3 baseColor=c.rgb/max(c.a,.0001);
    float3 glass=lerp(baseColor,_GlassTint.rgb,_GlassEdge.w);
    float alpha=c.a*(1-_GlassParams.y);
    if(_GlassHasBackdrop>.5)
    {
        float2 f=texel*_GlassParams.w;
        float3 bg=tex2D(_GlassBackdrop,saturate(b)).rgb*4;
        bg+=tex2D(_GlassBackdrop,saturate(b+float2(f.x,0))).rgb;
        bg+=tex2D(_GlassBackdrop,saturate(b-float2(f.x,0))).rgb;
        bg+=tex2D(_GlassBackdrop,saturate(b+float2(0,f.y))).rgb;
        bg+=tex2D(_GlassBackdrop,saturate(b-float2(0,f.y))).rgb;
        glass=lerp(bg*.125,glass,1-_GlassParams.y);
        alpha=c.a;
    }
    float spec=rim*(.2+.8*saturate(dot(n,normalize(float2(-.65,.8)))))*_GlassEdge.z;
    float sheen=pow(saturate(uv.y),8)*_GlassEdge.z*.18;
    glass=lerp(glass,float3(1,1,1),saturate(spec+sheen));
    alpha=max(alpha,c.a*saturate(spec+sheen));
    return lerp(c,float4(glass*alpha,alpha),_GlassParams.x);
}
#endif
