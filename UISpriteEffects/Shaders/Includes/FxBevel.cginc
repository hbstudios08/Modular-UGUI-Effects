#ifndef MODULAR_UI_BEVEL
#define MODULAR_UI_BEVEL
float4 _BevelParams,_BevelHighlight,_BevelShadow,_BezelParams,_BezelColor,_BezelHighlight,_BezelShadow,_ExtrudeParams,_ExtrudeColor;
float _BevelAngle;
float2 EdgeDirection(float a) { return float2(cos(a),sin(a)); }
float3 EdgeLit(float3 baseColor,float3 hi,float3 lo,float light,float amount)
{
    float3 c=lerp(lo,hi,saturate(.5+light*.5));
    return lerp(baseColor,c,saturate(amount));
}
float3 BezelLit(float depth,float directional)
{
    float t=saturate(depth);
    if(_BezelParams.y>.5) t=frac(t*2);
    float profile=1-abs(2*t-1);
    return lerp(lerp(_BezelShadow.rgb,_BezelHighlight.rgb,saturate(.5+directional*.5)),_BezelColor.rgb,profile*.75);
}
#endif
