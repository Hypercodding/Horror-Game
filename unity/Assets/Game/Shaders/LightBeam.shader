// Visible flashlight beam on a cone mesh (apex at the light, axis +Z, uv.y 0 at the apex to 1 at the far end).
// Additive, brightest along the axis when seen side-on, fading with length and near the camera. No depth texture.
Shader "HollowLaws/LightBeam"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 0.93, 0.8, 1)
        _Intensity ("Intensity", Float) = 0.18
        _EdgePower ("Edge falloff", Float) = 2.5
        _FadeNear ("Fade within (m)", Float) = 1.0
        _FadeNearLight ("Fade when the camera is this close to the light (m)", Float) = 3.0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "LightBeam"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Intensity;
                float _EdgePower;
                float _FadeNear;
                float _FadeNearLight;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                half fogFactor : TEXCOORD3;
                half lightFade : TEXCOORD4;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = v.uv;
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                // standing at or inside someone's beam, the cone's own faces would fill the screen: fade it out
                float3 apexWS = TransformObjectToWorld(float3(0, 0, 0));
                o.lightFade = saturate((distance(GetCameraPositionWS(), apexWS) - 0.5) / _FadeNearLight);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 viewDir = normalize(GetCameraPositionWS() - i.positionWS);
                float facing = abs(dot(normalize(i.normalWS), viewDir));
                float edge = pow(facing, _EdgePower);
                float along = 1.0 - i.uv.y;
                float nearFade = saturate((distance(GetCameraPositionWS(), i.positionWS) - 0.2) / _FadeNear);
                half a = edge * along * along * _Intensity * nearFade * i.lightFade;
                half3 col = _Color.rgb * a;
                return half4(MixFogColor(col, half3(0, 0, 0), i.fogFactor), 1);
            }
            ENDHLSL
        }
    }
}
