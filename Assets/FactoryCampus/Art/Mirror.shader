Shader "FactoryCampus/Mirror"
{
 Properties { _MainTex("Reflection",2D)="black"{} }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
 Pass {
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); float4x4 _ReflectionVP;
 struct Attributes {float4 positionOS:POSITION;};
 struct Varyings {float4 positionCS:SV_POSITION;float4 reflection:TEXCOORD0;};
 Varyings vert(Attributes v){Varyings o;float3 world=TransformObjectToWorld(v.positionOS.xyz);o.positionCS=TransformWorldToHClip(world);o.reflection=mul(_ReflectionVP,float4(world,1));return o;}
 half4 frag(Varyings i):SV_Target {float2 uv=i.reflection.xy/i.reflection.w*.5+.5;uv.y=1-uv.y;return half4(SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv).rgb*.96+.015,1);}
 ENDHLSL
 }
 }
}
