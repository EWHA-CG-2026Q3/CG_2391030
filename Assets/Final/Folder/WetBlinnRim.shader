Shader "CG/WetBlinnRim"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (0.75, 0.88, 1.0, 1.0)
        _Shininess ("Specular Shininess", Range(4, 128)) = 48.0
        _SpecColor ("Specular Color", Color) = (1.0, 0.96, 0.88, 1.0)
        _RimPower ("Rim Power", Range(0.5, 8.0)) = 3.0
        _RimColor ("Rim Color", Color) = (0.35, 0.82, 1.0, 1.0)
        _SkyAmbient ("Top Ambient (Moon)", Color) = (0.16, 0.22, 0.36, 1.0)
        _WaterAmbient ("Bottom Ambient (Water)", Color) = (0.05, 0.16, 0.22, 1.0)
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
                float  _Shininess;
                float4 _SpecColor;
                float  _RimPower;
                float4 _RimColor;
                float4 _SkyAmbient;
                float4 _WaterAmbient;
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

            half4 frag(Varyings input) : SV_Target
            {
                float3 N = normalize(input.normalWS);
                float3 V = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;

                Light mainLight = GetMainLight();
                float3 L = normalize(mainLight.direction);
                float NdotL = max(0.0, dot(N, L));
                float3 H = normalize(L + V);
                float spec = pow(max(0.0, dot(N, H)), _Shininess);
                float3 directLight = (albedo * NdotL + _SpecColor.rgb * spec) * mainLight.color;

                #if defined(_ADDITIONAL_LIGHTS)
                uint lightCount = GetAdditionalLightsCount();
                for (uint i = 0u; i < lightCount; ++i)
                {
                    Light addLight = GetAdditionalLight(i, input.positionWS);
                    float3 addL = normalize(addLight.direction);
                    float addNdotL = max(0.0, dot(N, addL));
                    float3 addH = normalize(addL + V);
                    float addSpec = pow(max(0.0, dot(N, addH)), _Shininess);
                    directLight += (albedo * addNdotL + _SpecColor.rgb * addSpec)
                                 * addLight.color * addLight.distanceAttenuation;
                }
                #endif

                float fresnel = pow(1.0 - saturate(dot(N, V)), _RimPower);
                float3 rim = _RimColor.rgb * fresnel;

                float hemiFactor = N.y * 0.5 + 0.5;
                float3 ambient = lerp(_WaterAmbient.rgb, _SkyAmbient.rgb, hemiFactor) * albedo;

                return half4(directLight + rim + ambient, 1.0);
            }
            ENDHLSL
        }
    }
}