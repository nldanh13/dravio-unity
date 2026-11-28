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
#endif
