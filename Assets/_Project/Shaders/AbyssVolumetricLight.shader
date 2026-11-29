Shader "Hidden/Abyss/VolumetricLight"
{
    // Volumetric sunlight: 0 marches each view ray through the main light's shadow map (half resolution, jittered), so light
    // pours between trees and ridges as visible beams; 1 blurs the result; 2 adds it to the frame; 3 copies.
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off Blend Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        float4 _AbyssVolume;       // x = max distance (m), y = density, z = forward scattering (g), w = unused
        half4 _AbyssVolumeColor;   // sun colour x strength
        TEXTURE2D_X(_AbyssVolumeTex);
        ENDHLSL

        Pass
        {
            Name "March"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float raw = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, i.texcoord).r;
                float3 end = ComputeWorldSpacePosition(i.texcoord, raw, UNITY_MATRIX_I_VP);
                float3 start = _WorldSpaceCameraPos;
                float3 ray = end - start;
                float travel = min(max(0.001, sqrt(dot(ray, ray))), _AbyssVolume.x);
                float3 dir = normalize(ray);
                const int Steps = 24;
                float stepLength = travel / Steps;
                float jitter = frac(52.9829189 * frac(dot(i.positionCS.xy, float2(0.06711056, 0.00583715)))); // hides the banding
                float lit = 0.0;
                [loop] for (int s = 0; s < Steps; s++)
                {
                    float3 p = start + dir * ((s + jitter) * stepLength);
                    lit += MainLightRealtimeShadow(TransformWorldToShadowCoord(p));
                }
                lit *= stepLength * _AbyssVolume.y;
                float g = _AbyssVolume.z, cosTheta = dot(dir, _MainLightPosition.xyz);
                float phase = (1.0 - g * g) / (4.0 * PI * pow(abs(1.0 + g * g - 2.0 * g * cosTheta), 1.5)); // Henyey-Greenstein: brighter toward the sun
                return half4(_AbyssVolumeColor.rgb * lit * phase * 4.0 * PI, 1.0);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Blur"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 t = abs(float2(ddx(i.texcoord.x), ddy(i.texcoord.y))) * 1.5;
                half3 c = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, i.texcoord).rgb * 2.0;
                c += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, i.texcoord + float2(t.x, t.y)).rgb;
                c += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, i.texcoord + float2(-t.x, t.y)).rgb;
                c += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, i.texcoord + float2(t.x, -t.y)).rgb;
                c += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, i.texcoord - t).rgb;
                return half4(c / 6.0, 1.0);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Composite"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 c = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, i.texcoord);
                c.rgb += SAMPLE_TEXTURE2D_X(_AbyssVolumeTex, sampler_LinearClamp, i.texcoord).rgb;
                return c;
            }
            ENDHLSL
        }
        Pass
        {
            Name "Copy"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Varyings i) : SV_Target { UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, i.texcoord); }
            ENDHLSL
        }
    }
}
