// Skybox material per preview camera. Directional day-to-astral blend, no sky textures.
Shader "Dravio/Diorama/SG_Dravio_CloudAndDualSky"
{
    Properties
    {
        _DayHorizon ("Day Horizon", Color) = (0.68,0.86,0.96,1)
        _DayZenith ("Day Zenith", Color) = (0.18,0.48,0.90,1)
        _NightHorizon ("Astral Horizon", Color) = (0.39,0.35,0.69,1)
        _NightZenith ("Astral Zenith", Color) = (0.045,0.08,0.25,1)
        _StarColor ("Stars", Color) = (0.88,0.95,1,1)
        _AstralAxis ("Astral Direction", Vector) = (0.788,0,0.616,0)
        _StarStrength ("Stars", Range(0,1)) = 0.8
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off
        Pass
        {
            Name "Sky"
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _DayHorizon, _DayZenith, _NightHorizon, _NightZenith, _StarColor;
                float4 _AstralAxis;
                half _StarStrength;
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS:SV_POSITION; float3 ray:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert(Attributes i)
            {
                Varyings o=(Varyings)0;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS=TransformObjectToHClip(i.positionOS.xyz);
                o.ray=i.positionOS.xyz;
                return o;
            }
            float hash21(float2 p)
            {
                float3 q=frac(float3(p.xyx)*.1031);
                q+=dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z);
            }
            half4 frag(Varyings i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 d=normalize(i.ray);
                float axis=dot(d,SafeNormalize(_AstralAxis.xyz));
                // Derive viewport coordinates from the view ray (independent of target Y flip).
                float3 v=mul((float3x3)UNITY_MATRIX_V,d);
                float2 ndc=v.xy*float2(abs(UNITY_MATRIX_P._m00),abs(UNITY_MATRIX_P._m11))/max(-v.z,.001);
                half night=smoothstep(.02,.45,ndc.x)*smoothstep(.01,.32,ndc.y)*smoothstep(.04,.38,axis);
                // Diorama looks downward; bias gradient to keep a visible sky
                // beyond the floating islands even below the physical horizon.
                half altitude=smoothstep(-.80,.12,d.y);
                half3 day=lerp(_DayHorizon.rgb,_DayZenith.rgb,altitude);
                half3 dusk=lerp(_NightHorizon.rgb,_NightZenith.rgb,altitude);
                float2 grid=float2(d.y,d.x*.62-d.z*.79)*95.0;
                float2 cell=floor(grid),f=frac(grid)-.5;
                float chance=hash21(cell);
                float2 offset=float2(hash21(cell+17.0),hash21(cell+43.0))*.46-.23;
                float dist=length(f-offset);
                float aa=max(.015,length(fwidth(grid))*.7);
                float radius=lerp(.035,.085,hash21(cell+7.0));
                half star=(1.0-smoothstep(radius,radius+aa,dist))*step(.976,chance);
                // Fade unresolved point stars rather than let them shimmer.
                star*=1.0-smoothstep(.15,.75,length(fwidth(grid)));
                half3 color=lerp(day,dusk,night)+_StarColor.rgb*star*night*_StarStrength;
                return half4(color,1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
