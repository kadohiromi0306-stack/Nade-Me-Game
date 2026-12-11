
Shader "Custom/OthelloPlastic"
{
    Properties
    {
        _BaseColor ("Plastic Color", Color) = (0.03, 0.03, 0.035, 1)
        _Smoothness ("Glossiness", Range(0,1)) = 0.92
        _SpecularStrength ("Reflection Strength", Range(0,2)) = 1
        _RimStrength ("Edge Gloss", Range(0,2)) = 0.35
        _NoiseStrength ("Surface Micro Detail", Range(0,0.05)) = 0.008
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline"="UniversalPipeline"
            "RenderType"="Opaque"
            "Queue"="Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForwardOnly" }

            Cull Off
            ZWrite On

            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _Smoothness;
                float _SpecularStrength;
                float _RimStrength;
                float _NoiseStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 viewDirWS : TEXCOORD2;
            };

            float hashNoise(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            Varyings vert(Attributes input)
            {
                Varyings output;

                VertexPositionInputs pos =
                    GetVertexPositionInputs(input.positionOS.xyz);

                output.positionCS = pos.positionCS;
                output.positionWS = pos.positionWS;
                output.normalWS =
                    TransformObjectToWorldNormal(input.normalOS);
                output.viewDirWS =
                    GetWorldSpaceViewDir(pos.positionWS);

                return output;
            }

            // 1つのライトから受ける光を計算
            float3 CalculateLight(
                Light light,
                float3 N,
                float3 V,
                float3 baseColor
            )
            {
                float3 L = normalize(light.direction);
                float3 H = normalize(L + V);

                float NdotL = saturate(dot(N, L));
                float NdotH = saturate(dot(N, H));

                float specPower =
                    lerp(8.0, 128.0, _Smoothness);

                float specular =
                    pow(NdotH, specPower);

                float attenuation =
                    light.distanceAttenuation *
                    light.shadowAttenuation;

                float3 diffuse =
                    baseColor * NdotL * light.color;

                float3 highlight =
                    light.color * specular * _SpecularStrength;

                return (diffuse + highlight) * attenuation;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 N = normalize(input.normalWS);
                float3 V = normalize(input.viewDirWS);

                float noise =
                    (hashNoise(input.positionWS * 350.0) - 0.5)
                    * _NoiseStrength;

                float3 baseColor =
                    saturate(_BaseColor.rgb + noise);

                float NdotV = saturate(dot(N, V));

                // 環境光
                float3 ambient =
                    SampleSH(N) * baseColor;

                // メインライト
                Light mainLight = GetMainLight();

                float3 lighting =
                    CalculateLight(mainLight, N, V, baseColor);

                // Point Lightなどの追加ライト
                #if defined(_ADDITIONAL_LIGHTS)

                    uint lightCount = GetAdditionalLightsCount();

                    for (uint i = 0; i < lightCount; i++)
                    {
                        Light additionalLight =
                            GetAdditionalLight(i, input.positionWS);

                        lighting += CalculateLight(
                            additionalLight,
                            N,
                            V,
                            baseColor
                        );
                    }

                #endif

                // 端の光沢
                float fresnel =
                    pow(1.0 - NdotV, 5.0);

                float3 rim =
                    baseColor * fresnel * _RimStrength;

                float3 finalColor =
                    ambient + lighting + rim;

                return half4(finalColor, 1);
            }

            ENDHLSL
        }
    }
}
