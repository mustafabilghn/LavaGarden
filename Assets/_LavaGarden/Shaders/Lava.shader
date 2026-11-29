// Cheap animated lava for the island tiles: unlit, procedural noise in world space, no textures.
// _Cool (0..1) is driven per tile while water turns it into basalt.
Shader "LavaGarden/Lava"
{
    Properties
    {
        _DeepColor ("Deep", Color) = (0.78, 0.14, 0.11, 1)
        _MidColor ("Mid", Color) = (1.0, 0.35, 0.12, 1)
        _HotColor ("Hot", Color) = (1.0, 0.77, 0.23, 1)
        _CrustColor ("Crust", Color) = (0.32, 0.09, 0.08, 1)
        _CooledColor ("Cooled", Color) = (0.23, 0.2, 0.24, 1)
        _Scale ("Pattern Scale", Float) = 1.7
        _Speed ("Flow Speed", Float) = 0.16
        _Glow ("Glow", Float) = 1.12
        _Wave ("Wave Height", Float) = 0.018
        _Cool ("Cooled Amount", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _DeepColor;
            half4 _MidColor;
            half4 _HotColor;
            half4 _CrustColor;
            half4 _CooledColor;
            float _Scale;
            float _Speed;
            float _Glow;
            float _Wave;
            float _Cool;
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
            float wave = ValueNoise(positionWS.xz * 2.3 + _Time.y * 0.7) - 0.5;
            positionWS.y += wave * _Wave * 2.0 * (1.0 - _Cool);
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

                float slow = ValueNoise(p + float2(time, time * 0.6));
                float fast = ValueNoise(p * 2.1 - float2(time * 0.8, time * 1.4));
                float heat = saturate(slow * 0.68 + fast * 0.45);

                half3 color = lerp(_DeepColor.rgb, _MidColor.rgb, smoothstep(0.28, 0.56, heat));
                color = lerp(color, _HotColor.rgb, smoothstep(0.68, 0.84, heat));

                float crust = smoothstep(0.6, 0.76, ValueNoise(p * 0.85 + float2(-time * 0.35, time * 0.2) + 19.7));
                color = lerp(color, _CrustColor.rgb, crust * 0.75);
                color *= _Glow + 0.08 * sin(_Time.y * 2.2 + slow * 6.28);

                // Cooling: darken to basalt, with glowing cracks that die out last.
                float cool = smoothstep(0.0, 0.75, _Cool);
                float crack = 1.0 - smoothstep(0.015, 0.06, abs(ValueNoise(p * 1.9 + 4.2) - 0.5));
                half3 cooled = _CooledColor.rgb + _MidColor.rgb * crack * (1.0 - _Cool);
                color = lerp(color, cooled, cool);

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
