// Stylized low-poly props and vegetation: vertex-coloured, faceted, GPU-instanced, with global wind sway
// (uv0.x = sway weight from base 0 to tip 1, uv0.y = flexibility) and an emissive mask in vertex alpha
// (crystals, bioluminescent fungi, lanterns). Snow/wet response follows the global weather.
Shader "Abyss/Prop"
{
    Properties
    {
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _WindStrength ("Wind Strength (m)", Range(0, 3)) = 0.35
        _EmissionColor ("Emission", Color) = (0, 0, 0, 1)
        _Smoothness ("Smoothness", Range(0, 1)) = 0.1
        _WetResponse ("Wetness Response", Range(0, 1)) = 0
        _CoverColor ("Top Cover", Color) = (0.93, 0.96, 1, 1)
        _CoverAmount ("Top Cover Amount", Range(0, 1)) = 0
        _PulseResponse ("Heartbeat Pulse Response", Range(0, 1)) = 0
        _Translucency ("Leaf Translucency (sun through leaves)", Range(0, 2)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull [_Cull]

        HLSLINCLUDE
        #include "AbyssLowPolyCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _Tint, _EmissionColor, _CoverColor;
            float _WindStrength, _Smoothness, _WetResponse, _CoverAmount, _Cull, _PulseResponse, _Translucency;
        CBUFFER_END

        float3 PropWorldPosition(float3 positionOS, float2 sway)
        {
            float3 positionWS = TransformObjectToWorld(positionOS);
            float3 pivotWS = TransformObjectToWorld(float3(0, 0, 0));
            return positionWS + AbyssWindOffset(positionWS, pivotWS, sway.x, sway.y * _WindStrength);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; half4 color : TEXCOORD2; float fogFactor : TEXCOORD3; half soft : TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID };

            Varyings Vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input); UNITY_TRANSFER_INSTANCE_ID(input, o);
                o.positionWS = PropWorldPosition(input.positionOS.xyz, input.uv);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.color = input.color;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                o.soft = (half)saturate(input.uv1.x); // 1 on crowns and blades: soft authored normals instead of facets
                return o;
            }

            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 viewDir = SafeNormalize(GetWorldSpaceNormalizeViewDir(i.positionWS));
                float3 n = AbyssFacetNormal(i.positionWS, viewDir);
                if (i.soft > 0.001) // authored soft normals (crowns, grass); everything else keeps its facets
                {
                    float3 meshNormal = AbyssSafeNormal(i.normalWS, n) * (front ? 1.0 : -1.0);
                    n = AbyssSafeNormal(lerp(n, meshNormal, i.soft), n);
                }
                half3 albedo = i.color.rgb * _Tint.rgb;
                float cover = smoothstep(0.55, 0.75, n.y) * _CoverAmount;
                albedo = lerp(albedo, _CoverColor.rgb, cover);
                float wet = _AbyssWetness * _WetResponse;
                albedo *= 1.0 - wet * 0.3;
                half3 emission = _EmissionColor.rgb * i.color.a * i.color.rgb * lerp(1.0, 0.3 + 0.9 * _AbyssHeartPulse, _PulseResponse);
                if (_Translucency > 0.0) // the sun shining through leaves, petals and grass from behind
                {
                    Light sun = GetMainLight();
                    half back = pow(saturate(dot(-viewDir, sun.direction)), 3.0);
                    emission += albedo * sun.color * back * _Translucency * 0.8;
                }
                return AbyssShadeWrap(i.positionWS, i.positionCS, n, albedo, saturate(_Smoothness + wet * 0.5), emission, i.fogFactor, lerp(0.2, 0.7, i.soft));
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 ShadowVert(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return AbyssShadowPositionCS(PropWorldPosition(input.positionOS.xyz, input.uv), TransformObjectToWorldNormal(input.normalOS));
            }
            half4 ShadowFrag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 DepthVert(Attributes input) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(input); return TransformWorldToHClip(PropWorldPosition(input.positionOS.xyz, input.uv)); }
            half DepthFrag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex DNVert
            #pragma fragment DNFrag
            #pragma multi_compile_instancing
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; };
            Varyings DNVert(Attributes input)
            {
                Varyings o; UNITY_SETUP_INSTANCE_ID(input);
                o.positionWS = PropWorldPosition(input.positionOS.xyz, input.uv); o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS); return o;
            }
            half4 DNFrag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            { return half4(AbyssFacetNormal(i.positionWS, GetWorldSpaceNormalizeViewDir(i.positionWS)), 0.0); }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
