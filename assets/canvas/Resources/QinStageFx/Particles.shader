Shader "Qin/Canvas/Particles"
{
    Properties
    {
        [PerRendererData] _MainTex ("Artwork", 2D) = "white" {}
        [NoScaleOffset] _SnowTex ("Snow RGBA", 2D) = "black" {}
        [HideInInspector] _SnowTexMode ("Enable Snow", Float) = 0
        [HideInInspector] _SnowTexRect ("Snow UV", Vector) = (0,0,1,1)
        [NoScaleOffset] _MistTex ("Mist RGBA", 2D) = "black" {}
        [HideInInspector] _MistTexMode ("Enable Mist", Float) = 0
        [HideInInspector] _MistTexRect ("Mist UV", Vector) = (0,0,1,1)
        [NoScaleOffset] _SparkTex ("Spark RGBA", 2D) = "black" {}
        [HideInInspector] _SparkTexMode ("Enable Spark", Float) = 0
        [HideInInspector] _SparkTexRect ("Spark UV", Vector) = (0,0,1,1)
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
        Blend SrcAlpha One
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
            sampler2D _SnowTex;
            float _SnowTexMode;
            float4 _SnowTexRect;
            sampler2D _MistTex;
            float _MistTexMode;
            float4 _MistTexRect;
            sampler2D _SparkTex;
            float _SparkTexMode;
            float4 _SparkTexRect;


            // One packed UI mesh per depth. UV1 selects halo, star, soft snow, ring,
            // hexagonal snow crystal, vapour or a spinning reward disc.
            half4 Frag(QinStagePixel input) : SV_Target
            {
                float2 p = input.uv * 2 - 1;
                float d = dot(p,p);
                float r = sqrt(d);
                float kind = input.data.x;
                float a = saturate(1-d);
                // Low-cost CPU simulated particles skip all texture reads and shape evaluation.
                if (kind < -.5) return Coverage(input,half4(1.,1.,1.,a*a*_Energy));
                float3 rgb = 1;
                // Packed mesh shape selects the emitter. Mode -1 mutes its bound texture for QA.
                if (kind > .5 && kind < 1.5 && _SparkTexMode != 0)
                {
                    half4 star = tex2D(_SparkTex, _SparkTexRect.xy + input.uv * _SparkTexRect.zw);
                    rgb = star.rgb;
                    a = star.a * saturate(_SparkTexMode) * 1.55;
                }
                else if (((kind > 1.5 && kind < 2.5) || (kind > 3.5 && kind < 4.5)) && _SnowTexMode != 0)
                {
                    half4 flake = tex2D(_SnowTex, _SnowTexRect.xy + input.uv * _SnowTexRect.zw);
                    rgb = flake.rgb;
                    float soft = .66*(1-smoothstep(.24,.66,r))+.34*a*a;
                    a = (kind > 3 ? flake.a : .72*soft + .46*flake.a) * saturate(_SnowTexMode);
                }
                else if (kind > 4.5 && kind < 5.5 && _MistTexMode != 0)
                {
                    half4 mist = tex2D(_MistTex, _MistTexRect.xy + input.uv * _MistTexRect.zw);
                    rgb = mist.rgb;
                    a = mist.a * saturate(_MistTexMode) * 1.87;
                }
                else if (kind < .5) a = a*a*a;
                else if (kind < 1.5)
                {
                    float2 q = abs(p);
                    a = saturate(exp2(-106*d) + exp2(-min(q.x,q.y)*46) * a*a + .16*exp2(-d*5));
                }
                else if (kind < 2.5)
                    a = .66*(1-smoothstep(.24,.66,r))+.34*a*a;
                else if (kind < 3.5)
                    a = exp2(-abs(r-.84)*36) + .26*exp2(-abs(r-.81)*8);
                else if (kind < 4.5)
                {
                    float2 q = abs(p);
                    float2 axis = float2(.5,.8660254);
                    q = dot(q,axis)>q.x ? float2(dot(q,axis),abs(dot(q,axis.yx*float2(-1,1)))) : q;
                    float arms = min(q.y, abs(q.y - (q.x-.39)*.84) + max(0, q.x-.68));
                    a = (1-smoothstep(.016,.10,arms)) * (1-smoothstep(.78,1,r)) + .18*a*a;
                }
                else if (kind < 5.5)
                {
                    float swirl = sin(8*p.x+input.data.y+sin(5*p.y)) * cos(7*p.y-input.data.y*.7);
                    a = a*a*(.7+.28*swirl);
                }
                else
                {
                    float rim = exp2(-abs(r-.76)*28);
                    a = (1-smoothstep(.82,.96,r)) * (.42+.52*rim+.2*p.y);
                    rgb = float3(1,.52+.39*rim,.06+.34*rim);
                }
                return Coverage(input, half4(rgb, saturate(a)*_Energy));
            }
            ENDCG
        }
    }
    Fallback Off
}
