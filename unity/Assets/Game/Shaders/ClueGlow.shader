// A clue's faint warm edge (Game/Case/ClueGlow.cs): an additive shell drawn over the prop's own mesh. Strongest on the
// silhouette (Fresnel), a little on the faces too so flat paper seen from above still reads. No lights, no textures,
// no depth texture: one cheap pass that works on every tier. The script sets _Intensity every frame (breathing,
// nearness, the torch beam); fog fades it with the room, so it never shines through the dark from far away.
Shader "HollowLaws/ClueGlow"
{
    Properties
    {
        _Color ("Colour (linear, warm)", Color) = (1, 0.72, 0.42, 1)
        _Intensity ("Intensity (set by ClueGlow)", Float) = 0
        _RimPower ("Edge falloff", Float) = 2.2
        _Face ("Share on faces (0 = edge only)", Range(0, 1)) = 0.3
        _Push ("Push along the normal (m)", Float) = 0.0015
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "ClueGlow"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Intensity;
                float _RimPower;
                float _Face;
                float _Push;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half fogFactor : TEXCOORD2;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 n = normalize(v.normalOS);
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz + n * _Push);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 viewDir = normalize(GetCameraPositionWS() - i.positionWS);
                float facing = saturate(abs(dot(normalize(i.normalWS), viewDir)));
                float rim = pow(1.0 - facing, _RimPower);
                half a = (rim * (1.0 - _Face) + _Face) * _Intensity;
                half3 col = _Color.rgb * a;
                return half4(MixFogColor(col, half3(0, 0, 0), i.fogFactor), 1);
            }
            ENDHLSL
        }
    }
}
