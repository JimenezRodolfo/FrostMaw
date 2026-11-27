// Stylized low-poly abyss terrain: faceted lighting, rock strata banding, slope-driven top cover (snow / moss / leaf
// litter) masked by vertex alpha (0 under overhangs), vertex colour tint, rain wetness and optional ice fresnel.
Shader "Abyss/Terrain"
{
    Properties
    {
        _RockColor ("Rock", Color) = (0.42, 0.45, 0.52, 1)
        _RockDark ("Rock Dark", Color) = (0.24, 0.26, 0.32, 1)
        _StrataColor ("Strata", Color) = (0.55, 0.58, 0.66, 1)
        _StrataScale ("Strata Frequency", Float) = 0.25
        _StrataStrength ("Strata Strength", Range(0, 1)) = 0.14
        _TopColor ("Top Cover", Color) = (0.92, 0.95, 1, 1)
        _TopColor2 ("Top Cover Variation", Color) = (0.92, 0.95, 1, 1)
        _Sparkle ("Cover Sparkle (snow glitter in the sun)", Range(0, 4)) = 0
        _SoftCover ("Soft Cover (rolling ground: smooth normals on grass and snow)", Range(0, 1)) = 0
        _BackShade ("Back Face Shade", Range(0, 1)) = 0.55
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        _TopThreshold ("Top Cover Slope", Range(0, 1)) = 0.62
        _TopSoftness ("Top Cover Softness", Range(0.01, 0.5)) = 0.08
        _NoiseScale ("Noise Scale", Float) = 0.12
        _NoiseStrength ("Noise Strength", Range(0, 1)) = 0.35
        _Smoothness ("Smoothness", Range(0, 1)) = 0.12
        _WetResponse ("Wetness Response", Range(0, 1)) = 0
        _FresnelColor ("Ice Fresnel", Color) = (0, 0, 0, 1)
        _FresnelPower ("Ice Fresnel Power", Range(0.5, 8)) = 3
        _VeinGlow ("Vein Glow (HDR vertex colour above 1)", Color) = (0, 0, 0, 1)
        _VeinScale ("Procedural Vein Frequency (0 = off)", Float) = 0
        _VeinWidth ("Procedural Vein Width", Range(0.002, 0.2)) = 0.03
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        LOD 200
        Cull [_Cull]

        HLSLINCLUDE
        #include "AbyssLowPolyCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _RockColor, _RockDark, _StrataColor, _TopColor, _TopColor2, _FresnelColor, _VeinGlow;
            float _StrataScale, _StrataStrength, _TopThreshold, _TopSoftness, _NoiseScale, _NoiseStrength, _Smoothness, _WetResponse, _FresnelPower, _VeinScale, _VeinWidth, _Sparkle, _SoftCover, _BackShade;
        CBUFFER_END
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

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; half4 color : TEXCOORD2; float fogFactor : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };

            Varyings Vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input); UNITY_TRANSFER_INSTANCE_ID(input, o);
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = p.positionCS; o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.color = input.color;
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 viewDir = SafeNormalize(GetWorldSpaceNormalizeViewDir(i.positionWS));
                float3 n = AbyssFacetNormal(i.positionWS, viewDir);
                float3 smoothN = AbyssSafeNormal(i.normalWS, n) * (front ? 1.0 : -1.0);
                float noise = AbyssValueNoise(i.positionWS * _NoiseScale);
                float fine = AbyssValueNoise(i.positionWS * _NoiseScale * 4.1 + 17.0);
                half3 rock = lerp(_RockDark.rgb, _RockColor.rgb, saturate(noise * 1.2 - 0.1));
                float band = sin((i.positionWS.y + noise * 6.0) * _StrataScale) * 0.5 + 0.5;
                rock = lerp(rock, _StrataColor.rgb, step(0.8, band) * step(0.42, fine) * _StrataStrength); // broken strata, not stripes
                rock *= lerp(1.0 - _NoiseStrength * 0.5, 1.0 + _NoiseStrength * 0.25, fine);
                rock *= i.color.rgb;
                half macro = (half)AbyssValueNoise(i.positionWS * 0.011 + 31.0), macroHue = (half)AbyssValueNoise(i.positionWS * 0.0045 + 7.0);
                rock *= lerp(half3(0.86, 0.88, 0.92), half3(1.1, 1.06, 1.0), macro) * lerp(half3(1.04, 0.98, 0.94), half3(0.95, 1.0, 1.06), macroHue); // broad sunlit and shaded swathes
                float cover = smoothstep(_TopThreshold - _TopSoftness, _TopThreshold + _TopSoftness, n.y + (noise - 0.5) * 0.25) * i.color.a;
                float patches = AbyssValueNoise(i.positionWS * 0.045 + 5.3) * 0.65 + AbyssValueNoise(i.positionWS * 0.17 + 1.7) * 0.35; // drifts and patches across the cover
                half3 top = lerp(_TopColor.rgb, _TopColor2.rgb, smoothstep(0.35, 0.7, patches));
                top *= lerp(half(0.92), half(1.05), macro);
                // brush strokes in the cover: blades of grass and wind-combed snow at two crossing scales
                half strokes = (half)(AbyssValueNoise(float3(i.positionWS.x * 1.7, i.positionWS.y * 0.4, i.positionWS.z * 0.42)) * 0.5 + AbyssValueNoise(float3(i.positionWS.x * 0.42, i.positionWS.y * 0.4 + 9.0, i.positionWS.z * 1.7)) * 0.5);
                top *= lerp(half(0.9), half(1.07), strokes);
                half3 albedo = lerp(rock, top, cover);
                albedo *= front ? 1.0 : _BackShade; // the inside of a wall seen through a gap reads as dark rock, never as a black hole
                float wet = _AbyssWetness * _WetResponse;
                albedo *= 1.0 - wet * 0.35;
                half smooth = saturate(_Smoothness + wet * 0.55 * (1.0 - cover * 0.5));
                half3 emission = _FresnelColor.rgb * pow(1.0 - saturate(dot(n, viewDir)), _FresnelPower);
                half vein = saturate(max(i.color.r, max(i.color.g, i.color.b)) - 1.0); // veins are painted brighter than white
                if (_VeinScale > 0.0) // thin branching veins drawn in world space, independent of the facet size
                {
                    float3 q = i.positionWS * _VeinScale;
                    q += (float3(AbyssValueNoise(q * 0.45 + 3.1), AbyssValueNoise(q * 0.45 + 7.7), AbyssValueNoise(q * 0.45 + 1.3)) - 0.5) * 1.8;
                    float n1 = AbyssValueNoise(q), n2 = AbyssValueNoise(q * 2.3 + 11.0);
                    float w1 = max(_VeinWidth, fwidth(n1)), w2 = max(_VeinWidth * 0.6, fwidth(n2));
                    float lines = max(1.0 - smoothstep(0.0, w1, abs(n1 - 0.5)), (1.0 - smoothstep(0.0, w2, abs(n2 - 0.5))) * 0.55);
                    vein = max(vein, lines);
                }
                emission += _VeinGlow.rgb * vein * (0.3 + 0.7 * _AbyssHeartPulse);
                if (_Sparkle > 0.0) // glitter: tiny crystals in the cover catch the sun as you move
                {
                    float3 cell = floor(i.positionWS * 7.0);
                    float glint = step(0.985, AbyssHash31(cell + floor(viewDir * 3.0)));
                    Light sun = GetMainLight();
                    emission += sun.color * glint * cover * saturate(dot(n, sun.direction)) * _Sparkle;
                }
                float soft = cover * _SoftCover; // grass and snow roll softly over the ground; bare rock keeps its facets
                float3 shadeN = soft > 0.001 ? AbyssSafeNormal(lerp(n, dot(smoothN, viewDir) > 0.0 ? smoothN : n, soft), n) : n;
                return AbyssShadeWrap(i.positionWS, i.positionCS, shadeN, albedo, smooth, emission, i.fogFactor, 0.2 + 0.3 * soft);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Back
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 ShadowVert(Attributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                return AbyssShadowPositionCS(TransformObjectToWorld(input.positionOS.xyz), TransformObjectToWorldNormal(input.normalOS));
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
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 DepthVert(Attributes input) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(input); return TransformObjectToHClip(input.positionOS.xyz); }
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
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; };
            Varyings DNVert(Attributes input)
            {
                Varyings o; UNITY_SETUP_INSTANCE_ID(input);
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS); return o;
            }
            half4 DNFrag(Varyings i) : SV_Target { return half4(AbyssFacetNormal(i.positionWS, GetWorldSpaceNormalizeViewDir(i.positionWS)), 0.0); }
            ENDHLSL
        }
    }
    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
