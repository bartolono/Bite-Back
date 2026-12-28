Shader "Bite Back/Canal Water"
{
    Properties
    {
        _BaseColor("Water color", Color) = (0.13,0.34,0.40,1)
        _RippleColor("Ripple color", Color) = (0.30,0.55,0.58,1)
        _FlowSpeed("Flow speed (0 = still)", Range(0,2)) = 0.65
        _WaveScale("Ripple density", Range(0.2,2)) = 0.75
        _RippleStrength("Ripple strength", Range(0,1)) = 0.55
        [HideInInspector] _FlowDirection("Canal direction XZ", Vector) = (1,0,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "CanalWater"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Back
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _RippleColor;
                float4 _FlowDirection;
                float _FlowSpeed;
                float _WaveScale;
                float _RippleStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 worldXZ : TEXCOORD0;
                half fogFactor : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.worldXZ = TransformObjectToWorld(input.positionOS.xyz).xz;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                // World coordinates and shared time keep streamed districts seamless.
                // Float precision avoids visible jumps far from the starting district.
                float2 axis = _FlowDirection.xy * rsqrt(max(dot(_FlowDirection.xy, _FlowDirection.xy), 0.0001));
                float2 p = float2(dot(input.worldXZ, axis), dot(input.worldXZ, float2(-axis.y, axis.x))) * _WaveScale;
                float flow = _Time.y * _FlowSpeed;
                p.x -= flow;
                float bend = sin(p.x * 1.1 + p.y * 0.4) * 0.35;
                float wave = sin(p.y * 3.2 + bend + flow * 0.25) * 0.5 + 0.5;
                float gaps = smoothstep(0.15, 0.7, sin(p.x * 1.7 + p.y * 0.65) * 0.5 + 0.5);
                float crests = smoothstep(0.90, 0.99, wave) * gaps;
                float body = sin(p.x * 0.45 + p.y * 0.9) * 0.5 + 0.5;
                half ripple = saturate((crests + body * 0.12) * _RippleStrength);
                half3 color = lerp(_BaseColor.rgb, _RippleColor.rgb, ripple);
                return half4(MixFog(color, input.fogFactor), 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
