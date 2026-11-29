// Opaque stylised water for the spring and the surrounding sea: unlit, moving foam lines, no textures.
Shader "LavaGarden/Water"
{
    Properties
    {
        _DeepColor ("Deep", Color) = (0.1, 0.56, 0.65, 1)
        _ShallowColor ("Shallow", Color) = (0.18, 0.77, 0.79, 1)
        _FoamColor ("Foam", Color) = (0.81, 0.97, 0.95, 1)
        _Scale ("Pattern Scale", Float) = 1.5
        _Speed ("Flow Speed", Float) = 0.25
        _Foam ("Foam Amount", Range(0, 1)) = 0.6
        _Wave ("Wave Height", Float) = 0.015
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _DeepColor;
            half4 _ShallowColor;
            half4 _FoamColor;
            float _Scale;
            float _Speed;
            float _Foam;
            float _Wave;
        CBUFFER_END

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

        float3 Displace(float3 positionWS)
        {
            positionWS.y += sin(positionWS.x * 2.4 + _Time.y * 1.6) * cos(positionWS.z * 1.9 + _Time.y) * _Wave;
            return positionWS;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardUnlit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = Displace(TransformObjectToWorld(input.positionOS.xyz));
                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.positionWS.xz * _Scale;
                float time = _Time.y * _Speed;

                float a = ValueNoise(p + float2(time, time * 0.5));
                float b = ValueNoise(p * 1.7 - float2(time * 0.7, time));
                half3 color = lerp(_DeepColor.rgb, _ShallowColor.rgb, smoothstep(0.3, 0.75, a * 0.6 + b * 0.4));

                float band = 1.0 - smoothstep(0.012, 0.045, abs(a - b));
                float patches = smoothstep(0.55, 0.8, ValueNoise(p * 0.6 + time * 0.4 + 7.3));
                color = lerp(color, _FoamColor.rgb, band * patches * _Foam);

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
                return TransformWorldToHClip(Displace(TransformObjectToWorld(positionOS.xyz)));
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
                return TransformWorldToHClip(Displace(TransformObjectToWorld(positionOS.xyz)));
            }

            half4 Frag() : SV_Target
            {
                return half4(0.0, 1.0, 0.0, 0.0);
            }
            ENDHLSL
        }
    }
}
