Shader "Qin/Canvas/NormalBake"
{
    Properties { _MainTex ("Artwork", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Bake
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Step;
            float HeightAt(float2 uv)
            {
                half4 c = tex2D(_MainTex,uv);
                return c.a * (.38 + dot(c.rgb,half3(.213,.715,.072))*.62);
            }
            float Cover(float2 uv, float y)
            {
                float2 q = uv + float2(0,y);
                return tex2D(_MainTex,q).a * step(q.y,1);
            }
            half4 Bake(v2f_img input) : SV_Target
            {
                float2 p = input.uv;
                p.y += (p.y - .5) * _Step.w;
                float2 x = float2(_Step.x,0), y = float2(0,_Step.y);
                // Image UVs have positive Y towards the sky. Unpremultiplied RGB outside the cutout has no height.
                float2 grad = float2(HeightAt(p-x)-HeightAt(p+x),HeightAt(p-y)-HeightAt(p+y));
                float2 broad = float2(HeightAt(p-3*x)-HeightAt(p+3*x),HeightAt(p-3*y)-HeightAt(p+3*y));
                float3 n = normalize(float3(grad*1.65 + broad*.6, 1));
                // How much sky is visible just above this texel? It gives thickness to an exposed ridge.
                float gap = _Step.z;
                float sky = 1 - (.24*Cover(p,gap*.12)+.23*Cover(p,gap*.31)+.21*Cover(p,gap*.56)
                                 +.18*Cover(p,gap*.78)+.14*Cover(p,gap));
                return half4(n.xy*.5+.5,sky,saturate(.5+.65*broad.y));
            }
            ENDCG
        }
    }
    Fallback Off
}
