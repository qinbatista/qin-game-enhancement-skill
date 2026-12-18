#ifndef CARAVAN_CANVAS
#define CARAVAN_CANVAS
#include "UnityCG.cginc"
#include "UnityUI.cginc"

sampler2D _MainTex;
half4 _TextureSampleAdd;
float4 _ClipRect;
half4 _Color;
float _MotionSeconds;
float _Energy;

struct QinStageVertex
{
    float4 vertex : POSITION;
    half4 color : COLOR;
    float4 uv : TEXCOORD0;
    float4 data : TEXCOORD1;
};
struct QinStagePixel
{
    float4 position : SV_POSITION;
    half4 tint : COLOR;
    float2 uv : TEXCOORD0;
    float2 local : TEXCOORD1;
    float2 data : TEXCOORD2;
#ifdef SLOT_LIGHTING
    float2 projected : TEXCOORD3;
#endif
};
QinStagePixel Vert(QinStageVertex input)
{
    QinStagePixel o;
    o.position = UnityObjectToClipPos(input.vertex);
#ifdef SLOT_LIGHTING
    o.projected = ComputeScreenPos(o.position).xy / o.position.w;
#endif
    o.tint = input.color * _Color;
    o.uv = input.uv.xy;
    o.local = input.vertex.xy;
    o.data = input.data.xy;
    return o;
}
half4 Coverage(QinStagePixel input, half4 paint)
{
    paint *= input.tint;
    #ifdef UNITY_UI_CLIP_RECT
        paint.a *= UnityGet2DClipping(input.local, _ClipRect);
    #endif
    #ifdef UNITY_UI_ALPHACLIP
        clip(paint.a - 0.001);
    #endif
    return paint;
}
half4 ReadArt(QinStagePixel input)
{
    // Alpha8 atlases supply RGB via the per-renderer texture sample add.
    return tex2D(_MainTex, input.uv) + _TextureSampleAdd;
}
#endif
