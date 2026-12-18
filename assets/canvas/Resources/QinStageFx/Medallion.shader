Shader "Qin/Canvas/Medallion"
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

            // Shape, lettering and hit region are separate. The fluted mint rim is
            // evaluated per pixel, independent of sprite resolution.
            half4 Frag(QinStagePixel input) : SV_Target
            {
                float2 p = 2*input.uv-1;
                float radius = length(p);
                float phi = atan2(p.y,p.x + .00001);
                float t = _MotionSeconds;
                float light = .5+.5*dot(p,float2(-.63,.77));
                float shine = .5+.5*cos(phi*3 + t*2.26 + input.position.x*.003);
                float knurl = .5+.5*cos(phi*52);
                float bevel = smoothstep(.68,.84,radius);
                float ridge = exp2(-abs(radius-.78)*72)+exp2(-abs(radius-.956)*72);
                float recess = exp2(-abs(radius-.83)*58)+exp2(-abs(radius-.735)*48);
                float3 face = lerp(float3(.94,.55,.10),float3(1,.99,.58),light);
                face += .11*(1-radius*radius);
                float3 rim = lerp(float3(.60,.24,.046),float3(1,.89,.47),shine);
                rim += .19*knurl;
                float3 metal = lerp(face,rim,bevel);
                metal += (.48*ridge-.34*recess)*float3(.83,.96,.83);
                metal += bevel*pow(shine,5)*.34*_Energy;
                metal += .34*pow(saturate(1-abs(p.y-.83*p.x-.48)),17)*_Energy;
                return Coverage(input,half4(saturate(metal),1));
            }
            ENDCG
        }
    }
    Fallback Off
}
