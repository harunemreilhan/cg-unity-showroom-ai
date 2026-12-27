Shader "ShowroomAI/HologramScanline"
{
    Properties
    {
        _HoloColor ("Hologram Color", Color) = (0.10, 0.88, 1.0, 1.0)
        _FresnelPower ("Fresnel Power", Range(0.5, 8.0)) = 2.4
        _ScanlineFreq ("Scanline Frequency", Range(5.0, 120.0)) = 42.0
        _ScanlineSpeed ("Scanline Speed", Range(-15.0, 15.0)) = 5.0
        _BaseAlpha ("Base Alpha", Range(0.0, 1.0)) = 0.22
        _GlowIntensity ("Glow Intensity", Range(0.5, 4.0)) = 2.0
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back

        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings   { float4 positionHCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; };

            CBUFFER_START(UnityPerMaterial)
                half4 _HoloColor;
                half  _FresnelPower;
                half  _ScanlineFreq;
                half  _ScanlineSpeed;
                half  _BaseAlpha;
                half  _GlowIntensity;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs p = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionHCS = p.positionCS;
                OUT.positionWS  = p.positionWS;
                OUT.normalWS    = TransformObjectToWorldNormal(IN.normalOS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 N = normalize(IN.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));
                half fresnel = pow(1.0 - saturate(dot(N, V)), _FresnelPower);
                half scan = smoothstep(-0.25, 0.85, sin(IN.positionWS.y * _ScanlineFreq - _Time.y * _ScanlineSpeed));
                half pulse = 0.88 + 0.12 * sin(_Time.y * 6.5);
                half3 col = _HoloColor.rgb * (_GlowIntensity * (0.45 + fresnel * 1.5)) * pulse;
                half alpha = saturate(_BaseAlpha + fresnel * 0.72) * (0.55 + 0.45 * scan);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
