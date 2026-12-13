#ifndef MODULAR_UI_BEVEL
#define MODULAR_UI_BEVEL
float4 _BevelParams,_BevelHighlight,_BevelShadow,_BezelParams,_BezelColor,_BezelHighlight,_BezelShadow,_ExtrudeParams,_ExtrudeColor;
float _BevelAngle,_BevelSpecular;
float4 _BevelProfileParams,_BevelLighting,_BevelLightingShape;
float FxBevelProfileRelief(float t,float softness)
{
    t=saturate(t);
    float p=_BevelProfileParams.x;
    float curvature=saturate(_BevelProfileParams.w);
    float classic=(1-smoothstep(0,1,t))*pow(1-t,lerp(1.5,.35,softness));
    if(p<.5) return classic;
    float relief=classic;
    if(p<1.5) relief=pow(1-t,lerp(1.5,3,curvature));
    else if(p<2.5) relief=cos(t*1.5707963);
    else if(p<3.5) relief=lerp(cos(t*1.5707963),exp(-pow((t-.22)/.17,2)),.45);
    else if(p<4.5) relief=1-smoothstep(lerp(.45,.8,curvature),1,t);
    else if(p<5.5) relief=sin(t*3.14159265);
    else relief=1-smoothstep(0,1,t);
    return saturate(relief)*(1-smoothstep(.85,1,t));
}
float FxBevelProfileLight(float light)
{
    if(_BevelProfileParams.x>5.5) return -light;
    if(_BevelProfileParams.x>4.5 && _BevelProfileParams.x<5.5) return light*.65;
    return light;
}
float3 FxBevelSpecular(float3 face,float light,float t,float relief)
{
    float band=exp(-pow((t-.2)/.18,2));
    float weight=saturate(max(0,light)*band*relief*_BevelSpecular*_BevelParams.y);
    return lerp(face,_BevelHighlight.rgb,weight);
}
float3 FxBevelBlend(float3 a,float3 b,float w)
{
    w=saturate(w);
    if(_BevelLightingShape.z>.5)
    {
        #ifndef UNITY_COLORSPACE_GAMMA
        return pow(lerp(pow(max(a,0),.454545),pow(max(b,0),.454545),w),2.2);
        #endif
    }
    return lerp(a,b,w);
}
float3 FxAdvancedBevel(float3 face,float2 direction,float2 lightXY,float t,float relief,float orientation)
{
    float slope=saturate(relief)*lerp(.65,1.6,saturate(_BevelProfileParams.w));
    float3 n=normalize(float3(direction*slope*orientation,1));
    float elevation=_BevelLightingShape.x;
    float3 l=float3(lightXY*cos(elevation),sin(elevation));
    float3 h=normalize(l+float3(0,0,1));
    float diffuse=dot(n,l)-l.z;
    float contrast=1-saturate(_BevelLighting.y);
    float coverage=saturate(relief*_BevelParams.y);
    float hi=saturate(max(diffuse,0)*2*contrast*coverage*_BevelLighting.z);
    float lo=saturate(max(-diffuse,0)*2*contrast*coverage*_BevelLighting.w);
    float3 c=FxBevelBlend(face,_BevelHighlight.rgb,hi);
    c=FxBevelBlend(c,_BevelShadow.rgb,lo);
    float power=max(2,_BevelLightingShape.y);
    float spec=max(0,pow(saturate(dot(n,h)),power)-pow(saturate(h.z),power));
    return FxBevelBlend(c,_BevelHighlight.rgb,spec*coverage*_BevelSpecular*_BevelLighting.z);
}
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
float3 SingleBezelContour(float3 face,float depth,float aa,float2 normal)
{
    float t=saturate(depth);
    float coverage=1-smoothstep(1-aa,1+aa,depth);
    float slope=cos(t*3.14159265);
    float light=clamp(dot(normal,float2(-.38,.925))*slope,-1,1);
    float3 lit=lerp(_BezelColor.rgb,_BezelHighlight.rgb,max(0,light)*.72);
    lit=lerp(lit,_BezelShadow.rgb,max(0,-light)*.72);
    float rim=sin(t*3.14159265);
    lit=lerp(lit,_BezelColor.rgb,rim*.35);
    return lerp(face,lit,coverage*_BezelColor.a);
}
float3 SmoothBevelLit(float3 face,float light,float edge)
{
    float amount=saturate(edge*_BevelParams.y);
    float3 lit=lerp(face,_BevelHighlight.rgb,max(0,light)*amount);
    return lerp(lit,_BevelShadow.rgb,max(0,-light)*amount);
}
float3 DoubleBezelLit(float t,float normalY)
{
    t=saturate(t);
    float profile=sin(t*3.14159265);
    float light=saturate(.5+.38*normalY*cos(t*3.14159265));
    float3 metal=lerp(_BezelShadow.rgb,_BezelHighlight.rgb,light);
    return lerp(metal,_BezelColor.rgb,.35+.45*profile);
}
float3 DoubleBezelContour(float3 face,float depth,float aa,float normalY)
{
    if(_BezelParams.y>=2)
    {
        float outerEnd=_BezelParams.z, innerStart=_BezelParams.w;
        float outer=1-smoothstep(outerEnd-aa,outerEnd+aa,depth);
        float inner=smoothstep(innerStart-aa,innerStart+aa,depth)*(1-smoothstep(1-aa,1+aa,depth));
        float3 c=lerp(face,DoubleBezelLit(depth/max(.0001,outerEnd),normalY),outer*_BezelColor.a);
        return lerp(c,DoubleBezelLit((depth-innerStart)/max(.0001,1-innerStart),normalY),inner*_BezelColor.a*saturate(_BezelParams.y-2));
    }
    float outer=1-smoothstep(.44-aa,.44+aa,depth);
    float inner=smoothstep(.56-aa,.56+aa,depth)*(1-smoothstep(1-aa,1+aa,depth));
    float groove=saturate(1-outer-inner)*(1-smoothstep(1-aa,1+aa,depth));
    float3 c=lerp(face,_BezelShadow.rgb,groove*_BezelColor.a);
    c=lerp(c,DoubleBezelLit(depth/.44,normalY),outer*_BezelColor.a);
    return lerp(c,DoubleBezelLit((depth-.56)/.44,normalY),inner*_BezelColor.a);
}
#endif
