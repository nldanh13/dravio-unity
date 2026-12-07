#ifndef DRAVIO_TOON_LIGHTING_INCLUDED
#define DRAVIO_TOON_LIGHTING_INCLUDED
// Shared URP main-light response for the diorama materials. Linear RGB.
// Broad world-space brush tones use derivatives to fade detail at a distance.
half DravioSoftRamp(half ndl, half threshold, half softness)
{
    half width = max(softness, 0.01h);
    return smoothstep(threshold-width, threshold+width, ndl);
}
// Matte painterly response (no specular term anywhere in this file).
// Shaded side never drops below DRAVIO_MIN_AMBIENT and leans to a soft warm violet
// instead of a muddy grey; SSAO (URP renderer feature) darkens crevices and contact.
#define DRAVIO_MIN_AMBIENT 0.52h
static const half3 DravioWarmViolet = half3(0.80h, 0.76h, 0.96h);
half3 DravioPainterlyShadowTint(half3 shadowTint)
{
    return lerp(shadowTint, DravioWarmViolet, 0.45h);
}
// x = direct-light occlusion, y = ambient occlusion. 1 when SSAO is off or unavailable.
half2 DravioSSAO(float4 positionCS)
{
#if defined(_SCREEN_SPACE_OCCLUSION)
    AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(positionCS));
    return half2(ao.directAmbientOcclusion, ao.indirectAmbientOcclusion);
#else
    return half2(1.0h, 1.0h);
#endif
}
half3 DravioMatteShade(half3 lighting, half3 shadowTint, half lit, half ambientOcclusion)
{
    // Painted floor: lifts the dark side, keeps its violet hue, still lets SSAO deepen contact.
    half3 floorTint = lerp(DravioPainterlyShadowTint(shadowTint), half3(1,1,1), lit);
    return max(lighting, DRAVIO_MIN_AMBIENT * floorTint * ambientOcclusion);
}
half3 DravioCozyLightAO(half3 n, Light light, half3 floorColor, half3 shadowTint,
                        half threshold, half softness, half ambientStrength, half wrap, half2 ao)
{
    half ndl = dot(n, light.direction);
    half ramp = DravioSoftRamp(ndl, threshold, softness);
    half attenuation = light.shadowAttenuation * light.distanceAttenuation;
    half3 tint = DravioPainterlyShadowTint(shadowTint);
    half3 ambient = max(SampleSH(n), floorColor) * ambientStrength * ao.y;
    half3 direct = light.color * attenuation * ao.x * (ramp * 0.68h + saturate((ndl+0.35h)/1.35h)*wrap);
    half3 lighting = direct + ambient * lerp(tint, half3(1,1,1), ramp * attenuation);
    return DravioMatteShade(lighting, shadowTint, ramp * attenuation, ao.y);
}
half3 DravioCozyLight(half3 n, Light light, half3 floorColor, half3 shadowTint,
                      half threshold, half softness, half ambientStrength, half wrap)
{
    return DravioCozyLightAO(n, light, floorColor, shadowTint, threshold, softness, ambientStrength, wrap, half2(1.0h, 1.0h));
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
// Painterly micro-grain / brush variation: a very light (~6.5%) world-space value noise,
// projected on the three axes by the normal so every face gets it, two brush scales.
// Fades out where a pixel covers more than a few centimetres (no shimmer at a distance).
#define DRAVIO_PAINT_GRAIN 0.065h
half DravioPaintGrain(float3 p, half3 n)
{
    half3 w = abs(n); w = w / max(w.x + w.y + w.z, 1e-3h);
    float2 a = p.zy, b = p.xz, c = p.xy;
    float coarse = DravioValueNoise(a * 3.1) * w.x + DravioValueNoise(b * 3.1 + 7.7) * w.y + DravioValueNoise(c * 3.1 + 3.3) * w.z;
    float fine   = DravioValueNoise(a * 9.7 + 1.9) * w.x + DravioValueNoise(b * 9.7 + 5.1) * w.y + DravioValueNoise(c * 9.7 + 8.4) * w.z;
    float v = coarse * 0.65 + fine * 0.35;          // 0..1
    float footprint = max(length(ddx(p)), length(ddy(p)));
    half fade = 1.0h - smoothstep(0.03, 0.22, footprint);
    return 1.0h + DRAVIO_PAINT_GRAIN * (half)(v * 2.0 - 1.0) * fade;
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
