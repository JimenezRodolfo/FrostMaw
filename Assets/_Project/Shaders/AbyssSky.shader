// Stylized open sky: a zenith-to-horizon gradient whose horizon is the layer's fog (so far land melts into it), a sun
// disc with a warm halo, and two layers of drifting clouds lit from the sun side. Colours come from globals set by
// AbyssAtmosphere each frame, so the material asset never changes at runtime.
Shader "Abyss/Sky"
{
    Properties
    {
        _SunSize ("Sun Radius (deg)", Range(0.2, 5)) = 1.6
        _CloudCover ("Cloud Cover", Range(0, 1)) = 0.48
        _CloudScale ("Cloud Scale", Range(0.1, 4)) = 0.9
        _CloudSpeed ("Cloud Speed", Range(0, 0.1)) = 0.008
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "AbyssLowPolyCommon.hlsl"

            float _SunSize, _CloudCover, _CloudScale, _CloudSpeed;
            half4 _AbyssSkyZenith, _AbyssSkyHorizon; // set by AbyssAtmosphere

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 direction : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.direction = input.positionOS.xyz;
                return o;
            }

            float Clouds(float2 uv)
            {
                float n = AbyssValueNoise(float3(uv, 0.0)) * 0.55 + AbyssValueNoise(float3(uv * 2.1, 3.7)) * 0.3 + AbyssValueNoise(float3(uv * 4.3, 7.1)) * 0.15;
                return n;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.direction);
                half3 zenith = _AbyssSkyZenith.rgb, horizon = _AbyssSkyHorizon.rgb;
                half3 sky = lerp(horizon, zenith, pow(saturate(d.y), 0.5));
                if (d.y < 0.0) sky = horizon;
                float3 toSun = _MainLightPosition.xyz;
                float facing = dot(d, toSun);
                half3 sunColour = _MainLightColor.rgb;
                sky += sunColour * (pow(saturate(facing), 12.0) * 0.35 + pow(saturate(facing), 2.0) * 0.08); // warm halo around the sun
                float cosR = cos(radians(_SunSize));
                sky += sunColour * smoothstep(cosR - 0.0006, cosR + 0.0002, facing) * 6.0; // the disc itself, bright enough to bloom
                if (d.y > 0.0)
                {
                    float2 drift = _Time.y * _CloudSpeed * float2(1.0, 0.35);
                    float2 uv = d.xz / (d.y + 0.12) * _CloudScale;
                    float body = Clouds(uv + drift), detail = Clouds(uv * 1.7 - drift * 1.4 + 11.0);
                    float cover = smoothstep(_CloudCover, _CloudCover + 0.22, body * 0.75 + detail * 0.25) * saturate(d.y * 5.0);
                    half3 lit = lerp(horizon * 0.9 + zenith * 0.1, half3(1.0, 1.0, 1.0), 0.75) * (0.75 + 0.35 * saturate(facing));
                    half3 shade = lerp(zenith, horizon, 0.5) * 0.85;
                    half3 cloud = lerp(shade, lit, saturate(body * 1.4 - 0.2)) + sunColour * pow(saturate(facing), 6.0) * 0.6; // silver lining near the sun
                    sky = lerp(sky, cloud, cover * 0.92);
                }
                return half4(sky, 1.0);
            }
            ENDHLSL
        }
    }
}
