Shader "ShowroomAI/CarPaintMaster"
{
    Properties
    {
        _BaseColor ("Paint Base Color", Color) = (0.08, 0.28, 0.78, 1.0)
        _BaseMap ("Albedo Map", 2D) = "white" {}
        [Normal] _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Range(0.0, 2.0)) = 0.6
        _AmbientStrength ("Ambient Strength", Range(0.0, 1.0)) = 0.24
        _SpecColor ("Specular Color", Color) = (1.0, 1.0, 1.0, 1.0)
        _Shininess ("Shininess", Range(4.0, 256.0)) = 110.0
        _SpecStrength ("Specular Strength", Range(0.0, 3.0)) = 1.45
        _FresnelColor ("Clearcoat Fresnel Color", Color) = (0.85, 0.95, 1.0, 1.0)
        _FresnelPower ("Fresnel Power", Range(0.5, 8.0)) = 3.2
        _FresnelStrength ("Fresnel Strength", Range(0.0, 2.0)) = 0.75
        // [B] Bonus: 0 = Per-Pixel Blinn-Phong, 1 = Gouraud (Per-Vertex), 2 = Flat (Faceted)
        _ShadingMode ("Shading Mode (0=PerPixel, 1=Gouraud, 2=Flat)", Float) = 0.0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS  : SV_POSITION;
                float3 positionWS   : TEXCOORD0;
                float3 normalWS     : TEXCOORD1;
                float3 tangentWS    : TEXCOORD2;
                float3 bitangentWS  : TEXCOORD3;
                float2 uv           : TEXCOORD4;
                half3  gouraudColor : TEXCOORD5;
            };

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);

            CBUFFER_START(UnityPerMaterial)
                half4  _BaseColor;
                float4 _BaseMap_ST;
                half   _BumpScale;
                half   _AmbientStrength;
                half4  _SpecColor;
                half   _Shininess;
                half   _SpecStrength;
                half4  _FresnelColor;
                half   _FresnelPower;
                half   _FresnelStrength;
                float  _ShadingMode;
            CBUFFER_END

            half3 EvaluateBlinnPhong(float3 N, float3 V, float3 L, half3 lightCol, half3 albedo)
            {
                half3 ambient = albedo * (_AmbientStrength * max(SampleSH(N), half3(0.30, 0.32, 0.36)));
                half NdotL = saturate(dot(N, L));
                half3 diffuse = albedo * lightCol * NdotL;
                float3 H = normalize(L + V);
                half spec = pow(saturate(dot(N, H)), _Shininess) * step(0.001, NdotL);
                half3 specular = _SpecColor.rgb * lightCol * spec * _SpecStrength;
                half fresnel = pow(1.0 - saturate(dot(N, V)), _FresnelPower);
                half3 rim = _FresnelColor.rgb * fresnel * _FresnelStrength;
                return ambient + diffuse + specular + rim;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs  = GetVertexNormalInputs(IN.normalOS, IN.tangentOS);

                OUT.positionHCS = posInputs.positionCS;
                OUT.positionWS  = posInputs.positionWS;
                OUT.normalWS    = normInputs.normalWS;
                OUT.tangentWS   = normInputs.tangentWS;
                OUT.bitangentWS = normInputs.bitangentWS;
                OUT.uv          = TRANSFORM_TEX(IN.uv, _BaseMap);

                // Per-vertex Gouraud lighting calculation
                float3 N = normalize(normInputs.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(posInputs.positionWS));
                Light mainLight = GetMainLight();
                float3 L = normalize(mainLight.direction);
                OUT.gouraudColor = EvaluateBlinnPhong(N, V, L, mainLight.color, _BaseColor.rgb);

                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half3 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).rgb;
                half3 albedo = texCol * _BaseColor.rgb;

                // Mode 1: Gouraud (per-vertex interpolated)
                if (_ShadingMode > 0.5 && _ShadingMode < 1.5)
                {
                    return half4(IN.gouraudColor * texCol, 1.0);
                }

                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float3 L = normalize(mainLight.direction);
                half3 lightCol = mainLight.color * mainLight.shadowAttenuation;

                float3 N;
                if (_ShadingMode >= 1.5)
                {
                    // Mode 2: Flat faceted shading using screen-space partial derivatives
                    N = normalize(cross(ddy(IN.positionWS), ddx(IN.positionWS)));
                }
                else
                {
                    // Mode 0: Per-pixel Blinn-Phong + Normal Mapping (TBN)
                    half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, IN.uv), _BumpScale);
                    float3x3 tbn = float3x3(normalize(IN.tangentWS), normalize(IN.bitangentWS), normalize(IN.normalWS));
                    N = normalize(mul(normalTS, tbn));
                }

                half3 color = EvaluateBlinnPhong(N, V, L, lightCol, albedo);
                return half4(color, 1.0);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
