Shader "Qin/Canvas/SurfaceLight"
{
    Properties
    {
        _Sweep ("Sweep", Range(0,1)) = 1
        [HideInInspector] _NormalY ("Normal grid height", Float) = 1
        [NoScaleOffset] _NormalTex ("Surface normals and exposure", 2D) = "gray" {}
        _Relief ("Normal strength", Range(0,2)) = 1
        _SnowDepth ("Snow", Range(0,1)) = 0
        _SnowMask ("Accumulation", Range(0,1)) = 1
        _KeyLight ("Lighting", Range(0,1)) = 1
        _KeyTint ("Key tint", Color) = (1,1,1,1)
        _FillTint ("Local light", Color) = (1,.65,.28,1)
        _Caustics ("Caustics", Range(0,1)) = 0
        _Sun ("Direction", Vector) = (-.45,.7,.65,0)
        _Lamp ("Lamp", Vector) = (0,0,0,0)
        _Thaw ("Win", Vector) = (0,0,0,0)
        [PerRendererData] _MainTex ("Artwork", 2D) = "white" {}
        [HideInInspector] _Accent ("Animation accent", Range(0,1)) = 0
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
            #define SLOT_LIGHTING
            #include "QinStageCanvas.cginc"

            #include "QinStageGlint.cginc"
            sampler2D _NormalTex;
            float _NormalY, _Caustics;
            half4 _KeyTint, _FillTint;
            float4 _Sun, _Lamp, _Thaw;
            float _SnowDepth, _Relief, _SnowMask, _KeyLight;
            float grain(float2 p)
            {
                float3 q = frac(float3(p.xyx)*.1031);
                q += dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            float LocalLight(float2 delta, float3 n, float depth)
            {
                float3 v = float3(delta,depth);
                return saturate(dot(normalize(v),n)) / (1+dot(delta,delta)*2.6);
            }
            // QIN_RECEIVER_RESPONSE
            half4 Frag(QinStagePixel input) : SV_Target
            {
                half4 ink = ReadArt(input);
                float2 uv = input.uv;
                float2 scene = (input.projected-.5) * _ScreenParams.xy / min(_ScreenParams.x/1600.,_ScreenParams.y/900.);
                half4 mapped = tex2D(_NormalTex,float2(uv.x,(uv.y-.5)*_NormalY+.5));
                float2 slope = mapped.xy*2-1;
                float3 n = normalize(float3(slope*_Relief,sqrt(saturate(1-dot(slope,slope)))));
                float3 L = normalize(_Sun.xyz);
                float3 H = normalize(L+float3(0,0,1));
                half diff = saturate(dot(n,L));
                half spec = pow(saturate(dot(n,H)),29)*.46;
                float lamp = _Lamp.w*LocalLight((_Lamp.xy-scene)/max(_Lamp.z,1.),n,.64);
                float melt = _Thaw.z*LocalLight((_Thaw.xy-scene)/395.,n,.65);
                #ifdef QIN_RECEIVER_LIGHT
                    half3 baseInk = ink.rgb;
                #endif
                half3 metal = lerp(half3(.63,.93,1.),half3(1,.84,.5),saturate(ink.r-ink.b));
                half3 lit = ink.rgb*(half3(.64,.69,.76)+half3(.48,.49,.48)*diff);
                lit += (1-.56*ink.rgb)*metal*spec;
                lit += (.24+.76*ink.rgb)*(1-.70*ink.rgb)*(_FillTint.rgb*lamp*.51 + half3(1,.65,.28)*melt*.96);
                lit *= _KeyTint.rgb;
                if (_Caustics > 0)
                {
                    float t = _MotionSeconds;
                    float2 q = scene * .013;
                    float ridge = sin(q.x + sin(q.y*1.6+t*.8) + t*.68)
                                + cos(q.y*2.1+sin(q.x*1.7-t*.44)+t*.9);
                    float band = exp2(-25*ridge*ridge) * _Caustics * _Energy;
                    lit += (1-lit) * _KeyTint.rgb * band * (.5+.5*diff);
                }
                ink.rgb = lerp(ink.rgb,lit,_KeyLight);
                #ifdef QIN_RECEIVER_LIGHT
                    ink.rgb = ReceiverLight(ink.rgb,baseInk,n,uv,scene,diff,spec,lamp,mapped);
                #endif
                if (_SnowDepth*_SnowMask > .0001)
                {
                    // Static grain sticks to the surface. Only the deposition threshold changes over time.
                    float dust = grain(floor(uv*177));
                    float drift = .058*sin(uv.x*49+uv.y*13)+.036*sin(uv.x*117-uv.y*29);
                    float up = saturate(.72*n.y + (mapped.a-.5)*1.16);
                    float ledge = mapped.b + .08*n.y;
                    float capacity = max(ledge,.71*up);
                    float depth = _SnowDepth*_SnowMask;
                    if (_Thaw.w > 0)
                    {
                        float behind = smoothstep(-130.,140.,scene.x-_Thaw.x);
                        depth = lerp(0.,min(1.,depth*(1.+1.2*(1.-_Thaw.w))),behind);
                    }
                    float edge = capacity + drift + (dust-.5)*.102 - (1.23-.96*depth);
                    float snow = smoothstep(-.068,.071,edge)*smoothstep(0,.18,depth);
                    float crest = saturate(.16+.58*mapped.b+.18*up+drift+.065*dust+.13*smoothstep(.01,.19,edge));
                    half3 ice = lerp(half3(.37,.60,.84),half3(.965,.99,1),crest);
                    ice += .15*pow(dust,18.) + .045*diff + .08*lamp*half3(1,.56,.2);
                    ink.rgb *= 1 - .25*smoothstep(-.16,-.065,edge)*smoothstep(0,.24,depth);
                    ink.rgb = lerp(ink.rgb,ice,snow*.97);
                }
                #ifdef QIN_RECEIVER_LIGHT
                    if (ReceiverInspect(ink.rgb,n,mapped)) return Coverage(input,ink);
                #endif
                return Coverage(input, Glimmer(ink,input.position.xy));
            }
            ENDCG
        }
    }
    Fallback Off
}
