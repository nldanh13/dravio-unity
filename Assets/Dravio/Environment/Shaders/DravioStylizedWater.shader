// Phase 2 preview shader; derived from DravioPainterlyLit, separate from runtime materials.
// Dravio U1-ENV - stylized "painterly" lit shader for the Origin Sanctuary kit.
// URP 17 (Unity 6). Mobile friendly: main light only, SH ambient, no normal maps,
// one texture sample (+1 emission). SRP Batcher compatible (all material
// properties live in UnityPerMaterial).
//   * soft two-tone light ramp with a cool painted shadow tint
//   * vertex colour RGB = painted AO, vertex colour A = wind weight / path mask
//   * optional alpha clip (foliage cards) and pulsing emission (runes, glow caps)
//   * world-space ground tones and two-sided foliage lighting; no extra texture reads
//   * U1-ENV.3 globals (set by the Living Environment, all zero by default so the
//     U1-ENV.2 look is unchanged when no Living Environment is in the scene):
//       _DravioWind   x = extra wind strength, y = gust 0..1, zw = gust direction (xz)
//       _DravioLiving x = night glow 0..1 (emission boost), y = ambient floor cut 0..1
Shader "Dravio/Diorama/SG_Dravio_StylizedWater"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _AbyssTone ("Deep abyss palette", Range(0,1)) = 0
        [NoScaleOffset] _EmissionMap ("Emission Map", 2D) = "black" {}
        [HDR] _EmissionColor ("Emission Color", Color) = (0,0,0,1)
        _EmissionPulse ("Emission Pulse", Range(0,1)) = 0.35
        _PulseSpeed ("Pulse Speed", Float) = 1.3

        _ShadowTint ("Shadow Tint", Color) = (0.62,0.66,0.86,1)
        _RampThreshold ("Ramp Threshold", Range(-1,1)) = 0.05
        _RampSoftness ("Ramp Softness", Range(0.01,1)) = 0.48
        _AmbientStrength ("Ambient Strength", Range(0,2)) = 1
        _AmbientFloor ("Ambient Floor", Color) = (0.24,0.26,0.30,1)
        _VertexAO ("Vertex AO Strength", Range(0,1)) = 0
        _RimColor ("Rim Color", Color) = (1,0.92,0.74,1)
        _RimStrength ("Rim Strength", Range(0,1)) = 0.12

        _WindStrength ("Wind Strength (x vertex A)", Range(0,0.5)) = 0
        _WindSpeed ("Wind Speed", Float) = 1.6
        _PathColor ("Path Colour (x vertex A)", Color) = (0.62,0.49,0.33,1)
        _PathBlend ("Path Blend", Range(0,1)) = 0
        _BrightFantasy ("Bright Fantasy grade", Range(0,1)) = 0
        _SoftSheen ("Soft surface sheen", Range(0,0.3)) = 0
        _GroundDetail ("Ground Tonal Variation", Range(0,0.3)) = 0.18
        _LeafTransmission ("Leaf Backlight", Range(0,0.3)) = 0.14

        [Toggle(_ALPHATEST_ON)] _AlphaClip ("Alpha Clip", Float) = 0
        _Cutoff ("Alpha Cutoff", Range(0,1)) = 0.45
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" }
        LOD 200

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_BaseMap);      SAMPLER(sampler_BaseMap);
        TEXTURE2D(_EmissionMap);  SAMPLER(sampler_EmissionMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _AbyssTone;
            half4 _EmissionColor;
            half _EmissionPulse;
            half _PulseSpeed;
            half4 _ShadowTint;
            half _RampThreshold;
            half _RampSoftness;
            half _AmbientStrength;
            half4 _AmbientFloor;
            half _VertexAO;
            half4 _RimColor;
            half _RimStrength;
            half _WindStrength;
            half _WindSpeed;
            half4 _PathColor;
            half _PathBlend;
            half _BrightFantasy;
            half _SoftSheen;
            half _GroundDetail;
            half _LeafTransmission;
            half _Cutoff;
        CBUFFER_END

        // Globals (outside UnityPerMaterial, so the SRP Batcher is unaffected).
        float4 _DravioWind;
        half4 _DravioLiving;

        float3 DravioWind(float3 positionWS, half weight)
        {
            float gust = saturate(_DravioWind.y);
            float w = weight * _WindStrength * max(0.0, 1.0 + _DravioWind.x + gust * 0.8);
            float phase = _Time.y * _WindSpeed + positionWS.x * 0.6 + positionWS.z * 0.45;
            positionWS.x += sin(phase) * w;
            positionWS.z += cos(phase * 0.83) * w * 0.6;
            // Gusts lean foliage downwind (amplitude only, so no phase pops).
            float lean = weight * _WindStrength * gust * (0.75 + 0.25 * sin(phase * 0.37));
            positionWS.xz += _DravioWind.zw * lean;
            return positionWS;
        }

        half DravioAlpha(float2 uv)
        {
            return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a * _BaseColor.a;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "DravioToonLighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                half4  color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3  normalWS   : TEXCOORD2;
                half   fogFactor  : TEXCOORD3;
                half4  color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 positionWS = DravioWind(TransformObjectToWorld(input.positionOS.xyz), input.color.a);
                o.positionWS = positionWS;
                o.positionCS = TransformWorldToHClip(positionWS);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.color = input.color;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings input, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                #if defined(_ALPHATEST_ON)
                    clip(albedo.a - _Cutoff);
                #endif


                // Water proxy: world-space flow on walls and broad ripples on caps.
                // Scene depth drives tint and alpha; no refraction grab.
                half3 n = normalize(input.normalWS);
                float3 p = input.positionWS;
                half vertical = 1.0h - abs(n.y);
                float phase = p.y * 3.4 + _Time.y * 2.0;
                float lateral = (p.x+p.z)*1.6;
                float waveA = sin(p.x*1.2+p.z*.64-_Time.y*.8);
                float waveB = sin(p.z*1.5-p.x*.52+_Time.y*.55);
                float stream = sin(lateral + .23*sin(phase));
                float band = lerp(.5+.25*(waveA+waveB),.5+.5*stream,vertical);
                float footprint = max(length(ddx(p)),length(ddy(p)));
                half detailFade = 1.0h-smoothstep(.10,.75,footprint);
                half foam = smoothstep(.81,.98,band)*detailFade;
                half3 baseWater = _BaseColor.rgb * lerp(.72h,1.13h,band);
                half3 water = lerp(baseWater,half3(.83,.97,1),foam*.42h);
                Light light = GetMainLight(TransformWorldToShadowCoord(p));
                half3 lighting = DravioCozyLight(n,light,_AmbientFloor.rgb,_ShadowTint.rgb,_RampThreshold,_RampSoftness,_AmbientStrength,.22h);
                float sceneZ=LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(input.positionCS)),_ZBufferParams);
                float depth=max(0,sceneZ+TransformWorldToView(p).z);
                // Suspended pools can see the sky through their floor. Treat a far-plane
                // sample as open water and keep the ripple colours visible at full depth.
                half clearBed = sceneZ < _ProjectionParams.z * .99;
                half depthTint = clearBed ? saturate(depth/5) : .65h;
                half3 deep = lerp(half3(.012,.14,.25), half3(.035,.32,.38), band);
                water=lerp(water,deep,depthTint*.62h);
                half shore=clearBed*(1-smoothstep(.05,.42+.09*waveA,depth));
                half3 color = water * max(lighting,half3(.52,.55,.58));
                color = MixFog(color, input.fogFactor);
                half3 normalWater=lerp(color,half3(.74,.92,.88),shore*(.22h+.36h*foam));
                half3 abyss=_BaseColor.rgb*lerp(.88h,1.32h,band)+half3(.012h,.025h,.044h)*foam;
                // Clear painted pond: 0.55 alpha at the shore so the stone/sand bed shows through,
                // easing to 0.92 in the deep middle (scene depth below the surface, metres).
                half clarity = clearBed ? lerp(.55h,.92h,smoothstep(0,1.6,depth)) : .92h;
                return half4(lerp(normalWater,abyss,_AbyssTone),lerp(clarity,.99h,_AbyssTone));
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                half4  color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings ShadowVert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                float3 positionWS = DravioWind(TransformObjectToWorld(input.positionOS.xyz), input.color.a);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 lightDir = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDir = _LightDirection;
                #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDir));
                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.positionCS = positionCS;
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return o;
            }

            half4 ShadowFrag(Varyings input) : SV_Target
            {
                #if defined(_ALPHATEST_ON)
                    clip(DravioAlpha(input.uv) - _Cutoff);
                #endif
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                half4  color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings DepthVert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 positionWS = DravioWind(TransformObjectToWorld(input.positionOS.xyz), input.color.a);
                o.positionCS = TransformWorldToHClip(positionWS);
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return o;
            }

            half DepthFrag(Varyings input) : SV_Target
            {
                #if defined(_ALPHATEST_ON)
                    clip(DravioAlpha(input.uv) - _Cutoff);
                #endif
                return input.positionCS.z;
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
