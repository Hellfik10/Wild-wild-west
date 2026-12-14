Shader "Wild Wild West/Entrance Smoke"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            static const float2 HashDirection = float2(127.1, 311.7);
            static const float HashScale = 43758.5453;
            static const float NoiseTiling = 5.0;
            static const float2 NoiseDrift = float2(0.13, -0.19);
            static const float2 EdgeFadeRange = float2(0.03, 0.52);
            static const float2 NoiseOpacityRange = float2(0.45, 0.95);
            static const float2 NoiseBrightnessRange = float2(0.78, 1.12);
            static const float GeometryFadeDistance = 0.6;

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                float eyeDepth : TEXCOORD1;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS);
                output.positionCS = position.positionCS;
                output.eyeDepth = -position.positionVS.z;
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            float Hash(float2 cell)
            {
                return frac(sin(dot(cell, HashDirection)) * HashScale);
            }

            float Noise(float2 uv)
            {
                float2 cell = floor(uv);
                float2 weight = frac(uv);
                weight = weight * weight * (3.0 - 2.0 * weight);
                return lerp(
                    lerp(Hash(cell), Hash(cell + float2(1, 0)), weight.x),
                    lerp(Hash(cell + float2(0, 1)), Hash(cell + float2(1, 1)), weight.x),
                    weight.y);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 centeredUV = input.uv * 2.0 - 1.0;
                float edge = saturate(1.0 - dot(centeredUV, centeredUV));
                float textureNoise = Noise(input.uv * NoiseTiling + _Time.y * NoiseDrift);
                float opacity = smoothstep(EdgeFadeRange.x, EdgeFadeRange.y, edge) *
                    lerp(NoiseOpacityRange.x, NoiseOpacityRange.y, textureNoise);
                float rawDepth = SampleSceneDepth(GetNormalizedScreenSpaceUV(input.positionCS));
                float sceneDepth = LinearEyeDepth(rawDepth, _ZBufferParams);
                opacity *= smoothstep(0.0, GeometryFadeDistance, sceneDepth - input.eyeDepth);
                return half4(input.color.rgb * lerp(NoiseBrightnessRange.x, NoiseBrightnessRange.y, textureNoise),
                    input.color.a * opacity);
            }
            ENDHLSL
        }
    }
}
