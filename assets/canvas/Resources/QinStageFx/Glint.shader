Shader "Qin/Canvas/Glint"
{
    Properties
    {
        _Sweep ("Sweep", Range(0,1)) = 1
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
            #include "QinStageCanvas.cginc"

            #include "QinStageGlint.cginc"
            half4 Frag(QinStagePixel input) : SV_Target
            {
                return Coverage(input, Glimmer(ReadArt(input),input.position.xy));
            }
            ENDCG
        }
    }
    Fallback Off
}
