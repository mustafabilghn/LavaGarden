// Stylised turquoise ocean: unlit, gentle vertex swell, drifting foam lines and shallows around islands.
Shader "Tidebound/Ocean"
{
    Properties
    {
        _DeepColor ("Deep", Color) = (0.05, 0.36, 0.55, 1)
        _MidColor ("Mid", Color) = (0.07, 0.53, 0.66, 1)
        _ShallowColor ("Shallow", Color) = (0.24, 0.80, 0.76, 1)
        _FoamColor ("Foam", Color) = (0.86, 0.98, 0.96, 1)
        _Wave ("Wave Height", Float) = 0.07
        _ShoreA ("Shore A (x, z, radius x, radius z)", Vector) = (0, 0, 1, 1)
        _ShoreB ("Shore B (x, z, radius x, radius z)", Vector) = (1000, 1000, 1, 1)
        _ShoreC ("Shore C (x, z, radius x, radius z)", Vector) = (1000, 1000, 1, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _DeepColor;
            half4 _MidColor;
            half4 _ShallowColor;
            half4 _FoamColor;
            float _Wave;
            float4 _ShoreA;
            float4 _ShoreB;
            float4 _ShoreC;
        CBUFFER_END

        // Day-night tint set by DayNightCycle; alpha is the strength (0 in the editor and by day).
        float4 _TideWaterTint;

        float3 Swell(float3 p)
        {
            float t = _Time.y;
            p.y += (sin(p.x * 0.55 + t * 1.1) + sin(p.z * 0.72 + t * 0.85) + sin((p.x + p.z) * 0.31 + t * 0.6)) * _Wave * 0.333;
            return p;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float fog : TEXCOORD1;
            };

            float Hash(float2 p)
            {
                p = frac(p * float2(0.1031, 0.1030));
                p += dot(p, p.yx + 33.33);
                return frac((p.x + p.y) * p.x);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), u.x),
                            lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), u.x), u.y);
            }

            // Approximate distance in metres from the edge of an elliptical shore (negative inside).
            float ShoreDistance(float2 p, float4 shore)
            {
                float2 r = max(shore.zw, 0.01);
                return (length((p - shore.xy) / r) - 1.0) * min(r.x, r.y);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = Swell(TransformObjectToWorld(input.positionOS.xyz));
                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.positionWS.xz;
                float t = _Time.y;

                float broad = ValueNoise(p * 0.07 + float2(t * 0.03, -t * 0.02));
                float mid = ValueNoise(p * 0.21 - float2(t * 0.05, t * 0.04));
                half3 color = lerp(_DeepColor.rgb, _MidColor.rgb, smoothstep(0.25, 0.8, broad * 0.65 + mid * 0.35));

                float a = ValueNoise(p * 0.72 + float2(t * 0.22, t * 0.11));
                float b = ValueNoise(p * 1.19 - float2(t * 0.16, t * 0.2));
                float lineMask = 1.0 - smoothstep(0.006, 0.028, abs(a - b));
                float patches = smoothstep(0.58, 0.86, ValueNoise(p * 0.27 + t * 0.07 + 7.3));
                color = lerp(color, _FoamColor.rgb, lineMask * patches * 0.28);

                float shore = min(ShoreDistance(p, _ShoreA), min(ShoreDistance(p, _ShoreB), ShoreDistance(p, _ShoreC)));
                float wobble = (ValueNoise(p * 1.4 + t * 0.35) - 0.5) * 0.7;
                float shallow = 1.0 - smoothstep(0.0, 4.5, shore + wobble);
                color = lerp(color, _ShallowColor.rgb, shallow * 0.92);

                float foamEdge = 1.0 - smoothstep(0.22, 0.42, shore + wobble * 0.8);
                float ripple = step(0.86, sin(shore * 5.5 - t * 1.9 + wobble * 3.0)) * (1.0 - smoothstep(0.4, 1.9, shore));
                color = lerp(color, _FoamColor.rgb, saturate(foamEdge + ripple * 0.7));

                float shadow = MainLightRealtimeShadow(TransformWorldToShadowCoord(input.positionWS));
                color *= lerp(0.76, 1.0, shadow);

                color = lerp(color, color * _TideWaterTint.rgb, _TideWaterTint.a);

                color = MixFog(color, input.fog);
                return half4(color, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            float4 Vert(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformWorldToHClip(Swell(TransformObjectToWorld(positionOS.xyz)));
            }

            half Frag(float4 positionCS : SV_POSITION) : SV_Target
            {
                return positionCS.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormalsOnly"
            Tags { "LightMode" = "DepthNormalsOnly" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            float4 Vert(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformWorldToHClip(Swell(TransformObjectToWorld(positionOS.xyz)));
            }

            half4 Frag() : SV_Target
            {
                return half4(0.0, 1.0, 0.0, 0.0);
            }
            ENDHLSL
        }
    }
}
