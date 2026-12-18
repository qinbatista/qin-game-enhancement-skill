Shader "Qin/Canvas/Foil"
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

            // Local glyph-space metallic bands keep their position under a Canvas rescale.
            // Header Text uses 2x point size, centred on its parent.
            half4 Frag(QinStagePixel input) : SV_Target
            {
                half4 ink = ReadArt(input);
                float y = saturate(input.local.y / 144.0 + .5);
                float x = input.local.x / 1220;
                float mirrored = smoothstep(.38,.65,y);
                float highlight = exp2(-abs(y-.64)*17) + .8*exp2(-abs(y-.13)*23);
                float beam = x + .1*y - (frac(.188*_MotionSeconds + .17)*2.48 - .95);
                float spec = exp2(-beam*beam*466)*_Energy;
                float3 gold = lerp(float3(1,.63,.22),float3(1,.97,.69),mirrored);
                gold += (.51*highlight + .66*spec)*float3(.3,.73,.87);
                gold -= .24*float3(0,.76,1)*exp2(-abs(y-.46)*17);
                ink.rgb *= saturate(gold);
                return Coverage(input, ink);
            }
            ENDCG
        }
    }
    Fallback Off
}
