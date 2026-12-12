Shader "CG/RoughWoodNight"
{
    Properties
    {
        [MainTexture] _BaseMap ("Base Map", 2D) = "white" {}
        [MainColor]   _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _Roughness ("Surface Roughness (Oren-Nayar)", Range(0.0, 1.0)) = 0.85
        _PhongPower ("Phong Glossiness", Range(2.0, 64.0)) = 12.0
        _PhongStrength ("Phong Specular Strength", Range(0.0, 1.0)) = 0.22
        _NightAmbient ("Night Ambient Color", Color) = (0.16, 0.20, 0.30, 1.0)
        _MistColor ("Low Mist Tint", Color) = (0.18, 0.24, 0.36, 1.0)
        _MistStrength ("Ground Mist Blend", Range(0.0, 0.5)) = 0.15
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv          : TEXCOORD0;
                float3 positionWS  : TEXCOORD1;
                float3 normalWS    : TEXCOORD2;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float  _Roughness;
                float  _PhongPower;
                float  _PhongStrength;
                float4 _NightAmbient;
                float4 _MistColor;
                float  _MistStrength;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionHCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            // Oren-Nayar °ÅÄ£ Ç¥¸é È®»ê±¤ °è»ê
            float EvalOrenNayar(float3 N, float3 V, float3 L, float roughness)
            {
                float NdotL = saturate(dot(N, L));
                float NdotV = saturate(dot(N, V));
                float sigma2 = roughness * roughness;

                float A = 1.0 - 0.5 * (sigma2 / (sigma2 + 0.33));
                float B = 0.45 * (sigma2 / (sigma2 + 0.09));

                float sinAlphaSinBeta = sqrt(max(0.0, 1.0 - NdotL * NdotL) * max(0.0, 1.0 - NdotV * NdotV));
                float tanBeta = sinAlphaSinBeta / (max(NdotL, NdotV) + 1e-4);

                float3 L_perp = normalize(L - N * NdotL + 1e-5);
                float3 V_perp = normalize(V - N * NdotV + 1e-5);
                float cosPhiDiff = max(0.0, dot(L_perp, V_perp));

                return NdotL * (A + B * cosPhiDiff * tanBeta);
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 N = normalize(input.normalWS);
                float3 V = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;

                // 1. ÁÖ Á¶¸í (Oren-Nayar È®»ê±¤ + Å¬·¡½Ä Phong ¹Ý»ç º¤ÅÍ)
                Light mainLight = GetMainLight();
                float3 L = normalize(mainLight.direction);
                float diff = EvalOrenNayar(N, V, L, _Roughness);
                float3 R = reflect(-L, N);
                float spec = pow(max(0.0, dot(R, V)), _PhongPower) * _PhongStrength;

                float3 directLight = (albedo * diff + spec) * mainLight.color;

                // 2. ¸ð´ÚºÒ µî Ãß°¡ Á¡±¤¿ø ¹Ý¿µ
                #if defined(_ADDITIONAL_LIGHTS)
                uint lightCount = GetAdditionalLightsCount();
                for (uint i = 0u; i < lightCount; ++i)
                {
                    Light addLight = GetAdditionalLight(i, input.positionWS);
                    float3 addL = normalize(addLight.direction);
                    float addDiff = EvalOrenNayar(N, V, addL, _Roughness);
                    float3 addR = reflect(-addL, N);
                    float addSpec = pow(max(0.0, dot(addR, V)), _PhongPower) * _PhongStrength;
                    directLight += (albedo * addDiff + addSpec) * addLight.color * addLight.distanceAttenuation;
                }
                #endif

                // 3. ¹ã È¯°æ±¤ + Áö¸é ³ôÀÌ ±â¹Ý ¹ã¾È°³ °¨¼è
                float3 color = directLight + albedo * _NightAmbient.rgb;
                float heightFactor = saturate(exp(-max(0.0, input.positionWS.y) * 0.45)) * _MistStrength;
                color = lerp(color, _MistColor.rgb, heightFactor);

                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
}