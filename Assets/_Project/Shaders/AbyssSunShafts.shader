Shader "Hidden/Abyss/SunShafts"
{
    // Screen-space sun shafts: 0 builds a mask of the sky and the far fog around the sun from the camera depth, 1-2 blur it
    // radially toward the sun (long then short), 3 adds the shafts to the frame, 4 copies.
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off Blend Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        float4 _AbyssSunScreen; // xy = sun in viewport, z = aspect, w = unused
        half4 _AbyssShaftColor;
        TEXTURE2D_X(_AbyssShaftTex);

        half3 Radial(float2 uv, float length)
        {
            float2 delta = (_AbyssSunScreen.xy - uv) * length / 20.0;
            half3 sum = 0; half weight = 1.0, total = 0.0;
            [unroll] for (int s = 0; s < 20; s++)
            {
                sum += SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv).rgb * weight;
                total += weight; weight *= 0.95; uv += delta;
            }
            return sum / total;
        }
        ENDHLSL

        Pass
        {
            Name "Mask"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float raw = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, i.texcoord).r;
                float sky = smoothstep(0.72, 1.0, Linear01Depth(raw, _ZBufferParams)); // the sky and what the fog already swallowed
                float2 d = (i.texcoord - _AbyssSunScreen.xy) * float2(_AbyssSunScreen.z, 1.0);
                float glow = exp(-dot(d, d) * 5.0) + exp(-dot(d, d) * 60.0) * 0.6;
                return half4(_AbyssShaftColor.rgb * sky * glow, 1.0);
            }
            ENDHLSL
        }
        Pass
        {
            Name "BlurLong"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Varyings i) : SV_Target { UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); return half4(Radial(i.texcoord, 0.85), 1.0); }
            ENDHLSL
        }
        Pass
        {
            Name "BlurShort"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Varyings i) : SV_Target { UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); return half4(Radial(i.texcoord, 0.3), 1.0); }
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
                c.rgb += SAMPLE_TEXTURE2D_X(_AbyssShaftTex, sampler_LinearClamp, i.texcoord).rgb;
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
