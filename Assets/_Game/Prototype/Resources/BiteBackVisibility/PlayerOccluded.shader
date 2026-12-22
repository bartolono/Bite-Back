Shader "Bite Back/Player Occluded"
{
    Properties
    {
        _Tint("Hidden player color", Color) = (0.12,1,0.78,0.8)
        _RimColor("Silhouette edge color", Color) = (0.7,1,0.95,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+10" }
        Pass
        {
            Name "PlayerSilhouette"
            Tags { "LightMode"="SRPDefaultUnlit" }
            ZTest Greater
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Back
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half4 _RimColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                // Orthographic cameras need a parallel view direction for the brighter silhouette edge.
                float3 view = normalize(lerp(_WorldSpaceCameraPos.xyz - input.positionWS,
                    UNITY_MATRIX_V[2].xyz, unity_OrthoParams.w));
                half rim = 1.0h - saturate(abs(dot(normalize(input.normalWS), view)));
                rim *= rim;
                return half4(lerp(_Tint.rgb, _RimColor.rgb, rim), lerp(_Tint.a, _RimColor.a, rim));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
