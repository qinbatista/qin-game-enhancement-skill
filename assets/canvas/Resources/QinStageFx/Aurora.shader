Shader "Qin/Canvas/Aurora"
{
    Properties
    {
        [PerRendererData] _MainTex ("Artwork", 2D) = "white" {}
        [NoScaleOffset] _CurtainTex ("Curtain RGBA", 2D) = "black" {}
        [HideInInspector] _CurtainTexMode ("Enable Curtain", Float) = 0
        [HideInInspector] _CurtainTexRect ("Curtain UV", Vector) = (0,0,1,1)
        [HideInInspector] _SkyRegion ("Sky extent", Vector) = (0,0,1,.20)
        _Color ("Tint", Color) = (1,1,1,1)
        _Energy ("Intensity", Range(0,2)) = 1
        [HideInInspector] _MotionSeconds ("Scene time", Float) = 0
        [HideInInspector] _Stencil ("Reference", Float) = 0
        [HideInInspector] _StencilComp ("Comparison", Float) = 8
        [HideInInspector] _StencilOp ("Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Write", Float) = 255
        [HideInInspector] _StencilReadMask ("Read", Float) = 255
        [HideInInspector] _ColorMask ("Channels", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Alpha clip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "QinStageCanvas.cginc"
            sampler2D _CurtainTex;
            float _CurtainTexMode;
            float4 _CurtainTexRect;
            float4 _SkyRegion;


            // The two emission sheets have separate base curves and vertical structure.
            // Camera UVs are never displaced. Blue shadow, alpine snow and fur stay fixed.
            float3 Sheet(float x, float y, float t, float height, float drift, float3 lower, float3 upper)
            {
                float u = x + drift*t + .009*sin(26*x-1.2*t);
                float wave = .034*sin(u*13 + .44*t) + .017*sin(39*u - .84*t) + .007*cos(69*u + .35*t);
                float z = height + wave - y;
                float ray = u + z * (.114 + .059*cos(9*u+t*.7));
                float ribs = .65 + .24*sin(ray*308 + 2.6*sin(81*ray-t*.6)) + .11*sin(ray*718);
                float reach = 10 + 6*sin(18*u-.62*t);
                float column = exp2(-max(0,z)*reach) * smoothstep(-.022,.011,z) * ribs;
                float hem = exp2(-abs(z)*116) * (.56+.44*ribs);
                float pulse = .72 + .28*cos(36*u+.83*t);
                return pulse*(column*lerp(lower, upper, saturate(z*9)) + lower*hem*.49);
            }

            half4 Frag(QinStagePixel input) : SV_Target
            {
                half4 ink = ReadArt(input);
                float x = input.uv.x;
                float y = 1 - input.uv.y;
                if (_CurtainTexMode != 0)
                {
                    // Design coordinates refer to the whole untrimmed Qin image. Advect emission only.
                    float2 uv = (float2(x,y) - _SkyRegion.xy) / _SkyRegion.zw;
                    if (_CurtainTexMode > 0 && all(uv >= 0) && all(uv <= 1))
                    {
                        float t = _MotionSeconds;
                        float h = .28 + .127*sin(uv.x*14 - t*.72) + .078*cos(uv.x*29 + t*.56);
                        float flow = .069*sin(t*.61) + .009*sin(uv.x*23 - t*.86 + uv.y*2.0);
                        float2 curtain = float2(.095 + .81*uv.x + flow, 1 - uv.y - h);
                        float2 coord = _CurtainTexRect.xy + curtain*_CurtainTexRect.zw;
                        half4 texel = tex2D(_CurtainTex, saturate(coord));
                        float rays = .78 + .21*cos(curtain.x*381 + 4*sin(54*uv.x+t) + uv.y*3.7);
                        float pulse = .83 + .17*sin(uv.x*41 - t*1.53);
                        float skyline = (1 - smoothstep(.50,1,uv.y)) * (1 - smoothstep(.15,.52,ink.r));
                        float3 radiance = texel.rgb*float3(.45,1.18,.93)*texel.a*rays*pulse*skyline;
                        ink.rgb = 1 - (1 - ink.rgb)*exp2(-radiance * 3.18 * _Energy);
                    }
                }
                else if (y < .265)
                {
                    float t = _MotionSeconds;
                    float cyan = smoothstep(.04,.39,ink.g-ink.r) * smoothstep(-.28,.09,ink.g-ink.b);
                    float sky = 1-smoothstep(.099,.232,y);
                    float mask = max(sky * (1-smoothstep(.25,.67,ink.r)), cyan * (1-smoothstep(.21,.265,y)));
                    float drift = .5+.5*sin(x*60-1.9*t + 1.36*sin(24*x+.67*t)+y*2.8);
                    float3 light = Sheet(x,y,t,.116,.017,float3(.08,.98,.54),float3(.18,.27,.87));
                    light += .51*Sheet(x,y,t,.077,-.023,float3(.07,.67,1),float3(.56,.12,.78));
                    // Re-light the painted curtain selectively. Do not warp the input.
                    float3 night = float3(.022,.081,.26);
                    float3 base = lerp(ink.rgb,night,cyan*(.58-.50*drift));
                    float3 composite = 1-(1-base)*exp2(-light*1.87);
                    ink.rgb = lerp(ink.rgb,composite,saturate(_Energy*mask));
                }
                return Coverage(input, ink);
            }
            ENDCG
        }
    }
    Fallback Off
}
