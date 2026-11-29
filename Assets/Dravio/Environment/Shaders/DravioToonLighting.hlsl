#ifndef DRAVIO_TOON_LIGHTING_INCLUDED
#define DRAVIO_TOON_LIGHTING_INCLUDED
// Shared URP main-light response for the diorama materials. Linear RGB.
// Broad world-space brush tones use derivatives to fade detail at a distance.
half DravioSoftRamp(half ndl, half threshold, half softness)
{
    half width = max(softness, 0.01h);
    return smoothstep(threshold-width, threshold+width, ndl);
}
half3 DravioCozyLight(half3 n, Light light, half3 floorColor, half3 shadowTint,
                      half threshold, half softness, half ambientStrength, half wrap)
{
    half ndl = dot(n, light.direction);
    half ramp = DravioSoftRamp(ndl, threshold, softness);
    half attenuation = light.shadowAttenuation * light.distanceAttenuation;
    half3 ambient = max(SampleSH(n), floorColor) * ambientStrength;
    half3 direct = light.color * attenuation * (ramp * 0.68h + saturate((ndl+0.35h)/1.35h)*wrap);
    return direct + ambient * lerp(shadowTint, half3(1,1,1), ramp * attenuation);
}
half DravioBrush(float3 p, half strength)
{
    float broad = sin(dot(p, float3(.43,.24,.37))) * sin(dot(p,float3(-.28,.41,.56))+1.4);
    float fine = sin(dot(p,float3(2.8,1.1,-1.7))) * sin(dot(p,float3(1.6,-.9,2.4)));
    float footprint = max(length(ddx(p)),length(ddy(p)));
    return 1.0h + strength * (0.78h*broad + 0.22h*fine*(1-smoothstep(.08,.4,footprint)));
}
// Smooth 2D value noise (0..1), no texture read.
float DravioHash21(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}
float DravioValueNoise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    float2 u = f * f * (3.0 - 2.0 * f);
    float a = DravioHash21(i), b = DravioHash21(i + float2(1,0));
    float c = DravioHash21(i + float2(0,1)), d = DravioHash21(i + float2(1,1));
    return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
}
// Low-frequency world-space colour patches for grass caps: two octaves, upward faces only,
// so cliffs and sides keep their colour. strength 0 returns the albedo unchanged.
half3 DravioGrassVariation(half3 albedo, float3 positionWS, half3 n, half scale, half3 warm, half3 cool, half strength)
{
    float2 p = positionWS.xz * scale;
    float v = DravioValueNoise(p) * 0.65 + DravioValueNoise(p * 2.7 + 17.3) * 0.35;
    half3 tint = lerp(cool, warm, smoothstep(0.25, 0.75, v));
    half up = smoothstep(0.55h, 0.85h, n.y);
    // Blend actual painted tones so the bright grass can also gain cooler, darker patches.
    float brush = DravioValueNoise(positionWS.xz * .85 + 2.3 * v);
    half3 varied = tint * lerp(.76h, .98h, smoothstep(.20, .80, brush));
    return lerp(albedo, varied, saturate(strength * 1.45h) * up);
}
#endif
