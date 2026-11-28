// Soft cloud banks intersect the opaque scene using the URP camera depth texture.
Shader "Dravio/Diorama/Stylized Cloud"
{
    Properties
    {
        _BaseColor ("Cloud Highlight", Color) = (1,0.98,0.94,1)
        _ShadowColor ("Cloud Shadow", Color) = (0.50,0.66,0.85,1)
        _Opacity ("Opacity", Range(0,1)) = 0.8
        _Drift ("Drift", Range(0,1)) = 0.12
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Name "CloudForward"
            Tags { "LightMode"="UniversalForward" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _ShadowColor;
                half _Opacity;
                half _Drift;
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; float2 worldXZ:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            Varyings vert(Attributes i)
            {
                Varyings o=(Varyings)0;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS=TransformObjectToHClip(i.positionOS.xyz);
                o.worldXZ=TransformObjectToWorld(i.positionOS.xyz).xz; o.uv=i.uv; return o;
            }
            float puff(float2 p,float2 c,float2 size)
            {
                return 1.0-smoothstep(.55,1.0,length((p-c)/size));
            }
            half4 frag(Varyings i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 p=i.uv*2.0-1.0;
                float drift=sin(_Time.y*.18)*_Drift*.12;
                p.x+=drift;
                float body=max(puff(p,float2(-.37,-.08),float2(.46,.55)),
                               puff(p,float2(.29,-.10),float2(.53,.52)));
                body=max(body,puff(p,float2(-.08,.18),float2(.47,.64)));
                body=max(body,puff(p,float2(.49,.04),float2(.34,.43)));
                // Fade at all card edges; avoid a visible rectangle.
                float edge=(1.0-smoothstep(.78,1.0,abs(p.x-drift)))*(1.0-smoothstep(.76,1.0,abs(p.y)));
                float variation=sin(p.x*9.1+p.y*3.2)*sin(p.y*8.2-p.x*4.1);
                half alpha=saturate(body*(.93+.07*variation)*edge)*_Opacity;
                half bright=smoothstep(-.48,.55,p.y+.13*variation);
                half3 col=lerp(_ShadowColor.rgb,_BaseColor.rgb,bright);
                float sceneZ=LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.positionCS)),_ZBufferParams);
                float fade=saturate((sceneZ-LinearEyeDepth(i.positionCS.z,_ZBufferParams))/2.4);
                float clearance=smoothstep(0,5,max(i.worldXZ.x+14,i.worldXZ.y));
                return half4(col,alpha*fade*clearance);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
