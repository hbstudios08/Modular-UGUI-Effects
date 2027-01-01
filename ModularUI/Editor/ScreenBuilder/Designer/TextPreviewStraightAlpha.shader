Shader "Hidden/ModularUI/TextPreviewStraightAlpha"
{
    Properties { _MainTex ("Texture", 2D) = "white" {} }
    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always
        Blend Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 frag(v2f_img i) : SV_Target
            {
                float4 c=tex2D(_MainTex,i.uv);
                c.rgb=c.a>0.0001?saturate(c.rgb/c.a):float3(0,0,0);
                return c;
            }
            ENDCG
        }
    }
    Fallback Off
}
