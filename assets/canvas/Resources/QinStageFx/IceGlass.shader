Shader "Qin/Canvas/IceGlass"
{
    Properties
    {
        [PerRendererData] _MainTex ("Artwork", 2D) = "white" {}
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

            half4 Frag(QinStagePixel input) : SV_Target
            {
                float2 p = input.position.xy / _ScreenParams.xy;
                float t = _MotionSeconds;
                float s = .5 + .5*sin(15*p.x - 3.5*p.y + 1.27*t + 1.9*sin(8*p.y + .57*t));
                float2 edge = (.5 - abs(input.uv - .5)) * float2(178,162);
                float d = min(edge.x,edge.y);
                float node = length(edge);
                float pulse = .52 + .48 * sin(4.4*t + 15*p.x - 1.7*p.y);
                float cross = exp2(-.072*node) * (1.18*exp2(-.73*d)+.23);
                float aura = exp2(-d*.123) * .14 + exp2(-d*.72) * .24;
                float halo = exp2(-.00059 * dot(edge-float2(89,81),edge-float2(89,81)));
                half4 paint = Coverage(input, half4(1,1,1,1));
                paint.rgb += (aura + .13*halo + _Energy*.091*s*s) * half3(.05,.74,.80);
                paint.rgb += cross * (.71 + _Energy * .69*pulse) * half3(.69,1,.94);
                return paint;
            }
            ENDCG
        }
    }
    Fallback Off
}
