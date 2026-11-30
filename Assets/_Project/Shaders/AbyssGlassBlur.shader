Shader "Hidden/Abyss/GlassBlur"
{
    // Dual-filter blur behind the glass UI. Passes 0-1 run in the render graph (camera frame), passes 2-4 through
    // Graphics.Blit (menu videos: 2 down, 3 up, 4 cross-fade between two clips).
    Properties
    {
        _MainTex ("Source", 2D) = "black" {}
        _NextTex ("Next clip", 2D) = "black" {}
        _Mix ("Cross-fade", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off Blend Off

        Pass
        {
            Name "GraphDown"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            half4 Tap(float2 uv) { return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv); }
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv = i.texcoord, t = abs(float2(ddx(uv.x), ddy(uv.y))) * 0.5;
                half4 c = Tap(uv) * 4.0 + Tap(uv - t) + Tap(uv + t) + Tap(uv + float2(t.x, -t.y)) + Tap(uv - float2(t.x, -t.y));
                return half4(c.rgb / 8.0, 1.0);
            }
            ENDHLSL
        }
        Pass
        {
            Name "GraphUp"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            half4 Tap(float2 uv) { return SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv); }
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv = i.texcoord, t = abs(float2(ddx(uv.x), ddy(uv.y)));
                half4 c = Tap(uv + float2(-t.x * 2.0, 0.0)) + Tap(uv + float2(t.x * 2.0, 0.0)) + Tap(uv + float2(0.0, t.y * 2.0)) + Tap(uv + float2(0.0, -t.y * 2.0));
                c += (Tap(uv + float2(-t.x, t.y)) + Tap(uv + t) + Tap(uv + float2(t.x, -t.y)) + Tap(uv - t)) * 2.0;
                return half4(c.rgb / 12.0, 1.0);
            }
            ENDHLSL
        }
        Pass
        {
            Name "BlitDown"
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _MainTex_TexelSize;
            fixed4 Frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv, t = _MainTex_TexelSize.xy;
                fixed4 c = tex2D(_MainTex, uv) * 4.0 + tex2D(_MainTex, uv - t) + tex2D(_MainTex, uv + t) + tex2D(_MainTex, uv + float2(t.x, -t.y)) + tex2D(_MainTex, uv - float2(t.x, -t.y));
                return fixed4(c.rgb / 8.0, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "BlitUp"
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _MainTex_TexelSize;
            fixed4 Frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv, t = _MainTex_TexelSize.xy * 0.5;
                fixed4 c = tex2D(_MainTex, uv + float2(-t.x * 2.0, 0.0)) + tex2D(_MainTex, uv + float2(t.x * 2.0, 0.0)) + tex2D(_MainTex, uv + float2(0.0, t.y * 2.0)) + tex2D(_MainTex, uv + float2(0.0, -t.y * 2.0));
                c += (tex2D(_MainTex, uv + float2(-t.x, t.y)) + tex2D(_MainTex, uv + t) + tex2D(_MainTex, uv + float2(t.x, -t.y)) + tex2D(_MainTex, uv - t)) * 2.0;
                return fixed4(c.rgb / 12.0, 1.0);
            }
            ENDCG
        }
        Pass
        {
            Name "ClipFade"
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _NextTex; float _Mix;
            fixed4 Frag(v2f_img i) : SV_Target { return fixed4(lerp(tex2D(_MainTex, i.uv).rgb, tex2D(_NextTex, i.uv).rgb, _Mix), 1.0); }
            ENDCG
        }
    }
}
