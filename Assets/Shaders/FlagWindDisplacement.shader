Shader "ShowroomAI/FlagWindDisplacement"
{
    // [B] Bonus 3.1 Custom GPU Vertex-Displacement Shader for Showroom Banner Flags
    Properties
    {
        _BaseMap ("Banner Texture", 2D) = "white" {}
        _WindSpeed ("Wind Speed", Range(0.5, 10.0)) = 3.2
        _WindStrength ("Wind Amplitude", Range(0.0, 0.35)) = 0.10
        _WaveFreq ("Wave Frequency", Range(1.0, 12.0)) = 4.5
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Cull Off

        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings   { float4 positionHCS : SV_POSITION; float3 normalWS : TEXCOORD0; float2 uv : TEXCOORD1; float wave : TEXCOORD2; };

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half   _WindSpeed;
                half   _WindStrength;
                half   _WaveFreq;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                // Pin top edge (uv.y == 1) to mounting bar; bottom edge (uv.y == 0) ripples freely on GPU
                float weight = saturate(1.0 - IN.uv.y);
                float phase = IN.positionOS.z * _WaveFreq + IN.positionOS.x * 2.5 - _Time.y * _WindSpeed;
                float w1 = sin(phase);
                float w2 = 0.4 * sin(phase * 1.9 + 1.2);
                float disp = (w1 + w2) * _WindStrength * (weight * weight);

                float3 displacedOS = IN.positionOS.xyz;
                displacedOS.y += disp;

                VertexPositionInputs p = GetVertexPositionInputs(displacedOS);
                OUT.positionHCS = p.positionCS;
                OUT.normalWS    = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv          = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.wave        = w1 * weight;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).rgb;
                Light mainLight = GetMainLight();
                half NdotL = abs(dot(normalize(IN.normalWS), normalize(mainLight.direction)));
                half shade = 0.45 + 0.55 * NdotL + IN.wave * 0.12;
                return half4(albedo * shade, 1.0);
            }
            ENDHLSL
        }
    }
}
