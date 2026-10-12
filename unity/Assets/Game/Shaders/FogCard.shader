// Drifting fog card for mobile (research/07: fog computed in shaders + a few cards; no depth texture needed).
// Soft edges, two octaves of scrolling value noise in world space, fades out when the camera gets close.
Shader "HollowLaws/FogCard"
{
    Properties
    {
        _Color ("Colour (alpha = density)", Color) = (0.55, 0.6, 0.55, 0.22)
        _NoiseScale ("Noise scale", Float) = 0.35
        _Scroll ("Drift (xy)", Vector) = (0.03, 0.012, 0, 0)
        _EdgeSoftness ("Edge softness", Range(0.01, 0.5)) = 0.5
        _FadeNear ("Fade within (m)", Float) = 3.0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "FogCard"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _NoiseScale;
                float4 _Scroll;
                float _EdgeSoftness;
                float _FadeNear;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half fogFactor : TEXCOORD2;
            };

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float a = Hash(i), b = Hash(i + float2(1, 0)), c = Hash(i + float2(0, 1)), d = Hash(i + 1);
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.uv = v.uv;
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 e = min(i.uv, 1.0 - i.uv);
                float2 soft = saturate(e / _EdgeSoftness);
                float edge = soft.x * soft.x * soft.y * soft.y; // squared: no visible card outline
                float t = _Time.y;
                float2 p = i.positionWS.xz + i.positionWS.yy * 0.5;
                float n = ValueNoise(p * _NoiseScale + _Scroll.xy * t * 10.0) * 0.6
                        + ValueNoise(p * _NoiseScale * 2.3 - _Scroll.yx * t * 7.0) * 0.4;
                float dist = distance(GetCameraPositionWS(), i.positionWS);
                float nearFade = saturate((dist - 0.5) / _FadeNear);
                // cards seen face-on read as flat rectangles: fade them, keep the slanted ones
                float3 n3 = normalize(cross(ddx(i.positionWS), ddy(i.positionWS)));
                float faceOn = abs(dot(n3, normalize(GetCameraPositionWS() - i.positionWS)));
                float slant = 1.0 - faceOn * 0.7;
                half alpha = _Color.a * edge * smoothstep(0.25, 0.85, n) * 1.6 * nearFade * slant;
                return half4(MixFog(_Color.rgb, i.fogFactor), alpha);
            }
            ENDHLSL
        }
    }
}
