Shader "Dravio/Diorama/TropicalShoreV21"
{
    Properties
    {
        _Shallow ("Shallow", Color) = (0.08,0.78,0.83,1)
        _Deep ("Deep", Color) = (0.02,0.32,0.65,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Name "TropicalShore"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Shallow;
                half4 _Deep;
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; float2 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; float3 world:TEXCOORD1; };
            Varyings Vert(Attributes v)
            {
                Varyings o; o.world=TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS=TransformWorldToHClip(o.world);o.uv=v.uv;return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                float d=saturate(i.uv.y);
                float wobble=sin(i.world.x*1.1+i.world.z*.8+_Time.y*.8)*.018;
                float line=1-smoothstep(.013,.035,abs(d-.075+wobble));
                float line2=(1-smoothstep(.008,.025,abs(d-.18+wobble*.6)))*.42;
                float wave=sin(i.world.x*2.6+i.world.z*1.1+_Time.y*.5)*sin(i.world.z*3.2-i.world.x*.8-_Time.y*.4);
                half3 col=lerp(_Shallow.rgb,_Deep.rgb,smoothstep(.05,.9,d));
                col=lerp(col,half3(.89,.99,1),saturate(max(line,line2)+smoothstep(.84,.99,wave)*.17));
                return half4(col,1-smoothstep(.72,1,d));
            }
            ENDHLSL
        }
    }
}
