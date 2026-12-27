Shader "ShowroomAI/DissolveTransition"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.10, 0.28, 0.78, 1.0)
        _EdgeColor ("Dissolve Edge Color", Color) = (0.15, 0.92, 1.0, 1.0)
        _DissolveAmount ("Dissolve Amount", Range(0.0, 1.0)) = 0.0
        _NoiseScale ("Noise Scale", Range(1.0, 30.0)) = 7.5
        _EdgeWidth ("Edge Width", Range(0.01, 0.25)) = 0.08
    }

    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" }
        Cull Off

        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings   { float4 positionHCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _EdgeColor;
                half  _DissolveAmount;
                half  _NoiseScale;
                half  _EdgeWidth;
            CBUFFER_END

            // Simple 3D procedural value noise for organic dissolve pattern
            float hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float noise3D(float3 x)
            {
                float3 i = floor(x);
                float3 f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                float n000 = hash31(i + float3(0,0,0)); float n100 = hash31(i + float3(1,0,0));
                float n010 = hash31(i + float3(0,1,0)); float n110 = hash31(i + float3(1,1,0));
                float n001 = hash31(i + float3(0,0,1)); float n101 = hash31(i + float3(1,0,1));
                float n011 = hash31(i + float3(0,1,1)); float n111 = hash31(i + float3(1,1,1));
                float nx00 = lerp(n000, n100, f.x); float nx10 = lerp(n010, n110, f.x);
                float nx01 = lerp(n001, n101, f.x); float nx11 = lerp(n011, n111, f.x);
                return lerp(lerp(nx00, nx10, f.y), lerp(nx01, nx11, f.y), f.z);
            }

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
                float n = noise3D(IN.positionWS * _NoiseScale);
                float diff = n - _DissolveAmount;
                clip(diff);

                float3 N = normalize(IN.normalWS);
                Light mainLight = GetMainLight();
                half NdotL = saturate(dot(N, normalize(mainLight.direction)));
                half3 lit = _BaseColor.rgb * (0.28 + 0.72 * NdotL * mainLight.color);

                half edge = 1.0 - smoothstep(0.0, _EdgeWidth, diff);
                half3 finalCol = lerp(lit, _EdgeColor.rgb * 3.0, edge * step(0.01, _DissolveAmount));
                return half4(finalCol, 1.0);
            }
            ENDHLSL
        }
    }
}
