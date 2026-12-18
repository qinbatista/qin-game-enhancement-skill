float _Accent, _Sweep;
half4 Glimmer(half4 ink, float2 screen)
{
    float2 p = screen / _ScreenParams.xy;
    // Narrow glint with a weak trailing band. It crosses the whole ornament
    // continuously instead of restarting at each sprite or font glyph.
    float x = p.x + .21 * p.y;
    float phase = frac(_MotionSeconds * .206 + .14) * 3.7 - .55;
    float d = x - phase;
    float sheen = exp2(-d*d * 730) + .19 * exp2(-abs(d+.07) * 48);
    half light = saturate(dot(ink.rgb, half3(.6,.8,.3)) - .28);
    half3 spec = lerp(half3(.47,.91,1),half3(1,.94,.65),saturate(ink.r-ink.b));
    ink.rgb += (1-ink.rgb)*spec * (_Energy * light * (.81 * sheen * _Sweep + _Accent));
    return ink;
}
