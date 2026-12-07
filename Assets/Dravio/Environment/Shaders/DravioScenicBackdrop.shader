Shader "Dravio/Diorama/Scenic Backdrop Unlit"
{
    Properties
    {
        _BaseMap ("Scenic Backdrop", 2D) = "white" {}
        _Crop ("Cover UV Scale and Offset", Vector) = (1,1,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" "RenderType"="Opaque" }
        Pass
        {
            Name "ScenicBackdrop"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off ZWrite Off ZTest Always
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _Crop;
            CBUFFER_END
            struct A { float4 positionOS:POSITION; float2 uv:TEXCOORD0; };
            struct V { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; };
            V vert(A a)
            {
                V o;
                // Full viewport, independent of camera lens shift, parent scale, or projection.
                // The camera-facing mesh is retained only to give URP a visible renderer bound.
                float2 ndc=a.uv*2.0-1.0;
                o.positionCS=float4(ndc.x,ndc.y*_ProjectionParams.x,UNITY_RAW_FAR_CLIP_VALUE,1.0);
                o.uv=a.uv*_Crop.xy+_Crop.zw;
                return o;
            }
            half4 frag(V i):SV_Target { return half4(SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,saturate(i.uv)).rgb,1); }
            ENDHLSL
        }
    }
    Fallback Off
}
