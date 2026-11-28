Shader "Dravio/Diorama/SG_Dravio_WaterfallAndWind"
{
 Properties { _BaseColor ("Flow color", Color)=(.07,.53,.71,1)
 _Ribbon ("Along ribbon",Float)=0
 _Speed ("UV speed", Float)=.8 }
 SubShader { Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
 Pass { Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 half4 _BaseColor;
 float _Speed,_Ribbon;
 CBUFFER_END
 struct App { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
 struct Vary { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
 Vary vert(App a){ Vary o; o.pos=TransformObjectToHClip(a.vertex.xyz); o.uv=a.uv; return o; }
 half4 frag(Vary i):SV_Target {
 float2 coords=lerp(i.uv,i.uv.yx,_Ribbon);
 float2 uv=coords+float2(0,_Time.y*_Speed);
 float strand=sin(uv.x*36+1.3*sin(uv.y*9+uv.x*4));
 float streak=smoothstep(.38,.96,strand)*(.6+.4*sin(uv.y*15+uv.x*8));
 float edge=smoothstep(0,.16,coords.x)*smoothstep(0,.16,1-coords.x);
 return half4(lerp(_BaseColor.rgb,half3(.83,.97,1),streak),_BaseColor.a*edge*(.45+.55*streak));
 }
 ENDHLSL
 } }
}